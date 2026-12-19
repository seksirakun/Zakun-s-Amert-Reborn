using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CustomPlayerEffects;
using Footprinting;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    public static partial class RolesTests
    {
        private static ZRoleDef Role(string id, RoleTypeId baseRole, Action<ZRoleDef> change = null)
        {
            ZRoleDef role = new ZRoleDef { Id = id, Name = id, BaseRole = baseRole.ToString() };
            change?.Invoke(role);
            return role;
        }

        private static void Hit(Player victim, Player attacker, float amount)
            => victim.Damage(new ExplosionDamageHandler(new Footprint(attacker.ReferenceHub), new Footprint(victim.ReferenceHub), Vector3.zero, amount, 100, ExplosionType.Grenade));

        private static void Unprotect(params Player[] players)
        {
            foreach (Player player in players)
                player.DisableEffect<SpawnProtected>();
        }

        private static string Vec(Vector3 vector)
            => string.Format(CultureInfo.InvariantCulture, "vec({0}, {1}, {2})", vector.x, vector.y, vector.z);

        [ZTest("roles.assign")]
        public static IEnumerator<float> Assign(Test t)
        {
            Player player = t.Dummy("Ayşe");
            Player other = t.Dummy("Mehmet");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Spawned",
                t.B("var.add", "Target", "spawned"),
                t.B("var.set", "Target", "id", "Value", "customRole"),
                t.B("var.set", "Target", "who", "Value", "player.Nickname"));
            bundle.Variables.Add(Test.Var("spawned"));
            bundle.Variables.Add(Test.Var("id", "text"));
            bundle.Variables.Add(Test.Var("who", "text"));
            bundle.Roles.Add(Role("medic", RoleTypeId.Scientist, r =>
            {
                r.Health = 150f;
                r.ArtificialHealth = 40f;
                r.HumeShield = 60f;
                r.Scale = new ZVec(1.3f, 1.3f, 1.3f);
                r.Info = "Medic {player.Nickname}";
                r.Items.AddRange(new[] { "Medkit", "Painkillers" });
                r.Ammo.Add(new ZAmmoDef { Ammo = "Ammo9x19", Amount = 40 });
                r.Effects.Add(new ZEffectDef { Effect = "MovementBoost", Intensity = 20 });
                r.SpawnHint = "Hello {player.Nickname}";
                r.SpawnBroadcast = "Welcome {player.Nickname}";
                r.MessageSeconds = 1f;
            }));
            ZProject project = t.Start(bundle);

            t.True(ZRoles.Custom.Knows("medic") && ZRoles.Custom.Ids.Contains("medic"), "the role is registered while the project runs");
            t.True(ZRoles.Assign(player, "medic"), "assigning works");
            t.Equal(RoleTypeId.Scientist, player.Role, "base role");
            t.Equal("medic", ZRoles.NameOf(player), "custom id");
            t.Near(150f, player.MaxHealth, 0.1f, "max health");
            t.Near(150f, player.Health, 0.1f, "health");
            t.Near(40f, player.ArtificialHealth, 1f, "shield");
            t.Near(60f, player.MaxHumeShield, 0.1f, "hume shield limit");
            t.Near(60f, player.HumeShield, 0.1f, "hume shield");
            t.Near(1.3f, player.Scale.x, 0.01f, "size");
            t.Equal("Medic Ayşe", player.CustomInfo, "info under the name");
            t.True((player.InfoArea & PlayerInfoArea.CustomInfo) != 0 && (player.InfoArea & PlayerInfoArea.Role) == 0, "the role name is hidden");
            t.True(player.Items.Any(x => x.Type == ItemType.Medkit) && player.Items.Any(x => x.Type == ItemType.Painkillers), "items of the role");
            t.True(!player.Items.Any(x => x.Type == ItemType.KeycardScientist), "the items of the base role are replaced");
            t.True(player.Ammo.TryGetValue(ItemType.Ammo9x19, out ushort ammo) && ammo == 40, "ammo");
            t.True(player.HasEffect<MovementBoost>() && player.GetEffect<MovementBoost>().Intensity == 20, "effect");
            t.Equal(1d, Test.Value(project, "spawned"), "Role.Spawned runs once");
            t.Equal("medic", Test.Value(project, "id"), "Role.Spawned knows the role");
            t.Equal("Ayşe", Test.Value(project, "who"), "Role.Spawned knows the player");

            ZProject reader = t.Run(player, new[] { Test.Var("mine", "text"), Test.Var("count") },
                t.B("var.set", "Target", "mine", "Value", "customRole(player)"),
                t.B("var.set", "Target", "count", "Value", "playersWithCustomRole(\"medic\").Count"));
            t.Equal("medic", Test.Value(reader, "mine"), "customRole()");
            t.Equal(1d, Test.Value(reader, "count"), "playersWithCustomRole()");

            t.Run(other, null, t.B("customrole.give", "Players", "player", "Role", "medic"));
            t.Equal("medic", ZRoles.NameOf(other), "the block gives the role");
            t.Equal(2, CustomRolesFeatureCount(), "two players have it");

            t.Run(player, null, t.B("customrole.remove", "Players", "player"));
            t.Equal("Scientist", ZRoles.NameOf(player), "back to the base role");
            t.Near(1f, player.Scale.x, 0.01f, "size is undone");
            t.Equal(string.Empty, player.CustomInfo, "info is undone");
            t.True((player.InfoArea & PlayerInfoArea.Role) != 0, "the role name is back");
            t.True(!player.HasEffect<MovementBoost>(), "effects are undone");
            t.Near(100f, player.MaxHealth, 0.1f, "health limit is undone");
            t.Equal(RoleTypeId.Scientist, player.Role, "the base role stays");

            t.Stop(project);
            t.Equal(string.Empty, other.CustomInfo, "stopping the project takes the role away");
            t.True(!ZRoles.Custom.Knows("medic") && ZRoles.NameOf(other) == "Scientist", "nothing of the project is left");
            t.True(!ZRoles.Assign(other, "medic"), "a role of a stopped project cannot be given");
        }

        private static int CustomRolesFeatureCount() => Features.CustomRolesFeature.Instance.PlayersWith("medic").Count;

        [ZTest("roles.end")]
        public static IEnumerator<float> End(Test t)
        {
            Player died = t.Dummy("died");
            Player changed = t.Dummy("changed");
            Player left = t.Dummy("left");
            Player removed = t.Dummy("removed");
            Player killer = t.Dummy("killer", RoleTypeId.NtfPrivate);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Ended", t.B("list.add", "List", "reasons", "Value", "reason + \":\" + player.Nickname"));
            bundle.Scripts[0].Triggers.Add(t.Trigger("Role.Died",
                t.B("var.set", "Target", "killer", "Value", "attacker.Nickname"),
                t.B("var.add", "Target", "deaths")));
            bundle.Variables.Add(Test.Var("reasons", "list:text"));
            bundle.Variables.Add(Test.Var("killer", "text"));
            bundle.Variables.Add(Test.Var("deaths"));
            bundle.Roles.Add(Role("guard", RoleTypeId.ClassD, r => r.Health = 120f));
            ZProject project = t.Start(bundle);

            foreach (Player player in new[] { died, changed, left, removed })
                ZRoles.Assign(player, "guard");
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(0, ((List<object>)Test.Value(project, "reasons")).Count, "giving the role does not end it");

            Hit(died, killer, 500f);
            changed.SetRole(RoleTypeId.Scientist);
            NetworkServer.Destroy(left.GameObject);
            Features.CustomRolesFeature.Instance.Remove(removed);
            yield return Timing.WaitForSeconds(0.5f);

            List<string> reasons = ((List<object>)Test.Value(project, "reasons")).Select(x => ZValues.ToText(x)).ToList();
            t.Equal(4, reasons.Count, "every role ended exactly once: " + string.Join(", ", reasons));
            t.True(reasons.Contains("died:died"), "death ends it");
            t.True(reasons.Contains("changed:changed"), "another role ends it");
            t.True(reasons.Contains("left:left"), "leaving ends it");
            t.True(reasons.Contains("removed:removed"), "taking it away ends it");
            t.Equal("killer", Test.Value(project, "killer"), "Role.Died knows the attacker");
            t.Equal(1d, Test.Value(project, "deaths"), "Role.Died runs only for a death");
            t.True(new[] { died, changed, removed }.All(x => ZRoles.NameOf(x) != "guard"), "nobody keeps the role");

            Player holder = t.Dummy("holder");
            yield return Timing.WaitForSeconds(0.3f);
            ZRoles.Assign(holder, "guard");
            Features.CustomRolesFeature.Instance.RoundOver();
            t.True(ZRoles.NameOf(holder) != "guard", "a round restart forgets who had a role");
        }

        [ZTest("roles.damage")]
        public static IEnumerator<float> Damage(Test t)
        {
            Player tank = t.Dummy("tank");
            Player pacifist = t.Dummy("pacifist");
            Player brute = t.Dummy("brute", RoleTypeId.NtfSergeant);
            Player plain = t.Dummy("plain");
            Player special = t.Dummy("special");
            Player ntf = t.Dummy("ntf", RoleTypeId.NtfPrivate);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Hurt",
                t.B("var.set", "Target", "hurtSeen", "Value", "damage"),
                t.B("var.set", "Target", "hurtBy", "Value", "attacker.Nickname"),
                Test.With(t.B("flow.if", "Condition", "damage >= 30"), t.B("event.cancel")));
            bundle.Scripts[0].Triggers[0].Args["Role"] = new ZArg("tank");
            bundle.Scripts[0].Triggers.Add(t.Trigger("Role.Attacking",
                t.B("var.set", "Target", "attackSeen", "Value", "damage"),
                Test.With(t.B("flow.if", "Condition", "target.Nickname == \"special\""), t.B("var.set", "Target", "damage", "Value", "5"))));
            bundle.Variables.Add(Test.Var("hurtSeen"));
            bundle.Variables.Add(Test.Var("hurtBy", "text"));
            bundle.Variables.Add(Test.Var("attackSeen"));
            bundle.Roles.Add(Role("tank", RoleTypeId.ClassD, r => r.DamageTakenMultiplier = 0.5f));
            bundle.Roles.Add(Role("pacifist", RoleTypeId.ClassD, r => r.FriendlyTeams.Add("FoundationForces")));
            bundle.Roles.Add(Role("brute", RoleTypeId.NtfSergeant, r => r.DamageMultiplier = 3f));
            ZProject project = t.Start(bundle);
            ZRoles.Assign(tank, "tank");
            ZRoles.Assign(pacifist, "pacifist");
            ZRoles.Assign(brute, "brute");
            Unprotect(tank, pacifist, brute, plain, special, ntf);

            Hit(tank, ntf, 40f);
            t.Near(80f, tank.Health, 1.5f, "damage taken is halved");
            t.Near(20f, ZValues.ToSingle(Test.Value(project, "hurtSeen")), 1.5f, "Role.Hurt sees the damage after the multiplier");
            t.Equal("ntf", Test.Value(project, "hurtBy"), "Role.Hurt knows the attacker");
            Hit(tank, ntf, 100f);
            t.Near(80f, tank.Health, 1.5f, "a cancelled Role.Hurt does no damage");

            Hit(plain, brute, 10f);
            t.Near(70f, plain.Health, 2f, "damage dealt is tripled");
            t.Near(30f, ZValues.ToSingle(Test.Value(project, "attackSeen")), 2f, "Role.Attacking sees the damage");
            Hit(special, brute, 10f);
            t.Near(95f, special.Health, 1.5f, "Role.Attacking can change the damage");

            Hit(pacifist, ntf, 30f);
            t.Near(100f, pacifist.Health, 0.1f, "friendly teams cannot hurt the role");
            Hit(ntf, pacifist, 30f);
            t.Near(100f, ntf.Health, 0.1f, "the role cannot hurt friendly teams");
            ntf.Damage(20f, "test");
            t.Near(80f, ntf.Health, 1f, "other damage still works");
            pacifist.Damage(15f, "test");
            t.Near(85f, pacifist.Health, 1f, "damage without an attacker still works");
            yield break;
        }

        [ZTest("roles.again")]
        public static IEnumerator<float> Again(Test t)
        {
            Player reborn = t.Dummy("reborn");
            Player loyal = t.Dummy("loyal");
            Player killer = t.Dummy("killer", RoleTypeId.NtfPrivate);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Died", t.B("customrole.give", "Players", "player", "Role", "second"));
            bundle.Scripts[0].Triggers[0].Args["Role"] = new ZArg("first");
            ZTriggerDef back = t.Trigger("Role.Ended", t.B("customrole.give", "Players", "player", "Role", "again"));
            back.Args["Role"] = new ZArg("again");
            bundle.Scripts[0].Triggers.Add(back);
            bundle.Scripts[0].Triggers.Add(t.Trigger("Role.Ended", t.B("list.add", "List", "reasons", "Value", "reason + \":\" + customRole")));
            bundle.Variables.Add(Test.Var("reasons", "list:text"));
            bundle.Roles.Add(Role("first", RoleTypeId.ClassD));
            bundle.Roles.Add(Role("second", RoleTypeId.Scientist));
            bundle.Roles.Add(Role("again", RoleTypeId.ClassD));
            ZProject project = t.Start(bundle);

            ZRoles.Assign(reborn, "first");
            Unprotect(reborn);
            Hit(reborn, killer, 500f);
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal("second", ZRoles.NameOf(reborn), "a role given when the old one dies stays");
            t.True(reborn.IsAlive && reborn.Role == RoleTypeId.Scientist, "and the player is alive with it");
            List<string> reasons = ((List<object>)Test.Value(project, "reasons")).Select(x => ZValues.ToText(x)).ToList();
            t.True(reasons.SequenceEqual(new[] { "died:first" }), "the old role ended by dying: " + string.Join(", ", reasons));

            ZRoles.Assign(loyal, "again");
            loyal.SetRole(RoleTypeId.NtfPrivate);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(ZRoles.NameOf(loyal) == "again" && loyal.Role == RoleTypeId.ClassD, "it comes back after another role: " + ZRoles.NameOf(loyal));

            ZRoles.Assign(loyal, "second");
            t.Equal("second", ZRoles.NameOf(loyal), "giving another role wins over a script that gives the old one back");
            reasons = ((List<object>)Test.Value(project, "reasons")).Select(x => ZValues.ToText(x)).ToList();
            t.Equal(2, reasons.Count(x => x == "changed:again"), "each end is told once: " + string.Join(", ", reasons));
        }

        [ZTest("roles.undo")]
        public static IEnumerator<float> Undoing(Test t)
        {
            Player giant = t.Dummy("giant");
            Player killer = t.Dummy("killer", RoleTypeId.NtfPrivate);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Spawned");
            bundle.Roles.Add(Role("giant", RoleTypeId.ClassD, r =>
            {
                r.Scale = new ZVec(1.3f, 1.3f, 1.3f);
                r.HumeShield = 50f;
                r.ArtificialHealth = 100f;
            }));
            bundle.Roles.Add(Role("tough", RoleTypeId.ClassD, r => r.DamageTakenMultiplier = 0.5f));
            t.Start(bundle);

            ZRoles.Assign(giant, "giant");
            Unprotect(giant);
            Hit(giant, killer, 5000f);
            yield return Timing.WaitForSeconds(0.3f);
            giant.SetRole(RoleTypeId.ClassD);
            yield return Timing.WaitForSeconds(0.3f);
            t.Near(1f, giant.Scale.x, 0.01f, "after dying as a giant the next life is normal sized");

            ZRoles.Assign(giant, "giant");
            giant.SetRole(RoleTypeId.ChaosRifleman);
            yield return Timing.WaitForSeconds(0.3f);
            t.Near(1f, giant.Scale.x, 0.01f, "another role takes the size away");
            Unprotect(giant);
            Hit(giant, killer, 10f);
            t.True(giant.IsAlive && giant.Health < 100f, "the next role takes damage as usual: " + giant.Health);
            t.True(giant.HumeShield <= 0f, "no hume shield is left: " + giant.HumeShield);

            ZRoles.Assign(giant, "giant");
            CustomRolesFeatureRemove(giant);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(giant.HumeShield <= 0f && giant.ArtificialHealth <= 0f, "taking the role takes its shields");
            t.Near(75f, giant.MaxArtificialHealth, 0.1f, "and the shield limit is the usual one again");
            Unprotect(giant);
            float health = giant.Health;
            Hit(giant, killer, 10f);
            t.True(giant.IsAlive && giant.Health > health - 15f, "damage after removing is normal: " + giant.Health);

            ZRoles.Assign(giant, "tough");
            Unprotect(giant);
            giant.Damage(new UniversalDamageHandler(StandardDamageHandler.KillValue, DeathTranslations.Warhead));
            t.True(!giant.IsAlive, "an instant kill still kills a role that takes less damage");
        }

        [ZTest("roles.places")]
        public static IEnumerator<float> Places(Test t)
        {
            Player standing = t.Dummy("standing");
            Player ghost = t.Dummy("ghost", RoleTypeId.Spectator);
            Cube(t, new Vector3(3200f, 700f, 3200f), Quaternion.identity, new Vector3(10f, 1f, 10f));
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Spawned");
            bundle.Points.Add(new ZPointDef { Id = "floor", Position = new ZVec(3200f, 700.5f, 3200f) });
            bundle.Roles.Add(Role("stander", RoleTypeId.ClassD, r => r.Spawns.Add(new ZSpawnDef { Where = "point", Target = "floor" })));
            bundle.Roles.Add(Role("keeper", RoleTypeId.Scientist, r =>
            {
                r.KeepPosition = true;
                r.KeepInventory = true;
                r.Items.Add("Adrenaline");
            }));
            t.Start(bundle);

            ZRoles.Assign(standing, "stander");
            t.True(standing.Position.y > 701.2f && standing.Position.y < 701.8f, "a point on the floor puts the player on it: " + standing.Position.y);

            ZRoles.Assign(ghost, "keeper");
            t.True(ghost.IsAlive && ghost.Position.sqrMagnitude > 1f, "someone without a body spawns normally: " + ghost.Position);
            t.True(ghost.Items.Any(x => x.Type == ItemType.Adrenaline), "and gets the items, having none to keep");
        }

        private static void CustomRolesFeatureRemove(Player player) => Features.CustomRolesFeature.Instance.Remove(player);

        [ZTest("roles.rules")]
        public static IEnumerator<float> Rules(Test t)
        {
            Player limited = t.Dummy("limited");
            Player free = t.Dummy("free");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Spawned");
            bundle.Roles.Add(Role("limited", RoleTypeId.ClassD, r =>
            {
                r.CanPickUpItems = false;
                r.CanDropItems = false;
                r.CanUseDoors = false;
                r.CanTriggerTesla = false;
                r.CanEscape = false;
            }));
            t.Start(bundle);
            ZRoles.Assign(limited, "limited");
            limited.AddItem(ItemType.Coin);
            free.AddItem(ItemType.Coin);

            Pickup pickup = Pickup.Create(ItemType.Coin, limited.Position);
            pickup.Spawn();
            t.Own(pickup.GameObject);
            foreach (Player player in new[] { limited, free })
            {
                bool allowed = player == free;
                PlayerSearchingPickupEventArgs search = new PlayerSearchingPickupEventArgs(player.ReferenceHub, pickup.Base);
                PlayerEvents.OnSearchingPickup(search);
                t.Equal(allowed, search.IsAllowed, player.Nickname + " picking up");

                PlayerDroppingItemEventArgs drop = new PlayerDroppingItemEventArgs(player.ReferenceHub, player.Items.First().Base, false);
                PlayerEvents.OnDroppingItem(drop);
                t.Equal(allowed, drop.IsAllowed, player.Nickname + " dropping");

                PlayerInteractingDoorEventArgs door = new PlayerInteractingDoorEventArgs(player.ReferenceHub, Door.List.First().Base, true);
                PlayerEvents.OnInteractingDoor(door);
                t.Equal(allowed, door.IsAllowed, player.Nickname + " using doors");

                PlayerEscapingEventArgs escape = new PlayerEscapingEventArgs(player.ReferenceHub, RoleTypeId.ClassD, RoleTypeId.ChaosConscript, default, new Bounds());
                PlayerEvents.OnEscaping(escape);
                t.Equal(allowed, escape.IsAllowed, player.Nickname + " escaping");

                if (Tesla.List.Count > 0)
                {
                    PlayerTriggeringTeslaEventArgs tesla = new PlayerTriggeringTeslaEventArgs(player.ReferenceHub, Tesla.List.First().Base);
                    PlayerEvents.OnTriggeringTesla(tesla);
                    t.Equal(allowed, tesla.IsAllowed, player.Nickname + " triggering the tesla");
                }
            }

            yield break;
        }

        [ZTest("roles.spawn")]
        public static IEnumerator<float> Spawn(Test t)
        {
            Player player = t.Dummy("spawner");
            yield return Timing.WaitForSeconds(0.5f);
            Vector3 home = new Vector3(3000f, 700f, 3000f);
            Vector3 elsewhere = new Vector3(3100f, 700f, 3100f);

            ZBundle bundle = t.Bundle("Role.Spawned");
            bundle.Points.Add(new ZPointDef { Id = "p1", Position = new ZVec(home.x, home.y, home.z) });
            bundle.Roles.Add(Role("placed", RoleTypeId.Scientist, r => r.Spawns.Add(new ZSpawnDef { Where = "point", Target = "p1" })));
            bundle.Roles.Add(Role("stays", RoleTypeId.Scientist, r =>
            {
                r.KeepPosition = true;
                r.Spawns.Add(new ZSpawnDef { Where = "point", Target = "p1" });
            }));
            bundle.Roles.Add(Role("keeper", RoleTypeId.Scientist, r =>
            {
                r.KeepInventory = true;
                r.Items.Add("Adrenaline");
                r.Ammo.Add(new ZAmmoDef { Ammo = "Ammo556x45", Amount = 30 });
            }));
            bundle.Roles.Add(Role("base", RoleTypeId.Scientist));
            bundle.Roles.Add(Role("nowhere", RoleTypeId.Scientist, r => r.Spawns.Add(new ZSpawnDef { Where = "room", Target = "NoSuchRoom" })));
            t.Start(bundle, true);

            player.AddItem(ItemType.Coin);
            ZRoles.Assign(player, "placed");
            t.True(Vector3.Distance(player.Position, home) < 1f, "spawns at the point: " + player.Position);

            player.Position = elsewhere;
            ZRoles.Assign(player, "stays");
            t.True(Vector3.Distance(player.Position, elsewhere) < 1f, "keeps its position: " + player.Position);

            player.AddItem(ItemType.Coin);
            List<ushort> carried = player.Items.Select(x => x.Serial).OrderBy(x => x).ToList();
            ZRoles.Assign(player, "keeper");
            t.True(carried.SequenceEqual(player.Items.Select(x => x.Serial).OrderBy(x => x)), "keeps its inventory and does not get the items: " + string.Join(", ", player.Items.Select(x => x.Type)));
            t.True(player.GetAmmo(ItemType.Ammo556x45) >= 30, "the ammo of the role still comes");

            ZRoles.Assign(player, "base");
            t.True(player.Items.Any(x => x.Type == ItemType.KeycardScientist) && !player.Items.Any(x => x.Type == ItemType.Coin), "no items listed gives the loadout of the base role");

            t.True(ZRoles.Assign(player, "nowhere"), "a spawn that does not exist falls back to the normal spawn");
            t.Equal(RoleTypeId.Scientist, player.Role, "role after a missing spawn");
            yield break;
        }

        [ZTest("roles.auto")]
        public static IEnumerator<float> Auto(Test t)
        {
            Player[] starters = { t.Dummy("a"), t.Dummy("b"), t.Dummy("c") };
            Player[] wave = { t.Dummy("w1", RoleTypeId.Spectator), t.Dummy("w2", RoleTypeId.Spectator) };
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Spawned");
            bundle.Roles.Add(Role("boss", RoleTypeId.ClassD, r =>
            {
                r.AutoAssign = "roundStart";
                r.Replaces.Add("ClassD");
                r.MaxAlive = 1;
            }));
            bundle.Roles.Add(Role("never", RoleTypeId.Scientist, r =>
            {
                r.AutoAssign = "roundStart";
                r.Replaces.Add("ClassD");
                r.Chance = 0f;
            }));
            bundle.Roles.Add(Role("crowd", RoleTypeId.Scientist, r =>
            {
                r.AutoAssign = "roundStart";
                r.Replaces.Add("ClassD");
                r.MinPlayers = 1000;
            }));
            bundle.Roles.Add(Role("captain", RoleTypeId.NtfCaptain, r =>
            {
                r.AutoAssign = "wave";
                r.Replaces.Add("NtfPrivate");
            }));
            t.Start(bundle);

            foreach (Player player in starters)
                player.SetRole(RoleTypeId.ClassD, RoleChangeReason.RoundStart);
            yield return Timing.WaitForSeconds(0.6f);
            t.Equal(1, starters.Count(x => ZRoles.NameOf(x) == "boss"), "at most one boss, and at least one");
            t.Equal(0, starters.Count(x => ZRoles.NameOf(x) == "never" || ZRoles.NameOf(x) == "crowd"), "chance 0 and too few players never assign");
            t.True(starters.All(x => x.Role == RoleTypeId.ClassD), "the others stay as they are");

            wave[0].SetRole(RoleTypeId.NtfPrivate, RoleChangeReason.Respawn);
            wave[1].SetRole(RoleTypeId.NtfSergeant, RoleChangeReason.Respawn);
            yield return Timing.WaitForSeconds(0.6f);
            t.Equal("captain", ZRoles.NameOf(wave[0]), "a wave player becomes it");
            t.Equal(RoleTypeId.NtfCaptain, wave[0].Role, "with the base role");
            t.Equal("NtfSergeant", ZRoles.NameOf(wave[1]), "a role that is not replaced stays");

            Player late = t.Dummy("late");
            yield return Timing.WaitForSeconds(0.3f);
            late.SetRole(RoleTypeId.ClassD, RoleChangeReason.RemoteAdmin);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(ZRoles.NameOf(late) == "ClassD", "only the round start and waves assign by themselves");
        }

        [ZTest("roles.info")]
        public static IEnumerator<float> Info(Test t)
        {
            Player player = t.Dummy("Info");
            Player odd = t.Dummy("Odd");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Role.Spawned");
            bundle.Roles.Add(Role("live", RoleTypeId.ClassD, r =>
            {
                r.Info = "HP {player.Health:0}";
                r.HideRoleName = false;
            }));
            bundle.Roles.Add(Role("odd", RoleTypeId.ClassD, r => r.Info = "<size=900>[bad]</size><color=#abc>x</color> ü ok"));
            t.Start(bundle);

            ZRoles.Assign(player, "live");
            t.Equal("HP 100", player.CustomInfo, "info right away");
            t.True((player.InfoArea & PlayerInfoArea.Role) != 0, "the role name stays when asked");
            player.Health = 60f;
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal("HP 100", player.CustomInfo, "info is not refreshed more often than every few seconds");
            yield return Timing.WaitForSeconds(2.2f);
            t.Equal("HP 60", player.CustomInfo, "info follows the player");

            ZRoles.Assign(odd, "odd");
            t.True(Player.ValidateCustomInfo(odd.CustomInfo, out _) && odd.CustomInfo.Length > 0, "text the game refuses is cleaned up: " + odd.CustomInfo);
        }
    }
}
