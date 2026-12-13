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
            ground.Type = PrimitiveType.Cube;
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
