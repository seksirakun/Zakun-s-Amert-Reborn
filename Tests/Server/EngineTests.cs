using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    public static class EngineTests
    {
        [ZTest("engine.variables")]
        public static IEnumerator<float> Variables(Test t)
        {
            Player player = t.Dummy("Ayşe");
            Player other = t.Dummy("Mehmet", RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = t.Run(player,
                new[] { Test.Var("score", "number", "10"), Test.Var("name", "text"), Test.Var("money", "number", "100", true), Test.Var("names", "list:text"), Test.Var("who", "Player"), Test.Var("role", "enum:RoleTypeId") },
                t.B("var.add", "Target", "score", "Amount", "5 * 2"),
                t.B("var.set", "Target", "name", "Value", "\"{player.Nickname}: {score:0.0}\""),
                t.B("var.add", "Target", "money", "Amount", "-30"),
                t.B("var.set", "Target", "bonus", "Value", "money + 1"),
                t.B("var.add", "Target", "score", "Amount", "bonus"),
                t.B("list.add", "List", "names", "Value", "\"a\""),
                t.B("list.add", "List", "names", "Value", "\"A\"", "Once", "true"),
                t.B("list.add", "List", "names", "Value", "\"b\""),
                t.B("list.remove", "List", "names", "Value", "\"a\""),
                t.B("var.set", "Target", "who", "Value", "player"),
                t.B("var.set", "Target", "role", "Value", "player.Role"));
            t.Equal(91d, Test.Value(project, "score"), "score");
            t.Equal(player.Nickname + ": 20.0", Test.Value(project, "name"), "text with a number in it");
            t.Equal(70d, Test.Value(project, "money", player), "money of the player");
            t.Equal(100d, Test.Value(project, "money", other), "money of someone else");
            t.Equal("b", ZValues.ToText(Test.Value(project, "names")), "list");
            t.True(Test.Value(project, "who") == player, "player variable");
            t.Equal(RoleTypeId.ClassD, Test.Value(project, "role"), "role variable");
        }

        [ZTest("engine.flow")]
        public static IEnumerator<float> Flow(Test t)
        {
            ZProject project = t.Run(null, new[] { Test.Var("log", "text"), Test.Var("n") },
                Test.With(t.B("flow.repeat", "Count", "5", "Counter", "i"),
                    Test.With(t.B("flow.if", "Condition", "i == 2"), t.B("flow.continue")),
                    Test.With(t.B("flow.if", "Condition", "i == 4"), t.B("flow.break")),
                    t.B("var.set", "Target", "log", "Value", "log + i")),
                Test.With(t.B("flow.foreach", "List", "[\"x\", \"y\"]", "Name", "letter"), t.B("var.set", "Target", "log", "Value", "log + letter")),
                Test.With(t.B("flow.while", "Condition", "n < 3"), t.B("var.add", "Target", "n")),
                Test.Otherwise(Test.With(t.B("flow.switch", "Value", "n"),
                    Test.With(t.B("flow.case", "Value", "[1, 2]"), t.B("var.set", "Target", "log", "Value", "log + \"!\"")),
                    Test.With(t.B("flow.case", "Value", "3"), t.B("var.set", "Target", "log", "Value", "log + \"three\""))), t.B("var.set", "Target", "log", "Value", "log + \"none\"")),
                Test.Otherwise(Test.With(t.B("flow.chance", "Percent", "0"), t.B("var.set", "Target", "log", "Value", "\"never\"")), t.B("var.set", "Target", "log", "Value", "log + \".\"")),
                Test.With(t.B("flow.random"), Test.With(t.B("flow.randomcase", "Weight", "0"), t.B("var.set", "Target", "log", "Value", "\"never\"")), Test.With(t.B("flow.randomcase"), t.B("var.set", "Target", "log", "Value", "log + \"r\""))),
                t.B("flow.stop"));
            t.Equal("13xythree.r", Test.Value(project, "log"), "order of everything");
            t.Equal(3d, Test.Value(project, "n"), "while");
            yield break;
        }

        [ZTest("engine.waiting")]
        public static IEnumerator<float> Waiting(Test t)
        {
            float start = Time.time;
            ZProject project = t.Run(null, new[] { Test.Var("log", "text"), Test.Var("done", "bool"), Test.Var("ticks") },
                Test.With(t.B("flow.repeat", "Count", "3"), t.B("flow.wait", "Seconds", "0.2"), t.B("var.set", "Target", "log", "Value", "log + i")),
                Test.With(t.B("flow.background"), t.B("flow.wait", "Seconds", "0.3"), t.B("var.set", "Target", "log", "Value", "log + \"b\"")),
                Test.With(t.B("flow.after", "Seconds", "0.1"), t.B("var.set", "Target", "log", "Value", "log + \"a\"")),
                Test.With(t.B("flow.every", "Seconds", "0.1", "Times", "3"), t.B("var.add", "Target", "ticks")),
                Test.Otherwise(t.B("flow.waituntil", "Condition", "done", "Limit", "0.5"), t.B("var.set", "Target", "log", "Value", "log + \"late\"")),
                t.B("var.set", "Target", "done", "Value", "true"));
            t.Equal("", Test.Value(project, "log"), "nothing before the first wait");
            yield return Timing.WaitForSeconds(0.75f);
            t.True(((string)Test.Value(project, "log")).StartsWith("123", System.StringComparison.Ordinal), "a wait inside a loop keeps the loop going: " + Test.Value(project, "log"));
            yield return Timing.WaitForSeconds(1f);
            t.Equal("123ablate", Test.Value(project, "log"), "background, later and time limit");
            t.Equal(3d, Test.Value(project, "ticks"), "every");
            t.Equal(true, Test.Value(project, "done"), "goes on after the limit");
            t.Equal(0, ZScheduler.All.Count(x => x.Context.Project == project), "nothing left running");
        }

        [ZTest("engine.functions")]
        public static IEnumerator<float> Functions(Test t)
        {
            ZBlockDef call = Test.Store(t.B("flow.call", "Function", "Power", "$base", "2", "$times", "5"), "result");
            ZBundle bundle = t.Bundle("Project.Started", t.B("var.set", "Target", "local", "Value", "7"), call, t.B("var.set", "Target", "after", "Value", "local"));
            bundle.Variables.Add(Test.Var("result"));
            bundle.Variables.Add(Test.Var("after"));
            bundle.Functions.Add(new ZRoutineDef
            {
                Id = "f", Name = "Power", Returns = "number",
                Inputs = { new ZFieldDef { Name = "base", Type = "number" }, new ZFieldDef { Name = "times", Type = "number" } },
                Blocks =
                {
                    Test.With(t.B("flow.if", "Condition", "times <= 0"), t.B("flow.return", "Value", "1")),
                    t.B("flow.wait", "Seconds", "0.02"),
                    Test.Store(t.B("flow.call", "Function", "Power", "$base", "base", "$times", "times - 1"), "rest"),
                    t.B("flow.return", "Value", "base * rest"),
                },
            });
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.8f);
            t.Equal(32d, Test.Value(project, "result"), "a function that waits and calls itself");
            t.Equal(7d, Test.Value(project, "after"), "temporary variables of the caller survive");
        }

        [ZTest("engine.events")]
        public static IEnumerator<float> Events(Test t)
        {
            Player victim = t.Dummy("victim");
            Player attacker = t.Dummy("attacker", RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = t.Bundle("Player.Hurting",
                t.B("var.set", "Target", "seen", "Value", "damage"),
                t.B("var.set", "Target", "kind", "Value", "damageType"),
                Test.Otherwise(Test.With(t.B("flow.if", "Condition", "damage > 50"), t.B("event.cancel")), t.B("var.set", "Target", "damage", "Value", "damage * 2")));
            bundle.Scripts[0].Triggers[0].Conditions.Add("player.Nickname == \"" + victim.Nickname + "\"");
            bundle.Variables.Add(Test.Var("seen"));
            bundle.Variables.Add(Test.Var("kind", "text"));
            ZProject project = t.Start(bundle);

            victim.Health = 100f;
            victim.Damage(new UniversalDamageHandler(10f, DeathTranslations.Falldown));
            t.Near(80f, victim.Health, 0.5f, "damage doubled");
            t.Equal("Falldown", Test.Value(project, "kind"), "damage type");
            victim.Damage(60f, "test");
            t.Near(80f, victim.Health, 0.5f, "big damage cancelled");
            t.Equal(60d, Test.Value(project, "seen"), "seen damage");
            float before = attacker.Health;
            attacker.Damage(10f, "test");
            t.Near(before - 10f, attacker.Health, 0.5f, "condition keeps others out");
            t.Stop(project);
            victim.Damage(10f, "test");
            t.Near(70f, victim.Health, 0.5f, "a stopped project no longer reacts");
        }

        [ZTest("engine.triggers")]
        public static IEnumerator<float> Triggers(Test t)
        {
            ZProject Make(System.Action<ZTriggerDef> change, params ZBlockDef[] blocks)
            {
                ZBundle bundle = t.Bundle("Signal.Received", blocks);
                bundle.Variables.Add(Test.Var("n"));
                bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("go");
                change(bundle.Scripts[0].Triggers[0]);
                return t.Start(bundle);
            }

            void Go(ZProject project, int times)
            {
                for (int i = 0; i < times; i++)
                    ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "go");
            }

            ZProject cooled = Make(x => x.Cooldown = 0.3f, t.B("var.add", "Target", "n"));
            Go(cooled, 5);
            t.Equal(1d, Test.Value(cooled, "n"), "cooldown");
            yield return Timing.WaitForSeconds(0.4f);
            Go(cooled, 2);
            t.Equal(2d, Test.Value(cooled, "n"), "after the cooldown");

            ZProject limited = Make(x => x.MaxRuns = 2, t.B("var.add", "Target", "n"));
            Go(limited, 5);
            t.Equal(2d, Test.Value(limited, "n"), "most runs");

            ZProject ignored = Make(x => x.Overlap = ZOverlap.Ignore, t.B("flow.wait", "Seconds", "0.2"), t.B("var.add", "Target", "n"));
            ZProject restarted = Make(x => x.Overlap = ZOverlap.Restart, t.B("flow.wait", "Seconds", "0.2"), t.B("var.add", "Target", "n"));
            ZProject parallel = Make(x => { }, t.B("flow.wait", "Seconds", "0.2"), t.B("var.add", "Target", "n"));
            ZProject cancelled = Make(x => { }, t.B("flow.stopothers", "What", "trigger"), t.B("flow.wait", "Seconds", "0.2"), t.B("var.add", "Target", "n"));
            foreach (ZProject project in new[] { ignored, restarted, parallel, cancelled })
                Go(project, 3);
            yield return Timing.WaitForSeconds(0.6f);
            t.Equal(1d, Test.Value(ignored, "n"), "ignore while running");
            t.Equal(1d, Test.Value(restarted, "n"), "restart");
            t.Equal(3d, Test.Value(parallel, "n"), "in parallel");
            t.Equal(1d, Test.Value(cancelled, "n"), "stop waiting runs");
        }

        [ZTest("engine.endless", ExpectsProblems = true)]
        public static IEnumerator<float> Endless(Test t)
        {
            ZProject project = t.Run(null, new[] { Test.Var("n") }, Test.With(t.B("flow.while", "Condition", "true"), t.B("var.add", "Target", "n")));
            for (int i = 0; i < 10; i++)
                yield return Timing.WaitForOneFrame;
            List<float> frames = new List<float>();
            float until = Time.realtimeSinceStartup + 45f;
            while (Time.realtimeSinceStartup < until && ZScheduler.All.Any(x => x.Context.Project == project))
            {
                frames.Add(Time.unscaledDeltaTime);
                yield return Timing.WaitForOneFrame;
            }

            t.True(!ZScheduler.All.Any(x => x.Context.Project == project), "an endless loop is stopped");
            t.True(ZValues.ToNumber(Test.Value(project, "n")) > 10000d, "it did run");
            frames.Sort();
            float typical = frames.Count == 0 ? 0f : frames[frames.Count / 2];
            t.True(typical < 0.15f, "the server stayed responsive, typical frame " + typical);
            t.True(ZLog.Recent.Any(x => x.Message.Contains("Wait") || x.Message.Contains("Bekle")), "the message explains what to do");

            ZBundle bundle = t.Bundle("Signal.Received", t.B("signal.send", "Name", "echo"));
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("echo");
            t.Start(bundle);
            ZSignalEvent.Instance.Fire(x => x.ArgText("Name") == "echo", "signal", "echo");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("causing itself") || x.Message.Contains("kendini")), "self-triggering is reported");
        }

        [ZTest("engine.missing")]
        public static IEnumerator<float> Missing(Test t)
        {
            ZProject project = t.Run(null, new[] { Test.Var("a", "text"), Test.Var("b", "number", "5"), Test.Var("c", "bool", "true") },
                t.B("var.set", "Target", "a", "Value", "\"[{player.Nickname}{player.CurrentItem.Type}{player.Room.Name}]\""),
                t.B("var.set", "Target", "b", "Value", "player.Health / 0 + 1"),
                t.B("var.set", "Target", "c", "Value", "player.Role == ClassD or player.Health < 5"),
                t.B("var.set", "Target", "player.Health", "Value", "50"),
                t.B("api.call", "Method", "Player.Heal", "On", "player", "$Amount", "5"));
            t.Equal("[]", Test.Value(project, "a"), "text of missing things");
            t.Equal(1d, Test.Value(project, "b"), "number of missing things");
            t.Equal(false, Test.Value(project, "c"), "comparing missing things");
            yield break;
        }

        [ZTest("engine.labapi-call")]
        public static IEnumerator<float> LabApiCall(Test t)
        {
            Player player = t.Dummy();
            yield return Timing.WaitForSeconds(0.5f);
            player.Health = 20f;
            ZProject project = t.Run(player, new[] { Test.Var("given", "Item"), Test.Var("seed") },
                t.B("api.call", "Method", "Player.Heal", "On", "player", "$Amount", "30"),
                Test.Store(t.B("api.call", "Method", "Player.AddItem", "On", "player", "$Item", "Medkit"), "given"),
                t.B("var.set", "Target", "seed", "Value", "Map.Seed"));
            t.Near(50f, player.Health, 0.5f, "healed through LabAPI");
            t.True(player.Items.Any(x => x.Type == ItemType.Medkit), "item given through LabAPI");
            t.True(Test.Value(project, "given") is Item item && item.Type == ItemType.Medkit, "result stored");
            t.Equal((double)Map.Seed, Test.Value(project, "seed"), "static value");
        }

        [ZTest("engine.saved")]
        public static IEnumerator<float> Saved(Test t)
        {
            ZBundle Make()
            {
                ZBundle bundle = t.Bundle("Project.Started", t.B("var.add", "Target", "visits"), t.B("list.add", "List", "places", "Value", "vec(1, 2.5, 3)"));
                bundle.Name = "SavedTest";
                bundle.Variables.Add(Test.Var("visits", "number", "0", false, true));
                bundle.Variables.Add(Test.Var("places", "list:vector", null, false, true));
                bundle.Settings.Add(new ZSettingDef { Name = "price", Type = "number", Default = "12.5" });
                return bundle;
            }

            ZStorage.Delete("SavedTest");
            ZProject first = t.Start(Make());
            t.Equal(1d, Test.Value(first, "visits"), "first visit");
            t.Equal(12.5d, first.Setting("price"), "setting default");
            t.Stop(first);
            ZProject second = t.Start(Make());
            t.Equal(2d, Test.Value(second, "visits"), "kept after a restart");
            t.Equal(2, ((List<object>)Test.Value(second, "places")).Count, "saved list");
            t.Equal(new Vector3(1f, 2.5f, 3f), ((List<object>)Test.Value(second, "places"))[0], "saved position");
            ZStorage.Delete("SavedTest");
            yield break;
        }
    }
}
