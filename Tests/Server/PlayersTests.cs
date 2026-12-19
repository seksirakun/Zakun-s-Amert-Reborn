using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CustomPlayerEffects;
using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items;
using InventorySystem.Items.Usables.Scp330;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.FirstPersonControl.NetworkMessages;
using RelativePositioning;
using UnityEngine;
using ZamertNext.Library;
using BreakableDoor = Interactables.Interobjects.BreakableDoor;
using PrimitiveObjectToy = LabApi.Features.Wrappers.PrimitiveObjectToy;

namespace ZamertNext.ServerTests
{
    public static class PlayersTests
    {
        private sealed class StubRoles : ZRoles.ICustomRoles
        {
            public readonly Dictionary<uint, string> Held = new Dictionary<uint, string>();

            public bool Knows(string id) => ZNames.Same(id, "Medic");

            public IEnumerable<string> Ids => new[] { "Medic" };

            public bool Assign(Player player, string id)
            {
                player.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
                Held[player.NetworkId] = "Medic";
                return true;
            }

            public void Remove(Player player) => Held.Remove(player.NetworkId);

            public string IdOf(Player player) => Held.TryGetValue(player.NetworkId, out string id) ? id : null;
        }

        private sealed class StubItems : ZItems.ICustomItems
        {
            private readonly Dictionary<ushort, string> _ids = new Dictionary<ushort, string>();

            public bool Knows(string id) => ZNames.Same(id, "Lucky");

            public IEnumerable<string> Ids => new[] { "Lucky" };

            public Item Give(Player player, string id)
            {
                if (player.IsInventoryFull)
                    return null;
                Item item = player.AddItem(ItemType.Coin);
                if (item != null)
                    _ids[item.Serial] = "Lucky";
                return item;
            }

            public Pickup Spawn(string id, Vector3 position, Quaternion rotation)
            {
                Pickup pickup = Pickup.Create(ItemType.Coin, position, rotation);
                pickup?.Spawn();
                if (pickup != null)
                    _ids[pickup.Serial] = "Lucky";
                return pickup;
            }

            public string IdOf(ushort serial) => _ids.TryGetValue(serial, out string id) ? id : null;
        }

        private static string Id(Player player) => player.PlayerId.ToString(CultureInfo.InvariantCulture);

        private static string P(Player player) => "findPlayer(" + Id(player) + ")";

        private static string Odd(string value) => "(" + value + " * 1)";

        private static string Num(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static string Vec(Vector3 value) => "vec(" + Num(value.x) + ", " + Num(value.y) + ", " + Num(value.z) + ")";

        private static void Do(Test t, Player player, params ZBlockDef[] blocks)
        {
            ZProject project = t.Run(player, null, blocks);
            t.Stop(project);
        }

        private static object Eval(Test t, Player player, string type, string expression)
        {
            ZProject project = t.Run(player, new[] { Test.Var("r", type) }, t.B("var.set", "Target", "r", "Value", expression));
            object value = Test.Value(project, "r");
            t.Stop(project);
            return value;
        }

        private static double Number(Test t, Player player, string expression) => ZValues.ToNumber(Eval(t, player, "number", expression));

        private static bool Yes(Test t, Player player, string expression) => ZValues.ToBool(Eval(t, player, "bool", expression));

        private const float FloorTop = 400.5f;

        private static readonly Vector3 Spot = new Vector3(0f, FloorTop + 0.97f, 0f);

        private static void Floor(Test t) => Box(t, new Vector3(0f, FloorTop - 0.5f, 0f), new Vector3(200f, 1f, 200f));

        private static GameObject Box(Test t, Vector3 position, Vector3 size)
        {
            PrimitiveObjectToy box = PrimitiveObjectToy.Create(position, Quaternion.identity, size, null, false);
            box.Type = AdminToys.PrimitiveToyType.Cube;
            box.Spawn();
            t.Own(box.GameObject);
            return box.GameObject;
        }

        private static Player Place(Test t, string name, Vector3 offset, RoleTypeId role = RoleTypeId.ClassD)
        {
            Player player = t.Dummy(name, role);
            player.Position = Spot + offset;
            return player;
        }

        private static ZProject RunWith(Test t, Player player, Action<ZBundle> setup, params ZBlockDef[] blocks)
        {
            ZBundle bundle = t.Bundle("Signal.Received", blocks);
            string signal = "with" + Guid.NewGuid().ToString("N");
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg(signal);
            setup?.Invoke(bundle);
            ZProject project = t.Start(bundle);
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", signal, "player", player);
            return project;
        }

        private static ZBundle WithPoint(Test t, string signal, Vector3 position, Vector3 rotation, params ZBlockDef[] blocks)
        {
            ZBundle bundle = t.Bundle("Signal.Received", blocks);
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg(signal);
            bundle.Points.Add(new ZPointDef { Id = "spot", Position = new ZVec(position.x, position.y, position.z), Rotation = new ZVec(rotation.x, rotation.y, rotation.z) });
            return bundle;
        }

        private static RoleTypeId Seen(Player target, Player receiver, out NetworkReader data)
        {
            NetworkWriter writer = new NetworkWriter();
            RoleTypeId role = FpcServerPositionDistributor.InvokeRoleSyncEvent(target.ReferenceHub, receiver.ReferenceHub, target.Role, writer) ?? target.Role;
            data = new NetworkReader(writer.ToArraySegment());
            return role;
        }

        [ZTest("players.groups")]
        public static IEnumerator<float> Groups(Test t)
        {
            string[] groups = { "everyone", "alive", "spectators", "humans", "scps", "classD", "scientists", "guards", "mtf", "chaos", "tutorials" };
            Dictionary<string, double> before = groups.ToDictionary(x => x, x => Number(t, null, x + ".Count"));
            double countBefore = Number(t, null, "playerCount");
            double atMiddleBefore = Number(t, null, "playersNear(vec(0, 0, 0), 2).Count");

            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player classD = Place(t, "g_classd", Vector3.zero);
            Player scientist = Place(t, "g_scientist", Vector3.right * 3f, RoleTypeId.Scientist);
            Player guard = Place(t, "g_guard", Vector3.right * 30f, RoleTypeId.FacilityGuard);
            Place(t, "g_ntf", Vector3.forward * 40f, RoleTypeId.NtfPrivate);
            Place(t, "g_chaos", Vector3.forward * 45f, RoleTypeId.ChaosRifleman);
            Place(t, "g_scp", Vector3.back * 40f, RoleTypeId.Scp173);
            Place(t, "g_tutorial", Vector3.back * 45f, RoleTypeId.Tutorial);
            Player spectator = t.Dummy("g_spectator", RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.6f);

            Dictionary<string, double> gained = groups.ToDictionary(x => x, x => Number(t, null, x + ".Count") - before[x]);
            t.Equal(8d, gained["everyone"], "everyone");
            t.Equal(7d, gained["alive"], "alive");
            t.Equal(1d, gained["spectators"], "spectators");
            t.Equal(6d, gained["humans"], "humans have no SCPs and no spectators");
            t.Equal(1d, gained["scps"], "scps");
            t.Equal(1d, gained["classD"], "classD");
            t.Equal(1d, gained["scientists"], "scientists");
            t.Equal(1d, gained["guards"], "guards");
            t.Equal(1d, gained["mtf"], "mtf without guards");
            t.Equal(1d, gained["chaos"], "chaos");
            t.Equal(1d, gained["tutorials"], "tutorials");
            t.Equal(countBefore + 8d, Number(t, null, "playerCount"), "playerCount");
            t.True(Yes(t, null, "any(mtf, x => x.Nickname == \"g_ntf\")") && !Yes(t, null, "any(mtf, x => x.Nickname == \"g_guard\")"), "guards are not in mtf");

            Func<Player, bool> before2 = ZPlayers.NpcCheck;
            ZPlayers.NpcCheck = x => x == classD;
            try
            {
                t.Equal(7d, Number(t, null, "everyone.Count") - before["everyone"], "an NPC is not in everyone");
                t.Equal(0d, Number(t, null, "classD.Count") - before["classD"], "an NPC is not in classD");
                t.Equal(countBefore + 7d, Number(t, null, "playerCount"), "an NPC is not counted");
                t.True(Yes(t, classD, "player.IsNpc"), "IsNpc");
                t.True(!Yes(t, scientist, "player.IsNpc"), "a player is not an NPC");
            }
            finally
            {
                ZPlayers.NpcCheck = before2;
            }

            t.Equal(1d, Number(t, null, "playersWithRole(\"Scientist\").Count") - Number(t, null, "scientists.Count") + 1d, "playersWithRole");
            t.Equal(1d, Number(t, null, "playersWithRole(\"scp173\").Count"), "playersWithRole ignores case");
            t.Equal(0d, Number(t, null, "playersWithRole(\"\").Count"), "playersWithRole with nothing");
            t.True(Number(t, null, "playersInTeam(Team.SCPs).Count") >= 1d, "playersInTeam with Team.SCPs");
            t.True(Number(t, null, "playersInTeam(ChaosInsurgency).Count") >= 1d, "playersInTeam with the plain name");

            t.True(Yes(t, classD, "any(playersNear(player.Position, 5), x => x == findPlayer(" + Id(scientist) + "))"), "playersNear finds the one who is near");
            t.True(!Yes(t, classD, "any(playersNear(player.Position, 5), x => x == findPlayer(" + Id(guard) + "))"), "playersNear leaves the far one out");
            t.Equal(0d, Number(t, null, "playersNear(player.Position, -1).Count"), "negative distance");
            t.Equal(atMiddleBefore, Number(t, null, "playersNear(vec(0, 0, 0), 2).Count"), "the dead are not at the middle of the world");
            t.True(Yes(t, classD, "nearestPlayer(player.Position, without(playersNear(player.Position, 100), [player])) == findPlayer(" + Id(scientist) + ")"), "nearestPlayer among a list");
            t.True(Yes(t, classD, "nearestPlayer(vec(0, 0, 0), [findPlayer(" + Id(spectator) + ")]) == null"), "nearestPlayer is never a dead player");
            t.True(Yes(t, classD, "nearestPlayer(player.Position, []) == null"), "nearestPlayer of nobody");
            t.True(Yes(t, null, "findPlayer(\"g_scien\") == findPlayer(" + Id(scientist) + ")"), "findPlayer by the beginning of the name");
            t.True(Yes(t, null, "findPlayer(\"no such person\") == null"), "findPlayer of nobody");
            t.True(Yes(t, classD, "any(playersInRoom(player.Room), x => x == player)") || classD.Room == null, "playersInRoom");
            t.True(Yes(t, classD, "any(playersInZone(player.Zone), x => x == player)") || classD.Room == null, "playersInZone");
        }

        [ZTest("players.members")]
        public static IEnumerator<float> Members(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "m_player", Vector3.zero);
            Player other = Place(t, "m_other", Vector3.right * 4f, RoleTypeId.Scientist);
            Place(t, "m_scp", Vector3.back * 40f, RoleTypeId.Scp173);
            Player dead = t.Dummy("m_dead", RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.6f);
            Vector3 spot = player.Position;

            t.True(Yes(t, player, "player.IsNear(" + Vec(spot + Vector3.right * 2f) + ", 3)"), "IsNear");
            t.True(!Yes(t, player, "player.IsNear(" + Vec(spot + Vector3.right * 10f) + ", 3)"), "IsNear far");
            t.Near(10f, (float)Number(t, player, "player.DistanceTo(" + Vec(spot + Vector3.right * 10f) + ")"), 0.2f, "DistanceTo");
            t.Near(4f, (float)Number(t, player, "player.DistanceTo(findPlayer(" + Id(other) + "))"), 0.2f, "DistanceTo a player");
            t.True(!Yes(t, dead, "player.IsNear(vec(0, 0, 0), 100)"), "a dead player is near nothing");
            t.True(!Yes(t, dead, "player.DistanceTo(vec(0, 0, 0)) < 5"), "and has no distance");

            player.AddItem(ItemType.Medkit);
            player.AddItem(ItemType.Medkit);
            player.AddItem(ItemType.Coin);
            player.SetAmmo(ItemType.Ammo9x19, 40);
            player.CurrentItem = player.Items.First(x => x.Type == ItemType.Coin);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Yes(t, player, "player.HasItem(\"Medkit\")"), "HasItem");
            t.True(!Yes(t, player, "player.HasItem(\"Radio\")"), "HasItem without it");
            t.True(!Yes(t, player, "player.HasItem(\"\")"), "HasItem of nothing");
            t.Equal(2d, Number(t, player, "player.CountItems(\"Medkit\")"), "CountItems");
            t.Equal(40d, Number(t, player, "player.CountItems(\"Ammo9x19\")"), "CountItems of ammo is the number of bullets");
            t.True(Yes(t, player, "player.Holds(\"Coin\")"), "Holds");
            t.True(!Yes(t, player, "player.Holds(\"Medkit\")"), "Holds something else");
            t.Equal("Coin", Eval(t, player, "text", "player.HeldItemName"), "HeldItemName");
            t.Equal(40d, Number(t, player, "player.AmmoOf(Ammo9x19)"), "AmmoOf");
            t.Equal(0d, Number(t, player, "player.AmmoOf(Ammo44cal)"), "AmmoOf without any");

