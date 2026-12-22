using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using InventorySystem.Items.Coin;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using PlayerRoles.Voice.LandlinePhones;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.ServerTests
{
    public static class ExampleTests
    {
        private const string Prefix = "example/";

        private static string Folder(string mod) => Path.Combine(ZPaths.Mods, "example-" + mod);

        private static void Install(string mod)
        {
            Assembly assembly = typeof(ExampleTests).Assembly;
            foreach (string name in assembly.GetManifestResourceNames())
            {
                string path = name.Replace('\\', '/');
                if (!path.StartsWith(Prefix + mod + "/", System.StringComparison.Ordinal))
                    continue;

                string target = Path.Combine(Folder(mod), path.Substring(Prefix.Length + mod.Length + 1));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using (Stream source = assembly.GetManifestResourceStream(name))
                using (FileStream file = File.Create(target))
                    source.CopyTo(file);
            }

            ZMods.Rescan();
        }

        private static void Uninstall(string mod)
        {
            if (Directory.Exists(Folder(mod)))
                Directory.Delete(Folder(mod), true);
            ZMods.Rescan();
        }

        private static void CheckMod(Test t, string id)
        {
            ZMod mod = ZMods.Find(id);
            t.True(mod != null && mod.Enabled, "the mod " + id + " is on");
            if (mod == null)
                return;
            t.True(mod.Problems.Count == 0, "without problems: " + string.Join("; ", mod.Problems));
            foreach (ZProject project in mod.Projects)
                foreach (ZDiagnostic item in project.Program.Diagnostics.Items)
                    t.True(false, "compiler: " + item);
        }

        private static ZProject LogicOf(Test t, string schematic)
        {
            ZProject project = ZNextgen.Projects.FirstOrDefault(x => x.Schematic != null && x.Schematic.Name == schematic);
            t.True(project != null, "the schematic " + schematic + " stands with its logic");
            if (project != null)
                foreach (ZDiagnostic item in project.Program.Diagnostics.Items)
                    t.True(false, "compiler: " + item);
            return project;
        }

        private static bool ScreenHidden()
        {
            GameObject screen = GameObject.Find("StartRound");
            return screen != null && screen.transform.localScale == Vector3.zero;
        }

        private static IEnumerator<float> Until(ZProject rules, string state, float limit)
        {
            for (float waited = 0f; waited < limit && ZValues.ToText(Test.Value(rules, "state")) != state; waited += Timing.DeltaTime)
                yield return Timing.WaitForOneFrame;
        }

        private static bool Faces(Player npc, Vector3 direction) => Vector3.Dot(npc.Rotation * Vector3.forward, direction) > 0.9f;

        [ZTest("examples.courier", Timeout = 90f)]
        public static IEnumerator<float> Courier(Test t)
        {
            Install("Courier");
            try
            {
                CheckMod(t, "courier");
                ZProject project = ZMods.Find("courier")?.Projects.FirstOrDefault();
                if (project == null)
                    yield break;

                Player runner = t.Dummy("runner");
                Player watcher = t.Dummy("watcher");
                yield return Timing.WaitForSeconds(0.5f);
                Library.DataActions.SendSignal("courier.call", null);
                yield return Timing.WaitForSeconds(0.3f);
                ZPhone phone = Test.Value(project, "callPhone") as ZPhone;
                t.Equal("ringing", Test.Value(project, "phase"), "a phone rings");
                t.True(phone != null && phone.State == LandlinePhone.PhoneState.Ringing, "it is the chosen one");
                if (phone == null)
                    yield break;
                phone.Base.ServerInteract(runner.ReferenceHub, 0);
                yield return Timing.WaitForSeconds(0.5f);
                t.Equal("running", Test.Value(project, "phase"), "answering starts the job");
                t.Equal(runner, Test.Value(project, "courier"), "for the player who answered");
                t.True(Panels.Instance.LooksOf(runner).Count >= 2 && Outlines.Instance.EffectOf(runner) != null, "the courier has a bar and an outline");
                t.True(Panels.Instance.LooksOf(watcher).Count >= 1, "the others are told");
                yield return Timing.WaitForSeconds(2.2f);
                ZPhone goal = Test.Value(project, "goalPhone") as ZPhone;
                t.True(goal != null && !goal.Equals(phone), "the goal is another phone");
                goal?.Base.ServerInteract(watcher.ReferenceHub, 0);
                t.Equal("running", Test.Value(project, "phase"), "somebody else cannot deliver");
                Library.PhoneActions.HangUp(goal);
                yield return Timing.WaitForSeconds(0.1f);
                goal?.Base.ServerInteract(runner.ReferenceHub, 0);
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal("idle", Test.Value(project, "phase"), "the courier can");
                t.Equal(1d, Test.Value(project, "deliveries", runner), "the packet is counted");
                t.True(Outlines.Instance.EffectOf(runner) == null, "the outline is gone");

                Library.DataActions.SendSignal("courier.call", null);
                yield return Timing.WaitForSeconds(0.3f);
                (Test.Value(project, "callPhone") as ZPhone)?.Base.ServerInteract(watcher.ReferenceHub, 0);
                yield return Timing.WaitForSeconds(0.5f);
                watcher.Kill();
                yield return Timing.WaitForSeconds(0.5f);
                t.Equal("idle", Test.Value(project, "phase"), "a dead courier ends the job");
            }
            finally
            {
                foreach (ZPhone used in Library.PhoneActions.AllPhones())
                    Library.PhoneActions.HangUp(used);
                Uninstall("Courier");
            }
        }

        [ZTest("examples.freeze", Timeout = 150f)]
        public static IEnumerator<float> Freeze(Test t)
        {
            Install("Freeze");
            try
            {
                yield return Timing.WaitForSeconds(2f);
                CheckMod(t, "freeze");
                ZProject rules = ZMods.Find("freeze").Projects.FirstOrDefault(x => x.Schematic == null);
                ZProject arena = LogicOf(t, "FreezeArena");
                if (rules == null || arena == null)
                    yield break;

                Transform field = arena.Schematic.transform;
                Player runner = t.Dummy("runner");
                Player mover = t.Dummy("mover");
                yield return Timing.WaitForSeconds(0.5f);

                ServerConsole.EnterCommand("freeze start");
                yield return Timing.WaitForSeconds(2.5f);
                t.Equal("countdown", Test.Value(rules, "state"), "the countdown runs");
                Vector3 line = field.TransformPoint(new Vector3(0f, 1.1f, -17f));
                t.True(Mathf.Abs(runner.Position.z - line.z) < 1f && Mathf.Abs(runner.Position.y - line.y) < 1.5f && Mathf.Abs(runner.Position.x - line.x) < 6f,
                    "the runners stand on the start line: " + (runner.Position - line));
                t.True(Faces(runner, field.forward), "and look down the track: " + runner.Rotation * Vector3.forward);
                Npc warden = NpcFeature.Instance.Find("warden");
                t.True(warden != null && warden.Exists, "The Warden stands at the end");
                if (warden == null || !warden.Exists)
                    yield break;
                t.True(warden.Player.Scale.y > 2.9f, "three times as big: " + warden.Player.Scale);

                IEnumerator<float> wait = Until(rules, "green", 8f);
                while (wait.MoveNext())
                    yield return wait.Current;
                t.Equal("green", Test.Value(rules, "state"), "the light turns green");
                yield return Timing.WaitForSeconds(0.5f);
                t.True(Faces(warden.Player, field.forward), "while it is green The Warden looks away: " + warden.Player.Rotation * Vector3.forward);
                runner.Position += field.forward * 3f;
                mover.Position += field.forward * 3f;

                wait = Until(rules, "red", 10f);
                while (wait.MoveNext())
                    yield return wait.Current;
                t.Equal("red", Test.Value(rules, "state"), "then red");
                t.True(Faces(warden.Player, -field.forward), "and The Warden looks at the runners: " + warden.Player.Rotation * Vector3.forward);
                t.True(runner.IsAlive && mover.IsAlive, "moving on green is allowed");
                yield return Timing.WaitForSeconds(0.3f);
                mover.Position += field.right * 0.8f;
                yield return Timing.WaitForSeconds(0.5f);
                t.True(!mover.IsAlive, "who moves on red is out: " + (mover.IsAlive ? "state " + Test.Value(rules, "state") + ", mark " + Test.Value(rules, "mark", mover) + ", now " + mover.Position + ", done " + Test.Value(rules, "done", mover) + ", clock " + Test.Value(rules, "clock") : string.Empty));
                t.True(runner.IsAlive, "who stands still is not");

                wait = Until(rules, "green", 8f);
                while (wait.MoveNext())
                    yield return wait.Current;
                runner.Position = field.TransformPoint(new Vector3(0f, 1.1f, 13.8f));
                yield return Timing.WaitForSeconds(1f);
                t.True(Test.Value(rules, "results").ToString().Contains("runner"), "crossing the line is written down: " + Test.Value(rules, "results"));
                t.True(ZValues.ToNumber(Test.Value(rules, "best")) > 0d, "with a record time: " + Test.Value(rules, "best"));

                wait = Until(rules, "off", 20f);
                while (wait.MoveNext())
                    yield return wait.Current;
                t.Equal("off", Test.Value(rules, "state"), "the game ends when nobody is still running");
                t.True(runner.IsAlive, "the winner stays on the field");

                ServerConsole.EnterCommand("freeze start");
                yield return Timing.WaitForSeconds(2.5f);
                t.True(mover.IsAlive && runner.IsAlive && Mathf.Abs(mover.Position.z - line.z) < 1f, "a second game brings everyone back to the line");
                ServerConsole.EnterCommand("freeze stop");
                Round.IsLocked = true;
                yield return Timing.WaitForSeconds(1.5f);
                t.Equal("off", Test.Value(rules, "state"), "the game can be stopped");
                t.Equal(RoleTypeId.Spectator, runner.Role, "and the players are let go");
                t.True(NpcFeature.Instance.Find("warden") == null, "The Warden leaves");
                t.True(!RespawnWaves.PrimaryMtfWave.IsForcefullyPaused, "waves may come again");
            }
            finally
            {
                ServerConsole.EnterCommand("freeze stop");
                Uninstall("Freeze");
                Round.IsLocked = true;
            }
        }

        [ZTest("examples.lobby", Timeout = 60f)]
        public static IEnumerator<float> Lobby(Test t)
        {
            Player waiting = t.Dummy("waiting");
            yield return Timing.WaitForSeconds(0.5f);
            Install("Lobby");
            try
            {
                yield return Timing.WaitForSeconds(2f);
                CheckMod(t, "lobby");
                ZProject box = LogicOf(t, "ZamertLobby");
                t.True(ScreenHidden(), "the game's waiting screen is hidden");
                if (box == null)
                    yield break;

                ReferenceHub.TryGetHostHub(out ReferenceHub host);
                try
                {
                    host.characterClassManager.NetworkRoundStarted = false;
                    PlayerEvents.OnJoined(new PlayerJoinedEventArgs(waiting.ReferenceHub));
                    yield return Timing.WaitForSeconds(1.5f);
                    Vector3 spot = box.Schematic.transform.TransformPoint(new Vector3(0f, 0.6f, -2f));
                    t.Equal(RoleTypeId.Tutorial, waiting.Role, "a player who joins is brought into the lobby");
                    t.True(Vector3.Distance(waiting.Position, spot) < 2.5f, "and stands in the room: " + (waiting.Position - spot));
                    t.True(waiting.IsGodModeEnabled, "and cannot be hurt");

                    host.characterClassManager.NetworkRoundStarted = true;
                    LabApi.Events.Handlers.ServerEvents.OnRoundStarted();
                    t.Equal(RoleTypeId.None, waiting.Role, "when the round starts they are handed back to the game");
                    t.True(!waiting.IsGodModeEnabled, "and can be hurt again");
                }
                finally
                {
                    host.characterClassManager.NetworkRoundStarted = true;
                }
            }
            finally
            {
                Uninstall("Lobby");
            }

            yield return Timing.WaitForSeconds(0.5f);
            t.True(!ScreenHidden(), "without the mod the waiting screen is back");
        }

        [ZTest("examples.robot", Timeout = 90f)]
        public static IEnumerator<float> Robot(Test t)
        {
            Install("Robot");
            try
            {
                yield return Timing.WaitForSeconds(2f);
                CheckMod(t, "robot");
                Npc robot = NpcFeature.Instance.Find("robot");
                t.True(robot != null && robot.Exists, "the robot is there");
                if (robot == null || !robot.Exists)
                    yield break;

                Vector3 start = robot.Player.Position;
                for (float waited = 0f; waited < 20f && Vector3.Distance(robot.Player.Position, start) < 3f; waited += 0.5f)
                    yield return Timing.WaitForSeconds(0.5f);
                t.True(Vector3.Distance(robot.Player.Position, start) >= 3f, "it walks around on its own: " + (robot.Player.Position - start));

                robot.Stop(true);
                Player friend = t.Dummy("friend");
                friend.Position = robot.Player.Position + robot.Player.Rotation * Vector3.forward * 1.2f;
                yield return Timing.WaitForSeconds(0.5f);
                robot.Toy.Base.ServerInteract(friend.ReferenceHub, 0);
                yield return Timing.WaitForSeconds(0.3f);
                ZProject logic = ZMods.Find("robot").Projects.First();
                t.True(Test.Value(logic, "friend") == friend, "pressing E makes friends");
                t.True(robot.IsWalking, "and it comes along");

                friend.Position = start;
                for (float waited = 0f; waited < 30f && Vector3.Distance(robot.Player.Position, friend.Position) > 3.4f; waited += 0.5f)
                    yield return Timing.WaitForSeconds(0.5f);
                t.True(Vector3.Distance(robot.Player.Position, friend.Position) <= 3.4f, "it follows its friend: " + Vector3.Distance(robot.Player.Position, friend.Position));
            }
            finally
            {
                Uninstall("Robot");
            }

            yield return Timing.WaitForSeconds(0.5f);
            t.True(NpcFeature.Instance.Find("robot") == null, "the robot leaves with its mod");
        }

        [ZTest("examples.garden", Timeout = 60f)]
        public static IEnumerator<float> Garden(Test t)
        {
            Install("SurfaceGarden");
            try
            {
                yield return Timing.WaitForSeconds(2f);
                CheckMod(t, "surface-garden");
                ZProject garden = LogicOf(t, "ZamertGarden");
                if (garden == null)
                    yield break;

                Vector3 middle = garden.Schematic.transform.TransformPoint(new Vector3(2.5f, 1.3f, 0f));
                Player visitor = t.Dummy("visitor");
                visitor.Position = middle;
                visitor.Health = 50f;
                yield return Timing.WaitForSeconds(3.5f);
                t.True(visitor.Health > 50f, "resting in the garden heals: " + visitor.Health);
                t.True(Vector3.Distance(visitor.Position, middle) < 2f, "the deck holds the visitor: " + (visitor.Position - middle));
            }
            finally
            {
                Uninstall("SurfaceGarden");
            }
        }

        [ZTest("examples.arsenal", Timeout = 60f)]
        public static IEnumerator<float> Arsenal(Test t)
        {
            Vector3 floor = new Vector3(2000f, 500f, 2000f);
            PrimitiveObjectToy ground = PrimitiveObjectToy.Create(floor, Quaternion.identity, new Vector3(20f, 1f, 20f), null, false);
            ground.Type = AdminToys.PrimitiveToyType.Cube;
            ground.Spawn();
            t.Own(ground.GameObject);
            t.Own(WaypointToy.Create(floor + Vector3.up, null, true).GameObject);
            Install("Arsenal");
            try
            {
                yield return Timing.WaitForSeconds(1f);
                CheckMod(t, "arsenal");
                Player medic = t.Dummy("medic", RoleTypeId.Scientist);
                Player hurt = t.Dummy("hurt", RoleTypeId.Scientist);
                medic.Position = floor + new Vector3(0f, 1.5f, 0f);
                hurt.Position = floor + new Vector3(0f, 1.5f, 4f);
                yield return Timing.WaitForSeconds(0.5f);
                Item pistol = ZItems.Give(medic, "HealingPistol");
                t.True(pistol is FirearmItem, "the healing pistol can be given");
                if (!(pistol is FirearmItem gun))
                    yield break;

                medic.CurrentItem = pistol;
                medic.LookRotation = Vector2.zero;
                hurt.Health = 40f;
                yield return Timing.WaitForSeconds(0.3f);
                PlayerShootingWeaponEventArgs shot = new PlayerShootingWeaponEventArgs(medic.ReferenceHub, gun.Base);
                PlayerEvents.OnShootingWeapon(shot);
                t.True(!shot.IsAllowed, "nothing is fired");
                yield return Timing.WaitForSeconds(0.3f);
                t.Near(65f, hurt.Health, 1f, "but the teammate aimed at is healed");

                Item coin = ZItems.Give(medic, "LuckyCoin");
                t.True(coin != null && coin.Base is Coin, "the lucky coin can be given");
                if (coin != null)
                {
                    medic.CurrentItem = coin;
                    PlayerEvents.OnFlippedCoin(new PlayerFlippedCoinEventArgs(medic.ReferenceHub, (Coin)coin.Base, true));
                    yield return Timing.WaitForSeconds(0.3f);
                    t.True(ZItems.NameOf(coin) == "LuckyCoin", "a flip uses one of its three uses");
                }

                LabApi.Events.Handlers.ServerEvents.OnRoundStarted();
                yield return Timing.WaitForSeconds(2f);
                t.True(Player.ReadyList.Where(x => x.Role == RoleTypeId.Scientist).SelectMany(x => x.Items).Count(x => ZItems.NameOf(x) == "HealingPistol") >= 2,
                    "at the start of a round a scientist gets a pistol");
            }
            finally
            {
                Uninstall("Arsenal");
            }
        }
    }
}
