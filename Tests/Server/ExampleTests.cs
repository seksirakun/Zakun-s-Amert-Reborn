using System;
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

        private static Transform Part(ZProject logic, string name) => logic.Schematic.AttachedBlocks.First(x => x != null && x.name == name).transform;

        private static void Use(Test t, ZProject logic, string name, Player player)
        {
            AdminToys.InvisibleInteractableToy toy = Part(logic, name).GetComponentInChildren<AdminToys.InvisibleInteractableToy>();
            t.True(toy != null, name + " can be used");
            if (toy == null)
                return;

            if (toy.InteractionDuration <= 0f)
                toy.ServerInteract(player.ReferenceHub, 0);
            else
                ((Action<ReferenceHub>)typeof(AdminToys.InvisibleInteractableToy).GetField("OnSearched", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(toy))?.Invoke(player.ReferenceHub);
        }

        private static void Beside(Player player, ZProject logic, string name) => player.Position = Part(logic, name).position + new Vector3(1.1f, 0.3f, 0f);

        private static List<Pickup> Scrap() => Pickup.List.Where(x => !x.IsDestroyed && new[] { "rusty_cog", "broken_radio", "sealed_case", "glowing_bottle" }.Any(id => ZItems.Matches(x, id))).ToList();

        private static IEnumerator<float> SellUntilQuota(Test t, ZProject rules, ZProject ship, Player seller)
        {
            for (int i = 0; i < 40 && ZValues.ToNumber(Test.Value(rules, "shiftSold")) < ZValues.ToNumber(Test.Value(rules, "shiftQuota")); i++)
            {
                Pickup next = Scrap().FirstOrDefault();
                if (next == null)
                    break;
                Item more = seller.AddItem(next);
                yield return Timing.WaitForSeconds(0.2f);
                Beside(seller, ship, "Hatch");
                seller.CurrentItem = more;
                yield return Timing.WaitForSeconds(0.8f);
                Use(t, ship, "Hatch", seller);
                yield return Timing.WaitForSeconds(0.3f);
            }

            t.True(ZValues.ToNumber(Test.Value(rules, "shiftSold")) >= ZValues.ToNumber(Test.Value(rules, "shiftQuota")), "the quota is filled: " + Test.Value(rules, "shiftSold"));
        }

        private static IEnumerator<float> PullLever(Test t, ZProject ship, Player player, float after)
        {
            Beside(player, ship, "Lever");
            yield return Timing.WaitForSeconds(0.3f);
            Use(t, ship, "Lever", player);
            yield return Timing.WaitForSeconds(after);
        }

        [ZTest("examples.scrapshift", Timeout = 240f)]
        public static IEnumerator<float> ScrapShift(Test t)
        {
            Install("ScrapShift");
            try
            {
                yield return Timing.WaitForSeconds(2f);
                CheckMod(t, "scrapshift");
                ZProject rules = ZMods.Find("scrapshift").Projects.FirstOrDefault(x => x.Schematic == null);
                ZProject ship = LogicOf(t, "ScrapShiftShip");
                ZProject beacon = LogicOf(t, "ScrapShiftBeacon");
                if (rules == null || ship == null || beacon == null)
                    yield break;

                Player ada = t.Dummy("ada");
                Player bora = t.Dummy("bora");
                yield return Timing.WaitForSeconds(0.5f);

                ServerConsole.EnterCommand("shift start");
                yield return Timing.WaitForSeconds(3f);
                t.Equal("ship", Test.Value(rules, "shiftState"), "the shift waits on the ship");
                t.Equal(120d, Test.Value(rules, "shiftQuota"), "the quota grows with the crew");
                t.Equal(RoleTypeId.ClassD, ada.Role, "the crew are scavengers");
                t.True(ada.Items.Any(x => ZItems.Matches(x, "ship_key")) && ada.Items.Any(x => ZItems.Matches(x, "ship_lamp")), "with the ship's key and lamp: " + string.Join(", ", ada.Items.Select(x => x.Type)));
                t.True(RespawnWaves.PrimaryMtfWave.IsForcefullyPaused && RespawnWaves.PrimaryChaosWave.IsForcefullyPaused, "no respawn wave can take them away");
                Vector3 deck = ship.Schematic.transform.TransformPoint(new Vector3(0f, 0.8f, -1.5f));
                t.True(Vector3.Distance(ada.Position, deck) < 3f && Vector3.Distance(bora.Position, deck) < 3f, "and stand on the deck: " + (ada.Position - deck));
                yield return Timing.WaitForSeconds(2f);
                t.True(Vector3.Distance(ada.Position, deck) < 3f, "the deck holds them up: " + (ada.Position - deck));

                Beside(ada, ship, "Lever");
                yield return Timing.WaitForSeconds(0.3f);
                Use(t, ship, "Lever", ada);
                yield return Timing.WaitForSeconds(3f);
                t.Equal("day", Test.Value(rules, "shiftState"), "the lever starts the day");
                Vector3 arrive = beacon.Schematic.transform.TransformPoint(new Vector3(1.2f, 1.1f, 0f));
                t.True(Vector3.Distance(ada.Position, arrive) < 3f && Vector3.Distance(bora.Position, arrive) < 3f, "the crew arrive at the beacon: " + (ada.Position - arrive));
                ada.IsGodModeEnabled = true;
                bora.IsGodModeEnabled = true;

                List<Pickup> scrap = Scrap();
                t.True(scrap.Count >= 10, "scrap lies in the facility: " + scrap.Count);
                t.True(ZValues.ToNumber(Test.Value(rules, "lying")) >= 120d * 1.6d, "worth more than the quota: " + Test.Value(rules, "lying"));
                int lost = scrap.Count(x => Mathf.Abs(x.Position.y - arrive.y) > 6f);
                t.Equal(0, lost, "and none of it fell out of the map");
                List<Vector3> way = new List<Vector3>();
                int stranded = 0;
                foreach (Pickup piece in scrap)
                {
                    ZPathResult found = ZNavigation.TryFindPath(arrive, piece.Position, way);
                    for (int wait = 0; wait < 20 && found == ZPathResult.Pending; wait++)
                    {
                        yield return Timing.WaitForSeconds(0.5f);
                        found = ZNavigation.TryFindPath(arrive, piece.Position, way);
                    }

                    if (found != ZPathResult.Found || Vector3.Distance(way[way.Count - 1], piece.Position) > 2f)
                        stranded++;
                }

                t.Equal(0, stranded, "and every piece can be walked to from the beacon");
                t.Note("scrap in: " + string.Join(", ", scrap.Select(x => x.Room == null ? "?" : x.Room.Name.ToString()).Distinct()));
                Npc hollow = NpcFeature.Instance.Find("hollow");
                t.True(hollow != null && hollow.Exists && hollow.Player.Role == RoleTypeId.Scp0492, "The Hollow is down there");
                if (hollow == null || !hollow.Exists)
                    yield break;
                t.True(Vector3.Distance(hollow.Player.Position, arrive) > 15f, "far from where the crew arrive: " + Vector3.Distance(hollow.Player.Position, arrive));

                Item held = ada.AddItem(scrap.OrderByDescending(x => x.Type == ItemType.SCP207).First());
                t.True(held != null, "scrap can be picked up");
                ada.CurrentItem = held;
                yield return Timing.WaitForSeconds(0.8f);
                Beside(ada, beacon, "Button");
                yield return Timing.WaitForSeconds(0.3f);
                Use(t, beacon, "Button", ada);
                yield return Timing.WaitForSeconds(1f);
                t.True(Vector3.Distance(ada.Position, deck) < 3f, "the beacon takes her back to the ship: " + (ada.Position - deck));

                Beside(ada, ship, "Lever");
                yield return Timing.WaitForSeconds(0.3f);
                Use(t, ship, "Lever", ada);
                yield return Timing.WaitForSeconds(0.5f);
                t.Equal("day", Test.Value(rules, "shiftState"), "the ship does not leave under quota");

                Beside(ada, ship, "Hatch");
                ada.CurrentItem = held;
                yield return Timing.WaitForSeconds(0.8f);
                Use(t, ship, "Hatch", ada);
                yield return Timing.WaitForSeconds(0.5f);
                double sold = ZValues.ToNumber(Test.Value(rules, "shiftSold"));
                t.True(sold >= 15d, "the hatch pays for scrap: " + sold);
                t.True(!ada.Items.Any(x => x.Serial == held.Serial), "and keeps it");

                IEnumerator<float> sell = SellUntilQuota(t, rules, ship, ada);
                while (sell.MoveNext())
                    yield return sell.Current;

                bora.Position = hollow.Player.Position + hollow.Player.Rotation * Vector3.forward * 1.3f;
                bora.IsGodModeEnabled = false;
                float health = bora.Health;
                for (float waited = 0f; waited < 6f && bora.Health >= health; waited += 0.5f)
                    yield return Timing.WaitForSeconds(0.5f);
                t.True(bora.Health < health || !bora.IsAlive, "The Hollow hurts who it reaches: " + bora.Health);
                bora.IsGodModeEnabled = true;

                Beside(ada, ship, "Lever");
                yield return Timing.WaitForSeconds(0.3f);
                Use(t, ship, "Lever", ada);
                yield return Timing.WaitForSeconds(4f);
                t.Equal("ship", Test.Value(rules, "shiftState"), "a filled quota ends the day");
                t.Equal(2d, Test.Value(rules, "shiftDay"), "day two");
                t.Equal(156d, Test.Value(rules, "shiftQuota"), "with a bigger quota");
                t.True(bora.IsAlive && Vector3.Distance(bora.Position, deck) < 3f, "who was left behind is back for the next day");
                t.Equal(0, Scrap().Count, "yesterday's scrap is gone");
                t.True(NpcFeature.Instance.Find("hollow") == null, "and so is The Hollow");

                Player cem = t.Dummy("cem");
                yield return Timing.WaitForSeconds(0.5f);
                PlayerEvents.OnJoined(new PlayerJoinedEventArgs(cem.ReferenceHub));
                Item kept = ada.AddItem(ItemType.Medkit);
                IEnumerator<float> lever = PullLever(t, ship, ada, 4f);
                while (lever.MoveNext())
                    yield return lever.Current;
                t.Equal("day", Test.Value(rules, "shiftState"), "the second day starts");
                t.True(cem.Role == RoleTypeId.ClassD && Vector3.Distance(cem.Position, arrive) < 3f, "who joined between days goes down too: " + cem.Role);
                t.True(ada.Items.Any(x => x.Serial == kept.Serial), "and the others keep what they carry");

                ada.IsGodModeEnabled = bora.IsGodModeEnabled = cem.IsGodModeEnabled = true;
                sell = SellUntilQuota(t, rules, ship, ada);
                while (sell.MoveNext())
                    yield return sell.Current;
                foreach (Player crew in new[] { ada, bora, cem })
                {
                    crew.IsGodModeEnabled = false;
                    crew.Kill();
                }

                yield return Timing.WaitForSeconds(5f);
                t.Equal("ship", Test.Value(rules, "shiftState"), "a crew that dies with the quota sold still gets the next day");
                t.Equal(3d, Test.Value(rules, "shiftDay"), "day three");
                t.True(ada.IsAlive && bora.IsAlive && cem.IsAlive, "and everyone is back");

                lever = PullLever(t, ship, ada, 4f);
                while (lever.MoveNext())
                    yield return lever.Current;
                ada.IsGodModeEnabled = bora.IsGodModeEnabled = cem.IsGodModeEnabled = true;
                sell = SellUntilQuota(t, rules, ship, ada);
                while (sell.MoveNext())
                    yield return sell.Current;
                lever = PullLever(t, ship, ada, 0.3f);
                while (lever.MoveNext())
                    yield return lever.Current;
                t.Equal("ending", Test.Value(rules, "shiftState"), "the ship is leaving");
                ServerConsole.EnterCommand("shift stop");
                Round.IsLocked = true;
                yield return Timing.WaitForSeconds(4f);
                t.Equal("off", Test.Value(rules, "shiftState"), "stopping while the ship leaves really stops");
                t.Equal(3d, Test.Value(rules, "bestDay"), "the record is the day that was reached");
                t.Equal(RoleTypeId.Spectator, ada.Role, "and the crew are let go");
                t.True(!RespawnWaves.PrimaryMtfWave.IsForcefullyPaused, "waves may come again");
                t.Equal(0, Scrap().Count, "no scrap is left behind");
                t.True(Pickup.List.All(x => x.IsDestroyed || !ZItems.Matches(x, "ship_key") && !ZItems.Matches(x, "ship_lamp")), "nor dropped ship tools");

                ServerConsole.EnterCommand("shift start");
                yield return Timing.WaitForSeconds(3f);
                t.Equal("ship", Test.Value(rules, "shiftState"), "a second shift can start");
                t.Equal(1d, Test.Value(rules, "shiftDay"), "from day one");
                Round.IsLocked = true;
                foreach (Player crew in new[] { ada, bora, cem })
                {
                    crew.IsGodModeEnabled = false;
                    crew.Kill();
                }

                t.True(!ada.IsAlive && !bora.IsAlive && !cem.IsAlive, "the whole crew is dead");
                for (float waited = 0f; waited < 3f && ZValues.ToText(Test.Value(rules, "shiftState")) != "off"; waited += Timing.DeltaTime)
                    yield return Timing.WaitForOneFrame;
                Round.IsLocked = true;
                t.Equal("off", Test.Value(rules, "shiftState"), "a ship with nobody alive on it gives up");
            }
            finally
            {
                ServerConsole.EnterCommand("shift stop");
                Uninstall("ScrapShift");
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
