using System.Collections.Generic;
using System.Linq;
using AdminToys;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp096Events;
using LabApi.Events.Arguments.Scp173Events;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.RoleAssign;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.ServerTests
{
    public static partial class RolesTests
    {
        private static readonly Vector3 Ground = new Vector3(2000f, 500.5f, 2000f);

        private static void Cage(Test t, Vector3 middle)
        {
            foreach (Vector3 side in new[] { new Vector3(2.5f, 0f, 0f), new Vector3(-2.5f, 0f, 0f), new Vector3(0f, 0f, 2.5f), new Vector3(0f, 0f, -2.5f) })
                Cube(t, middle + side + Vector3.up * 0.5f, Quaternion.identity, side.x != 0f ? new Vector3(0.5f, 4f, 5.5f) : new Vector3(5.5f, 4f, 0.5f));
        }

        private static LabApi.Features.Wrappers.PrimitiveObjectToy Cube(Test t, Vector3 center, Quaternion rotation, Vector3 scale)
        {
            LabApi.Features.Wrappers.PrimitiveObjectToy cube = LabApi.Features.Wrappers.PrimitiveObjectToy.Create(center, rotation, scale, null, true);
            cube.Type = AdminToys.PrimitiveToyType.Cube;
            cube.Flags = PrimitiveFlags.Collidable | PrimitiveFlags.Visible;
            t.Own(cube.GameObject);
            return cube;
        }

        private static void Floor(Test t)
        {
            Cube(t, new Vector3(2000f, 500f, 2000f), Quaternion.identity, new Vector3(80f, 1f, 80f));
            t.Own(LabApi.Features.Wrappers.WaypointToy.Create(Ground, null, true).GameObject);
        }

        private static Vector3 SurfaceAbove(Vector3 position)
        {
            return Physics.Raycast(position + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 40f) ? hit.point + Vector3.up * 1f : position;
        }

        private static IEnumerator<float> Until(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
                yield return Timing.WaitForSeconds(0.2f);
        }

        [ZTest("npc.lifecycle", Timeout = 90f)]
        public static IEnumerator<float> Lifecycle(Test t)
        {
            Floor(t);
            Player visitor = t.Dummy("visitor");
            Player far = t.Dummy("far");
            yield return Timing.WaitForSeconds(0.5f);
            visitor.Position = Ground + new Vector3(0f, 1.2f, 2f);
            far.Position = Ground + new Vector3(30f, 1.2f, 0f);

            ZBundle bundle = t.Bundle("Npc.Talked", t.B("var.add", "Target", "talks"), t.B("var.set", "Target", "talker", "Value", "player.Nickname"), t.B("var.set", "Target", "talked", "Value", "npc.Nickname"));
            bundle.Scripts[0].Owners.Add("npc:guide");
            bundle.Scripts[0].Triggers.Add(t.Trigger("Npc.Hurt", t.B("var.set", "Target", "hurtBy", "Value", "player.Nickname"), t.B("var.set", "Target", "damage", "Value", "damage * 2")));
            bundle.Scripts[0].Triggers.Add(t.Trigger("Npc.Died", t.B("var.add", "Target", "deaths"), t.B("var.set", "Target", "killer", "Value", "player.Nickname")));
            foreach (string name in new[] { "talks", "deaths" })
                bundle.Variables.Add(Test.Var(name));
            foreach (string name in new[] { "talker", "talked", "hurtBy", "killer" })
                bundle.Variables.Add(Test.Var(name, "text"));
            bundle.Npcs.Add(new ZNpcDef
            {
                Id = "guide", Name = "Guide", Role = "Scientist", Point = new ZPointDef { Position = new ZVec(Ground.x, Ground.y + 1.5f, Ground.z) },
                Items = { "Medkit", "Coin" }, Health = 200f, GodMode = false, Info = "Helper <b>bold</b> [<u>x</u>]", Scale = new ZVec(1.1f, 1.1f, 1.1f),
                TalkRange = 3f, RespawnSeconds = 1f,
            });
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.6f);

            Npc npc = NpcFeature.Instance.Find("guide");
            t.True(npc != null && npc.Exists, "the NPC appears with its project");
            if (npc == null)
                yield break;
            Player body = npc.Player;
            t.True(ZPlayers.IsNpc(body), "ZPlayers knows it is an NPC");
            t.True(!ZPlayers.All().Contains(body) && ZPlayers.All().Contains(visitor), "NPCs are not players, others are");
            t.True(Player.ReadyList.Contains(body), "the game still lists the dummy");
            t.True(!ZPlayers.IsNpc(visitor), "other dummies are not NPCs");
            t.Equal(RoleTypeId.Scientist, body.Role, "role");
            t.Equal("Guide", body.Nickname, "name");
            t.Near(200f, body.Health, 0.1f, "health");
            t.Near(1.1f, body.Scale.x, 0.01f, "size");
            t.True(Player.ValidateCustomInfo(body.CustomInfo, out _) && body.CustomInfo.EndsWith("Helper <b>bold</b> x", System.StringComparison.Ordinal),
                "info keeps what the game shows and drops what it refuses: " + body.CustomInfo);
            t.True(body.Items.Any(x => x.Type == ItemType.Medkit) && body.CurrentItem != null && body.CurrentItem.Type == ItemType.Medkit, "items, and the first one in hand");
            t.True(!body.IsSpectatable, "hidden from the spectator list");
            t.True(!RoleAssigner.CheckPlayer(body.ReferenceHub), "the game does not pick it for a role at round start");
            t.True(Vector3.Distance(body.Position, Ground) < 3f, "stands at its point: " + body.Position);
            t.True(npc.Toy != null, "has something to talk to");

            ZProject reader = t.Run(visitor, new[] { Test.Var("found", "Player"), Test.Var("count"), Test.Var("none", "Player") },
                t.B("var.set", "Target", "found", "Value", "npc(\"guide\")"),
                t.B("var.set", "Target", "count", "Value", "npcs().Count"),
                t.B("var.set", "Target", "none", "Value", "npc(\"nobody\")"));
            t.True(Test.Value(reader, "found") == body, "npc(id) gives it as a player");
            t.Equal(1d, Test.Value(reader, "count"), "npcs() lists it");
            t.True(Test.Value(reader, "none") == null, "npc() of an unknown id is empty");

            visitor.Position = body.Position + Vector3.forward * 1.5f;
            npc.Toy.Base.ServerInteract(visitor.ReferenceHub, 0);
            npc.Toy.Base.ServerInteract(far.ReferenceHub, 0);
            t.Equal(1d, Test.Value(project, "talks"), "talking works close by and not from far away");
            t.Equal("visitor", Test.Value(project, "talker"), "Npc.Talked knows who talks");
            t.Equal("Guide", Test.Value(project, "talked"), "Npc.Talked knows the NPC");

            Player rebel = t.Dummy("rebel", RoleTypeId.ClassD);
            visitor.SetRole(RoleTypeId.Spectator);
            far.SetRole(RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.3f);
            RoundEndingConditionsCheckEventArgs ending = new RoundEndingConditionsCheckEventArgs(false);
            ServerEvents.OnRoundEndingConditionsCheck(ending);
            t.True(ending.CanEnd, "a scientist NPC does not keep the round going");
            RoundEndingEventArgs leader = new RoundEndingEventArgs(RoundSummary.LeadingTeam.FacilityForces);
            ServerEvents.OnRoundEnding(leader);
            t.Equal(RoundSummary.LeadingTeam.ChaosInsurgency, leader.LeadingTeam, "and does not win for its team");
            Player outsider = t.Dummy("outsider", RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.3f);
            ending = new RoundEndingConditionsCheckEventArgs(false);
            ServerEvents.OnRoundEndingConditionsCheck(ending);
            t.True(!ending.CanEnd, "a real player of another team keeps it going");
            ending = new RoundEndingConditionsCheckEventArgs(true);
            ServerEvents.OnRoundEndingConditionsCheck(ending);
            t.True(ending.CanEnd, "an answer that somebody else has changed is left alone");
            ending = new RoundEndingConditionsCheckEventArgs(false);
            outsider.SetRole(RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.2f);
            ServerEvents.OnRoundEndingConditionsCheck(ending);
            t.True(ending.CanEnd, "nobody left but the NPC and one team");

            Dictionary<ReferenceHub, RoleTypeId> roles = new Dictionary<ReferenceHub, RoleTypeId> { { body.ReferenceHub, RoleTypeId.NtfPrivate }, { visitor.ReferenceHub, RoleTypeId.NtfPrivate } };
            WaveRespawningEventArgs wave = new WaveRespawningEventArgs(RespawnWaves.PrimaryMtfWave.Base, roles);
            ServerEvents.OnWaveRespawning(wave);
            t.True(!wave.Roles.ContainsKey(body) && wave.Roles.ContainsKey(visitor), "NPCs are taken out of respawn waves");

            body.Health = 200f;
            visitor.SetRole(RoleTypeId.ClassD);
            Hit(body, visitor, 20f);
            t.Near(160f, body.Health, 2f, "Npc.Hurt can change the damage");
            t.Equal("visitor", Test.Value(project, "hurtBy"), "Npc.Hurt knows who did it");
            Hit(body, visitor, 5000f);
            yield return Timing.WaitForSeconds(0.15f);
            t.Equal(1d, Test.Value(project, "deaths"), "Npc.Died runs once");
            t.Equal("visitor", Test.Value(project, "killer"), "Npc.Died knows who killed it");
            yield return Timing.WaitForSeconds(0.5f);
            t.True(!body.ReferenceHub || !NpcFeature.Instance.IsNpc(body), "the dead NPC leaves instead of waiting among the spectators");
            t.True(NpcFeature.Instance.Find("guide") == null, "and is not listed any more");
            yield return Timing.WaitForSeconds(1.2f);
            Npc again = NpcFeature.Instance.Find("guide");
            t.True(again != null && again.Exists && again.Player.IsAlive && again.Player.Health > 190f, "it comes back after its respawn time");

            t.Stop(project);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(NpcFeature.Instance.Find("guide") == null && NpcFeature.Instance.All.Count == 0, "NPCs leave with their project");
            t.True(again == null || !again.Exists, "the dummy is destroyed");
        }

        [ZTest("npc.walk", Timeout = 120f)]
        public static IEnumerator<float> Walk(Test t)
        {
            Floor(t);
            for (int i = 1; i <= 5; i++)
                Cube(t, Ground + new Vector3(10f + i * 0.8f, 0.1f * i, 8f), Quaternion.identity, new Vector3(0.8f, 0.2f * i, 4f));
            Cube(t, Ground + new Vector3(-9f, 0.8f, -8f), Quaternion.Euler(0f, 0f, 15f), new Vector3(6f, 0.2f, 4f));
            Cube(t, Ground + new Vector3(0f, 2f, 20f), Quaternion.identity, new Vector3(12f, 4f, 0.5f));
            Vector3 cage = Ground + new Vector3(-22f, 1.5f, 22f);
            Cage(t, cage);
            Player watcher = t.Dummy("watcher");
            yield return Timing.WaitForSeconds(1f);
            watcher.Position = Ground + new Vector3(0f, 1.2f, -30f);

            ZBundle bundle = t.Bundle("Npc.Arrived", t.B("var.add", "Target", "arrivals"), t.B("var.set", "Target", "where", "Value", "point"));
            bundle.Scripts[0].Triggers.Add(t.Trigger("Npc.Stuck", t.B("var.add", "Target", "stuck")));
            bundle.Variables.Add(Test.Var("arrivals"));
            bundle.Variables.Add(Test.Var("stuck"));
            bundle.Variables.Add(Test.Var("where", "text"));
            bundle.Points.Add(new ZPointDef { Id = "a", Position = new ZVec(Ground.x - 10f, Ground.y + 1.5f, Ground.z + 5f) });
            bundle.Points.Add(new ZPointDef { Id = "b", Position = new ZVec(Ground.x - 10f, Ground.y + 1.5f, Ground.z + 12f) });
            bundle.Npcs.Add(new ZNpcDef
            {
                Id = "patroller", Name = "Patroller", Role = "Tutorial", Point = new ZPointDef { Position = new ZVec(Ground.x - 10f, Ground.y + 1.5f, Ground.z + 5f) },
                Patrol = { "a", "b" }, PatrolWait = 0.3f, LookRange = 0f,
            });

            Vector3 start = Ground + new Vector3(0f, 1.5f, 0f);
            Vector3 rampStage = Ground + new Vector3(-16f, 1.5f, -8f);
            Vector3 rampGoal = SurfaceAbove(Ground + new Vector3(-9f + 2f * Mathf.Cos(15f * Mathf.Deg2Rad), 0f, -8f));
            Vector3 stepsStage = Ground + new Vector3(6f, 1.5f, 8f);
            Vector3 stepsGoal = SurfaceAbove(Ground + new Vector3(10f + 4.5f * 0.8f, 0f, 8f));
            Vector3 wallGoal = Ground + new Vector3(0f, 1.5f, 28f);
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.5f);
            Npc patrol = NpcFeature.Instance.Find("patroller");
            t.True(patrol != null && patrol.Exists, "the patrolling NPC is there");

            ZProject orders = t.Run(watcher, new[] { Test.Var("walker", "Player") },
                Test.Store(t.B("npc.create", "Name", "Walker", "Position", Vec(start), "Id", "walker", "LookRange", "0"), "walker"));
            yield return Timing.WaitForSeconds(0.6f);
            Npc walker = NpcFeature.Instance.Find("walker");
            t.True(walker != null && Test.Value(orders, "walker") == walker?.Player, "npc.create gives the NPC back");
            if (walker == null)
                yield break;

            foreach (Vector3 goal in new[] { rampStage, rampGoal, stepsStage, stepsGoal })
            {
                ZProject go = t.Run(watcher, new[] { Test.Var("arrived", "bool"), Test.Var("over", "bool") },
                    Test.Store(t.B("npc.walk", "Npc", "npc(\"walker\")", "Position", Vec(goal), "Wait", "true"), "arrived"),
                    t.B("var.set", "Target", "over", "Value", "true"));
                yield return Timing.WaitForSeconds(0.1f);
                t.True(!ZValues.ToBool(Test.Value(go, "over")), "walking with 'wait' really waits");
                IEnumerator<float> wait = Until(() => ZValues.ToBool(Test.Value(go, "over")), 25f);
                while (wait.MoveNext())
                    yield return wait.Current;
                t.True(ZValues.ToBool(Test.Value(go, "arrived")), "arrived at " + goal + " but is at " + walker.Player.Position);
                t.True(Vector3.Distance(walker.Player.Position, goal) < 1.2f, "stands at " + goal + ": " + walker.Player.Position);
                if (goal == rampGoal)
                    t.True(walker.Player.Position.y > Ground.y + 1.2f, "climbed the ramp: " + walker.Player.Position.y);
            }

            t.True(walker.Player.Position.y > Ground.y + 1.8f, "climbed the steps: " + walker.Player.Position.y);
            t.True(ZValues.ToNumber(Test.Value(project, "arrivals")) >= 4d, "Npc.Arrived runs for every walk");

            walker.Player.Position = start + new Vector3(0f, 0f, 10f);
            yield return Timing.WaitForSeconds(0.3f);
            ZProject wall = t.Run(watcher, new[] { Test.Var("arrived", "bool"), Test.Var("over", "bool") },
                Test.Store(t.B("npc.walk", "Npc", "npc(\"walker\")", "Position", Vec(wallGoal), "Wait", "true"), "arrived"),
                t.B("var.set", "Target", "over", "Value", "true"));
            IEnumerator<float> waitWall = Until(() => ZValues.ToBool(Test.Value(wall, "over")), 30f);
            while (waitWall.MoveNext())
                yield return waitWall.Current;
            t.True(ZValues.ToBool(Test.Value(wall, "arrived")), "it finds its way around a wall: " + walker.Player.Position);

            double stuckBefore = ZValues.ToNumber(Test.Value(project, "stuck"));
            ZProject closed = t.Run(watcher, new[] { Test.Var("arrived", "bool"), Test.Var("over", "bool") },
                Test.Store(t.B("npc.walk", "Npc", "npc(\"walker\")", "Position", Vec(cage), "Wait", "true"), "arrived"),
                t.B("var.set", "Target", "over", "Value", "true"));
            IEnumerator<float> waitClosed = Until(() => ZValues.ToBool(Test.Value(closed, "over")), 40f);
            while (waitClosed.MoveNext())
                yield return waitClosed.Current;
            t.True(ZValues.ToBool(Test.Value(closed, "over")), "a walk that cannot succeed ends instead of going on forever");
            t.True(!ZValues.ToBool(Test.Value(closed, "arrived")), "and says it did not arrive");
            Vector3 inside = walker.Player.Position - cage;
            t.True(Mathf.Abs(inside.x) > 2f || Mathf.Abs(inside.z) > 2f, "the NPC did not walk through the walls: " + walker.Player.Position);
            t.Equal(stuckBefore + 1d, Test.Value(project, "stuck"), "Npc.Stuck runs");
            t.True(!walker.IsWalking, "it stands still afterwards");

            walker.Player.Position = start + new Vector3(0f, 0f, -10f);
            watcher.Position = Ground + new Vector3(0f, 1.5f, -20f);
            yield return Timing.WaitForSeconds(0.5f);
            t.Run(watcher, null, t.B("npc.follow", "Npc", "npc(\"walker\")", "Player", "player", "Distance", "2"));
            IEnumerator<float> follow = Until(() => Vector3.Distance(walker.Player.Position, watcher.Position) < 3.4f, 20f);
            while (follow.MoveNext())
                yield return follow.Current;
            t.True(Vector3.Distance(walker.Player.Position, watcher.Position) < 3.4f, "follows a player: " + Vector3.Distance(walker.Player.Position, watcher.Position));
            watcher.Position = Ground + new Vector3(0f, 1.5f, -12f);
            yield return Timing.WaitForSeconds(3f);
            t.True(Vector3.Distance(walker.Player.Position, watcher.Position) < 3.6f, "and keeps following");
            t.Run(watcher, null, t.B("npc.stop", "Npc", "npc(\"walker\")"));
            Vector3 stopped = walker.Player.Position;
            watcher.Position = Ground + new Vector3(20f, 1.5f, -12f);
            yield return Timing.WaitForSeconds(1f);
            t.True(Vector3.Distance(walker.Player.Position, stopped) < 0.5f, "stops when told to");

            IEnumerator<float> patrolling = Until(() => ZValues.ToNumber(Test.Value(project, "arrivals")) >= 9d, 40f);
            while (patrolling.MoveNext())
                yield return patrolling.Current;
            t.True(ZValues.ToNumber(Test.Value(project, "arrivals")) >= 9d, "patrols from point to point");
            t.True(Test.Value(project, "where") is string place && (place == "a" || place == "b"), "Npc.Arrived knows the point: " + Test.Value(project, "where"));
            t.Run(watcher, null, t.B("npc.patrol", "Npc", "npc(\"patroller\")", "On", "false"));
            yield return Timing.WaitForSeconds(0.2f);
            patrol.Stop(true);
            Vector3 there = patrol.Player.Position;
            yield return Timing.WaitForSeconds(1.5f);
            t.True(!patrol.IsWalking && Vector3.Distance(there, patrol.Player.Position) < 0.5f, "the patrol can be stopped");
        }

        [ZTest("npc.actions", Timeout = 90f)]
        public static IEnumerator<float> Actions(Test t)
        {
            Floor(t);
            Player target = t.Dummy("target");
            Player near = t.Dummy("near");
            Vector3 npcAt = Ground + new Vector3(0f, 1.5f, 0f);
            target.Position = Ground + new Vector3(0f, 1.5f, 6f);
            near.Position = Ground + new Vector3(2f, 1.5f, 0f);
            yield return Timing.WaitForSeconds(1f);

            ZProject first = t.Run(near, new[] { Test.Var("shooter", "Player"), Test.Var("second", "Player") },
                Test.Store(t.B("npc.create", "Name", "Shooter", "Position", Vec(npcAt), "Id", "shooter", "LookRange", "0"), "shooter"),
                Test.Store(t.B("npc.create", "Name", "Second", "Position", Vec(npcAt + Vector3.right * 4f), "Id", "shooter"), "second"));
            t.Equal(1, NpcFeature.Instance.All.Count, "creating an NPC with a taken id replaces the old one");
            t.Equal("Second", NpcFeature.Instance.Find("shooter")?.Player.Nickname, "the new one stays");
            t.True(Test.Value(first, "second") == NpcFeature.Instance.Find("shooter")?.Player, "and is the one that is given back");
            t.Run(near, null, t.B("npc.remove", "Npc", "npc(\"shooter\")"));
            t.Equal(0, NpcFeature.Instance.All.Count, "npc.remove takes it away");

            t.Run(near, null, t.B("npc.create", "Name", "Gunner", "Position", Vec(npcAt), "Id", "gunner", "Role", "NtfPrivate", "LookRange", "0"));
            yield return Timing.WaitForSeconds(0.5f);
            Npc gunner = NpcFeature.Instance.Find("gunner");
            t.True(gunner != null && gunner.Exists, "created by a block");
            if (gunner == null)
                yield break;
            t.Equal(RoleTypeId.NtfPrivate, gunner.Player.Role, "role of an NPC that was created by a block");
            t.True(gunner.Hold("GunCOM15"), "holding an item the NPC does not have gives it");
            t.Equal(ItemType.GunCOM15, gunner.Player.CurrentItem.Type, "it holds the gun");
            t.True(gunner.Hold("Medkit") && gunner.Player.CurrentItem.Type == ItemType.Medkit, "holding another item");
            t.Run(near, null, t.B("npc.hold", "Npc", "npc(\"gunner\")", "Item", "GunCOM15"));
            yield return Timing.WaitForSeconds(0.6f);
            t.Equal(ItemType.GunCOM15, gunner.Player.CurrentItem.Type, "the block makes it hold the gun");

            t.Run(near, null, t.B("npc.look", "Npc", "npc(\"gunner\")", "Position", Vec(target.Position + Vector3.up * 0.2f)));
            yield return Timing.WaitForSeconds(0.5f);
            Vector3 toward = (target.Position - gunner.Player.Position).normalized;
            t.True(Vector3.Dot(gunner.Player.Rotation * Vector3.forward, new Vector3(toward.x, 0f, toward.z).normalized) > 0.95f, "looks where it was told to");

            target.Health = 100f;
            t.Run(near, null, t.B("npc.attack", "Npc", "npc(\"gunner\")", "Shots", "8", "Gap", "0.3"));
            for (float waited = 0f; waited < 6f && target.Health >= 100f; waited += 0.25f)
                yield return Timing.WaitForSeconds(0.25f);
            t.True(target.Health < 100f, "the NPC shot the target: " + target.Health);
            yield return Timing.WaitForSeconds(2f);

            t.Run(near, null, t.B("npc.say", "Npc", "npc(\"gunner\")", "Text", "Hi {player.Nickname}", "Seconds", "1", "Range", "30"));
            t.Run(near, null, t.B("npc.walk", "Npc", "npc(\"gunner\")", "Position", Vec(npcAt + Vector3.forward * 2f)));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(gunner.IsWalking, "a walk without waiting goes on in the background");
            t.Run(near, null, t.B("npc.stop", "Npc", "npc(\"gunner\")"));
            t.True(!gunner.IsWalking, "and can be stopped");

            t.Run(near, null,
                t.B("npc.walk", "Npc", "player", "Position", "player"),
                t.B("npc.say", "Npc", "player", "Text", "x"),
                t.B("npc.follow", "Npc", "player", "Player", "player"),
                t.B("npc.look", "Npc", "player"),
                t.B("npc.remove", "Npc", "player"),
                t.B("npc.walk", "Npc", "npc(\"gone\")", "Position", "player"));
            t.True(near.IsAlive && NpcFeature.Instance.All.Count == 1, "other players are never touched");

            ZBundle unknown = t.Bundle("Signal.Received", t.B("npc.spawn", "Npc", "missing"));
            unknown.Scripts[0].Triggers[0].Args["Name"] = new ZArg("go");
            ZProject bad = t.Start(unknown, true);
            t.True(bad.Program.Diagnostics.Items.Any(x => x.ToString().Contains("missing")), "a wrong NPC id is reported when the project loads");
            unknown = t.Bundle("Signal.Received", t.B("npc.spawn", "Npc", "{\"gone\"}"));
            unknown.Scripts[0].Triggers[0].Args["Name"] = new ZArg("go2");
            ZProject late = t.Start(unknown, true);
            ZSignalEvent.Instance.Fire(x => x.Project == late, "signal", "go2");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("gone")), "an unknown NPC is reported");
            ZLog.ClearProblems();
        }

        [ZTest("npc.start", Timeout = 60f)]
        public static IEnumerator<float> Start(Test t)
        {
            Floor(t);
            Player watcher = t.Dummy("watcher");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Signal.Received", Test.Store(t.B("npc.spawn", "Npc", "later"), "spawned"));
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("bring");
            bundle.Variables.Add(Test.Var("spawned", "Player"));
            bundle.Npcs.Add(new ZNpcDef { Id = "later", Name = "Later", Role = "ClassD", SpawnOnStart = false, Point = new ZPointDef { Position = new ZVec(Ground.x, Ground.y + 1.5f, Ground.z) }, LookRange = 8f, TalkRange = 0f });
            bundle.Npcs.Add(new ZNpcDef { Id = "nowhere", Name = "Nowhere", Role = "ClassD" });
            ZProject project = t.Start(bundle, true);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(NpcFeature.Instance.Find("later") == null, "an NPC without SpawnOnStart waits");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("no place") || x.Message.Contains("yer yok")), "an NPC without a place is reported");
            ZLog.ClearProblems();

            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "bring");
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "bring");
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1, NpcFeature.Instance.All.Count, "spawning twice does not make two");
            Npc later = NpcFeature.Instance.Find("later");
            t.True(Test.Value(project, "spawned") == later?.Player, "npc.spawn gives the NPC back");

            watcher.Position = Ground + new Vector3(3f, 1.5f, 0f);
            yield return Timing.WaitForSeconds(1.2f);
            Vector3 forward = later.Player.Rotation * Vector3.forward;
            t.True(Vector3.Dot(forward, Vector3.right) > 0.9f, "turns towards the player: " + forward);

            ZBundle roles = t.Bundle("Role.Spawned");
            roles.Roles.Add(Role("any", RoleTypeId.ClassD, r =>
            {
                r.AutoAssign = "roundStart";
                r.Replaces.Add("ClassD");
            }));
            t.Start(roles);
            later.Player.SetRole(RoleTypeId.ClassD, RoleChangeReason.RoundStart);
            watcher.SetRole(RoleTypeId.ClassD, RoleChangeReason.RoundStart);
            yield return Timing.WaitForSeconds(0.6f);
            t.True(ZRoles.NameOf(later.Player) != "any", "NPCs do not get custom roles by themselves");
            t.Equal("any", ZRoles.NameOf(watcher), "players do");

            NpcFeature.Instance.RoundOver();
            t.Equal(0, NpcFeature.Instance.All.Count, "a round restart removes every NPC");
        }

        private static ZNpcDef Character(string id, Vector3 at, System.Action<ZNpcDef> change = null)
        {
            ZNpcDef npc = new ZNpcDef
            {
                Id = id, Name = id, Role = "Scientist", Point = new ZPointDef { Position = new ZVec(at.x, at.y, at.z) }, LookRange = 0f, TalkRange = 0f,
            };
            change?.Invoke(npc);
            return npc;
        }

        [ZTest("npc.this", Timeout = 60f)]
        public static IEnumerator<float> ThisNpc(Test t)
        {
            Floor(t);
            Player visitor = t.Dummy("visitor");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Signal.Received",
                t.B("npc.hold", "Item", "Coin"),
                t.B("npc.remove", "Npc", "npc(\"nobody\")"));
            bundle.Scripts[0].Owners.Add("npc:a");
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("go");
            ZTriggerDef talked = t.Trigger("Npc.Talked", t.B("npc.hold", "Item", "Medkit"));
            bundle.Scripts.Add(new ZScriptDef { Id = "s2", Name = "other", Triggers = { talked } });
            bundle.Npcs.Add(Character("a", Ground + new Vector3(0f, 1.5f, 0f)));
            bundle.Npcs.Add(Character("b", Ground + new Vector3(3f, 1.5f, 0f), x => x.TalkRange = 3f));
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.5f);
            Npc a = NpcFeature.Instance.Find("a");
            Npc b = NpcFeature.Instance.Find("b");

            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "go");
            t.True(a.Exists && b.Exists, "an NPC that is not there removes nothing, not the own one either");
            t.Equal(ItemType.Coin, a.Player.CurrentItem?.Type ?? ItemType.None, "without an NPC given it is the one the script sits next to");
            t.True(b.Player.CurrentItem == null, "only that one");

            visitor.Position = b.Player.Position + Vector3.forward * 1.2f;
            b.Toy.Base.ServerInteract(visitor.ReferenceHub, 0);
            t.Equal(ItemType.Medkit, b.Player.CurrentItem?.Type ?? ItemType.None, "in an NPC event it is the NPC of the event");

            ZProject outside = t.Run(visitor, new[] { Test.Var("mine", "Player") }, t.B("var.set", "Target", "mine", "Value", "thisNpc"));
            t.True(Test.Value(outside, "mine") == null, "nowhere else there is no thisNpc");
        }

        [ZTest("npc.copies", Timeout = 60f)]
        public static IEnumerator<float> Copies(Test t)
        {
            Floor(t);
            Player visitor = t.Dummy("visitor");
            yield return Timing.WaitForSeconds(0.5f);

            List<ZProject> copies = new List<ZProject>();
            for (int i = 0; i < 2; i++)
            {
                ZBundle copy = t.Bundle("Npc.Talked", t.B("var.add", "Target", "talks"));
                copy.Scripts[0].Owners.Add("npc:guard");
                copy.Variables.Add(Test.Var("talks"));
                copy.Npcs.Add(Character("guard", Ground + new Vector3(i * 4f, 1.5f, 0f), x => x.TalkRange = 3f));
                copies.Add(t.Start(copy));
            }

            ZBundle package = t.Bundle("Npc.Talked", t.B("var.add", "Target", "talks"));
            package.Scripts[0].Triggers[0].Args["Npc"] = new ZArg("guard");
            package.Variables.Add(Test.Var("talks"));
            ZProject everyone = t.Start(package, true);
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(2, NpcFeature.Instance.All.Count, "every copy has its own NPC");

            Npc first = NpcFeature.Instance.FindIn(copies[0], "guard");
            visitor.Position = first.Player.Position + Vector3.forward * 1.2f;
            first.Toy.Base.ServerInteract(visitor.ReferenceHub, 0);
            t.True((double)Test.Value(copies[0], "talks") == 1d && (double)Test.Value(copies[1], "talks") == 0d, "only the copy of the NPC hears it");
            t.Equal(1d, Test.Value(everyone, "talks"), "a script elsewhere that names it hears every copy");

            ZProject reader = t.Run(visitor, new[] { Test.Var("found", "Player") }, t.B("var.set", "Target", "found", "Value", "npc(\"guard\")"));
            t.True(Test.Value(reader, "found") != null, "npc() finds one from anywhere");
            t.Stop(copies[0]);
            t.True(NpcFeature.Instance.All.Count == 1 && NpcFeature.Instance.FindIn(copies[1], "guard") != null, "stopping a copy takes only its NPC");
        }

        [ZTest("npc.notaplayer", Timeout = 60f)]
        public static IEnumerator<float> NotAPlayer(Test t)
        {
            Floor(t);
            Player real = t.Dummy("real", RoleTypeId.Scp173);
            Player other = t.Dummy("other");
            Player ntf = t.Dummy("ntf", RoleTypeId.NtfPrivate);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Project.Started");
            bundle.Roles.Add(Role("post", RoleTypeId.NtfPrivate, r => r.MaxAlive = 1));
            bundle.Npcs.Add(Character("sentry", Ground + new Vector3(0f, 1.5f, 0f), x =>
            {
                x.CustomRole = "post";
                x.GodMode = false;
                x.TalkRange = 3f;
            }));
            t.Start(bundle);
            yield return Timing.WaitForSeconds(0.5f);
            Npc npc = NpcFeature.Instance.Find("sentry");
            Player body = npc.Player;
            ReferenceHub hub = body.ReferenceHub;

            t.Equal("post", ZRoles.NameOf(body), "an NPC can have a custom role");
            ZProject count = t.Run(other, new[] { Test.Var("n") }, t.B("var.set", "Target", "n", "Value", "playersWithCustomRole(\"post\").Count"));
            t.Equal(0d, Test.Value(count, "n"), "but it is not counted among the players with it");
            t.True((body.InfoArea & PlayerInfoArea.Badge) == 0, "no dummy badge");
            body.Health = 100f;
            Hit(body, real, 5f);
            t.True(body.Health < 100f, "no spawn protection on a character: " + body.Health);

            PlayerEscapingEventArgs escape = new PlayerEscapingEventArgs(hub, RoleTypeId.Scientist, RoleTypeId.NtfPrivate, default, new Bounds());
            PlayerEvents.OnEscaping(escape);
            t.True(!escape.IsAllowed, "an NPC never escapes");
            PlayerKickingEventArgs kick = new PlayerKickingEventArgs(hub, hub, "AFK");
            PlayerEvents.OnKicking(kick);
            t.True(!kick.IsAllowed, "nor is it kicked for standing still");
            if (Tesla.List.Count > 0)
            {
                PlayerIdlingTeslaEventArgs idle = new PlayerIdlingTeslaEventArgs(hub, Tesla.List.First().Base);
                PlayerEvents.OnIdlingTesla(idle);
                PlayerTriggeringTeslaEventArgs zap = new PlayerTriggeringTeslaEventArgs(hub, Tesla.List.First().Base);
                PlayerEvents.OnTriggeringTesla(zap);
                t.True(!idle.IsAllowed && !zap.IsAllowed, "teslas ignore it");
            }

            Scp173AddingObserverEventArgs looks = new Scp173AddingObserverEventArgs(hub, real.ReferenceHub);
            Scp173Events.OnAddingObserver(looks);
            Scp173AddingObserverEventArgs person = new Scp173AddingObserverEventArgs(other.ReferenceHub, real.ReferenceHub);
            Scp173Events.OnAddingObserver(person);
            t.True(!looks.IsAllowed && person.IsAllowed, "an NPC does not stop SCP-173 by looking, a player does");
            Scp096AddingTargetEventArgs face = new Scp096AddingTargetEventArgs(real.ReferenceHub, hub, true);
            Scp096Events.OnAddingTarget(face);
            Scp096AddingTargetEventArgs shot = new Scp096AddingTargetEventArgs(real.ReferenceHub, hub, false);
            Scp096Events.OnAddingTarget(shot);
            t.True(!face.IsAllowed && shot.IsAllowed, "SCP-096 minds no look of an NPC, but minds being attacked by one");
            CassieQueuingScpTerminationEventArgs words = new CassieQueuingScpTerminationEventArgs(hub, "x", new Subtitles.SubtitlePart[0], null);
            ServerEvents.OnCassieQueuingScpTermination(words);
            t.True(!words.IsAllowed, "no announcement when an NPC SCP dies");

            int layer = npc.Toy.GameObject.layer;
            int bullets = HitscanHitregModuleBase.HitregMask;
            t.True((bullets & (1 << layer)) == 0, "bullets pass the talking toy, layer " + LayerMask.LayerToName(layer));
            t.True((LayerMask.GetMask("Default", "Player", "InteractableNoPlayerCollision", "Hitbox") & (1 << layer)) != 0, "the E key finds it");

            ZProject quick = t.Run(other, new[] { Test.Var("made", "Player") },
                Test.Store(t.B("npc.create", "Name", "Safe", "Position", Vec(Ground + new Vector3(8f, 1.5f, 0f)), "Id", "safe"), "made"));
            Player safe = (Player)Test.Value(quick, "made");
            safe.Damage(50f, "test");
            t.Near(safe.MaxHealth, safe.Health, 0.1f, "no damage right after it appears");
            yield return Timing.WaitForSeconds(0.3f);
            safe.Damage(50f, "test");
            t.Near(safe.MaxHealth, safe.Health, 0.1f, "nor later");
            t.True(safe.IsGodModeEnabled, "god mode is on");

            int exceptions = 0;
            void Count(string message, string stack, LogType type)
            {
                if (type == LogType.Exception)
                    exceptions++;
            }

            Application.logMessageReceived += Count;
            try
            {
                t.Run(other, null,
                    t.B("npc.create", "Name", "Blink", "Position", Vec(Ground + new Vector3(-8f, 1.5f, 0f)), "Id", "blink"),
                    t.B("npc.create", "Name", "Blink2", "Position", Vec(Ground + new Vector3(-8f, 1.5f, 0f)), "Id", "blink"),
                    t.B("npc.remove", "Npc", "npc(\"blink\")"));
                yield return Timing.WaitForSeconds(0.6f);
            }
            finally
            {
                Application.logMessageReceived -= Count;
            }

            t.Equal(0, exceptions, "no errors of the game");
            t.True(Player.List.All(x => x.Nickname != "Blink" && x.Nickname != "Blink2"), "the dummies are gone");
            t.True(NpcFeature.Instance.Find("blink") == null, "and so is the NPC");
        }

        [ZTest("npc.follow", Timeout = 60f)]
        public static IEnumerator<float> Following(Test t)
        {
            Floor(t);
            Cube(t, Ground + new Vector3(0f, 2f, 8f), Quaternion.identity, new Vector3(14f, 4f, 0.5f));
            Vector3 cage = Ground + new Vector3(-22f, 1.5f, 22f);
            Cage(t, cage);
            Player target = t.Dummy("target");
            target.Position = Ground + new Vector3(0f, 1.2f, 16f);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Npc.Stuck", t.B("var.add", "Target", "stuck"));
            bundle.Variables.Add(Test.Var("stuck"));
            bundle.Npcs.Add(Character("dog", Ground + new Vector3(0f, 1.5f, 0f)));
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.5f);
            Npc dog = NpcFeature.Instance.Find("dog");
            t.Run(target, null, t.B("npc.follow", "Npc", "npc(\"dog\")", "Distance", "2"));
            IEnumerator<float> around = Until(() => Vector3.Distance(dog.Player.Position, target.Position) < 3.4f, 20f);
            while (around.MoveNext())
                yield return around.Current;
            t.True(Vector3.Distance(dog.Player.Position, target.Position) < 3.4f, "it finds its way around a wall: " + dog.Player.Position);

            target.Position = cage + Vector3.up * -0.3f;
            IEnumerator<float> stuck = Until(() => ZValues.ToNumber(Test.Value(project, "stuck")) > 0d, 30f);
            while (stuck.MoveNext())
                yield return stuck.Current;
            yield return Timing.WaitForSeconds(2f);
            t.Equal(1d, Test.Value(project, "stuck"), "a follower that cannot get there says so once");
            Vector3 inside = dog.Player.Position - cage;
            t.True(dog.IsWalking && (Mathf.Abs(inside.x) > 2f || Mathf.Abs(inside.z) > 2f), "it stays outside and keeps following: " + dog.Player.Position);

            target.Position = Ground + new Vector3(10f, 1.2f, 0f);
            IEnumerator<float> wait = Until(() => Vector3.Distance(dog.Player.Position, target.Position) < 3.4f, 20f);
            while (wait.MoveNext())
                yield return wait.Current;
            t.True(Vector3.Distance(dog.Player.Position, target.Position) < 3.4f, "it goes on when the player moves: " + dog.Player.Position);
        }

        [ZTest("npc.attack", Timeout = 60f)]
        public static IEnumerator<float> Shooting(Test t)
        {
            Floor(t);
            Player target = t.Dummy("target");
            Player near = t.Dummy("near");
            yield return Timing.WaitForSeconds(0.5f);
            target.Position = Ground + new Vector3(0f, 1.2f, 6f);
            near.Position = Ground + new Vector3(8f, 1.2f, 0f);

            ZBundle bundle = t.Bundle("Project.Started");
            bundle.Npcs.Add(Character("gunner", Ground + new Vector3(0f, 1.5f, 0f), x =>
            {
                x.Role = "NtfPrivate";
                x.Items.Add("GunCOM15");
                x.TalkRange = 3f;
            }));
            t.Start(bundle);
            yield return Timing.WaitForSeconds(1f);
            Npc gunner = NpcFeature.Instance.Find("gunner");
            target.MaxHealth = 5000f;
            target.Health = 5000f;
            t.Run(near, null, t.B("npc.look", "Npc", "npc(\"gunner\")", "Position", Vec(Ground + new Vector3(0f, 1.2f, 6f))));
            yield return Timing.WaitForSeconds(0.5f);
            t.Run(near, null, t.B("npc.attack", "Npc", "npc(\"gunner\")", "Shots", "30", "Gap", "0.15"));
            yield return Timing.WaitForSeconds(6f);
            FirearmItem gun = gunner.Player.CurrentItem as FirearmItem;
            t.True(gun != null && gun.StoredAmmo > 0, "it never runs out of ammo: " + gun?.StoredAmmo);
            t.True(target.Health < 4800f, "many shots hit: " + target.Health);
        }

        [ZTest("npc.lobby", Timeout = 60f)]
        public static IEnumerator<float> Lobby(Test t)
        {
            Floor(t);
            Player watcher = t.Dummy("watcher");
            yield return Timing.WaitForSeconds(0.5f);
            ReferenceHub.TryGetHostHub(out ReferenceHub host);

            try
            {
                host.characterClassManager.NetworkRoundStarted = false;
                t.True(!Round.IsRoundStarted, "as in the lobby");
                ZBundle bundle = t.Bundle("Project.Started");
                bundle.Npcs.Add(Character("early", Ground + new Vector3(0f, 1.5f, 0f)));
                t.Start(bundle);
                ZProject script = t.Run(watcher, new[] { Test.Var("made", "Player"), Test.Var("over", "bool") },
                    Test.Store(t.B("npc.create", "Name", "Waiter", "Position", Vec(Ground + new Vector3(3f, 1.5f, 0f)), "Id", "waiter"), "made"),
                    t.B("var.set", "Target", "over", "Value", "true"));
                yield return Timing.WaitForSeconds(0.5f);
                t.Equal(0, NpcFeature.Instance.All.Count, "no NPC in the lobby, where it would count as a player");
                t.True(!ZValues.ToBool(Test.Value(script, "over")), "the block waits for the round");

                host.characterClassManager.NetworkRoundStarted = true;
                ServerEvents.OnRoundStarted();
                yield return Timing.WaitForSeconds(1.6f);
                t.True(NpcFeature.Instance.Find("early") != null, "NPCs of projects come when the round starts");
                Npc waiter = NpcFeature.Instance.Find("waiter");
                t.True(waiter != null && Test.Value(script, "made") == waiter.Player && ZValues.ToBool(Test.Value(script, "over")), "and the script goes on with its NPC");
            }
            finally
            {
                host.characterClassManager.NetworkRoundStarted = true;
            }
        }

        [ZTest("npc.respawn", Timeout = 60f)]
        public static IEnumerator<float> Respawn(Test t)
        {
            Floor(t);
            Player killer = t.Dummy("killer", RoleTypeId.ChaosRifleman);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Signal.Received", t.B("npc.spawn", "Npc", "phoenix"));
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("back");
            bundle.Npcs.Add(Character("phoenix", Ground + new Vector3(0f, 1.5f, 0f), x =>
            {
                x.GodMode = false;
                x.RespawnSeconds = 1.5f;
            }));
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.5f);

            Hit(NpcFeature.Instance.Find("phoenix").Player, killer, 5000f);
            yield return Timing.WaitForSeconds(0.6f);
            t.True(NpcFeature.Instance.Find("phoenix") == null, "it is gone");
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "back");
            yield return Timing.WaitForSeconds(0.3f);
            Npc again = NpcFeature.Instance.Find("phoenix");
            t.True(again != null, "a block brings it back before its time");
            Hit(again.Player, killer, 5000f);
            yield return Timing.WaitForSeconds(1.2f);
            t.True(NpcFeature.Instance.Find("phoenix") == null, "the respawn planned for the first death does not count for the second");
            yield return Timing.WaitForSeconds(1.2f);
            t.True(NpcFeature.Instance.Find("phoenix") != null, "which has its own");
        }

        [ZTest("npc.faraway", Timeout = 30f, ExpectsProblems = true)]
        public static IEnumerator<float> FarAway(Test t)
        {
            Player watcher = t.Dummy("watcher");
            yield return Timing.WaitForSeconds(0.5f);
            t.Run(watcher, null, t.B("npc.create", "Name", "Lost", "Position", Vec(new Vector3(6000f, 500f, 6000f)), "Id", "lost"));
            yield return Timing.WaitForSeconds(0.3f);
            t.True(ZLog.Recent.Any(x => x.Message.Contains("Waypoint")), "the mapper is told to add a waypoint");
            ZLog.ClearProblems();
        }
    }
}
