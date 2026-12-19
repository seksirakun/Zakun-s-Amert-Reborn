using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    public static partial class RolesTests
    {
        [ZTest("waves.control", Timeout = 60f)]
        public static IEnumerator<float> Control(Test t)
        {
            RespawnWave mtf = RespawnWaves.PrimaryMtfWave;
            RespawnWave chaos = RespawnWaves.PrimaryChaosWave;
            t.True(mtf != null && chaos != null && RespawnWaves.MiniMtfWave != null && RespawnWaves.MiniChaosWave != null, "the four waves exist");
            int tokens = mtf.RespawnTokens;
            float influence = mtf.Influence;
            float chaosInfluence = chaos.Influence;
            float left = mtf.TimeLeft;

            ZProject project = t.Run(null, new[] { Test.Var("a"), Test.Var("b"), Test.Var("c"), Test.Var("unknown"), Test.Var("chaosLeft") },
                t.B("waves.time", "Wave", "mtf", "Seconds", "100", "Mode", "set"),
                t.B("var.set", "Target", "a", "Value", "nextWaveSeconds(\"mtf\")"),
                t.B("waves.time", "Wave", "mtf", "Seconds", "20", "Mode", "add"),
                t.B("var.set", "Target", "b", "Value", "nextWaveSeconds(\"mtf\")"),
                t.B("waves.time", "Wave", "chaos", "Seconds", "50"),
                t.B("var.set", "Target", "chaosLeft", "Value", "nextWaveSeconds(\"Chaos\")"),
                t.B("waves.time", "Wave", "mtf", "Seconds", "-500", "Mode", "add"),
                t.B("var.set", "Target", "c", "Value", "nextWaveSeconds(\"mtf\")"),
                t.B("var.set", "Target", "unknown", "Value", "nextWaveSeconds(\"nonsense\")"));
            t.Near(100f, (float)ZValues.ToNumber(Test.Value(project, "a")), 1f, "time set");
            t.Near(120f, (float)ZValues.ToNumber(Test.Value(project, "b")), 1f, "time added");
            t.Near(50f, (float)ZValues.ToNumber(Test.Value(project, "chaosLeft")), 1f, "time of the other wave");
            t.Near(0f, (float)ZValues.ToNumber(Test.Value(project, "c")), 0.1f, "time never goes below 0");
            t.Equal(-1d, Test.Value(project, "unknown"), "unknown wave");

            t.Run(null, null,
                t.B("waves.influence", "Wave", "mtf", "Amount", "40", "Mode", "set"),
                t.B("waves.influence", "Wave", "chaos", "Amount", "5", "Mode", "add"),
                t.B("waves.tokens", "Wave", "mtf", "Amount", "3", "Mode", "set"));
            t.Equal(3, mtf.RespawnTokens, "tokens set");
            t.Near(40f, mtf.Influence, 0.1f, "influence set");
            t.Near(40f, RespawnWaves.MiniMtfWave.Influence, 0.1f, "a small wave shares the influence of its team");
            t.Near(chaosInfluence + 5f, chaos.Influence, 0.1f, "influence added");
            t.Run(null, null, t.B("waves.tokens", "Wave", "all", "Amount", "-100", "Mode", "add"));
            t.Equal(0, mtf.RespawnTokens, "tokens never go below 0");

            mtf.TimeLeft = 200f;
            ZProject stopper = t.Run(null, null, t.B("waves.allow", "Wave", "mtf", "Allow", "false"));
            t.True(mtf.IsForcefullyPaused && mtf.PausedTime > 1000f, "stopped");
            t.True(!chaos.IsForcefullyPaused, "only the chosen wave");
            float before = mtf.TimeLeft;
            yield return Timing.WaitForSeconds(1.2f);
            t.Near(before, mtf.TimeLeft, 0.2f, "a stopped wave does not count down");
            t.Stop(stopper);
            t.True(!mtf.IsForcefullyPaused && mtf.PausedTime < 1f, "allowed again when the project ends");
            float after = mtf.TimeLeft;
            yield return Timing.WaitForSeconds(1.2f);
            t.True(mtf.TimeLeft < after - 0.5f, "and counting down again");

            t.Run(null, null, t.B("waves.allow", "Wave", "all", "Allow", "false"), t.B("waves.allow", "Wave", "all", "Allow", "true"));
            t.True(!mtf.IsForcefullyPaused && !chaos.IsForcefullyPaused && chaos.PausedTime < 1f, "allowing undoes stopping");

            mtf.RespawnTokens = tokens;
            mtf.Influence = influence;
            chaos.Influence = chaosInfluence;
            mtf.TimeLeft = left;
        }

        [ZTest("waves.spawn", Timeout = 60f)]
        public static IEnumerator<float> SpawnWave(Test t)
        {
            Player[] waiting = { t.Dummy("w1", RoleTypeId.Spectator), t.Dummy("w2", RoleTypeId.Spectator), t.Dummy("w3", RoleTypeId.Spectator) };
            Player alive = t.Dummy("alive");
            yield return Timing.WaitForSeconds(0.5f);
            int tokens = RespawnWaves.PrimaryMtfWave.RespawnTokens;
            RespawnWaves.PrimaryMtfWave.RespawnTokens = 3;
            foreach (Player player in waiting)
                player.SetRole(RoleTypeId.Spectator);
            t.Equal(3, waiting.Count(x => Respawning.Waves.WaveSpawner.CanBeSpawned(x.ReferenceHub)), "three wait right before the block runs");

            ZProject project = t.Run(null, new[] { Test.Var("spawned") }, Test.Store(t.B("waves.spawn", "Wave", "mtf"), "spawned"));
            yield return Timing.WaitForSeconds(0.5f);
            int came = waiting.Count(x => x.Team == Team.FoundationForces);
            t.True(came >= 1, "the wave came in");
            t.Equal((double)came, Test.Value(project, "spawned"), "the result says how many came");
            t.Equal(RoleTypeId.ClassD, alive.Role, "players who are alive stay as they are");

            foreach (Player player in waiting)
                player.SetRole(RoleTypeId.ClassD);
            ZProject nobody = t.Run(null, new[] { Test.Var("spawned", "number", "5") }, Test.Store(t.B("waves.spawn", "Wave", "chaos"), "spawned"));
            t.Equal(0d, Test.Value(nobody, "spawned"), "with nobody waiting nothing happens");

            foreach (Player player in waiting)
                player.SetRole(RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.5f);
            RespawnWaves.PrimaryMtfWave.RespawnTokens = 3;
            ZProject stopped = t.Run(null, null, t.B("waves.allow", "Wave", "all", "Allow", "false"));
            RespawnWaves.PrimaryMtfWave.InstantRespawn();
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(3, waiting.Count(x => x.Role == RoleTypeId.Spectator), "a stopped wave that was already on its way does not come");
            t.Run(null, null, t.B("waves.spawn", "Wave", "mtf"));
            yield return Timing.WaitForSeconds(0.5f);
            t.True(waiting.Any(x => x.Team == Team.FoundationForces), "the block that asks for a wave still brings it");
            t.Stop(stopped);
            RespawnWaves.PrimaryMtfWave.RespawnTokens = tokens;
        }

        [ZTest("waves.spawnrole", Timeout = 60f)]
        public static IEnumerator<float> SpawnRole(Test t)
        {
            Player[] waiting = { t.Dummy("w1", RoleTypeId.Spectator), t.Dummy("w2", RoleTypeId.Spectator), t.Dummy("w3", RoleTypeId.Spectator) };
            Player alive = t.Dummy("alive", RoleTypeId.ClassD);
            yield return Timing.WaitForSeconds(0.5f);
            Vector3 place = new Vector3(3000f, 700f, 3000f);

            ZProject two = t.Run(null, new[] { Test.Var("n") },
                Test.Store(t.B("waves.spawnrole", "Role", "Scientist", "Position", Vec(place), "Count", "2"), "n"));
            t.Equal(2d, Test.Value(two, "n"), "the result says how many came");
            t.Equal(2, waiting.Count(x => x.Role == RoleTypeId.Scientist), "only as many as asked");
            t.Equal(1, waiting.Count(x => x.Role == RoleTypeId.Spectator), "the rest keep waiting");
            t.True(waiting.Where(x => x.Role == RoleTypeId.Scientist).All(x => Vector3.Distance(x.Position, place) < 4f), "they appear at the position");
            t.Equal(RoleTypeId.ClassD, alive.Role, "players who are alive are left alone");

            ZBundle bundle = t.Bundle("Role.Spawned");
            bundle.Roles.Add(Role("ghost", RoleTypeId.Tutorial, r => r.Health = 30f));
            t.Start(bundle);
            ZProject all = t.Run(null, new[] { Test.Var("n") },
                Test.Store(t.B("waves.spawnrole", "Role", "Scientist", "CustomRole", "ghost", "Position", Vec(place)), "n"));
            t.Equal(1d, Test.Value(all, "n"), "everyone who waits, with a custom role");
            Player ghost = waiting.First(x => ZRoles.NameOf(x) == "ghost");
            t.Equal(RoleTypeId.Tutorial, ghost.Role, "base role of the custom role");
            t.Near(30f, ghost.Health, 0.1f, "health of the custom role");

            ZProject none = t.Run(null, new[] { Test.Var("n", "number", "5") }, Test.Store(t.B("waves.spawnrole", "Role", "Scientist"), "n"));
            t.Equal(0d, Test.Value(none, "n"), "nobody waiting, nobody comes");
            ZLog.ClearProblems();
        }

        [ZTest("waves.hold", Timeout = 30f)]
        public static IEnumerator<float> Hold(Test t)
        {
            RespawnWave mtf = RespawnWaves.PrimaryMtfWave;
            float left = mtf.TimeLeft;
            ZProject first = t.Run(null, null, t.B("waves.allow", "Wave", "mtf", "Allow", "false"), t.B("waves.allow", "Wave", "mtf", "Allow", "false"));
            ZProject second = t.Run(null, null, t.B("waves.allow", "Wave", "mtf", "Allow", "false"));
            t.Stop(first);
            t.True(mtf.IsForcefullyPaused, "stays stopped while another project wants it");
            t.Stop(second);
            t.True(!mtf.IsForcefullyPaused, "allowed when nobody stops it any more");

            mtf.TimeLeft = 100f;
            ZProject nobody = t.Run(null, new[] { Test.Var("n", "number", "5") }, Test.Store(t.B("waves.spawn", "Wave", "mtf"), "n"));
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(0d, Test.Value(nobody, "n"), "nobody came");
            t.Near(100f, mtf.TimeLeft, 1f, "the countdown goes on");
            mtf.TimeLeft = left;
        }
    }
}