            ZItems.ICustomItems itemsBefore = ZItems.Custom;
            ZItems.Custom = new StubItems();
            try
            {
                ZItems.Give(player, "Lucky");
                t.Equal(1d, Number(t, player, "player.CountItems(\"Lucky\")"), "a custom item is counted by its id");
                t.Equal(1d, Number(t, player, "player.CountItems(\"Coin\")"), "and no longer as its base type");
            }
            finally
            {
                ZItems.Custom = itemsBefore;
            }

            player.EnableEffect<MovementBoost>(30, 0f);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Yes(t, player, "player.HasEffect(\"MovementBoost\")"), "HasEffect");
            t.True(Yes(t, player, "player.HasEffect(\"movement boost\")"), "HasEffect ignores case and spaces");
            t.Equal(30d, Number(t, player, "player.EffectIntensity(\"MovementBoost\")"), "EffectIntensity");
            t.True(!Yes(t, player, "player.HasEffect(\"Poisoned\")"), "HasEffect without it");
            t.True(!Yes(t, player, "player.HasEffect(\"NoSuchEffect\")"), "HasEffect of nothing");
            t.Equal(0d, Number(t, player, "player.EffectIntensity(\"NoSuchEffect\")"), "EffectIntensity of nothing");

            t.Equal("ClassD", Eval(t, player, "text", "player.RoleName"), "RoleName");
            t.True(!Yes(t, player, "player.IsNpc"), "IsNpc");
            t.True(!Yes(t, player, "player.HasPermission(\"zamert.test\")"), "HasPermission without a provider");
            t.True(Number(t, player, "player.SecondsAlive") > 0.3d, "SecondsAlive");
            t.Equal(0d, Number(t, null, "findPlayer(\"nobody here\").SecondsAlive"), "SecondsAlive of nobody");
            t.Near(100f, (float)Number(t, player, "player.HealthPercent"), 0.5f, "HealthPercent");
            player.Health = 25f;
            t.Near(25f, (float)Number(t, player, "player.HealthPercent"), 0.5f, "HealthPercent after damage");

            t.True(!Yes(t, player, "player.IsMoving"), "standing still is not moving");
            t.True(!Yes(t, player, "player.IsSneaking"), "standing is not sneaking");
            FirstPersonMovementModule module = ((IFpcRole)other.RoleBase).FpcModule;
            module.Motor.ReceivedPosition = new RelativePosition(other.Position + Vector3.forward * 3f);
            yield return Timing.WaitForSeconds(0.1f);
            t.True(Yes(t, other, "player.IsMoving"), "walking is moving");
            t.True(!Yes(t, other, "player.IsSprinting"), "walking is not sprinting");
            yield return Timing.WaitForSeconds(1.5f);
            t.True(!Yes(t, other, "player.IsMoving"), "and stops when the player stands again");
            module.CurrentMovementState = PlayerMovementState.Sneaking;
            t.True(Yes(t, other, "player.IsSneaking"), "sneaking");

            t.True(!Yes(t, player, "player.IsFrozen"), "IsFrozen");
            player.EnableEffect<Ensnared>(1, 0f);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Yes(t, player, "player.IsFrozen"), "IsFrozen when frozen");

            Player victim = Place(t, "m_victim", Vector3.forward * 10f);
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(0d, Number(t, other, "player.Kills"), "no kills yet");
            Do(t, other, t.B("player.damage", "Players", P(victim), "Amount", "5000", "Attacker", P(other)));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(!victim.IsAlive, "the victim died");
            t.Equal(1d, Number(t, other, "player.Kills"), "the kill is counted for the attacker");
            t.Equal(0d, Number(t, victim, "player.Kills"), "not for the victim");
            Do(t, other, t.B("player.kill", "Players", P(other), "Reason", "test"));
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(1d, Number(t, other, "player.Kills"), "a suicide is not a kill");
            ZNextgen.Feature<ZPlayerTracker>().RoundOver();
            t.Equal(0d, Number(t, other, "player.Kills"), "kills are forgotten when the round restarts");
        }

        [ZTest("players.look")]
        public static IEnumerator<float> Look(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "l_player", Vector3.zero);
            Player target = Place(t, "l_target", Vector3.forward * 6f, RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.8f);

            Vector3 eye = player.Camera.position;
            Vector3 aim = target.Position + Vector3.up * 0.3f;
            Do(t, player, t.B("player.lookat", "Players", P(player), "Position", Vec(aim)));
            yield return Timing.WaitForSeconds(0.4f);
            Vector3 direction = (Vector3)Eval(t, player, "vector", "player.LookDirection");
            t.True(Vector3.Dot(direction, (aim - eye).normalized) > 0.999f, "lookat turns the player towards the place, direction is " + direction + " but wanted " + (aim - eye).normalized);
            t.True(((ZObject)Eval(t, player, "SceneObject", "player.LookTarget"))?.GameObject == target.GameObject, "LookTarget is the player in the way");
            t.True(Yes(t, player, "player.IsLookingAt(findPlayer(" + Id(target) + "))"), "IsLookingAt");
            t.True(Yes(t, player, "player.IsLookingAt(findPlayer(" + Id(target) + "), 10)"), "IsLookingAt within reach");
            t.True(!Yes(t, player, "player.IsLookingAt(findPlayer(" + Id(target) + "), 2)"), "IsLookingAt too far away");
            t.True(!Yes(t, player, "player.IsLookingAt(null)"), "IsLookingAt nothing");
            Vector3 point = (Vector3)Eval(t, player, "vector", "player.LookPoint");
            t.True(Vector3.Distance(point, target.Position) < 1.5f, "LookPoint is on the one in the way, " + point + " versus " + target.Position);

            Do(t, player, t.B("player.lookat", "Players", P(player), "Position", Vec(eye + Vector3.up * 50f + Vector3.forward)));
            yield return Timing.WaitForSeconds(0.3f);
            Vector3 far = (Vector3)Eval(t, player, "vector", "player.LookPoint");
            t.True(far.y > eye.y + 20f, "LookPoint of the sky is far above, " + far);

            Do(t, player, t.B("player.lookat", "Players", P(player), "Position", Vec(player.Position + Vector3.down * 3f + Vector3.forward * 0.5f)));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(((Vector3)Eval(t, player, "vector", "player.LookDirection")).y < -0.9f, "looking down");
            t.Near(FloorTop, ((Vector3)Eval(t, player, "vector", "player.LookPoint")).y, 0.05f, "LookPoint on the floor");
            t.True(((ZObject)Eval(t, player, "SceneObject", "player.LookTarget"))?.Transform.localScale.x > 100f, "LookTarget is the floor");
            t.Near(player.Camera.position.y, ((Vector3)Eval(t, player, "vector", "player.EyePosition")).y, 0.01f, "EyePosition");

            Do(t, player, t.B("player.lookat", "Players", "player", "Position", Vec(player.Position + Vector3.back * 5f)));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(player.Camera.forward.z < -0.9f, "looking behind");
            Player dead = t.Dummy("l_dead", RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.3f);
            dead.SetRole(RoleTypeId.Spectator, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            t.True(Yes(t, dead, "player.LookPoint == null && player.EyePosition == null"), "a dead player looks nowhere, role " + dead.Role);
        }

        [ZTest("players.health")]
        public static IEnumerator<float> Health(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "h_player", Vector3.zero);
            Player attacker = Place(t, "h_attacker", Vector3.right * 3f, RoleTypeId.Scientist);
            Player scp = Place(t, "h_scp", Vector3.right * 6f, RoleTypeId.Scp173);
            Player ghost = t.Dummy("h_ghost", RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.6f);

            player.Health = 40f;
            Do(t, player, t.B("player.heal", "Players", "player", "Amount", "25"));
            t.Near(65f, player.Health, 0.5f, "heal");
            Do(t, player, t.B("player.heal", "Players", "player", "Amount", "1000"));
            t.Near(player.MaxHealth, player.Health, 0.5f, "heal stops at the maximum");
            Do(t, player, t.B("player.heal", "Players", "player", "Amount", "(0 - 5)"));
            t.Near(player.MaxHealth, player.Health, 0.5f, "a negative heal does nothing");

            Do(t, player, t.B("player.damage", "Players", "player", "Amount", "30", "Reason", "fell into a trap"));
            t.Near(player.MaxHealth - 30f, player.Health, 0.5f, "damage");
            Do(t, player, t.B("player.damage", "Players", "player", "Amount", "(0 - 20)"));
            t.Near(player.MaxHealth - 30f, player.Health, 0.5f, "negative damage does nothing");
            player.Health = 100f;
            Do(t, player, t.B("player.damage", "Players", "player", "Amount", "30", "Attacker", P(attacker)));
            t.Near(70f, player.Health, 1f, "damage with an attacker");
            Do(t, player, t.B("player.damage", "Players", "player", "Amount", "30", "Attacker", P(ghost)));
            t.Near(40f, player.Health, 1f, "a dead attacker cannot be blamed, the damage still happens");
            Do(t, attacker, t.B("player.damage", "Players", P(attacker), "Amount", "30", "Attacker", P(attacker)));
            Do(t, scp, t.B("player.damage", "Players", "player", "Amount", "30", "Attacker", P(scp)));
            t.True(scp.Health >= 0f, "nobody is spared their own damage");

            Do(t, player, t.B("player.sethealth", "Players", "player", "Health", "150", "Maximum", "200"));
            t.Near(200f, player.MaxHealth, 0.1f, "maximum health");
            t.Near(150f, player.Health, 0.5f, "health");
            Do(t, player, t.B("player.sethealth", "Players", "player", "Health", Odd("0")));
            t.Near(1f, player.Health, 0.5f, "health is at least 1");
            t.Near(200f, player.MaxHealth, 0.1f, "0 as maximum keeps the maximum");
            Do(t, player, t.B("player.sethealth", "Players", "player", "Health", "500"));
            t.True(player.Health <= 200.5f, "health does not go above the maximum");

            player.Health = 100f;
            Do(t, player, t.B("player.shield", "Players", "player", "Amount", "50"));
            yield return Timing.WaitForSeconds(0.1f);
            t.Near(50f, player.ArtificialHealth, 1f, "shield");
            player.Damage(30f, "test");
            yield return Timing.WaitForSeconds(0.2f);
            t.Near(100f, player.Health, 0.5f, "the shield takes the damage first");
            t.Near(20f, player.ArtificialHealth, 1f, "and gets used up");
            Do(t, player, t.B("player.shield", "Players", "player", "Amount", "40", "LossPerSecond", "20"));
            yield return Timing.WaitForSeconds(1f);
            t.True(player.ArtificialHealth < 45f, "a shield that loses strength gets smaller, it is " + player.ArtificialHealth);

            Do(t, scp, t.B("player.humeshield", "Players", "player", "Amount", "1234"));
            t.Near(1234f, scp.HumeShield, 1f, "hume shield");
            t.True(scp.MaxHumeShield >= 1234f, "the maximum grew along");
            Do(t, player, t.B("player.humeshield", "Players", "player", "Amount", "30"));
            t.Near(30f, player.HumeShield, 1f, "hume shield of a human");

            Do(t, attacker, t.B("player.kill", "Players", P(player), "Reason", "by the test"));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(!player.IsAlive, "kill");
            Do(t, player, t.B("player.heal", "Players", "player", "Amount", "50"), t.B("player.damage", "Players", "player", "Amount", "50"),
                t.B("player.sethealth", "Players", "player", "Health", "50"), t.B("player.shield", "Players", "player", "Amount", "50"), t.B("player.kill", "Players", "player"));
            t.True(!player.IsAlive && player.Role == RoleTypeId.Spectator, "a dead player stays dead and unharmed by the other blocks");
        }

        [ZTest("players.roles", ExpectsProblems = true)]
        public static IEnumerator<float> Roles(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "r_player", Vector3.zero);
            Player other = Place(t, "r_other", Vector3.right * 3f, RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.6f);

            Do(t, player, t.B("player.setrole", "Players", "player", "Role", "Scientist"));
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(RoleTypeId.Scientist, player.Role, "setrole");
            t.True(player.Items.Any(), "setrole gives the starting items");
            Do(t, player, t.B("player.setrole", "Players", "player", "Role", "ClassD", "Items", "false"));
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(RoleTypeId.ClassD, player.Role, "setrole again");
            t.True(player.Items.Any(), "setrole without the items keeps what the player carries");
            Do(t, player, t.B("player.setrole", "Players", "player", "Role", "None"));
            t.Equal(RoleTypeId.ClassD, player.Role, "None is not a role");

            ZRoles.ICustomRoles before = ZRoles.Custom;
            StubRoles stub = new StubRoles();
            ZRoles.Custom = stub;
            try
            {
                t.Stop(RunWith(t, player, x => x.Roles.Add(new ZRoleDef { Id = "Medic" }), t.B("player.setcustomrole", "Players", "player", "Role", "Medic")));
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal("Medic", ZRoles.NameOf(player), "setcustomrole");
                t.Equal(1d, Number(t, null, "playersWithRole(\"Medic\").Count"), "playersWithRole finds a custom role");
                t.Equal("Medic", Eval(t, player, "text", "player.RoleName"), "RoleName of a custom role");

                player.Position = Spot;
                Do(t, player, t.B("player.respawn", "Players", "player"));
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal("Medic", ZRoles.NameOf(player), "respawn keeps the custom role");
            }
            finally
            {
                ZRoles.Custom = before;
            }

            Do(t, player, t.B("player.setrole", "Players", "player", "Role", "ClassD"));
            yield return Timing.WaitForSeconds(0.3f);
            Vector3 away = Spot + Vector3.right * 20f;
            player.Position = away;
            yield return Timing.WaitForSeconds(0.2f);
            player.Health = 10f;
            Do(t, player, t.B("player.respawn", "Players", "player"));
            yield return Timing.WaitForSeconds(0.4f);
            t.True(Vector3.Distance(player.Position, away) > 20f, "respawn sends the player to the spawn point of the role");
            t.Equal(RoleTypeId.ClassD, player.Role, "respawn keeps the role");
            t.True(player.Health > 50f, "respawn starts the role again");

            player.Position = Spot;
            yield return Timing.WaitForSeconds(0.3f);
            ZProject disguise = t.Run(other, null, t.B("player.disguise", "Players", P(player), "Role", "Scp173", "Seconds", "0"));
            t.Equal(RoleTypeId.Scp173, Seen(player, other, out NetworkReader data), "the others see the disguise");
            RelativePosition read = data.ReadRelativePosition();
            data.ReadUShort();
            t.True(Vector3.Distance(read.Position, player.Position) < 0.1f && data.Remaining == 0, "with the data a client needs to build that role");
            t.Equal(RoleTypeId.ClassD, Seen(player, player, out data), "the player sees themselves as they are");
            t.True(ZPlayerTracker.IsDisguised(player), "IsDisguised");
            Do(t, other, t.B("player.undisguise", "Players", P(player)));
            t.Stop(disguise);
            t.Equal(RoleTypeId.ClassD, Seen(player, other, out data), "undisguise");

            ZProject brief = t.Run(other, null, t.B("player.disguise", "Players", P(player), "Role", "NtfSergeant", "Seconds", "0.4"));
            t.Equal(RoleTypeId.NtfSergeant, Seen(player, other, out data), "a guard of the Foundation");
            data.ReadByte();
            data.ReadRelativePosition();
            data.ReadUShort();
            t.Equal(0, data.Remaining, "has a unit number in its data");
            yield return Timing.WaitForSeconds(0.9f);
            t.Equal(RoleTypeId.ClassD, Seen(player, other, out data), "a disguise for some seconds ends by itself");
            t.Stop(brief);

            ZProject zombie = t.Run(other, null, t.B("player.disguise", "Players", P(player), "Role", "Scp0492"));
            t.Equal(RoleTypeId.Scp0492, Seen(player, other, out data), "a zombie");
            data.ReadUShort();
            data.ReadBool();
            data.ReadRelativePosition();
            data.ReadUShort();
            t.Equal(0, data.Remaining, "with a zombie's data");

            player.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            t.True(!ZPlayerTracker.IsDisguised(player), "a new role ends the disguise");
            t.Stop(zombie);

            ZProject project = t.Run(other, null, t.B("player.disguise", "Players", P(player), "Role", "ChaosRifleman"));
            t.True(ZPlayerTracker.IsDisguised(player), "disguised by a running project");
            t.Stop(project);
            t.True(!ZPlayerTracker.IsDisguised(player), "a disguise ends when its project stops");
            ZLog.ClearProblems();
            t.Run(other, null, t.B("player.disguise", "Players", P(player), "Role", "Spectator"));
            t.True(!ZPlayerTracker.IsDisguised(player), "nobody can look like a spectator");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("Spectator")), "and the mapper is told");
            t.Run(other, null, t.B("player.disguise", "Players", P(player), "Role", "Scp079"));
            t.True(!ZPlayerTracker.IsDisguised(player), "SCP-079 has no body to look like");
        }

        [ZTest("players.places", ExpectsProblems = true)]
        public static IEnumerator<float> Places(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "p_player", Vector3.zero);
            Player other = Place(t, "p_other", Vector3.back * 7f, RoleTypeId.Scientist);
            Player dead = t.Dummy("p_dead", RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.8f);
            player.IsGodModeEnabled = true;
            Vector3 spot = player.Position;
            t.Near(Spot.y, spot.y, 0.05f, "the player stands on the test floor");

            player.Position = spot + Vector3.right * 15f;
            Do(t, player, t.B("player.teleport", "Players", "player", "Position", Vec(spot)));
            t.True(Vector3.Distance(player.Position, spot) < 0.1f, "teleport, now at " + player.Position + " instead of " + spot);
            Vector3 floorPoint = new Vector3(5f, FloorTop, 0f);
            Do(t, player, t.B("player.teleport", "Players", "player", "Position", Vec(floorPoint)));
            t.Near(Spot.y, player.Position.y, 0.05f, "a place on the floor puts the player on it, not into it");
            yield return Timing.WaitForSeconds(0.5f);
            t.True(Vector3.Distance(player.Position, floorPoint + Vector3.up * 0.97f) < 0.1f, "and the player stays there, " + player.Position);
            Do(t, player, t.B("player.teleport", "Players", "player", "Position", Vec(floorPoint + Vector3.down * 0.3f)));
            t.Near(Spot.y, player.Position.y, 0.05f, "also a little under the floor");
            Do(t, player, t.B("player.teleport", "Players", "player", "Position", Vec(floorPoint + Vector3.up * 5f)));
            t.Near(FloorTop + 5f, player.Position.y, 0.05f, "a place in the air stays in the air");
            Do(t, player, t.B("player.teleport", "Players", "player", "Position", Vec(floorPoint), "Stand", "false"));
            t.Near(FloorTop, player.Position.y, 0.05f, "standing on the floor can be switched off");

            Do(t, player, t.B("player.teleport", "Players", "player", "Position", P(other)));
            t.True(Vector3.Distance(player.Position, other.Position) < 0.1f, "teleport to another player");

            Vector3 stay = player.Position;
            Do(t, player, t.B("player.teleport", "Players", "player", "Position", P(dead)), t.B("player.teleport", "Players", "player", "Position", "findPlayer(\"nobody\")"),
                t.B("player.teleport", "Players", "player", "Position", "findPlayer(\"nobody\").LookPoint"), t.B("player.lookat", "Players", "player", "Position", P(dead)));
            t.True(Vector3.Distance(player.Position, stay) < 0.1f, "nowhere is not the middle of the world");
            ZLog.ClearProblems();
            Do(t, player, t.B("player.teleport", "Players", "player", "Position", "vec(100000000, 0, 0)"));
            t.True(Vector3.Distance(player.Position, stay) < 0.1f, "a place that is not real is ignored");
            t.True(ZLog.Recent.Any(), "and the mapper is told");

            player.Position = spot;
            other.Position = spot + Vector3.right * 20f;
            yield return Timing.WaitForSeconds(0.3f);
            Do(t, player, t.B("player.swap", "First", "player", "Second", P(other)));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Vector3.Distance(player.Position, spot + Vector3.right * 20f) < 0.6f && Vector3.Distance(other.Position, spot) < 0.6f, "swap");
            Vector3 swapped = player.Position;
            Do(t, player, t.B("player.swap", "First", "player", "Second", "null"), t.B("player.swap", "First", "player", "Second", "player"),
                t.B("player.swap", "First", "player", "Second", P(dead)));
            t.True(Vector3.Distance(player.Position, swapped) < 0.1f, "there is nobody to swap with");

            other.Position = spot + Vector3.back * 7f;
            player.Position = spot;
            yield return Timing.WaitForSeconds(0.3f);
            Do(t, player, t.B("player.push", "Players", "player", "Direction", "vec(1, 0, 0)", "Strength", "10"));
            yield return Timing.WaitForSeconds(0.8f);
            t.True(player.Position.x - spot.x > 2f, "push moves the player, by " + (player.Position.x - spot.x));
            t.True(Mathf.Abs(player.Position.z - spot.z) < 0.5f, "in the direction given");
            float stopped = player.Position.x;
            yield return Timing.WaitForSeconds(1.5f);
            t.True(player.Position.x - stopped < 1f, "and the push dies out, " + (player.Position.x - stopped) + " more");

            player.Position = spot;
            yield return Timing.WaitForSeconds(0.3f);
            Do(t, player, t.B("player.push", "Players", "player", "Direction", "vec(0, 0, 0)", "Strength", "10"));
            Do(t, player, t.B("player.push", "Players", "player", "Direction", "vec(1, 0, 0)", "Strength", "0"));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(Vector3.Distance(player.Position, spot) < 0.5f, "pushing without direction or strength does nothing");

            Box(t, new Vector3(2f, FloorTop + 1.5f, -20f), new Vector3(0.3f, 3f, 6f));
            player.Position = spot + Vector3.back * 20f;
            yield return Timing.WaitForSeconds(0.4f);
            Do(t, player, t.B("player.push", "Players", "player", "Direction", "vec(1, 0, 0)", "Strength", "60"));
            yield return Timing.WaitForSeconds(1f);
            t.True(player.Position.x < 1.9f, "a wall stops the push, at " + player.Position.x);

            player.Position = spot;
            Do(t, player, t.B("player.push", "Players", "player", "Direction", "vec(1, 0, 0)", "Strength", "10"));
            yield return Timing.WaitForSeconds(0.1f);
            player.Position = spot + Vector3.forward * 30f;
            yield return Timing.WaitForSeconds(0.6f);
            t.True(Vector3.Distance(player.Position, spot + Vector3.forward * 30f) < 0.5f, "a teleport ends the push");

            player.Position = spot;
            yield return Timing.WaitForSeconds(0.3f);
            Do(t, player, t.B("player.jump", "Players", "player"));
            t.True(((IFpcRole)player.RoleBase).FpcModule.Motor.JumpController.IsJumping, "jump");
            Do(t, player, t.B("player.jump", "Players", "player", "Strength", "12"));
            t.True(((IFpcRole)player.RoleBase).FpcModule.Motor.JumpController.IsJumping, "jump with a strength");
            yield return Timing.WaitForSeconds(1.5f);

            ZBundle bundle = WithPoint(t, "gotopoint", new Vector3(8f, FloorTop, 0f), new Vector3(0f, 90f, 0f), t.B("player.teleportpoint", "Players", "player", "Point", "spot"));
            ZProject project = t.Start(bundle);
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "gotopoint", "player", player);
            t.True(Vector3.Distance(player.Position, new Vector3(8f, Spot.y, 0f)) < 0.1f, "teleportpoint stands the player on the floor, " + player.Position);
            yield return Timing.WaitForSeconds(0.3f);
            t.Near(90f, player.LookRotation.y, 1f, "teleportpoint turns the player the way the point faces");
            t.Stop(project);

            ZBundle down = WithPoint(t, "lookdown", spot, new Vector3(45f, 0f, 0f), t.B("player.teleportpoint", "Players", "player", "Point", "spot"));
            ZProject downProject = t.Start(down);
            ZSignalEvent.Instance.Fire(x => x.Project == downProject, "signal", "lookdown", "player", player);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(player.Camera.forward.y < -0.6f, "a point that faces down turns the player down, " + player.Camera.forward);
            t.Stop(downProject);

            player.Position = spot;
            ZLog.ClearProblems();
            ZBundle missing = WithPoint(t, "gotonothing", spot, Vector3.zero, t.B("player.teleportpoint", "Players", "player", "Point", "{missing}"));
            missing.Variables.Add(Test.Var("missing", "text", "\"nowhere\""));
            ZProject missingProject = t.Start(missing);
            Vector3 beforeMissing = player.Position;
            ZSignalEvent.Instance.Fire(x => x.Project == missingProject, "signal", "gotonothing", "player", player);
            t.True(Vector3.Distance(player.Position, beforeMissing) < 0.1f, "a point that does not exist leaves the player where they are");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("nowhere")), "and says so");

            Do(t, player, t.B("player.teleportroom", "Players", "player", "Room", "LczArmory"));
            yield return Timing.WaitForSeconds(0.6f);
            t.True(player.Room != null && player.Room.Name == RoomName.LczArmory, "teleportroom, in " + player.Room?.Name);
            float armory = player.Position.y;
            yield return Timing.WaitForSeconds(0.5f);
            t.True(player.IsAlive && Mathf.Abs(player.Position.y - armory) < 0.2f, "standing, not falling");

            RoomName none = Enum.GetValues(typeof(RoomName)).Cast<RoomName>().First(x => Room.List.All(r => r.Name != x));
            Vector3 here = player.Position;
            ZLog.ClearProblems();
            Do(t, player, t.B("player.teleportroom", "Players", "player", "Room", none.ToString()));
            t.True(Vector3.Distance(player.Position, here) < 0.1f, "a room that does not exist leaves the player where they are");
            t.True(ZLog.Recent.Any(x => x.Message.Contains(none.ToString())), "and says so");

            other.IsGodModeEnabled = true;
            Do(t, player, t.B("player.teleportzone", "Players", "[player, findPlayer(" + Id(other) + ")]", "Zone", "HeavyContainment"));
            yield return Timing.WaitForSeconds(0.6f);
            t.Equal(FacilityZone.HeavyContainment, player.Zone, "teleportzone, player");
            t.Equal(FacilityZone.HeavyContainment, other.Zone, "teleportzone, other player");
            float hcz = player.Position.y;
            yield return Timing.WaitForSeconds(0.5f);
            t.True(player.IsAlive && Mathf.Abs(player.Position.y - hcz) < 0.2f, "standing in the zone, not falling");
        }

        [ZTest("players.body")]
        public static IEnumerator<float> Body(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "b_player", Vector3.zero);
            Player other = Place(t, "b_other", Vector3.right * 3f, RoleTypeId.Scientist);
            Player friend = Place(t, "b_friend", Vector3.right * 6f);
            Player scp = Place(t, "b_scp", Vector3.right * 9f, RoleTypeId.Scp173);
            yield return Timing.WaitForSeconds(0.6f);

            Do(t, player, t.B("player.size", "Players", "player", "Size", "2"));
            t.Near(2f, player.Scale.y, 0.01f, "size");
            t.Near(2f, player.Scale.x, 0.01f, "width follows the size");
            Do(t, player, t.B("player.size", "Players", "player", "Size", "1.5", "Width", "0.5"));
            t.Near(1.5f, player.Scale.y, 0.01f, "size again");
            t.Near(0.5f, player.Scale.x, 0.01f, "width of its own");
            Do(t, player, t.B("player.size", "Players", "player", "Size", Odd("1000")));
            t.True(player.Scale.y <= 10.01f, "size has a limit");
            Do(t, player, t.B("player.size", "Players", "player"));
            t.Near(1f, player.Scale.y, 0.01f, "size back to normal");

            Do(t, player, t.B("player.gravity", "Players", "player", "Multiplier", "0.25"));
            t.Near(-19.6f * 0.25f, player.Gravity.y, 0.05f, "gravity");
            Do(t, player, t.B("player.gravity", "Players", "player", "Multiplier", "-1"));
            t.Near(19.6f, player.Gravity.y, 0.05f, "gravity upwards");
            Do(t, player, t.B("player.gravity", "Players", "player"));
            t.Near(-19.6f, player.Gravity.y, 0.05f, "gravity back to normal");
            player.Position = Spot;

            Do(t, player, t.B("player.freeze", "Players", "player", "Seconds", "0.6"));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Yes(t, player, "player.IsFrozen"), "freeze");
            yield return Timing.WaitForSeconds(1f);
            t.True(!Yes(t, player, "player.IsFrozen"), "freezing ends by itself");
            Do(t, player, t.B("player.freeze", "Players", "player", "Seconds", "0"));
            yield return Timing.WaitForSeconds(1f);
            t.True(Yes(t, player, "player.IsFrozen"), "freeze with 0 seconds stays");
            Do(t, player, t.B("player.unfreeze", "Players", "player"));
            t.True(!Yes(t, player, "player.IsFrozen"), "unfreeze");

            Do(t, player, t.B("player.godmode", "Players", "player"));
            t.True(player.IsGodModeEnabled, "god mode");
            player.Health = 100f;
            player.Damage(50f, "test");
            t.Near(100f, player.Health, 0.5f, "nothing hurts in god mode");
            Do(t, player, t.B("player.godmode", "Players", "player", "On", "false"));
            t.True(!player.IsGodModeEnabled, "god mode off");
            Do(t, player, t.B("player.noclip", "Players", "player"));
            t.True(player.IsNoclipEnabled, "noclip");
            Do(t, player, t.B("player.noclip", "Players", "player", "On", "false"));
            t.True(!player.IsNoclipEnabled, "noclip off");
            Do(t, player, t.B("player.bypass", "Players", "player"));
            t.True(player.IsBypassEnabled, "bypass");
            Do(t, player, t.B("player.bypass", "Players", "player", "On", "false"));
            t.True(!player.IsBypassEnabled, "bypass off");

            player.Position = Spot;
            player.AddItem(ItemType.Medkit);
            Do(t, player, t.B("player.handcuff", "Players", "player"));
            t.True(player.IsDisarmed, "handcuff");
            t.True(player.Items.Any(), "and keeps the items");
            Do(t, player, t.B("player.uncuff", "Players", "player"));
            t.True(!player.IsDisarmed, "uncuff");
            Do(t, player, t.B("player.handcuff", "Players", "player", "By", P(other), "DropItems", "true"));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(player.IsDisarmed && player.DisarmedBy == other, "handcuffed by someone");
            t.True(!player.Items.Any(), "and the items were dropped");
            Do(t, player, t.B("player.handcuff", "Players", "player", "By", "player"));
            t.True(player.DisarmedBy == other, "nobody handcuffs themselves");
            Do(t, player, t.B("player.uncuff", "Players", P(player)));
            t.True(!player.IsDisarmed, "uncuff someone handcuffed by another");
            Do(t, player, t.B("player.handcuff", "Players", "player", "By", P(friend)));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(player.IsDisarmed, "cuffs by a team mate stay on, although the game would not allow that pair");
            Do(t, player, t.B("player.uncuff", "Players", "player"));
            Do(t, scp, t.B("player.handcuff", "Players", "player"));
            t.True(!scp.IsDisarmed, "SCPs are not handcuffed");
            foreach (Pickup pickup in Pickup.List.ToList())
                if (Vector3.Distance(pickup.Position, Spot) < 3f)
                    t.Own(pickup.GameObject);

            string realName = player.DisplayName;
            Do(t, player, t.B("player.nickname", "Players", "player", "Name", "Captain Test"));
            t.True(player.DisplayName.StartsWith("Captain Test", StringComparison.Ordinal), "nickname, now " + player.DisplayName);
            Do(t, player, t.B("player.nickname", "Players", "player"));
            t.Equal(realName, player.DisplayName, "an empty name shows the real one again");
            t.True(player.Nickname.StartsWith("b_player", StringComparison.Ordinal), "the real name is untouched");

            Do(t, player, t.B("player.info", "Players", "player", "Text", "Prisoner 42"));
            t.Equal("Prisoner 42", player.CustomInfo, "info");
            t.True((player.InfoArea & PlayerInfoArea.CustomInfo) != 0, "the info area shows it");
            Do(t, player, t.B("player.info", "Players", "player"));
            t.Equal(string.Empty, player.CustomInfo, "info removed");

            Do(t, player, t.B("player.badge", "Players", "player", "Text", "Tester", "Color", "red"));
            t.Equal("Tester", player.ReferenceHub.serverRoles.Network_myText, "badge text");
            t.Equal("red", player.ReferenceHub.serverRoles.Network_myColor, "badge colour");

            foreach (ZChoice choice in ZRegistry.Catalog.Actions.First(x => x.Id == "player.badge").Params.First(x => x.Name == "Color").Choices)
            {
                Do(t, player, t.B("player.badge", "Players", "player", "Text", "[Rank] " + choice.Value, "Color", choice.Value));
                yield return Timing.WaitForSeconds(0.1f);
                t.True(player.ReferenceHub.serverRoles.Network_myColor == choice.Value && player.ReferenceHub.serverRoles.Network_myText == "(Rank) " + choice.Value,
                    "badge colour " + choice.Value + " stays, now " + player.ReferenceHub.serverRoles.Network_myColor + " " + player.ReferenceHub.serverRoles.Network_myText);
            }

            Do(t, player, t.B("player.badge", "Players", "player"));
            t.True(string.IsNullOrEmpty(player.ReferenceHub.serverRoles.Network_myText), "badge removed");

            Do(t, player, t.B("player.stamina", "Players", "player", "Percent", "30"));
            t.Near(0.3f, player.StaminaRemaining, 0.02f, "stamina");
            Do(t, player, t.B("player.stamina", "Players", "player", "Percent", Odd("500")));
            t.Near(1f, player.StaminaRemaining, 0.02f, "stamina has a limit");

            Do(t, player, t.B("player.speed", "Players", "player", "Percent", "150"));
            t.Equal(50d, Number(t, player, "player.EffectIntensity(\"MovementBoost\")"), "speed of 150 percent");
            Do(t, player, t.B("player.speed", "Players", "player", "Percent", "40"));
            t.Equal(0d, Number(t, player, "player.EffectIntensity(\"MovementBoost\")"), "a slower speed ends the boost");
            t.Equal(60d, Number(t, player, "player.EffectIntensity(\"Slowness\")"), "speed of 40 percent");
            Do(t, player, t.B("player.speed", "Players", "player", "Percent", "0"));
            t.Equal(100d, Number(t, player, "player.EffectIntensity(\"Slowness\")"), "speed of 0 percent");
            Do(t, player, t.B("player.speed", "Players", "player", "Percent", "100"));
            t.True(!Yes(t, player, "player.HasEffect(\"Slowness\") || player.HasEffect(\"MovementBoost\")"), "speed of 100 percent is normal");
            Do(t, player, t.B("player.speed", "Players", "player", "Percent", Odd("9999")));
            t.Equal(255d, Number(t, player, "player.EffectIntensity(\"MovementBoost\")"), "speed has a limit");

            Do(t, player, t.B("player.invisible", "Players", "player", "Seconds", "0.5"));
            t.True(Yes(t, player, "player.HasEffect(\"Invisible\")"), "invisible");
            yield return Timing.WaitForSeconds(1f);
            t.True(!Yes(t, player, "player.HasEffect(\"Invisible\")"), "invisible ends by itself");
            Do(t, player, t.B("player.invisible", "Players", "player", "Seconds", "0"));
            yield return Timing.WaitForSeconds(0.8f);
            t.True(Yes(t, player, "player.HasEffect(\"Invisible\")"), "invisible without a time stays");
            Do(t, player, t.B("player.visible", "Players", "player"));
            t.True(!Yes(t, player, "player.HasEffect(\"Invisible\")"), "visible");
        }

        [ZTest("players.inventory", Timeout = 90f)]
        public static IEnumerator<float> Inventory(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "i_player", Vector3.zero);
            Player other = Place(t, "i_other", Vector3.right * 10f, RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.6f);
            player.ClearInventory();
            other.ClearInventory();

            Do(t, player, t.B("inventory.give", "Players", "player", "Item", "Medkit", "Count", "3"));
            t.Equal(3, player.Items.Count(x => x.Type == ItemType.Medkit), "give three");
            ZLog.ClearProblems();
            ZProject strange = t.Run(player, new[] { Test.Var("what", "text", "\"NoSuchItem\""), Test.Var("none", "text") }, t.B("inventory.give", "Players", "player", "Item", "{what}"), t.B("inventory.give", "Players", "player", "Item", "{none}"),
                t.B("inventory.take", "Players", "player", "Item", "{none}"), t.B("inventory.take", "Players", "player", "Item", "{what}"), t.B("inventory.hold", "Players", "player", "Item", "{what}"));
            t.Stop(strange);
            t.Equal(3, player.Items.Count(), "an unknown or empty item gives nothing");
            t.True(ZLog.Recent.Count(x => x.Message.Contains("NoSuchItem")) >= 1 && ZLog.Recent.All(x => x.Details == null), "an unknown item is reported");
            ZLog.ClearProblems();

            int coinsBefore = Pickup.List.Count(x => x.Type == ItemType.Coin && Vector3.Distance(x.Position, player.Position) < 3f);
            Do(t, player, t.B("inventory.give", "Players", "player", "Item", "Coin", "Count", "20"));
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(8, player.Items.Count(), "the inventory is full");
            t.Equal(coinsBefore + 15, Pickup.List.Count(x => x.Type == ItemType.Coin && Vector3.Distance(x.Position, player.Position) < 3f), "what does not fit is dropped at the feet");
            foreach (Pickup pickup in Pickup.List.Where(x => x.Type == ItemType.Coin).ToList())
                t.Own(pickup.GameObject);
            Do(t, player, t.B("inventory.give", "Players", "player", "Item", "Radio", "WhenFull", "skip"));
            t.True(!player.Items.Any(x => x.Type == ItemType.Radio), "when full the item can be skipped");
            t.Equal(coinsBefore + 15, Pickup.List.Count(x => x.Type == ItemType.Coin && Vector3.Distance(x.Position, player.Position) < 3f), "and is not dropped");
            Do(t, player, t.B("inventory.keycard", "Players", "player"));
            t.True(!player.Items.OfType<LabApi.Features.Wrappers.KeycardItem>().Any(), "no card without room for it");

            Do(t, player, t.B("inventory.give", "Players", "player", "Item", "Ammo9x19", "Count", "2"));
            t.Equal(60, (int)player.GetAmmo(ItemType.Ammo9x19), "ammo goes to the ammo even when the inventory is full");

            ZProject project = t.Run(player, new[] { Test.Var("n") }, Test.Store(t.B("inventory.take", "Players", "player", "Item", "Medkit", "Count", "2"), "n"));
            t.Equal(2d, Test.Value(project, "n"), "take gives back how many were taken");
            t.Equal(1, player.Items.Count(x => x.Type == ItemType.Medkit), "take two of three");
            Do(t, player, t.B("inventory.take", "Players", "player", "Item", "Ammo9x19", "Count", "25"));
            t.Equal(35, (int)player.GetAmmo(ItemType.Ammo9x19), "take ammo by bullets");
            Do(t, player, t.B("inventory.take", "Players", "player", "Item", "Ammo9x19", "Count", "1000"));
            t.Equal(0, (int)player.GetAmmo(ItemType.Ammo9x19), "take more ammo than there is");
            Do(t, player, t.B("inventory.take", "Players", "player", "Item", "Radio"), t.B("inventory.take", "Players", "player", "Item", "Coin", "Count", Odd("0")));
            t.Equal(1, player.Items.Count(x => x.Type == ItemType.Medkit), "taking nothing changes nothing");

            Do(t, player, t.B("inventory.takeall", "Players", "player"));
            t.True(!player.Items.Any(), "take everything");
            player.AddItem(ItemType.Medkit);
            player.SetAmmo(ItemType.Ammo556x45, 30);
            Do(t, player, t.B("inventory.takeall", "Players", "player", "Ammo", "false"));
            t.True(!player.Items.Any() && player.GetAmmo(ItemType.Ammo556x45) == 30, "take everything but the ammo");
            Do(t, player, t.B("inventory.takeall", "Players", "player"));
            t.Equal(0, (int)player.GetAmmo(ItemType.Ammo556x45), "take the ammo too");

            player.AddItem(ItemType.Medkit);
            player.AddItem(ItemType.Coin);
            yield return Timing.WaitForSeconds(0.2f);
            Do(t, player, t.B("inventory.hold", "Players", "player", "Item", "Coin"));
            t.True(player.CurrentItem != null && player.CurrentItem.Type == ItemType.Coin, "hold");
            Do(t, player, t.B("inventory.hold", "Players", "player", "Item", "Radio"));
            t.True(player.CurrentItem != null && player.CurrentItem.Type == ItemType.Coin, "holding something the player does not have changes nothing");
            Do(t, player, t.B("inventory.hold", "Players", "player"));
            t.True(player.CurrentItem == null, "hold nothing");
            Do(t, player, t.B("inventory.hold", "Players", "player", "Item", "Medkit"));
            Do(t, player, t.B("inventory.dropheld", "Players", "player"));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(!player.Items.Any(x => x.Type == ItemType.Medkit) && player.Items.Any(x => x.Type == ItemType.Coin), "dropheld");
            Do(t, player, t.B("inventory.dropheld", "Players", "player"));
            player.SetAmmo(ItemType.Ammo762x39, 20);
            Do(t, player, t.B("inventory.dropall", "Players", "player"));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(!player.Items.Any() && player.GetAmmo(ItemType.Ammo762x39) == 0, "dropall");
            foreach (Pickup pickup in Pickup.List.Where(x => Vector3.Distance(x.Position, player.Position) < 3f).ToList())
                t.Own(pickup.GameObject);

            Do(t, player, t.B("inventory.setammo", "Players", "player", "Type", "Ammo44cal", "Amount", "24"));
            t.Equal(24, (int)player.GetAmmo(ItemType.Ammo44cal), "setammo");
            Do(t, player, t.B("inventory.addammo", "Players", "player", "Type", "Ammo44cal", "Amount", "10"));
            t.Equal(34, (int)player.GetAmmo(ItemType.Ammo44cal), "addammo");
            Do(t, player, t.B("inventory.addammo", "Players", "player", "Type", "Ammo44cal", "Amount", "-100"));
            t.Equal(0, (int)player.GetAmmo(ItemType.Ammo44cal), "addammo with a negative number");
            Do(t, player, t.B("inventory.setammo", "Players", "player", "Type", "Ammo44cal", "Amount", Odd("1000000")));
            t.Equal(65535, (int)player.GetAmmo(ItemType.Ammo44cal), "setammo has a limit");
            t.Stop(t.Run(player, new[] { Test.Var("kind", "text", "\"Medkit\"") }, t.B("inventory.setammo", "Players", "player", "Type", "{kind}", "Amount", "5")));
            t.True(player.Ammo.All(x => x.Key != ItemType.Medkit), "setammo with something that is no ammo does nothing");

            player.ClearInventory();
            Do(t, player, t.B("inventory.candy", "Players", "player", "Candy", "Red"));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(player.Items.Any(x => x.Type == ItemType.SCP330), "candy gives the bag");
            Do(t, player, t.B("inventory.candy", "Players", "player"));

            player.ClearInventory();
            player.AddItem(ItemType.Medkit);
            player.AddItem(ItemType.Coin);
            player.SetAmmo(ItemType.Ammo9x19, 33);
            yield return Timing.WaitForSeconds(0.2f);
            Do(t, player, t.B("inventory.restore", "Players", "player"));
            t.Equal(2, player.Items.Count(), "restore without anything saved changes nothing");
            ZBundle remember = t.Bundle("Signal.Received",
                t.B("inventory.save", "Players", "player", "Clear", "true"),
                t.B("inventory.give", "Players", "player", "Item", "Radio"),
                t.B("flow.wait", "Seconds", "0.3"),
                t.B("inventory.restore", "Players", "player"));
            remember.Scripts[0].Triggers[0].Args["Name"] = new ZArg("remember");
            ZProject saver = t.Start(remember);
            ZSignalEvent.Instance.Fire(x => x.Project == saver, "signal", "remember", "player", player);
            yield return Timing.WaitForSeconds(0.1f);
            t.True(!player.Items.Any(x => x.Type == ItemType.Medkit) && player.Items.Any(x => x.Type == ItemType.Radio) && player.GetAmmo(ItemType.Ammo9x19) == 0, "save and clear took everything away");
            yield return Timing.WaitForSeconds(0.6f);
            t.True(player.Items.Any(x => x.Type == ItemType.Medkit) && player.Items.Any(x => x.Type == ItemType.Coin), "restore gave the items back");
            t.True(!player.Items.Any(x => x.Type == ItemType.Radio), "and took what the minigame gave");
            t.Equal(33, (int)player.GetAmmo(ItemType.Ammo9x19), "and the ammo");

            ZBundle twice = t.Bundle("Signal.Received", t.B("inventory.restore", "Players", "player", "Clear", "false"));
            twice.Scripts[0].Triggers[0].Args["Name"] = new ZArg("again");
            ZProject stranger = t.Start(twice);
            ZSignalEvent.Instance.Fire(x => x.Project == stranger, "signal", "again", "player", player);
            t.Equal(2, player.Items.Count(), "another project has nothing saved");

            player.ClearInventory();
            FirearmItem gun = (FirearmItem)player.AddItem(ItemType.GunE11SR);
            yield return Timing.WaitForSeconds(0.2f);
            gun.StoredAmmo = 7;
            gun.AttachmentsCode = gun.AttachmentsCode + 1;
            uint attachments = gun.AttachmentsCode;
            player.GiveCandy(CandyKindID.Blue, ItemAddReason.AdminCommand);
            player.GiveCandy(CandyKindID.Green, ItemAddReason.AdminCommand);
            yield return Timing.WaitForSeconds(0.2f);
            player.CurrentItem = player.Items.First(x => x.Type == ItemType.GunE11SR);
            ZBundle keep = t.Bundle("Signal.Received", t.B("inventory.save", "Players", "player", "Clear", "true"), t.B("inventory.restore", "Players", "player"));
            keep.Scripts[0].Triggers[0].Args["Name"] = new ZArg("keep");
            ZProject weapons = t.Start(keep);
            ZSignalEvent.Instance.Fire(x => x.Project == weapons, "signal", "keep", "player", player);
            yield return Timing.WaitForSeconds(0.3f);
            FirearmItem back = player.Items.OfType<FirearmItem>().FirstOrDefault();
            t.True(back != null && back.StoredAmmo == 7, "the weapon keeps its ammo, has " + back?.StoredAmmo);
            t.Equal(attachments, back?.AttachmentsCode, "and its attachments");
            Scp330Item bag = player.Items.OfType<Scp330Item>().FirstOrDefault();
            t.Equal("Blue,Green", bag == null ? null : string.Join(",", bag.Candies), "the candy bag keeps its candies");
            t.True(player.CurrentItem != null && player.CurrentItem.Type == ItemType.GunE11SR, "and the held item is in the hand again");

            player.ClearInventory();
            player.AddItem(ItemType.Medkit);
            ZBundle save = t.Bundle("Signal.Received", t.B("inventory.save", "Players", "player"));
            save.Scripts[0].Triggers[0].Args["Name"] = new ZArg("save");
            ZProject keeper = t.Start(save);
            ZSignalEvent.Instance.Fire(x => x.Project == keeper, "signal", "save", "player", player);
            player.ClearInventory();
            t.Stop(keeper);
            ZProject again = t.Start(save);
            ZSignalEvent.Instance.Fire(x => x.Project == again, "signal", "save", "player", player);
            ZNextgen.Feature<ZPlayerTracker>().RoundOver();
            ZBundle load = t.Bundle("Signal.Received", t.B("inventory.restore", "Players", "player"));
            load.Scripts[0].Triggers[0].Args["Name"] = new ZArg("load");
            ZProject loader = t.Start(load);
            ZSignalEvent.Instance.Fire(x => x.Project == loader, "signal", "load", "player", player);
            t.Equal(0, player.Items.Count(), "a saved inventory is forgotten when the round restarts");

            ZItems.ICustomItems itemsBefore = ZItems.Custom;
            ZItems.Custom = new StubItems();
            try
            {
                player.ClearInventory();
                Action<ZBundle> lucky = x => x.Items.Add(new ZItemDef { Id = "Lucky" });
                t.Stop(RunWith(t, player, lucky, t.B("inventory.give", "Players", "player", "Item", "Lucky", "Count", "2")));
                t.Equal(2d, Number(t, player, "player.CountItems(\"Lucky\")"), "give a custom item");
                ZProject custom = RunWith(t, player, x => { x.Items.Add(new ZItemDef { Id = "Lucky" }); x.Variables.Add(Test.Var("n")); }, Test.Store(t.B("inventory.take", "Players", "player", "Item", "Lucky", "Count", "1"), "n"));
                t.Equal(1d, Test.Value(custom, "n"), "take a custom item");
                t.Stop(custom);
                t.Equal(1d, Number(t, player, "player.CountItems(\"Lucky\")"), "one is left");
                t.Stop(RunWith(t, player, lucky, t.B("inventory.hold", "Players", "player", "Item", "Lucky")));
                t.True(Yes(t, player, "player.Holds(\"Lucky\")"), "hold a custom item");
            }
            finally
            {
                ZItems.Custom = itemsBefore;
            }

            player.ClearInventory();
            Do(t, player, t.B("inventory.keycard", "Players", "player", "Name", "Lab pass", "Containment", "2", "Armory", "1", "Admin", "0", "CardColor", "#00AA00"));
            yield return Timing.WaitForSeconds(0.2f);
            LabApi.Features.Wrappers.KeycardItem card = player.Items.OfType<LabApi.Features.Wrappers.KeycardItem>().FirstOrDefault();
            t.True(card != null, "keycard gives a card");
            if (card != null)
            {
                t.Equal(2, card.Levels.Containment, "containment level");
                t.Equal(1, card.Levels.Armory, "armory level");
                t.Equal(0, card.Levels.Admin, "admin level");
            }

            Do(t, player, t.B("inventory.keycard", "Players", "player", "Containment", Odd("99"), "Armory", "(0 - 4)"));
            t.True(player.Items.OfType<LabApi.Features.Wrappers.KeycardItem>().Any(x => x.Levels.Containment == 3 && x.Levels.Armory == 0), "levels have limits");
        }

        [ZTest("players.effects", ExpectsProblems = true)]
        public static IEnumerator<float> Effects(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player player = Place(t, "e_player", Vector3.zero);
            Player other = Place(t, "e_other", Vector3.right * 3f, RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.6f);

            Do(t, player, t.B("effect.give", "Players", "player", "Effect", "MovementBoost", "Intensity", "40"));
            t.Equal(40d, Number(t, player, "player.EffectIntensity(\"MovementBoost\")"), "effect with no time stays");
            Do(t, player, t.B("effect.give", "Players", "player", "Effect", "Poisoned", "Seconds", "0.5"));
            t.True(Yes(t, player, "player.HasEffect(\"Poisoned\")"), "effect with a time and the default strength");
            yield return Timing.WaitForSeconds(1.2f);
            t.True(!Yes(t, player, "player.HasEffect(\"Poisoned\")"), "an effect with a time ends");
            t.True(Yes(t, player, "player.HasEffect(\"MovementBoost\")"), "the other effect stays");
            Do(t, player, t.B("effect.give", "Players", "player", "Effect", "Slowness", "Intensity", Odd("9999")));
            t.Equal(255d, Number(t, player, "player.EffectIntensity(\"Slowness\")"), "the strength has a limit");
            Do(t, player, t.B("effect.give", "Players", "[player, findPlayer(" + Id(other) + ")]", "Effect", "Burned"));
            t.True(Yes(t, other, "player.HasEffect(\"Burned\")"), "effects for a list");

            Do(t, player, t.B("effect.remove", "Players", "player", "Effect", "MovementBoost"));
            t.True(!Yes(t, player, "player.HasEffect(\"MovementBoost\")"), "remove");
            t.True(Yes(t, player, "player.HasEffect(\"Slowness\")"), "remove only takes one away");
            Do(t, player, t.B("effect.removeall", "Players", "[player, findPlayer(" + Id(other) + ")]"));
            t.True(!player.ActiveEffects.Any() && !other.ActiveEffects.Any(), "removeall");

            ZLog.ClearProblems();
            ZProject wrong = t.Run(player, new[] { Test.Var("fx", "text", "\"NoSuchEffect\"") }, t.B("effect.give", "Players", "player", "Effect", "{fx}"), t.B("effect.remove", "Players", "player", "Effect", "{fx}"));
            t.True(!player.ActiveEffects.Any(x => x.GetType().Name == "NoSuchEffect"), "an unknown effect does nothing");
            t.True(ZLog.Recent.Count(x => x.Message.Contains("NoSuchEffect")) >= 1, "and says so");
            t.Stop(wrong);

            Do(t, player, t.B("player.kill", "Players", "player"));
            yield return Timing.WaitForSeconds(0.3f);
            Do(t, player, t.B("effect.give", "Players", "player", "Effect", "Burned"));
            t.True(!player.ActiveEffects.Any(), "dead players get no effects");
        }

        [ZTest("players.combat", Timeout = 90f)]
        public static IEnumerator<float> Combat(Test t)
        {
            bool friendly = Server.FriendlyFire;
            Server.FriendlyFire = false;
            try
            {
                Floor(t);
                yield return Timing.WaitForSeconds(0.2f);
                Player near = Place(t, "c_near", Vector3.zero);
                Player mid = Place(t, "c_mid", Vector3.right * 4f, RoleTypeId.Scientist);
                Player far = Place(t, "c_far", Vector3.right * 30f, RoleTypeId.Scientist);
                Player attacker = Place(t, "c_attacker", Vector3.left * 60f, RoleTypeId.ChaosRifleman);
                Player ghost = t.Dummy("c_ghost", RoleTypeId.Spectator);
                yield return Timing.WaitForSeconds(0.8f);
                foreach (Player p in new[] { near, mid, far })
                    p.Health = 100f;
                Vector3 spot = near.Position;
                Vector3 chest = spot + Vector3.up;

                ZProject hurt = t.Run(near, new[] { Test.Var("n") }, Test.Store(t.B("combat.hurtarea", "Position", Vec(spot), "Radius", "6", "Damage", "40", "Reason", "acid"), "n"));
                t.Equal(2d, Test.Value(hurt, "n"), "hurtarea gives back how many were hurt");
                t.Near(40f, 100f - near.Health, 1f, "in the middle the damage is full");
                t.Near(40f * (1f - 4f / 6f), 100f - mid.Health, 2f, "further out it is smaller");
                t.Near(100f, far.Health, 0.1f, "outside nothing happens");
                near.Health = 100f;
                mid.Health = 100f;
                Do(t, near, t.B("combat.hurtarea", "Position", Vec(spot), "Radius", "6", "Damage", "40", "FallOff", "false"));
                t.Near(60f, near.Health, 1f, "without fall-off the damage is the same everywhere");
                t.Near(60f, mid.Health, 1f, "without fall-off the damage is the same everywhere, also further out");
                ZProject none = t.Run(near, new[] { Test.Var("n") }, Test.Store(t.B("combat.hurtarea", "Position", Vec(spot), "Radius", "0", "Damage", "40"), "n"));
                t.Equal(0d, Test.Value(none, "n"), "an area without size hurts nobody");

                Func<Player, bool> npcBefore = ZPlayers.NpcCheck;
                ZPlayers.NpcCheck = x => x == mid;
                try
                {
                    mid.Health = 100f;
                    Do(t, near, t.B("combat.hurtarea", "Position", Vec(spot), "Radius", "6", "Damage", "10", "FallOff", "false"));
                    t.Near(90f, mid.Health, 1f, "an area also hurts NPCs");
                }
                finally
                {
                    ZPlayers.NpcCheck = npcBefore;
                }

                near.Health = 100f;
                mid.Health = 100f;
                Do(t, near, t.B("combat.hurtarea", "Position", "findPlayer(\"nobody\")", "Radius", "10000", "Damage", "40"),
                    t.B("combat.hurtarea", "Position", P(ghost), "Radius", "10000", "Damage", "40"));
                t.Near(100f, near.Health, 0.1f, "nowhere hurts nobody");

                Do(t, near, t.B("combat.hurtarea", "Position", Vec(spot), "Radius", "6", "Damage", "5000", "Attacker", P(attacker)));
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!mid.IsAlive, "hurtarea with an attacker hurts their enemies");
                t.True(near.IsAlive && near.Health > 99f, "and spares their friends");
                t.Equal(1d, Number(t, attacker, "player.Kills"), "the kill counts for the attacker");

                mid.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
                mid.Position = spot + Vector3.right * 4f;
                yield return Timing.WaitForSeconds(0.6f);
                near.Health = 100f;
                mid.Health = 100f;

                Do(t, near, t.B("combat.explosion", "Position", Vec(chest), "Damage", "false"));
                yield return Timing.WaitForSeconds(0.2f);
                t.Near(100f, near.Health, 0.1f, "an explosion without damage hurts nobody");
                Do(t, near, t.B("combat.explosion", "Position", Vec(chest + Vector3.right * 0.5f)));
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!near.IsAlive || near.Health < 100f, "an explosion hurts, health is " + near.Health);
                t.True(!mid.IsAlive || mid.Health < 100f, "also further away, health is " + mid.Health);
                t.Near(100f, far.Health, 0.1f, "but not far away");

                IEnumerator<float> revive = Revive(near, mid, spot, 2f);
                while (revive.MoveNext())
                    yield return revive.Current;
                Do(t, near, t.B("combat.explosion", "Position", Vec(chest + Vector3.right * 1f), "Attacker", P(attacker)));
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!mid.IsAlive || mid.Health < 100f, "an explosion with an attacker hurts their enemies, health is " + mid.Health);
                t.True(near.Health > 99f, "and spares their friends");

                revive = Revive(near, mid, spot, 2f);
                while (revive.MoveNext())
                    yield return revive.Current;
                Do(t, near, t.B("combat.explosion", "Position", Vec(chest + Vector3.right * 1f), "Attacker", P(ghost)));
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!near.IsAlive || near.Health < 100f, "a dead attacker cannot be blamed, the explosion still hurts, health is " + near.Health);

                Door door = Door.List.FirstOrDefault(x => x.Base is BreakableDoor breakable && !breakable.IsDestroyed && breakable.ServerDamage(0f, DoorDamageType.Grenade));
                if (door != null)
                {
                    BreakableDoor wood = (BreakableDoor)door.Base;
                    float health = wood.RemainingHealth;
                    Do(t, near, t.B("combat.explosion", "Position", Vec(door.Position + Vector3.up)));
                    t.True(wood.IsDestroyed || wood.RemainingHealth < health, "the door is damaged");
                    wood.ServerRepair();
                }

                t.True(door != null, "there is a door to break");

                revive = Revive(near, mid, spot, 3f);
                while (revive.MoveNext())
                    yield return revive.Current;
                Do(t, mid, t.B("player.lookat", "Players", "player", "Position", Vec(chest)));
                yield return Timing.WaitForSeconds(0.3f);
                int grenades = TimedGrenadeProjectile.List.Count;
                ZProject flash = t.Run(mid, null, t.B("combat.flash", "Position", Vec(chest)));
                t.Equal(grenades + 1, TimedGrenadeProjectile.List.Count, "flash creates a flashbang");
                yield return Timing.WaitForSeconds(0.6f);
                t.Equal(grenades, TimedGrenadeProjectile.List.Count, "that goes off at once");
                t.True(mid.HasEffect<Flashed>(), "and blinds the one who looks at it");
                t.Stop(flash);
                mid.DisableAllEffects();
                near.DisableAllEffects();

                ZProject thrown = t.Run(near, null, t.B("combat.throw", "Position", Vec(chest), "Direction", "vec(0, 0, 1)", "Type", "GrenadeFlash", "Speed", "10", "Fuse", "5"));
                TimedGrenadeProjectile grenade = TimedGrenadeProjectile.List.FirstOrDefault(x => x.Type == ItemType.GrenadeFlash && Vector3.Distance(x.Position, chest) < 2f);
                t.True(grenade != null, "throw creates a grenade");
                if (grenade != null)
                {
                    t.Near(10f, grenade.Rigidbody != null ? grenade.Rigidbody.linearVelocity.magnitude : -1f, 2f, "with the given speed");
                    t.True(grenade.RemainingTime > 3d, "and the given fuse, remaining " + grenade.RemainingTime);
                    yield return Timing.WaitForSeconds(0.5f);
                    t.True(grenade.Position.z - chest.z > 2f, "and it flies in the direction given");
                }

                t.Stop(thrown);
                yield return Timing.WaitForSeconds(0.2f);
                t.True(grenade == null || grenade.IsDestroyed, "a grenade is removed when its project stops");
                t.Stop(t.Run(near, new[] { Test.Var("kind", "text", "\"Medkit\"") }, t.B("combat.throw", "Position", Vec(spot), "Direction", "vec(0, 0, 0)", "Type", "{kind}", "Fuse", "0.05")));
                yield return Timing.WaitForSeconds(0.3f);

                revive = Revive(near, mid, spot, 4f);
                while (revive.MoveNext())
                    yield return revive.Current;
                ZProject calm = t.Start(t.Bundle("Server.ExplosionSpawning", t.B("event.cancel")));
                ZProject quiet = t.Run(near, null, t.B("combat.throw", "Position", Vec(chest), "Direction", "vec(0, 0, 0)", "Speed", "0", "Fuse", "0.1"));
                yield return Timing.WaitForSeconds(0.5f);
                t.Near(100f, near.Health, 0.1f, "a cancelled explosion hurts nobody");
                t.Stop(quiet);
                t.Stop(calm);
                ZProject booby = t.Run(near, null, t.B("combat.throw", "Position", Vec(chest), "Direction", "vec(0, 0, 0)", "Speed", "0", "Fuse", "0.1"));
                yield return Timing.WaitForSeconds(0.5f);
                t.True(!near.IsAlive || near.Health < 100f, "a grenade nobody threw hurts, health is " + near.Health);
                t.True(!mid.IsAlive || mid.Health < 100f, "everyone near it, health is " + mid.Health);
                t.Stop(booby);

                revive = Revive(near, mid, spot, 4f);
                while (revive.MoveNext())
                    yield return revive.Current;
                ZProject owned = t.Run(near, null, t.B("combat.throw", "Position", Vec(chest), "Direction", "vec(0, 0, 0)", "Speed", "0", "Fuse", "0.1", "Thrower", P(attacker)));
                yield return Timing.WaitForSeconds(0.5f);
                t.True(!mid.IsAlive || mid.Health < 100f, "a thrown grenade hurts the enemies of the thrower");
                t.Near(100f, near.Health, 0.5f, "and spares their friends");
                t.Stop(owned);

                revive = Revive(near, mid, spot, 4f);
                while (revive.MoveNext())
                    yield return revive.Current;
                near.DisableAllEffects();
                Do(t, mid, t.B("player.lookat", "Players", "player", "Position", Vec(chest)));
                yield return Timing.WaitForSeconds(0.3f);
                ZProject blinding = t.Run(near, null, t.B("combat.throw", "Position", Vec(chest), "Direction", "vec(0, 0, 0)", "Type", "GrenadeFlash", "Speed", "0", "Fuse", "0.1"));
                yield return Timing.WaitForSeconds(0.5f);
                t.True(mid.HasEffect<Flashed>(), "a flashbang nobody threw blinds too");
                t.Stop(blinding);

                Do(t, near, t.B("combat.hitmarker", "Players", "[player, findPlayer(" + Id(mid) + ")]", "Size", "2"));
                int bodies = LabApi.Features.Wrappers.Ragdoll.List.Count;
                ZProject body = t.Run(near, null, t.B("combat.ragdoll", "Position", Vec(spot + Vector3.forward * 2f), "Role", "Scientist", "Name", "Dr. Test", "Reason", "Tested to death", "Turn", "90"));
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal(bodies + 1, LabApi.Features.Wrappers.Ragdoll.List.Count, "ragdoll places a body");
                LabApi.Features.Wrappers.Ragdoll made = LabApi.Features.Wrappers.Ragdoll.List.FirstOrDefault(x => x.Nickname == "Dr. Test");
                t.True(made != null && made.Role == RoleTypeId.Scientist, "with the name and role given");
                if (made != null)
                    t.True(Vector3.Distance(made.Position, spot + Vector3.forward * 2f) < 1f, "at the place given");
                t.Stop(body);
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal(bodies, LabApi.Features.Wrappers.Ragdoll.List.Count, "a body is removed when its project stops");
                Do(t, near, t.B("combat.ragdoll", "Position", Vec(spot), "Role", "None"));

                int tantrums = TantrumHazard.List.Count;
                ZProject hazard = t.Run(near, null, t.B("combat.hazard", "Position", Vec(spot + Vector3.back * 6f), "Kind", "tantrum", "Size", "1"));
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal(tantrums + 1, TantrumHazard.List.Count, "hazard places a tantrum");
                TantrumHazard slime = TantrumHazard.List.LastOrDefault();
                t.True(slime != null && slime.Base.netIdentity != null && slime.Base.netIdentity.netId != 0, "that exists for the players");
                float reach = slime?.MaxDistance ?? 0f;
                ZProject big = t.Run(near, null, t.B("combat.hazard", "Position", Vec(spot + Vector3.back * 9f), "Kind", "tantrum", "Size", "3"));
                TantrumHazard giant = TantrumHazard.List.LastOrDefault();
                t.Near(reach * 3f, giant?.MaxDistance ?? 0f, 0.1f, "a bigger hazard reaches further");
                t.Stop(big);
                ZProject brief = t.Run(near, null, t.B("combat.hazard", "Position", Vec(spot + Vector3.back * 9f), "Kind", "sinkhole", "Seconds", "0.5"));
                int briefly = SinkholeHazard.List.Count;
                yield return Timing.WaitForSeconds(1f);
                t.Equal(briefly - 1, SinkholeHazard.List.Count, "a hazard for some seconds goes away by itself");
                t.Stop(brief);
                int sinkholes = SinkholeHazard.List.Count;
                ZProject hole = t.Run(near, null, t.B("combat.hazard", "Position", Vec(spot + Vector3.back * 12f), "Kind", "sinkhole", "Seconds", "0"));
                ZProject cloud = t.Run(near, null, t.B("combat.hazard", "Position", Vec(spot + Vector3.back * 18f), "Kind", "cloud", "Seconds", "30"));
                yield return Timing.WaitForSeconds(0.8f);
                t.Equal(sinkholes + 1, SinkholeHazard.List.Count, "hazard places a sinkhole that stays");
                t.True(AmnesticCloudHazard.List.Any(), "hazard places a cloud");
                t.Stop(hazard);
                t.Stop(hole);
                t.Stop(cloud);
                yield return Timing.WaitForSeconds(0.4f);
                t.Equal(tantrums, TantrumHazard.List.Count, "a hazard is removed when its project stops");
                t.Equal(sinkholes, SinkholeHazard.List.Count, "also a sinkhole");
                t.True(!AmnesticCloudHazard.List.Any(), "also a cloud");
            }
            finally
            {
                Server.FriendlyFire = friendly;
            }
        }

        private static IEnumerator<float> Revive(Player near, Player mid, Vector3 spot, float distance)
        {
            near.SetRole(RoleTypeId.ClassD, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            mid.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            near.Position = spot;
            mid.Position = spot + Vector3.right * distance;
            yield return Timing.WaitForSeconds(0.6f);
            near.Health = 100f;
            mid.Health = 100f;
        }

        [ZTest("players.awkward", ExpectsProblems = true)]
        public static IEnumerator<float> Awkward(Test t)
        {
            Floor(t);
            yield return Timing.WaitForSeconds(0.2f);
            Player dead = t.Dummy("a_dead", RoleTypeId.Spectator);
            Player alive = Place(t, "a_alive", Vector3.zero);
            Player doomed = Place(t, "a_doomed", Vector3.right * 3f);
            yield return Timing.WaitForSeconds(0.6f);

            ZActionDef[] mine = ZRegistry.Catalog.Actions.Where(x => x.Id.StartsWith("player.", StringComparison.Ordinal) || x.Id.StartsWith("inventory.", StringComparison.Ordinal)
                || x.Id.StartsWith("effect.", StringComparison.Ordinal) || x.Id.StartsWith("combat.", StringComparison.Ordinal)).ToArray();
            t.True(mine.Length > 50, "the library has its blocks, found " + mine.Length);
            foreach (ZActionDef action in mine)
            {
                foreach (string who in new[] { "[]", "null", P(dead), "findPlayer(\"nobody\")" })
                {
                    bool single = action.Params.Any(x => (x.Name == "First" || x.Name == "Second") && x.Type == "Player");
                    if (single && who == "[]")
                        continue;
                    if (dead.Role != RoleTypeId.Spectator)
                        dead.SetRole(RoleTypeId.Spectator, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
                    ZLog.ClearProblems();
                    ZBlockDef block = t.B(action.Id);
                    foreach (ZParamDef param in action.Params)
                    {
                        if (param.Name == "Players" || param.Name == "First" || param.Name == "Second")
                            block.Args[param.Name] = new ZArg(who);
                        else if (param.Picker == "anyitem")
                            block.Args[param.Name] = new ZArg("Coin");
                        else if (param.Picker == "list:effects")
                            block.Args[param.Name] = new ZArg("Burned");
                        else if (param.Default == null && !param.Optional)
                            block.Args[param.Name] = new ZArg(param.Picker == "customrole" ? "Medic" : param.Picker == "point" ? "spot" : param.Type == "vector" ? "vec(0, 402, 0)" : "1");
                    }

                    ZBundle bundle = t.Bundle("Signal.Received", block, t.B("var.set", "Target", "reached", "Value", "true"));
                    bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("awkward");
                    bundle.Variables.Add(Test.Var("reached", "bool"));
                    bundle.Roles.Add(new ZRoleDef { Id = "Medic" });
                    bundle.Points.Add(new ZPointDef { Id = "spot", Position = new ZVec(0f, 402f, 0f) });
                    ZProject project = t.Start(bundle, true);
                    ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "awkward", "player", dead);
                    foreach (ZLog.Entry problem in ZLog.Recent.Where(x => x.Details != null))
                        t.True(false, action.Id + " with " + who + " threw: " + problem.Message + "\n" + problem.Details);
                    t.True(ZValues.ToBool(Test.Value(project, "reached")), action.Id + " with " + who + " did not let the script go on " + string.Join(" | ", project.Program.Diagnostics.Items));
                    t.Stop(project);
                }
            }

            ZBundle waiting = t.Bundle("Signal.Received",
                t.B("flow.wait", "Seconds", "0.4"),
                t.B("player.heal", "Players", "player"),
                t.B("player.teleport", "Players", "player", "Position", "vec(0, 402, 0)"),
                t.B("inventory.give", "Players", "player", "Item", "Medkit"),
                t.B("effect.give", "Players", "player", "Effect", "Burned"),
                t.B("player.disguise", "Players", "player", "Role", "Scientist"),
                t.B("var.set", "Target", "finished", "Value", "true"));
            waiting.Scripts[0].Triggers[0].Args["Name"] = new ZArg("wait");
            waiting.Variables.Add(Test.Var("finished", "bool"));
            ZProject waiter = t.Start(waiting);
            ZSignalEvent.Instance.Fire(x => x.Project == waiter, "signal", "wait", "player", doomed);
            doomed.Kill();
            yield return Timing.WaitForSeconds(0.3f);
            NetworkServer.Destroy(doomed.GameObject);
            yield return Timing.WaitForSeconds(0.5f);
            foreach (ZLog.Entry problem in ZLog.Recent.Where(x => x.Details != null))
                t.True(false, "waiting script threw: " + problem.Message + "\n" + problem.Details);
            t.True(ZValues.ToBool(Test.Value(waiter, "finished")), "a script goes on after its player is gone");

            Player moving = alive;
            moving.Position = Spot;
            yield return Timing.WaitForSeconds(0.3f);
            ZProject pusher = t.Run(moving, null, t.B("player.push", "Players", "player", "Direction", "vec(1, 0, 0)", "Strength", "10"));
            t.Stop(pusher);
            NetworkServer.Destroy(moving.GameObject);
            yield return Timing.WaitForSeconds(0.5f);
            foreach (ZLog.Entry problem in ZLog.Recent.Where(x => x.Details != null))
                t.True(false, "a push of a player who left threw: " + problem.Message + "\n" + problem.Details);
        }
    }
}
