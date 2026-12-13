using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using PlayerRoles;
using ProjectMER.Features;
using ProjectMER.Features.Objects;
using RemoteAdmin;
using UnityEngine;
using UserSettings.ServerSpecific;
using VoiceChat;
using ZamertNext.Features;

namespace ZamertNext.ServerTests
{
    public static class CommandsTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        private static IEnumerator<float> InEnglish(IEnumerator<float> steps)
        {
            bool was = ZText.Turkish;
            ZText.Turkish = false;
            try
            {
                while (steps.MoveNext())
                    yield return steps.Current;
            }
            finally
            {
                ZText.Turkish = was;
            }
        }

        private static ZCommandDef Def(string name, bool remoteAdmin = true, bool playerConsole = false, bool serverConsole = false, params ZFieldDef[] inputs)
        {
            ZCommandDef definition = new ZCommandDef { Id = name, Name = name, InRemoteAdmin = remoteAdmin, InPlayerConsole = playerConsole, InServerConsole = serverConsole };
            definition.Inputs.AddRange(inputs);
            return definition;
        }

        private static ZFieldDef Input(string name, string type, bool optional = false, string initial = null)
        {
            return new ZFieldDef { Name = name, Type = type, Optional = optional, Default = initial };
        }

        private static ZBundle Bundle(Test t, string name, ZCommandDef command, params ZBlockDef[] blocks)
        {
            ZBundle bundle = new ZBundle { Name = name, Kind = ZBundle.PackageKind };
            bundle.Commands.Add(command);
            ZScriptDef script = new ZScriptDef { Id = "s", Name = "s", Owners = { "command:" + command.Id } };
            script.Triggers.Add(t.Trigger("Command.Used", blocks));
            bundle.Scripts.Add(script);
            return bundle;
        }

        private static CommandHandler Handler(string where)
        {
            return where == "dot" ? Server.ClientCommandHandler : where == "ra" ? (CommandHandler)Server.RemoteAdminCommandHandler : Server.GameConsoleCommandHandler;
        }

        private static string Say(string where, string name, string words, ICommandSender sender, out bool ok)
        {
            if (!Handler(where).TryGetCommand(name, out ICommand command))
            {
                ok = false;
                return "<no such command>";
            }

            ok = command.Execute(new ArraySegment<string>(words.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)), sender, out string response);
            return response;
        }

        private static string Say(string where, string name, string words, Player player, out bool ok) => Say(where, name, words, new PlayerCommandSender(player.ReferenceHub), out ok);

        private static List<string> RemoteAdminList()
        {
            Array commands = (Array)typeof(QueryProcessor).GetField("_commands", Hidden).GetValue(null);
            List<string> names = new List<string>();
            foreach (object entry in commands)
                names.Add((string)entry.GetType().GetField("Command").GetValue(entry));
            return names;
        }

        private static void ProblemsAre(Test t, params string[] expected)
        {
            foreach (ZLog.Entry problem in ZLog.Recent)
                t.True(expected.Any(x => problem.Message.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0), "unexpected problem: " + problem.Message);
            foreach (string word in expected)
                t.True(ZLog.Recent.Any(x => x.Message.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0), "a problem mentioning '" + word + "' should have been reported");
            ZLog.ClearProblems();
        }

        [ZTest("commands.register")]
        public static IEnumerator<float> Register(Test t) => InEnglish(RegisterSteps(t));

        private static IEnumerator<float> RegisterSteps(Test t)
        {
            ZCommandDef def = Def("ztshop", true, true, false, Input("thing", "item"), Input("amount", "number", true));
            def.Aliases.AddRange(new[] { "ztbuy", "ztbuy", " ", "ztshop" });
            def.Description = "Buy something";
            ZProject project = t.Start(Bundle(t, "RegisterTest", def));

            t.True(Handler("dot").TryGetCommand("ztshop", out ICommand dot), "the player console knows the command");
            t.True(Handler("ra").TryGetCommand("ztshop", out ICommand admin), "the remote admin knows the command");
            t.True(!Handler("console").TryGetCommand("ztshop", out _), "the server console was not ticked");
            t.True(Handler("dot").TryGetCommand("ztbuy", out ICommand byAlias) && ReferenceEquals(byAlias, dot), "an alias leads to the command");
            t.Equal(1, dot.Aliases.Length, "aliases without doubles and without the name itself");
            t.Equal("Buy something", admin.Description, "description");
            string[] usage = ((IUsageProvider)admin).Usage;
            t.True(usage.Length == 2 && usage[0] == "<thing>" && usage[1] == "[amount]", "usage from the inputs: " + string.Join(" ", usage));
            t.True(RemoteAdminList().Contains("ztshop") && RemoteAdminList().Contains("ztbuy"), "the remote admin command list of the game has it");
            t.Equal(2, ZCommands.CommandsOf(project).Count(), "registered commands of the project");

            Player player = t.Dummy("Ayşe");
            yield return Timing.WaitForSeconds(0.5f);
            string answer = Say("dot", "ztshop", "Medkit", player, out bool ok);
            t.True(ok && answer == "Done.", "a command without a script confirms: " + answer);

            t.Stop(project);
            t.True(!Handler("dot").TryGetCommand("ztshop", out _) && !Handler("dot").TryGetCommand("ztbuy", out _), "gone from the player console");
            t.True(!Handler("ra").TryGetCommand("ztshop", out _), "gone from the remote admin");
            t.True(!RemoteAdminList().Contains("ztshop") && !RemoteAdminList().Contains("ztbuy"), "gone from the remote admin command list");
            answer = admin.Execute(new ArraySegment<string>(new[] { "Medkit" }), new PlayerCommandSender(player.ReferenceHub), out string stale) ? "ok" : stale;
            t.True(answer.Contains("not available"), "a command somebody still holds says it is gone: " + answer);
            t.Equal(0, ZCommands.CommandsOf(project).Count(), "nothing registered after the stop");
        }

        [ZTest("commands.clash", ExpectsProblems = true)]
        public static IEnumerator<float> Clash(Test t) => InEnglish(ClashSteps(t));

        private static IEnumerator<float> ClashSteps(Test t)
        {
            Handler("dot").TryGetCommand("help", out ICommand original);
            ZCommandDef taken = Def("help", true, true, false);
            taken.Aliases.Add("ztfree");
            ZCommandDef fine = Def("ztfine", false, true);
            fine.Aliases.Add("hello");
            ZBundle bundle = Bundle(t, "ClashTest", taken);
            bundle.Commands.Add(fine);
            ZProject project = t.Start(bundle);

            Handler("dot").TryGetCommand("help", out ICommand now);
            t.True(ReferenceEquals(original, now), "the command of the game was left alone");
            t.True(Handler("ra").TryGetCommand("help", out ICommand adminHelp) && !(adminHelp is IUsageProvider usage && usage.Usage.Length == 0 && adminHelp.GetType().Name == "ZProjectCommand"), "the admin command help of the game was left alone");
            t.True(!Handler("dot").TryGetCommand("ztfree", out _), "the alias of a command that was not registered is not registered");
            t.True(Handler("dot").TryGetCommand("ztfine", out _), "the next command is registered");
            t.True(Handler("dot").TryGetCommand("hello", out ICommand hello) && hello.GetType().Name != "ZProjectCommand", "an alias that is taken stays with the game");

            ZBundle second = Bundle(t, "ClashTwo", Def("ztfine", false, true));
            ZProject other = t.Start(second);
            t.Equal(1, ZCommands.CommandsOf(project).Count(x => x.Command == "ztfine"), "the first project keeps its command");
            t.Equal(0, ZCommands.CommandsOf(other).Count(), "the second project did not take it over");
            t.Stop(other);
            t.True(Handler("dot").TryGetCommand("ztfine", out _), "stopping the second project does not remove the command of the first");

            ProblemsAre(t, "'help'", "'hello'", "'ztfine'");
            yield break;
        }

        [ZTest("commands.inputs", Timeout = 90f)]
        public static IEnumerator<float> Inputs(Test t) => InEnglish(InputsSteps(t));

        private static IEnumerator<float> InputsSteps(Test t)
        {
            Player admin = t.Dummy("Admin");
            Player ayse = t.Dummy("Ayşe", RoleTypeId.Scientist);
            Player mehmet = t.Dummy("Mehmet");
            yield return Timing.WaitForSeconds(0.5f);

            ZCommandDef def = Def("ztinputs", true, true, false,
                Input("word", "text"), Input("amount", "number"), Input("flag", "bool"), Input("target", "player"), Input("group", "players"),
                Input("thing", "item"), Input("job", "role"), Input("message", "rest", true));
            ZBundle bundle = Bundle(t, "InputsTest", def,
                t.B("var.set", "Target", "vWord", "Value", "word"), t.B("var.set", "Target", "vAmount", "Value", "amount"), t.B("var.set", "Target", "vFlag", "Value", "flag"),
                t.B("var.set", "Target", "vTarget", "Value", "target"), t.B("var.set", "Target", "vGroup", "Value", "group"), t.B("var.set", "Target", "vThing", "Value", "thing"),
                t.B("var.set", "Target", "vJob", "Value", "job"), t.B("var.set", "Target", "vMessage", "Value", "message"),
                t.B("var.set", "Target", "vWho", "Value", "player"), t.B("var.set", "Target", "vTyped", "Value", "arguments"),
                t.B("var.add", "Target", "runs"));
            bundle.Variables.AddRange(new[]
            {
                Test.Var("vWord", "text"), Test.Var("vAmount"), Test.Var("vFlag", "bool"), Test.Var("vTarget", "Player"), Test.Var("vGroup", "list:Player"), Test.Var("vThing", "text"),
                Test.Var("vJob", "enum:RoleTypeId"), Test.Var("vMessage", "text"), Test.Var("vWho", "Player"), Test.Var("vTyped", "text"), Test.Var("runs"),
            });
            ZProject project = t.Start(bundle);

            string answer = Say("ra", "ztinputs", "\"two words\" 2,5 yes mehmet \"Ayşe,Admin\" medkit scientist this is the rest", admin, out bool ok);
            t.True(ok, "the command ran: " + answer);
            t.Equal("two words", Test.Value(project, "vWord"), "quotes keep words together");
            t.Equal(2.5d, Test.Value(project, "vAmount"), "a number with a decimal comma");
            t.Equal(true, Test.Value(project, "vFlag"), "yes");
            t.True(Test.Value(project, "vTarget") == mehmet, "a player by the start of the name");
            List<object> group = (List<object>)Test.Value(project, "vGroup");
            t.True(group.Count == 2 && group.Contains(ayse) && group.Contains(admin), "players separated by commas");
            t.Equal("Medkit", Test.Value(project, "vThing"), "an item in any case becomes the real name");
            t.Equal(RoleTypeId.Scientist, Test.Value(project, "vJob"), "a role");
            t.Equal("this is the rest", Test.Value(project, "vMessage"), "the rest takes everything left");
            t.True(Test.Value(project, "vWho") == admin, "player is who typed it");
            t.True(((string)Test.Value(project, "vTyped")).StartsWith("\"two words\" 2,5", StringComparison.Ordinal), "arguments are everything typed: " + Test.Value(project, "vTyped"));

            Say("ra", "ztinputs", "x 0 off me all Coin Tutorial \"quoted rest\"", ayse, out ok);
            t.Equal(false, Test.Value(project, "vFlag"), "off");
            t.True(Test.Value(project, "vTarget") == ayse, "me is whoever typed it");
            t.True(((List<object>)Test.Value(project, "vGroup")).Count >= 3, "all means everyone");
            t.Equal("quoted rest", Test.Value(project, "vMessage"), "a rest in quotes loses them");

            Say("ra", "ztinputs", "x 1 evet Mehmet Ayşe Coin ClassD", admin, out ok);
            t.Equal(true, Test.Value(project, "vFlag"), "evet");
            t.Equal("", Test.Value(project, "vMessage"), "an optional input that is left out is empty");
            t.Equal(3d, Test.Value(project, "runs"), "three runs");

            ZCommandDef optional = Def("ztoptional", true, false, false, Input("first", "text"), Input("count", "number", true, "7"), Input("friend", "player", true));
            ZBundle optionalBundle = Bundle(t, "OptionalTest", optional, t.B("var.set", "Target", "vCount", "Value", "count"), t.B("var.set", "Target", "vFirst", "Value", "first"), t.B("var.set", "Target", "vFriend", "Value", "friend"));
            optionalBundle.Variables.AddRange(new[] { Test.Var("vCount"), Test.Var("vFirst", "text"), Test.Var("vFriend", "Player") });
            ZProject second = t.Start(optionalBundle);
            Say("ra", "ztoptional", "abc", admin, out ok);
            t.True(ok, "optional inputs may be left out");
            t.Equal(7d, Test.Value(second, "vCount"), "the default of an optional input");
            t.Equal("abc", Test.Value(second, "vFirst"), "the input that was given");
            t.True(Test.Value(second, "vFriend") == null, "an optional player is nobody");
        }

        [ZTest("commands.messages")]
        public static IEnumerator<float> Messages(Test t) => InEnglish(MessagesSteps(t));

        private static IEnumerator<float> MessagesSteps(Test t)
        {
            Player admin = t.Dummy("Admin");
            t.Dummy("Ayşe");
            t.Dummy("Ayhan");
            yield return Timing.WaitForSeconds(0.5f);

            ZCommandDef def = Def("ztmessages", true, false, false, Input("target", "player"), Input("amount", "number"), Input("flag", "bool"), Input("thing", "item"), Input("job", "role"));
            ZProject project = t.Start(Bundle(t, "MessagesTest", def));

            string answer = Say("ra", "ztmessages", "", admin, out bool ok);
            t.True(!ok && answer.Contains("Missing: target") && answer.Contains("ztmessages <target> <amount>"), "a missing input says which and shows the usage: " + answer);
            answer = Say("ra", "ztmessages", "Aysee 1 yes Medkit ClassD", admin, out ok);
            t.True(!ok && answer.Contains("'Aysee'") && answer.Contains("Did you mean 'Ayşe'"), "an unknown player suggests the closest: " + answer);
            answer = Say("ra", "ztmessages", "Ay 1 yes Medkit ClassD", admin, out ok);
            t.True(!ok && answer.Contains("Several players") && answer.Contains("Ayhan"), "an unclear name lists the candidates: " + answer);
            answer = Say("ra", "ztmessages", "Ayşe many yes Medkit ClassD", admin, out ok);
            t.True(!ok && answer.Contains("must be a number") && answer.Contains("'many'"), "a wrong number: " + answer);
            answer = Say("ra", "ztmessages", "Ayşe 1 maybe Medkit ClassD", admin, out ok);
            t.True(!ok && answer.Contains("yes or no"), "a wrong yes/no: " + answer);
            answer = Say("ra", "ztmessages", "Ayşe 1 yes Medkt ClassD", admin, out ok);
            t.True(!ok && answer.Contains("Did you mean 'Medkit'"), "an unknown item suggests the closest: " + answer);
            answer = Say("ra", "ztmessages", "Ayşe 1 yes Medkit Scientst", admin, out ok);
            t.True(!ok && answer.Contains("Did you mean 'Scientist'"), "an unknown role suggests the closest: " + answer);
            answer = Say("ra", "ztmessages", "me 1 yes Medkit ClassD", ServerConsole.Scs, out ok);
            t.True(!ok && answer.Contains("'me' only works for players"), "me in the server console: " + answer);

            bool turkish = ZText.Turkish;
            ZText.Turkish = true;
            try
            {
                answer = Say("ra", "ztmessages", "Aysee 1 yes Medkit ClassD", admin, out ok);
                t.True(!ok && answer.Contains("adında oyuncu yok") && answer.Contains("mı demek istedin"), "a message in Turkish: " + answer);
                answer = Say("ra", "ztmessages", "", admin, out ok);
                t.True(!ok && answer.Contains("Eksik") && answer.Contains("Kullanım"), "a missing input in Turkish: " + answer);
            }
            finally
            {
                ZText.Turkish = turkish;
            }

            foreach (string odd in new[] { "\"", "\"\"\" \"", new string('x', 6000), "ğüşİıÖç 1 yes", "   ", "Ayşe 1e400 yes Medkit ClassD", "Ayşe -0 yes Medkit ClassD", "Ayşe NaN yes Medkit ClassD" })
            {
                answer = Say("ra", "ztmessages", odd, admin, out ok);
                t.True(answer != null, "odd input " + odd.Length + " is answered");
            }

            Player gone = t.Dummy("Gone");
            yield return Timing.WaitForSeconds(0.3f);
            PlayerCommandSender goneSender = new PlayerCommandSender(gone.ReferenceHub);
            NetworkServer.Destroy(gone.GameObject);
            yield return Timing.WaitForSeconds(0.3f);
            answer = Say("ra", "ztmessages", "Ayşe 1 yes Medkit ClassD", goneSender, out ok);
            t.True(!ok && answer.Contains("not available"), "somebody who already left is told off politely: " + answer);
            t.True(project.Running, "the project still runs");
        }

        [ZTest("commands.permission")]
        public static IEnumerator<float> Permission(Test t) => InEnglish(PermissionSteps(t));

        private static IEnumerator<float> PermissionSteps(Test t)
        {
            Player player = t.Dummy("Ayşe");
            Player other = t.Dummy("Mehmet");
            yield return Timing.WaitForSeconds(0.5f);

            ZCommandDef def = Def("ztsecret", true, true, false);
            def.Permission = "ztperm.secret";
            def.Cooldown = 0.6f;
            ZBundle permissionBundle = Bundle(t, "PermissionTest", def, t.B("var.add", "Target", "runs"));
            permissionBundle.Variables.Add(Test.Var("runs"));
            ZProject project = t.Start(permissionBundle);

            string answer = Say("ra", "ztsecret", "", player, out bool ok);
            t.True(!ok && answer.Contains("ztperm.secret"), "no permission, no command: " + answer);
            t.Equal(0d, Test.Value(project, "runs"), "the script did not run");
            answer = Say("ra", "ztsecret", "", ServerConsole.Scs, out ok);
            t.True(ok, "the server console may use it: " + answer);
            t.Equal(1d, Test.Value(project, "runs"), "the script ran");

            yield return Timing.WaitForSeconds(0.7f);
            try
            {
                player.AddPermissions("ztperm.secret");
                answer = Say("ra", "ztsecret", "", player, out ok);
                t.True(ok, "with the permission it works: " + answer);
                answer = Say("ra", "ztsecret", "", player, out ok);
                t.True(!ok && answer.Contains("Wait"), "a cooldown holds the same player back: " + answer);
                answer = Say("ra", "ztsecret", "", other, out ok);
                t.True(ok, "the cooldown is for every player alone (the permission is shared by the default group): " + answer);
            }
            finally
            {
                player.RemovePermissions("ztperm.secret");
            }

            answer = Say("ra", "ztsecret", "", other, out ok);
            t.True(!ok, "the permission is gone again: " + answer);
            yield return Timing.WaitForSeconds(0.7f);
            try
            {
                player.AddPermissions("ztperm.*");
                answer = Say("ra", "ztsecret", "", player, out ok);
                t.True(ok, "a wildcard permission works: " + answer);
            }
            finally
            {
                player.RemovePermissions("ztperm.*");
            }

            t.Equal(4d, Test.Value(project, "runs"), "the script ran every time it was allowed");
        }

        [ZTest("commands.reply", ExpectsProblems = true)]
        public static IEnumerator<float> Reply(Test t) => InEnglish(ReplySteps(t));

        private static IEnumerator<float> ReplySteps(Test t)
        {
            Player player = t.Dummy("Ayşe");
            yield return Timing.WaitForSeconds(0.5f);

            ZCommandDef def = Def("ztreply", true, false, false, Input("thing", "item"), Input("mode", "text", true));
            ZBundle bundle = Bundle(t, "ReplyTest", def,
                Test.With(t.B("flow.if", "Condition", "mode == \"fail\""), t.B("command.reply", "Text", "No {thing} for {player.Nickname}", "Success", "false"), t.B("flow.stop")),
                Test.With(t.B("flow.if", "Condition", "mode == \"twice\""), t.B("command.reply", "Text", "first"), t.B("command.reply", "Text", "second"), t.B("flow.stop")),
                Test.With(t.B("flow.if", "Condition", "mode == \"late\""), t.B("flow.wait", "Seconds", "0.1"), t.B("command.reply", "Text", "too late"), t.B("flow.stop")),
                Test.With(t.B("flow.if", "Condition", "mode == \"silent\""), t.B("flow.stop")),
                t.B("command.reply", "Text", "You bought {thing}."));
            t.Start(bundle);

            string answer = Say("ra", "ztreply", "Coin", player, out bool ok);
            t.True(ok && answer == "You bought Coin.", "the answer of the script: " + answer);
            answer = Say("ra", "ztreply", "Coin fail", player, out ok);
            t.True(!ok && answer == "No Coin for Ayşe", "a failed answer: " + answer);
            answer = Say("ra", "ztreply", "Coin twice", player, out ok);
            t.True(ok && answer == "second", "the last answer wins: " + answer);
            answer = Say("ra", "ztreply", "Coin late", player, out ok);
            t.True(ok && answer == "Done.", "an answer after a wait comes too late and the command confirms: " + answer);
            answer = Say("ra", "ztreply", "Coin silent", player, out ok);
            t.True(ok && answer == "Done.", "no answer, a short confirmation: " + answer);
            yield return Timing.WaitForSeconds(0.3f);
            ProblemsAre(t, "too late");

            ZBundle misplaced = t.Bundle("Signal.Received", t.B("command.reply", "Text", "x"));
            misplaced.Scripts[0].Triggers[0].Args["Name"] = new ZArg("ztmisplaced");
            ZProject project = t.Start(misplaced);
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "ztmisplaced");
            ProblemsAre(t, "only works under");
        }

        [ZTest("commands.console")]
        public static IEnumerator<float> Console(Test t) => InEnglish(ConsoleSteps(t));

        private static IEnumerator<float> ConsoleSteps(Test t)
        {
            ZCommandDef def = Def("ztconsole", false, false, true, Input("n", "number"));
            ZBundle consoleBundle = Bundle(t, "ConsoleTest", def,
                t.B("var.set", "Target", "vWho", "Value", "player"), t.B("var.set", "Target", "vN", "Value", "n"), t.B("command.reply", "Text", "got {n}"));
            consoleBundle.Variables.AddRange(new[] { Test.Var("vWho", "Player"), Test.Var("vN") });
            ZProject project = t.Start(consoleBundle);

            t.True(!Handler("ra").TryGetCommand("ztconsole", out _) && !Handler("dot").TryGetCommand("ztconsole", out _), "only the server console was ticked");
            string answer = ServerConsole.EnterCommand("ztconsole 41");
            t.Equal("got 41", answer, "typed in the server console");
            t.Equal(41d, Test.Value(project, "vN"), "the input arrived");
            t.True(Test.Value(project, "vWho") == null, "nobody typed it when the server did");
            answer = ServerConsole.EnterCommand("ztconsole");
            t.True(answer.Contains("Missing: n"), "a missing input in the server console: " + answer);

            ZProject admin = t.Start(Bundle(t, "ConsoleAdminTest", Def("ztraadmin", true, false, false), t.B("command.reply", "Text", "from admin")));
            t.Equal("from admin", ServerConsole.EnterCommand("/ztraadmin"), "the remote admin command through the server console");
            t.Stop(admin);
            t.Stop(project);
            t.True(ServerConsole.EnterCommand("ztconsole 1").Contains("does not exist"), "after the stop the console does not know it");
            yield break;
        }

        [ZTest("commands.listen")]
        public static IEnumerator<float> Listen(Test t) => InEnglish(ListenSteps(t));

        private static IEnumerator<float> ListenSteps(Test t)
        {
            Player player = t.Dummy("Ayşe");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = new ZBundle { Name = "ListenTest", Kind = ZBundle.PackageKind };
            bundle.Commands.Add(Def("ztone", true));
            bundle.Commands.Add(Def("zttwo", true));
            ZScriptDef script = new ZScriptDef { Id = "s", Name = "s" };
            ZTriggerDef everything = t.Trigger("Command.Used", t.B("var.add", "Target", "all"));
            ZTriggerDef named = t.Trigger("Command.Used", t.B("var.add", "Target", "named"));
            named.Args["Command"] = new ZArg("zttwo");
            script.Triggers.Add(everything);
            script.Triggers.Add(named);
            bundle.Scripts.Add(script);
            bundle.Variables.Add(Test.Var("all"));
            bundle.Variables.Add(Test.Var("named"));
            ZProject project = t.Start(bundle);

            Say("ra", "ztone", "", player, out _);
            Say("ra", "zttwo", "", player, out _);
            Say("ra", "zttwo", "", player, out _);
            t.Equal(3d, Test.Value(project, "all"), "an event without a command hears every command of the project");
            t.Equal(2d, Test.Value(project, "named"), "an event with a command hears only that one");
        }

        [ZTest("commands.words")]
        public static IEnumerator<float> Words(Test t) => InEnglish(WordsSteps(t));

        private static IEnumerator<float> WordsSteps(Test t)
        {
            Player admin = t.Dummy("Admin");
            Player ben = t.Dummy("Ben");
            Player ayse = t.Dummy("Ayşe");
            yield return Timing.WaitForSeconds(0.5f);

            ZCommandDef give = Def("ztwords", true, false, false, Input("who", "players"), Input("thing", "item"));
            ZBundle bundle = Bundle(t, "WordsTest", give, t.B("var.set", "Target", "vWho", "Value", "who"), t.B("var.set", "Target", "vThing", "Value", "thing"));
            bundle.Variables.AddRange(new[] { Test.Var("vWho", "list:Player"), Test.Var("vThing", "text") });
            ZProject project = t.Start(bundle);
            int Count() => ((List<object>)Test.Value(project, "vWho")).Count;

            string answer = Say("ra", "ztwords", "Ayşe, Ben medkit", admin, out bool ok);
            t.True(ok && Count() == 2, "a space after the comma: " + answer);
            answer = Say("ra", "ztwords", "Ayşe ,Ben coin", admin, out ok);
            t.True(ok && Count() == 2, "a space before the comma: " + answer);
            answer = Say("ra", "ztwords", "Ayşe, medkit", admin, out ok);
            t.True(ok && Count() == 1, "a comma before the item is punctuation: " + answer);
            answer = Say("ra", "ztwords", "Ayşe, Benn medkit", admin, out ok);
            t.True(!ok && answer.Contains("no player called 'Benn'"), "a misspelled name after a comma is still a name: " + answer);
            answer = Say("ra", "ztwords", ayse.PlayerId + "." + ben.PlayerId + ". medkit", admin, out ok);
            t.True(ok && Count() == 2, "player numbers as the game writes them: " + answer);
            answer = Say("ra", "ztwords", "Ayşe medkit extra", admin, out ok);
            t.True(!ok && answer.Contains("Too many words") && answer.Contains("ztwords <who> <thing>"), "a word too many: " + answer);
            answer = Say("ra", "ztwords", ", medkit", admin, out ok);
            t.True(!ok && answer.Contains("no player"), "a comma alone names nobody: " + answer);
            answer = Say("ra", "ztwords", "Ayşe Medkit,Coin", admin, out ok);
            t.True(!ok && answer.Contains("is not an item"), "two items are not one: " + answer);
            answer = Say("ra", "ztwords", "Ayşe None", admin, out ok);
            t.True(!ok && answer.Contains("is not an item"), "nothing is not an item: " + answer);

            ZCommandDef who = Def("ztwho", true, false, false, Input("target", "player"), Input("job", "role", true));
            ZBundle whoBundle = Bundle(t, "WhoTest", who, t.B("var.set", "Target", "vTarget", "Value", "target"));
            whoBundle.Variables.Add(Test.Var("vTarget", "Player"));
            ZProject people = t.Start(whoBundle);
            Say("ra", "ztwho", "Ben", admin, out ok);
            t.True(ok && Test.Value(people, "vTarget") == ben, "a player who is called Ben beats the word for yourself");
            Say("ra", "ztwho", "ben", admin, out ok);
            t.True(ok && Test.Value(people, "vTarget") == admin, "written small it means yourself");
            Say("ra", "ztwho", ayse.PlayerId + ".", admin, out ok);
            t.True(ok && Test.Value(people, "vTarget") == ayse, "a player number with a dot");
            answer = Say("ra", "ztwho", "Ayşe ClassD,Scientist", admin, out ok);
            t.True(!ok && answer.Contains("is not a role"), "two roles are not one: " + answer);
            answer = Say("ra", "ztwho", "Ayşe None", admin, out ok);
            t.True(!ok && answer.Contains("is not a role"), "nothing is not a role: " + answer);

            ZBundle kickBundle = Bundle(t, "KickTest", Def("ztkickwords", true, false, false, Input("who", "players"), Input("why", "rest")),
                t.B("var.set", "Target", "vWho", "Value", "who"), t.B("var.set", "Target", "vWhy", "Value", "why"));
            kickBundle.Variables.AddRange(new[] { Test.Var("vWho", "list:Player"), Test.Var("vWhy", "text") });
            ZProject kick = t.Start(kickBundle);
            answer = Say("ra", "ztkickwords", "Ayşe, being rude", admin, out ok);
            t.True(ok && ((List<object>)Test.Value(kick, "vWho")).Count == 1 && (string)Test.Value(kick, "vWhy") == "being rude", "a comma before the next input is punctuation: " + answer);
            answer = Say("ra", "ztkickwords", "Ayşe , Ben, being rude", admin, out ok);
            t.True(ok && ((List<object>)Test.Value(kick, "vWho")).Count == 2 && (string)Test.Value(kick, "vWhy") == "being rude", "names still join before the next input: " + answer);

            ZBundle freeBundle = Bundle(t, "FreeTest", Def("ztfree", true), t.B("var.set", "Target", "typed", "Value", "arguments"));
            freeBundle.Variables.Add(Test.Var("typed", "text"));
            ZProject free = t.Start(freeBundle);
            answer = Say("ra", "ztfree", "anything goes here", admin, out ok);
            t.True(ok, "a command without inputs takes anything: " + answer);
            t.Equal("anything goes here", Test.Value(free, "typed"), "and the script reads it");
        }

        [ZTest("commands.definitions", ExpectsProblems = true)]
        public static IEnumerator<float> Definitions(Test t) => InEnglish(DefinitionsSteps(t));

        private static IEnumerator<float> DefinitionsSteps(Test t)
        {
            ZCommandDef dot = Def(".ztdot", true, true, false, Input("arguments", "text", true), Input("n", "number", true, "abc"));
            dot.Aliases.Add("two words");
            ZBundle bundle = Bundle(t, "DefinitionsTest", dot);
            bundle.Commands.Add(Def("@ztbad", true));
            ZProject project = t.Start(bundle, true);
            t.True(project.Program.Diagnostics.Items.Count == 1 && project.Program.Diagnostics.Items[0].ToString().Contains("two words"), "the alias with a space is pointed out: " + string.Join("; ", project.Program.Diagnostics.Items));

            t.True(Handler("dot").TryGetCommand("ztdot", out _) && Handler("ra").TryGetCommand("ztdot", out _), "a dot written in the name is not part of it");
            t.True(!Handler("ra").TryGetCommand("@ztbad", out _), "a name that could never be typed is left out");
            string answer = Say("ra", "ztdot", "x y", ServerConsole.Scs, out bool ok);
            t.True(!ok && answer.Contains("Use: ztdot [arguments] [n]"), "the usage line uses the name that works: " + answer);
            ProblemsAre(t, "cannot be called 'arguments'", "does not fit its kind", "cannot start with");
            yield break;
        }

        [ZTest("commands.copies", Timeout = 90f)]
        public static IEnumerator<float> Copies(Test t) => InEnglish(CopiesSteps(t));

        private static IEnumerator<float> CopiesSteps(Test t)
        {
            const string name = "ZTestCopies";
            string folder = Path.Combine(ProjectMER.ProjectMER.SchematicsDir, name);
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, name + ".json"), "{\"RootObjectId\":1,\"Blocks\":[{\"Name\":\"Box\",\"ObjectId\":2,\"ParentId\":1,\"Position\":{\"x\":0,\"y\":1,\"z\":0},\"Rotation\":{\"x\":0,\"y\":0,\"z\":0},\"Scale\":{\"x\":1,\"y\":1,\"z\":1},\"BlockType\":1,\"Properties\":{\"PrimitiveType\":3,\"Color\":\"FF0000FF\",\"PrimitiveFlags\":3}}]}");
                ZBundle bundle = Bundle(t, name, Def("ztcopy", true, true), t.B("var.add", "Target", "runs"));
                bundle.Kind = ZBundle.SchematicKind;
                bundle.Variables.Add(Test.Var("runs"));
                File.WriteAllText(Path.Combine(folder, name + ZBundle.SchematicSuffix), bundle.ToJson());
                yield return Timing.WaitForSeconds(2.2f);

                SchematicObject one = ObjectSpawner.SpawnSchematic(name, new Vector3(0f, 1150f, 0f), Vector3.zero);
                t.Own(one.gameObject);
                yield return Timing.WaitForSeconds(0.3f);
                SchematicObject two = ObjectSpawner.SpawnSchematic(name, new Vector3(20f, 1150f, 0f), Vector3.zero);
                t.Own(two.gameObject);
                yield return Timing.WaitForSeconds(0.3f);
                ZProject first = ZNextgen.Projects.FirstOrDefault(x => x.Schematic == one);
                ZProject second = ZNextgen.Projects.FirstOrDefault(x => x.Schematic == two);
                t.True(first != null && second != null, "both copies run");
                if (first == null || second == null)
                    yield break;
                t.Equal(2, ZCommands.CommandsOf(first).Count(), "the first copy offers the command");
                t.Equal(0, ZCommands.CommandsOf(second).Count(), "the second one waits, without a complaint");
                Say("ra", "ztcopy", "", ServerConsole.Scs, out bool ok);
                t.Equal(1d, Test.Value(first, "runs"), "one copy answers");
                t.Equal(0d, Test.Value(second, "runs"), "not both");

                one.Destroy();
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!first.Running && ZCommands.CommandsOf(second).Count() == 2, "when the first copy goes, the next one takes over");
                t.True(RemoteAdminList().Contains("ztcopy"), "also in the remote admin list");
                Say("ra", "ztcopy", "", ServerConsole.Scs, out ok);
                t.Equal(1d, Test.Value(second, "runs"), "and answers");

                SchematicObject three = ObjectSpawner.SpawnSchematic(name, new Vector3(40f, 1150f, 0f), Vector3.zero);
                t.Own(three.gameObject);
                yield return Timing.WaitForSeconds(0.3f);
                string answer = Zamert("reload " + name, ServerConsole.Scs, out ok);
                t.True(ok && answer.Contains("(2 copies)"), "reload by name loads every copy again: " + answer);
                List<ZProject> fresh = ZNextgen.Projects.Where(x => x.Name == name).ToList();
                t.True(fresh.Count == 2 && fresh.Sum(x => ZCommands.CommandsOf(x).Count()) == 2, "the command is registered once after the reload");

                two.Destroy();
                three.Destroy();
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!Handler("ra").TryGetCommand("ztcopy", out _) && !Handler("dot").TryGetCommand("ztcopy", out _), "gone with the last copy");
            }
            finally
            {
                File.Delete(Path.Combine(folder, name + ZBundle.SchematicSuffix));
                File.Delete(Path.Combine(folder, name + ".json"));
            }
        }

        private static readonly MethodInfo SetId = typeof(ServerSpecificSettingBase).GetMethod("SetId", Hidden);

        private static ZMenuDef TestMenu()
        {
            ZMenuDef menu = new ZMenuDef { Id = "main", Title = "ZT Menu", Description = "For the tests" };
            menu.Entries.AddRange(new[]
            {
                new ZMenuEntryDef { Id = "b1", Kind = "button", Label = "ZT button", ButtonText = "Go", HoldSeconds = 0.5f },
                new ZMenuEntryDef { Id = "b2", Kind = "button", Label = "ZT other button" },
                new ZMenuEntryDef { Id = "t1", Kind = "toggle", Label = "ZT toggle", OptionA = "On", OptionB = "Off" },
                new ZMenuEntryDef { Id = "s1", Kind = "slider", Label = "ZT slider", Min = 0, Max = 10, Default = 5, WholeNumbers = true },
                new ZMenuEntryDef { Id = "d1", Kind = "dropdown", Label = "ZT dropdown", Options = { "a", "b", "c" }, DefaultOption = 1 },
                new ZMenuEntryDef { Id = "x1", Kind = "text", Label = "ZT text", Placeholder = "type", CharacterLimit = 10 },
                new ZMenuEntryDef { Id = "k1", Kind = "key", Label = "ZT key", Key = "F" },
                new ZMenuEntryDef { Id = "k2", Kind = "key", Label = "ZT spectator key", Key = "G", AllowSpectators = true },
                new ZMenuEntryDef { Kind = "label", Label = "ZT label" },
            });
            return menu;
        }

        private static ZBundle MenuBundle(Test t, string name, ZMenuDef menu)
        {
            ZBundle bundle = new ZBundle { Name = name, Kind = ZBundle.PackageKind };
            bundle.Menus.Add(menu);
            ZScriptDef script = new ZScriptDef { Id = "s", Name = "s", Owners = { "menu:" + menu.Id } };
            ZTriggerDef pressed = t.Trigger("Menu.Pressed", t.B("var.add", "Target", "pressed"), t.B("var.set", "Target", "lastEntry", "Value", "entry"), t.B("var.set", "Target", "who", "Value", "player"));
            pressed.Args["Entry"] = new ZArg("b1");
            ZTriggerDef anyPressed = t.Trigger("Menu.Pressed", t.B("var.add", "Target", "anyPressed"));
            ZTriggerDef changed = t.Trigger("Menu.Changed",
                t.B("var.add", "Target", "changes"), t.B("var.set", "Target", "lastEntry", "Value", "entry"), t.B("var.set", "Target", "vNumber", "Value", "number"),
                t.B("var.set", "Target", "vText", "Value", "text"), t.B("var.set", "Target", "vYes", "Value", "isOn"), t.B("var.set", "Target", "who", "Value", "player"));
            ZTriggerDef keyDown = t.Trigger("Key.Pressed", t.B("var.add", "Target", "keyDown"), t.B("var.set", "Target", "lastEntry", "Value", "entry"));
            ZTriggerDef keyUp = t.Trigger("Key.Released", t.B("var.add", "Target", "keyUp"));
            ZTriggerDef sliderOnly = t.Trigger("Menu.Changed", t.B("var.add", "Target", "sliderChanges"));
            sliderOnly.Args["Entry"] = new ZArg("s1");
            script.Triggers.AddRange(new[] { pressed, anyPressed, changed, keyDown, keyUp, sliderOnly });
            bundle.Scripts.Add(script);
            bundle.Variables.AddRange(new[]
            {
                Test.Var("pressed"), Test.Var("anyPressed"), Test.Var("changes"), Test.Var("keyDown"), Test.Var("keyUp"), Test.Var("sliderChanges"), Test.Var("vNumber"),
                Test.Var("lastEntry", "text"), Test.Var("vText", "text"), Test.Var("vYes", "bool"), Test.Var("who", "Player"),
            });
            return bundle;
        }

        private static ServerSpecificSettingBase Defined(string label) => ServerSpecificSettingsSync.DefinedSettings.FirstOrDefault(x => x.Label == label);

        private static void Feed(Player player, string label, Action<NetworkWriter> write)
        {
            ServerSpecificSettingBase definition = Defined(label);
            ServerSpecificSettingBase setting = ServerSpecificSettingsSync.CreateInstance(definition.GetType());
            SetId.Invoke(setting, new object[] { (int?)definition.SettingId, null });
            setting.ApplyDefaultValues();
            using (NetworkWriterPooled writer = NetworkWriterPool.Get())
            {
                write(writer);
                using (NetworkReaderPooled reader = NetworkReaderPool.Get(writer.ToArraySegment()))
                    setting.DeserializeValue(reader);
            }

            Action<ReferenceHub, ServerSpecificSettingBase> received = (Action<ReferenceHub, ServerSpecificSettingBase>)typeof(ServerSpecificSettingsSync).GetField("ServerOnSettingValueReceived", Hidden).GetValue(null);
            received(player.ReferenceHub, setting);
        }

        private static void Toggle(Player player, bool second) => Feed(player, "ZT toggle", w => w.WriteBool(second));

        private static void Slider(Player player, float value, bool dragging = false) => Feed(player, "ZT slider", w =>
        {
            w.WriteFloat(value);
            w.WriteBool(dragging);
        });

        private static void Drop(Player player, byte index) => Feed(player, "ZT dropdown", w => w.WriteByte(index));

        private static void Type(Player player, string text) => Feed(player, "ZT text", w => w.WriteString(text));

        private static void Key(Player player, string label, bool pressed) => Feed(player, label, w => w.WriteBool(pressed));

        [ZTest("menus.build")]
        public static IEnumerator<float> MenuBuild(Test t) => InEnglish(MenuBuildSteps(t));

        private static IEnumerator<float> MenuBuildSteps(Test t)
        {
            ServerSpecificSettingBase[] before = ServerSpecificSettingsSync.DefinedSettings ?? new ServerSpecificSettingBase[0];
            ZProject project = t.Start(MenuBundle(t, "MenuBuildTest", TestMenu()));
            yield return Timing.WaitForSeconds(0.3f);

            ServerSpecificSettingBase[] after = ServerSpecificSettingsSync.DefinedSettings;
            t.True(before.All(x => after.Contains(x)), "everything that was there is still there, " + before.Length + " entries");
            t.Equal(before.Length + 10, after.Length, "a header and nine entries were added");
            t.True(after.OfType<SSGroupHeader>().Any(x => x.Label == "ZT Menu" && x.HintDescription == "For the tests"), "a headline with the title of the menu");
            SSButton button = (SSButton)Defined("ZT button");
            t.True(button.ButtonText == "Go" && Mathf.Approximately(button.HoldTimeSeconds, 0.5f), "button");
            SSTwoButtonsSetting toggle = (SSTwoButtonsSetting)Defined("ZT toggle");
            t.True(toggle.OptionA == "On" && toggle.OptionB == "Off" && !toggle.DefaultIsB, "toggle");
            SSSliderSetting slider = (SSSliderSetting)Defined("ZT slider");
            t.True(slider.MinValue == 0f && slider.MaxValue == 10f && slider.DefaultValue == 5f && slider.Integer, "slider");
            SSDropdownSetting dropdown = (SSDropdownSetting)Defined("ZT dropdown");
            t.True(dropdown.Options.SequenceEqual(new[] { "a", "b", "c" }) && dropdown.DefaultOptionIndex == 1, "dropdown");
            SSKeybindSetting key = (SSKeybindSetting)Defined("ZT key");
            t.True(key.SuggestedKey == KeyCode.F && !key.AllowSpectatorTrigger, "key");
            t.True(((SSKeybindSetting)Defined("ZT spectator key")).AllowSpectatorTrigger, "key for spectators");
            t.True(Defined("ZT text") != null && Defined("ZT label") != null, "text and label");
            t.True(after.Select(x => x.SettingId).Distinct().Count() == after.Length, "every id is different");

            Dictionary<string, int> ids = after.Where(x => x.Label != null && x.Label.StartsWith("ZT", StringComparison.Ordinal)).ToDictionary(x => x.Label + x.GetType().Name, x => x.SettingId);
            ZProject twin = t.Start(MenuBundle(t, "MenuBuildTwin", TestMenu()));
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(before.Length + 20, ServerSpecificSettingsSync.DefinedSettings.Length, "a second project with the same ids");
            t.True(ServerSpecificSettingsSync.DefinedSettings.Select(x => x.SettingId).Distinct().Count() == before.Length + 20, "the ids of two projects never meet");

            t.Stop(twin);
            t.Stop(project);
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(before.Length, ServerSpecificSettingsSync.DefinedSettings.Length, "everything is gone after the stop");
            t.True(before.All(x => ServerSpecificSettingsSync.DefinedSettings.Contains(x)), "the entries of others are untouched");

            ZProject again = t.Start(MenuBundle(t, "MenuBuildTest", TestMenu()));
            yield return Timing.WaitForSeconds(0.2f);
            Dictionary<string, int> idsAgain = ServerSpecificSettingsSync.DefinedSettings.Where(x => x.Label != null && x.Label.StartsWith("ZT", StringComparison.Ordinal)).ToDictionary(x => x.Label + x.GetType().Name, x => x.SettingId);
            t.True(ids.Count == idsAgain.Count && ids.All(x => idsAgain.TryGetValue(x.Key, out int id) && id == x.Value), "the ids are the same after starting again");
            t.True(again.Running, "running");

            ServerSpecificSettingsSync.DefinedSettings = before;
            yield return Timing.WaitForSeconds(5.5f);
            t.True(Defined("ZT toggle") != null, "entries that another plugin wiped come back");

            global::ZAMERT.Config config = global::ZAMERT.ZAMERTPlugin.Singleton.Config;
            bool disabled = config.DisableSSS;
            t.Stop(again);
            config.DisableSSS = true;
            try
            {
                ZProject off = t.Start(MenuBundle(t, "MenuOffTest", TestMenu()));
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal(before.Length, ServerSpecificSettingsSync.DefinedSettings.Length, "DisableSSS keeps the menu out");
                t.Stop(off);
            }
            finally
            {
                config.DisableSSS = disabled;
            }
        }

        [ZTest("menus.events", Timeout = 120f)]
        public static IEnumerator<float> MenuEvents(Test t) => InEnglish(MenuEventsSteps(t));

        private static IEnumerator<float> MenuEventsSteps(Test t)
        {
            Player player = t.Dummy("Ayşe");
            Player other = t.Dummy("Mehmet");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle menuBundle = MenuBundle(t, "MenuEventsTest", TestMenu());
            ZScriptDef reader = new ZScriptDef { Id = "r", Name = "r" };
            ZTriggerDef ask = t.Trigger("Signal.Received",
                t.B("var.set", "Target", "n1", "Value", "menuNumber(player, \"t1\")"), t.B("var.set", "Target", "n2", "Value", "menuNumber(player, \"s1\")"), t.B("var.set", "Target", "n3", "Value", "menuNumber(player, \"d1\")"),
                t.B("var.set", "Target", "t1", "Value", "menuText(player, \"d1\")"), t.B("var.set", "Target", "y1", "Value", "menuYes(player, \"t1\")"), t.B("var.set", "Target", "t2", "Value", "menuText(player, \"t1\")"),
                t.B("var.set", "Target", "t3", "Value", "menuText(player, \"x1\")"), t.B("var.set", "Target", "n4", "Value", "menuNumber(player, \"s1\")"),
                t.B("var.set", "Target", "y2", "Value", "menuYes(player, \"k1\")"));
            ask.Args["Name"] = new ZArg("ztread");
            reader.Triggers.Add(ask);
            menuBundle.Scripts.Add(reader);
            menuBundle.Variables.AddRange(new[] { Test.Var("n1"), Test.Var("n2"), Test.Var("n3"), Test.Var("n4"), Test.Var("t1", "text"), Test.Var("t2", "text"), Test.Var("t3", "text"), Test.Var("y1", "bool"), Test.Var("y2", "bool") });
            ZProject project = t.Start(menuBundle);
            yield return Timing.WaitForSeconds(0.3f);

            void Read(Player who) => ZSignalEvent.Instance.Fire(x => x.Project == project && ZNames.Same(x.ArgText("Name"), "ztread"), "signal", "ztread", "player", who);
            Read(player);
            t.Equal(1d, Test.Value(project, "n1"), "a toggle starts on its first choice");
            t.Equal(5d, Test.Value(project, "n2"), "a slider starts at its default");
            t.Equal(1d, Test.Value(project, "n3"), "a dropdown starts at its default");
            t.Equal("b", Test.Value(project, "t1"), "the text of the dropdown default");
            t.Equal("On", Test.Value(project, "t2"), "the text of the toggle default");
            t.Equal(true, Test.Value(project, "y1"), "a toggle on its first choice is yes");

            Toggle(player, true);
            Slider(player, 7f);
            Drop(player, 2);
            Type(player, "old");
            Key(player, "ZT key", false);
            t.Equal(0d, Test.Value(project, "changes"), "values from joining are not changes");
            t.Equal(0d, Test.Value(project, "keyUp"), "a key that is not held is not released");

            Toggle(player, true);
            Slider(player, 7f);
            t.Equal(0d, Test.Value(project, "changes"), "the same value again is no change");

            Toggle(player, false);
            t.Equal(1d, Test.Value(project, "changes"), "a toggle changed");
            t.Equal("t1", Test.Value(project, "lastEntry"), "which entry");
            t.Equal(1d, Test.Value(project, "vNumber"), "number of a toggle");
            t.Equal("On", Test.Value(project, "vText"), "text of a toggle");
            t.Equal(true, Test.Value(project, "vYes"), "yes of a toggle");
            t.True(Test.Value(project, "who") == player, "who changed it");

            Slider(player, 3.4f, true);
            t.Equal(1d, Test.Value(project, "changes"), "a slider that is still dragged says nothing yet");
            Slider(player, 3.4f);
            t.Equal(2d, Test.Value(project, "changes"), "a slider that was let go");
            t.Equal(3d, Test.Value(project, "vNumber"), "whole numbers are rounded");
            t.Equal(1d, Test.Value(project, "sliderChanges"), "the script of one entry hears only that entry");
            Slider(player, 99f);
            t.Equal(10d, Test.Value(project, "vNumber"), "the highest value is the limit");
            Slider(player, -5f);
            t.Equal(0d, Test.Value(project, "vNumber"), "the lowest value is the limit");
            t.Equal(false, Test.Value(project, "vYes"), "a slider at zero is no");

            Drop(player, 0);
            t.Equal("d1", Test.Value(project, "lastEntry"), "dropdown entry");
            t.Equal(0d, Test.Value(project, "vNumber"), "dropdown position");
            t.Equal("a", Test.Value(project, "vText"), "dropdown text");
            t.Equal(false, Test.Value(project, "vYes"), "the first choice is no");
            Drop(player, 200);
            t.Equal(2d, Test.Value(project, "vNumber"), "a position that does not exist ends at the last one");

            Type(player, "12");
            t.Equal("x1", Test.Value(project, "lastEntry"), "text entry");
            t.Equal(12d, Test.Value(project, "vNumber"), "a text read as number");
            t.Equal(true, Test.Value(project, "vYes"), "text is not empty");
            Type(player, "");
            t.Equal(false, Test.Value(project, "vYes"), "empty text");
            double changes = (double)Test.Value(project, "changes");

            Read(player);
            t.Equal(2d, Test.Value(project, "n3"), "menuNumber follows what the player chose");
            t.Equal("c", Test.Value(project, "t1"), "menuText follows what the player chose");
            t.Equal(1d, Test.Value(project, "n1"), "menuNumber of the toggle");
            t.Equal(0d, Test.Value(project, "n4"), "menuNumber of the slider");
            t.Equal("", Test.Value(project, "t3"), "menuText of the empty text");
            Read(other);
            t.Equal(5d, Test.Value(project, "n2"), "somebody else still has the default");

            Toggle(other, true);
            t.Equal(changes, Test.Value(project, "changes"), "the first value of somebody else is theirs from joining");
            Toggle(other, false);
            t.Equal(changes + 1d, Test.Value(project, "changes"), "a change of somebody else");
            t.True(Test.Value(project, "who") == other, "who");

            Feed(player, "ZT button", w => { });
            Feed(player, "ZT button", w => { });
            Feed(other, "ZT other button", w => { });
            t.Equal(2d, Test.Value(project, "pressed"), "the script of a button hears only that button");
            t.Equal(3d, Test.Value(project, "anyPressed"), "the script without a button hears all of them");

            Key(player, "ZT key", true);
            t.Equal(1d, Test.Value(project, "keyDown"), "key pressed");
            t.Equal("k1", Test.Value(project, "lastEntry"), "key entry");
            Key(player, "ZT key", true);
            t.Equal(1d, Test.Value(project, "keyDown"), "a held key does not press again");
            Key(player, "ZT key", false);
            t.Equal(1d, Test.Value(project, "keyUp"), "key released");

            player.Kill();
            yield return Timing.WaitForSeconds(0.3f);
            Key(player, "ZT key", true);
            t.Equal(1d, Test.Value(project, "keyDown"), "a dead player cannot use a key that does not allow spectators");
            Key(player, "ZT key", false);
            Key(player, "ZT spectator key", true);
            t.Equal(2d, Test.Value(project, "keyDown"), "a key that allows spectators works for the dead");
            Key(player, "ZT spectator key", false);

            Action<ReferenceHub, ServerSpecificSettingBase> received = (Action<ReferenceHub, ServerSpecificSettingBase>)typeof(ServerSpecificSettingsSync).GetField("ServerOnSettingValueReceived", Hidden).GetValue(null);
            received(player.ReferenceHub, new SSButton(123456789, "nobody", "x"));
            received(player.ReferenceHub, null);
            received(null, Defined("ZT button"));
            received(player.ReferenceHub, new SSButton(Defined("ZT toggle").SettingId, "wrong kind", "x"));
            t.Equal(3d, Test.Value(project, "anyPressed"), "unknown or mistyped entries are ignored");

            Player late = t.Dummy("Late");
            yield return Timing.WaitForSeconds(0.5f);
            double before = (double)Test.Value(project, "changes");
            Toggle(late, true);
            t.Equal(before, Test.Value(project, "changes"), "a player who joins later starts quietly");
            NetworkServer.Destroy(late.GameObject);
            yield return Timing.WaitForSeconds(0.3f);

            Player dragger = t.Dummy("Dragger");
            yield return Timing.WaitForSeconds(0.5f);
            before = (double)Test.Value(project, "changes");
            Slider(dragger, 7f, true);
            Slider(dragger, 8f);
            t.Equal(before + 1d, Test.Value(project, "changes"), "a slider dragged right after joining is a change");
            t.Equal(8d, Test.Value(project, "vNumber"), "the value it was let go at");

            double down = (double)Test.Value(project, "keyDown");
            double up = (double)Test.Value(project, "keyUp");
            Key(other, "ZT key", true);
            Read(other);
            t.True((bool)Test.Value(project, "y2"), "menuYes says a held key is held");
            other.Kill();
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(up + 1d, Test.Value(project, "keyUp"), "dying lets the key go");
            Read(other);
            t.True(!(bool)Test.Value(project, "y2"), "and it is not held any more");
            Key(other, "ZT key", false);
            t.Equal(up + 1d, Test.Value(project, "keyUp"), "only once");
            other.SetRole(RoleTypeId.ClassD, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            yield return Timing.WaitForSeconds(0.3f);
            Key(other, "ZT key", true);
            t.Equal(down + 2d, Test.Value(project, "keyDown"), "after respawning the key works again");

            t.Stop(project);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Defined("ZT toggle") == null, "removed when the project stops");
        }

        [ZTest("menus.initial", Timeout = 60f)]
        public static IEnumerator<float> MenuInitial(Test t) => InEnglish(MenuInitialSteps(t));

        private static IEnumerator<float> MenuInitialSteps(Test t)
        {
            Player player = t.Dummy("Ayşe");
            yield return Timing.WaitForSeconds(0.5f);
            float seconds = ZMenus.InitialSeconds;
            ZMenus.InitialSeconds = 0.2f;
            ZProject project;
            try
            {
                project = t.Start(MenuBundle(t, "MenuInitialTest", TestMenu()));
                yield return Timing.WaitForSeconds(0.7f);
                Toggle(player, true);
            }
            finally
            {
                ZMenus.InitialSeconds = seconds;
            }

            t.Equal(1d, Test.Value(project, "changes"), "a value that arrives long after the menu was sent is a change, also when it is the first");
            Toggle(player, true);
            t.Equal(1d, Test.Value(project, "changes"), "and it is not told twice");
        }

        [ZTest("menus.defaults")]
        public static IEnumerator<float> MenuDefaults(Test t) => InEnglish(MenuDefaultsSteps(t));

        private static IEnumerator<float> MenuDefaultsSteps(Test t)
        {
            ZBundle bundle = new ZBundle { Name = "MenuDefaultsTest", Kind = ZBundle.PackageKind };
            bundle.Menus.Add(new ZMenuDef { Id = "one", Title = "ZT one", Entries = { new ZMenuEntryDef { Id = "s", Kind = "slider", Label = "ZT first", Max = 10, Default = 1 } } });
            bundle.Menus.Add(new ZMenuDef
            {
                Id = "two", Title = "ZT two", Entries =
                {
                    new ZMenuEntryDef { Id = "s", Kind = "slider", Label = "ZT second", Max = 10, Default = 2.6f, WholeNumbers = true },
                    new ZMenuEntryDef { Id = "d", Kind = "dropdown", Label = "ZT choice", Options = { "x", "y" }, DefaultOption = 9 },
                },
            });
            foreach (string owner in new[] { "two", "none" })
            {
                ZScriptDef script = new ZScriptDef { Id = owner, Name = owner };
                if (owner != "none")
                    script.Owners.Add("menu:" + owner);
                ZTriggerDef ask = t.Trigger("Signal.Received", t.B("var.set", "Target", "n_" + owner, "Value", "menuNumber(player, \"s\")"), t.B("var.set", "Target", "c_" + owner, "Value", "menuText(player, \"d\")"));
                ask.Args["Name"] = new ZArg("ztdefaults");
                script.Triggers.Add(ask);
                bundle.Scripts.Add(script);
                bundle.Variables.AddRange(new[] { Test.Var("n_" + owner), Test.Var("c_" + owner, "text") });
            }

            global::ZAMERT.Config config = global::ZAMERT.ZAMERTPlugin.Singleton.Config;
            bool disabled = config.DisableSSS;
            foreach (bool off in new[] { false, true })
            {
                ZProject project;
                config.DisableSSS = off;
                try
                {
                    project = t.Start(bundle);
                }
                finally
                {
                    config.DisableSSS = disabled;
                }

                Run("ztdefaults", project);
                string menu = off ? ", with the menu switched off" : string.Empty;
                t.Equal(3d, Test.Value(project, "n_two"), "the script of a menu reads its own entry, rounded" + menu);
                t.Equal(1d, Test.Value(project, "n_none"), "a script of no menu reads the first one" + menu);
                t.Equal("y", Test.Value(project, "c_two"), "a start position past the end is the last one" + menu);
                t.Stop(project);
            }

            yield break;
        }

        [ZTest("menus.options", ExpectsProblems = true)]
        public static IEnumerator<float> MenuOptions(Test t) => InEnglish(MenuOptionsSteps(t));

        private static IEnumerator<float> MenuOptionsSteps(Test t)
        {
            ZBundle bundle = new ZBundle { Name = "MenuOptionsTest", Kind = ZBundle.PackageKind };
            bundle.Menus.Add(new ZMenuDef
            {
                Id = "big", Title = "ZT big", Entries =
                {
                    new ZMenuEntryDef { Id = "many", Kind = "dropdown", Label = "ZT many", Options = Enumerable.Range(0, 300).Select(x => "o" + x).ToList() },
                    new ZMenuEntryDef { Id = "bad", Kind = "key", Label = "ZT bad key", Key = "NotAKey" },
                    new ZMenuEntryDef { Id = "none", Kind = "key", Label = "ZT empty key", Key = "" },
                    new ZMenuEntryDef { Id = "long", Kind = "text", Label = "ZT long text", CharacterLimit = 900 },
                },
            });
            t.Start(bundle);
            yield return Timing.WaitForSeconds(0.3f);

            t.Equal(255, ((SSDropdownSetting)Defined("ZT many")).Options.Length, "a list is cut at what the game can send");
            t.Equal(KeyCode.None.ToString(), ((SSKeybindSetting)Defined("ZT bad key")).SuggestedKey.ToString(), "an unknown key becomes none");
            t.Equal(KeyCode.None.ToString(), ((SSKeybindSetting)Defined("ZT empty key")).SuggestedKey.ToString(), "an empty key is none");
            t.Equal(900, ((SSPlaintextSetting)Defined("ZT long text")).CharacterLimit, "the text limit of the editor is kept");
            ProblemsAre(t, "255", "is not a key");
        }

        private static void Run(string signal, ZProject project, Player player = null) => ZSignalEvent.Instance.Fire(x => x.Project == project && ZNames.Same(x.ArgText("Name"), signal), "signal", signal, "player", player);

        private static ZProject Blocks(Test t, string signal, ZVariableDef[] variables, params ZBlockDef[] blocks)
        {
            ZBundle bundle = t.Bundle("Signal.Received", blocks);
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg(signal);
            bundle.Variables.AddRange(variables);
            return t.Start(bundle);
        }

        [ZTest("server.command", ExpectsProblems = true)]
        public static IEnumerator<float> RunCommand(Test t) => InEnglish(RunCommandSteps(t));

        private static IEnumerator<float> RunCommandSteps(Test t)
        {
            ZCommandDef admin = Def("ztping", true);
            ZCommandDef console = Def("ztpong", false, false, true, Input("word", "text"));
            ZBundle target = Bundle(t, "PingTest", admin, t.B("command.reply", "Text", "pong"));
            target.Commands.Add(console);
            ZScriptDef script = new ZScriptDef { Id = "s2", Name = "s2", Owners = { "command:ztpong" } };
            script.Triggers.Add(t.Trigger("Command.Used", t.B("command.reply", "Text", "pong {word}")));
            target.Scripts.Add(script);
            t.Start(target);

            ZProject project = Blocks(t, "ztrun", new[] { Test.Var("a", "text"), Test.Var("b", "text"), Test.Var("c", "text"), Test.Var("d", "text") },
                Test.Store(t.B("server.command", "Command", "/ztping"), "a"),
                Test.Store(t.B("server.command", "Command", "ztpong {\"x\" + \"y\"}", "TypedIn", "console"), "b"),
                Test.Store(t.B("server.command", "Command", "zamert help"), "c"),
                Test.Store(t.B("server.command", "Command", "ztpong sample", "TypedIn", "admin"), "d"));
            Run("ztrun", project);
            t.Equal("pong", Test.Value(project, "a"), "the answer of an admin command can be stored");
            t.Equal("pong xy", Test.Value(project, "b"), "a command typed in the server console, with a value in it");
            t.True(((string)Test.Value(project, "c")).Contains("status"), "a command of the game itself");
            t.True(((string)Test.Value(project, "d")).Contains("Unknown command"), "the console command is not an admin command: " + Test.Value(project, "d"));

            ZProject blocked = Blocks(t, "ztblocked", new[] { Test.Var("a", "text"), Test.Var("n") },
                Test.Store(t.B("server.command", "Command", "!verify"), "a"), Test.Store(t.B("server.command", "Command", ".something"), "a"), Test.Store(t.B("server.command", "Command", "@hello"), "a"),
                t.B("var.set", "Target", "n", "Value", "1"));
            Run("ztblocked", blocked);
            t.Equal(1d, Test.Value(blocked, "n"), "the script went on");
            t.Equal("", Test.Value(blocked, "a"), "commands to the central servers, the player console and the chat are not run");
            ProblemsAre(t, "are not allowed here");

            bool allowed = ZNextgen.Settings.AllowServerCommands;
            ZNextgen.Settings.AllowServerCommands = false;
            try
            {
                ZProject off = Blocks(t, "ztoff", new[] { Test.Var("a", "text") }, Test.Store(t.B("server.command", "Command", "ztping"), "a"));
                Run("ztoff", off);
                t.Equal("", Test.Value(off, "a"), "the config switch keeps the command from running");
                ProblemsAre(t, "does not allow");
            }
            finally
            {
                ZNextgen.Settings.AllowServerCommands = allowed;
            }

            yield break;
        }

        private static ZProject OneBlock(Test t, string signal, ZBlockDef block) => Blocks(t, signal, new ZVariableDef[0], block);

        [ZTest("server.moderation", ExpectsProblems = true)]
        public static IEnumerator<float> Moderation(Test t) => InEnglish(ModerationSteps(t));

        private static IEnumerator<float> ModerationSteps(Test t)
        {
            Player talker = t.Dummy("Talker");
            Player kicked = t.Dummy("Kicked");
            Player banned = t.Dummy("Banned");
            Player npc = t.Dummy("Npc");
            Player spared = t.Dummy("Spared");
            yield return Timing.WaitForSeconds(0.5f);

            ZProject mute = OneBlock(t, "ztmute", t.B("moderation.mute", "Players", "[player]"));
            ZProject unmute = OneBlock(t, "ztunmute", t.B("moderation.unmute", "Players", "[player]"));
            ZProject kick = OneBlock(t, "ztkick", t.B("moderation.kick", "Players", "[player]", "Reason", "ğ {player.Nickname}"));
            ZProject ban = OneBlock(t, "ztban", t.B("moderation.ban", "Players", "[player]", "Minutes", "30", "Reason", "test"));

            Run("ztmute", mute, talker);
            t.True(talker.IsMuted, "mute: nobody hears the player");
            Run("ztunmute", unmute, talker);
            t.True(!talker.IsMuted, "unmute: the player speaks again");

            Func<Player, bool> before = ZPlayers.NpcCheck;
            ZPlayers.NpcCheck = x => x == npc;
            try
            {
                Run("ztkick", kick, npc);
                Run("ztban", ban, npc);
                Run("ztmute", mute, npc);
                Run("ztkick", kick, ServerHost());
                Run("ztkick", kick, null);
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!npc.IsDestroyed && !npc.IsMuted, "players of the map (NPCs) are left alone");
                t.True(!ServerHost().IsDestroyed, "the server itself is left alone");
            }
            finally
            {
                ZPlayers.NpcCheck = before;
            }

            int bans = BanHandler.GetBans(BanHandler.BanType.UserId).Count;
            Run("ztkick", kick, kicked);
            Run("ztban", ban, banned);
            yield return Timing.WaitForSeconds(0.4f);
            t.True(kicked.IsDestroyed, "kick removes the player");
            t.True(banned.IsDestroyed, "a ban removes the player");
            t.Equal(bans, BanHandler.GetBans(BanHandler.BanType.UserId).Count, "a dummy does not end up in the ban list");

            bool allowed = ZNextgen.Settings.AllowModeration;
            ZNextgen.Settings.AllowModeration = false;
            try
            {
                Run("ztkick", kick, spared);
                Run("ztban", ban, spared);
                Run("ztmute", mute, spared);
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!spared.IsDestroyed && !spared.IsMuted, "the config switch keeps moderation from running");
            }
            finally
            {
                ZNextgen.Settings.AllowModeration = allowed;
            }

            ProblemsAre(t, "does not allow");
        }

        [ZTest("server.adminmute")]
        public static IEnumerator<float> AdminMute(Test t) => InEnglish(AdminMuteSteps(t));

        private static IEnumerator<float> AdminMuteSteps(Test t)
        {
            Player talker = t.Dummy("Talker");
            yield return Timing.WaitForSeconds(0.5f);
            ZProject unmute = OneBlock(t, "ztunmute", t.B("moderation.unmute", "Players", "[player]"));
            try
            {
                VoiceChatMutes.IssueLocalMute(talker.UserId);
                talker.Mute(true);
                Run("ztunmute", unmute, talker);
                t.True(talker.IsMuted, "a mute of the server's admins stays");
            }
            finally
            {
                VoiceChatMutes.RevokeLocalMute(talker.UserId);
            }

            talker.Mute(true);
            Run("ztunmute", unmute, talker);
            t.True(!talker.IsMuted, "a mute by a script is lifted");
        }

        private static Player ServerHost() => Server.Host;

        [ZTest("server.misc")]
        public static IEnumerator<float> Misc(Test t) => InEnglish(MiscSteps(t));

        private static IEnumerator<float> MiscSteps(Test t)
        {
            bool friendly = Server.FriendlyFire;
            try
            {
                ZProject project = Blocks(t, "ztff", new ZVariableDef[0], t.B("server.friendlyfire", "Enabled", "true"), t.B("server.adminchat", "Text", "hello admins"), t.B("server.adminchat", "Text", "  "));
                Server.FriendlyFire = false;
                Run("ztff", project);
                t.True(Server.FriendlyFire, "friendly fire is on");

                ZProject off = Blocks(t, "ztffoff", new ZVariableDef[0], t.B("server.friendlyfire", "Enabled", "false"));
                Run("ztffoff", off);
                t.True(!Server.FriendlyFire, "friendly fire is off");

                t.Stop(off);
                t.Stop(project);
                Server.FriendlyFire = false;
                ZProject one = Blocks(t, "ztffone", new ZVariableDef[0], t.B("server.friendlyfire", "Enabled", "true"));
                ZProject two = Blocks(t, "ztfftwo", new ZVariableDef[0], t.B("server.friendlyfire", "Enabled", "true"));
                Run("ztffone", one);
                Run("ztfftwo", two);
                t.Stop(one);
                t.True(Server.FriendlyFire, "still on while another project keeps it on");
                t.Stop(two);
                t.True(!Server.FriendlyFire, "back to how it was");

                ZProject owner = Blocks(t, "ztffowner", new ZVariableDef[0], t.B("server.friendlyfire", "Enabled", "false"));
                Run("ztffowner", owner);
                Server.FriendlyFire = true;
                t.Stop(owner);
                t.True(Server.FriendlyFire, "a change of the server owner is left alone");
            }
            finally
            {
                Server.FriendlyFire = friendly;
            }

            yield break;
        }

        private sealed class Hook : IDisposable
        {
            private readonly TcpListener _tcp;
            public readonly string Url;
            public volatile string Method;
            public volatile string Body;
            public volatile string ContentType;
            public volatile bool SaysLength;
            public int Hits;
            public int Status = 200;
            public string Answer = string.Empty;
            public int DelayMilliseconds;

            public Hook()
            {
                _tcp = new TcpListener(IPAddress.Loopback, 0);
                _tcp.Start();
                Url = "http://127.0.0.1:" + ((IPEndPoint)_tcp.LocalEndpoint).Port + "/hook";
                _tcp.BeginAcceptTcpClient(Accept, null);
            }

            private void Accept(IAsyncResult result)
            {
                TcpClient client;
                try
                {
                    client = _tcp.EndAcceptTcpClient(result);
                    _tcp.BeginAcceptTcpClient(Accept, null);
                }
                catch (Exception)
                {
                    return;
                }

                ThreadPool.QueueUserWorkItem(_ => Serve(client));
            }

            private void Serve(TcpClient client)
            {
                try
                {
                    using (client)
                    using (NetworkStream stream = client.GetStream())
                    {
                        List<byte> bytes = new List<byte>();
                        int header = -1;
                        int length = 0;
                        bool says = false;
                        byte[] buffer = new byte[4096];
                        while (true)
                        {
                            int read = stream.Read(buffer, 0, buffer.Length);
                            if (read <= 0)
                                break;
                            bytes.AddRange(buffer.Take(read));
                            string text = Encoding.UTF8.GetString(bytes.ToArray());
                            header = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                            if (header < 0)
                                continue;
                            string head = text.Substring(0, header);
                            foreach (string line in head.Split(new[] { "\r\n" }, StringSplitOptions.None))
                            {
                                if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                {
                                    length = int.Parse(line.Substring(15).Trim());
                                    says = true;
                                }
                                if (line.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase))
                                    ContentType = line.Substring(13).Trim();
                            }

                            Method = head.Split(' ')[0];
                            if (bytes.Count - (Encoding.UTF8.GetByteCount(head) + 4) >= length)
                                break;
                        }

                        Body = Encoding.UTF8.GetString(bytes.Skip(Encoding.UTF8.GetByteCount(Encoding.UTF8.GetString(bytes.ToArray()).Substring(0, header)) + 4).ToArray());
                        SaysLength = says;
                        Interlocked.Increment(ref Hits);
                        Thread.Sleep(DelayMilliseconds);
                        byte[] answer = Encoding.UTF8.GetBytes(Answer);
                        byte[] head2 = Encoding.ASCII.GetBytes("HTTP/1.1 " + Status + " X\r\nContent-Type: application/json\r\nContent-Length: " + answer.Length + "\r\nConnection: close\r\n\r\n");
                        stream.Write(head2, 0, head2.Length);
                        stream.Write(answer, 0, answer.Length);
                    }
                }
                catch (Exception)
                {
                }
            }

            public void Dispose() => _tcp.Stop();
        }

        private static readonly FieldInfo PlainHttp = typeof(ZNextgen).Assembly.GetType("ZamertNext.Library.ServerActions").GetField("AllowPlainHttp", Hidden);

        [ZTest("server.web", ExpectsProblems = true, Timeout = 90f)]
        public static IEnumerator<float> Web(Test t) => InEnglish(WebSteps(t));

        private static IEnumerator<float> WebSteps(Test t)
        {
            bool allowed = ZNextgen.Settings.AllowWebRequests;
            Hook hook = new Hook();
            try
            {
                ZBundle bundle = t.Bundle("Signal.Received",
                    t.B("web.request", "Url", hook.Url, "Body", "{{\"a\": 1, \"name\": \"{player.Nickname}\"}}", "AnswerSignal", "ztanswer", "Player", "player"),
                    t.B("var.set", "Target", "reached", "Value", "true"));
                bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("ztweb");
                ZScriptDef listener = new ZScriptDef { Id = "l", Name = "l" };
                ZTriggerDef answered = t.Trigger("Signal.Received", t.B("var.set", "Target", "answer", "Value", "value"), t.B("var.set", "Target", "who", "Value", "player"), t.B("var.add", "Target", "got"));
                answered.Args["Name"] = new ZArg("ztanswer");
                listener.Triggers.Add(answered);
                bundle.Scripts.Add(listener);
                bundle.Variables.AddRange(new[] { Test.Var("answer", "text"), Test.Var("who", "Player"), Test.Var("reached", "bool"), Test.Var("got") });
                ZProject project = t.Start(bundle);

                Player player = t.Dummy("Ayşe");
                yield return Timing.WaitForSeconds(0.5f);

                ZNextgen.Settings.AllowWebRequests = false;
                PlainHttp.SetValue(null, true);
                Run("ztweb", project, player);
                yield return Timing.WaitForSeconds(0.5f);
                t.Equal(0, hook.Hits, "the config switch keeps the web request from being sent");
                ProblemsAre(t, "does not allow");

                ZNextgen.Settings.AllowWebRequests = true;
                hook.Answer = "{\"ok\":true}";
                hook.DelayMilliseconds = 600;
                float start = Time.realtimeSinceStartup;
                Run("ztweb", project, player);
                t.True(Time.realtimeSinceStartup - start < 0.3f, "sending does not wait for the answer");
                t.Equal(true, Test.Value(project, "reached"), "the script went on at once");
                t.Equal(0d, Test.Value(project, "got"), "the answer is not there yet");
                yield return Timing.WaitForSeconds(1.5f);
                t.Equal(1, hook.Hits, "the request arrived");
                t.Equal("POST", hook.Method, "method");
                t.True(hook.ContentType != null && hook.ContentType.Contains("application/json"), "content type: " + hook.ContentType);
                t.Equal("{\"a\": 1, \"name\": \"Ayşe\"}", hook.Body, "body with the value put in");
                t.Equal(1d, Test.Value(project, "got"), "the answer started the signal");
                t.Equal("{\"ok\":true}", Test.Value(project, "answer"), "the answer is the value of the signal");
                t.True(Test.Value(project, "who") == player, "the player was sent along");

                hook.Status = 500;
                hook.DelayMilliseconds = 0;
                Run("ztweb", project, player);
                yield return Timing.WaitForSeconds(1f);
                t.Equal(1d, Test.Value(project, "got"), "no signal for a failed request");
                ProblemsAre(t, "failed");

                ZProject wrong = null;
                foreach (string url in new[] { "https://127.0.0.1/x", "https://localhost/x", "https://192.168.1.5/x", "https://10.0.0.1/x", "https://[::1]/x", "https://[::]/x", "https://100.64.0.1/x", "ftp://example.com/x", "not an address", "http://example.com/x" })
                {
                    PlainHttp.SetValue(null, false);
                    ZLog.ClearProblems();
                    ZProject one = Blocks(t, "ztwrong", new ZVariableDef[0], t.B("web.request", "Url", url, "Body", "{{}}"));
                    Run("ztwrong", one, player);
                    wrong = one;
                    t.True(ZLog.Recent.Count == 1, "refused: " + url);
                    t.Stop(one);
                }

                t.True(wrong != null, "addresses that are not https or lie inside the network are refused");
                ZLog.ClearProblems();
                PlainHttp.SetValue(null, true);
                int hits = hook.Hits;
                ZProject json = Blocks(t, "ztjson", new ZVariableDef[0], t.B("web.request", "Url", hook.Url, "Body", "this is {{ not json"));
                Run("ztjson", json, player);
                yield return Timing.WaitForSeconds(0.4f);
                t.Equal(hits, hook.Hits, "text that is not JSON is not sent");
                ProblemsAre(t, "not valid JSON");

                hook.Status = 200;
                ZProject get = Blocks(t, "ztget", new ZVariableDef[0], t.B("web.request", "Url", hook.Url, "Body", "{{\"x\":1}}", "Method", "get"));
                Run("ztget", get, player);
                yield return Timing.WaitForSeconds(0.6f);
                t.Equal("GET", hook.Method, "ask");
                t.Equal("", hook.Body, "nothing is sent along with a question");
                ZProject put = Blocks(t, "ztput", new ZVariableDef[0], t.B("web.request", "Url", hook.Url, "Body", "{{\"x\":1}}", "Method", "put"));
                Run("ztput", put, player);
                yield return Timing.WaitForSeconds(0.6f);
                t.Equal("PUT", hook.Method, "replace");
                ZProject bare = Blocks(t, "ztbare", new ZVariableDef[0], t.B("web.request", "Url", hook.Url));
                Run("ztbare", bare, player);
                yield return Timing.WaitForSeconds(0.6f);
                t.True(hook.Method == "POST" && hook.Body.Length == 0 && hook.SaysLength, "sending nothing still says how long it is: " + hook.Method);

                ZProject discord = Blocks(t, "ztdiscord", new ZVariableDef[0], t.B("web.discord", "Webhook", hook.Url, "Message", "@everyone hello {player.Nickname}", "Username", "ZT bot"));
                Run("ztdiscord", discord, player);
                yield return Timing.WaitForSeconds(0.6f);
                Newtonsoft.Json.Linq.JObject sent = Newtonsoft.Json.Linq.JObject.Parse(hook.Body);
                t.Equal("@everyone hello Ayşe", (string)sent["content"], "discord content");
                t.Equal("ZT bot", (string)sent["username"], "discord name");
                t.Equal(0, ((Newtonsoft.Json.Linq.JArray)sent["allowed_mentions"]["parse"]).Count, "nobody is pinged");
                string tooLong = new string('x', 3000);
                ZProject cut = Blocks(t, "ztcut", new ZVariableDef[0], t.B("web.discord", "Webhook", hook.Url, "Message", tooLong));
                Run("ztcut", cut, player);
                yield return Timing.WaitForSeconds(0.6f);
                t.Equal(2000, ((string)Newtonsoft.Json.Linq.JObject.Parse(hook.Body)["content"]).Length, "a long message is cut at 2000 characters");

                PlainHttp.SetValue(null, false);
                ZProject notDiscord = Blocks(t, "ztnotdiscord", new ZVariableDef[0], t.B("web.discord", "Webhook", "https://example.com/api/webhooks/1/2", "Message", "x"));
                Run("ztnotdiscord", notDiscord, player);
                ProblemsAre(t, "not a Discord webhook");

                MethodInfo isWebhook = typeof(ZNextgen).Assembly.GetType("ZamertNext.Library.ServerActions").GetMethod("IsDiscordWebhook", Hidden);
                bool Webhook(string url) => (bool)isWebhook.Invoke(null, new object[] { new Uri(url) });
                t.True(Webhook("https://discord.com/api/webhooks/1/a") && Webhook("https://ptb.discord.com/api/v10/webhooks/1/a") && Webhook("https://discordapp.com/api/webhooks/1/a"), "webhook addresses");
                t.True(!Webhook("https://discord.com/api/users/1") && !Webhook("https://discord.com.evil.net/api/webhooks/1/a") && !Webhook("https://evildiscord.com/api/webhooks/1/a"), "not webhook addresses");

                PlainHttp.SetValue(null, true);
                hits = hook.Hits;
                ZProject empty = Blocks(t, "ztempty", new ZVariableDef[0], t.B("web.discord", "Webhook", hook.Url, "Message", "{\"\"}"));
                Run("ztempty", empty, player);
                yield return Timing.WaitForSeconds(0.4f);
                t.Equal(hits, hook.Hits, "an empty message sends nothing");
                double got = (double)Test.Value(project, "got");
                hook.Status = 302;
                Run("ztweb", project, player);
                yield return Timing.WaitForSeconds(1f);
                t.Equal(got, Test.Value(project, "got"), "no signal for a redirect");
                ProblemsAre(t, "302");
                hook.Status = 200;

                Player quoted = t.Dummy("Say \"hi\" \\o/");
                yield return Timing.WaitForSeconds(0.5f);
                ZProject escaped = Blocks(t, "ztescaped", new ZVariableDef[0], t.B("web.request", "Url", hook.Url, "Body", "{{\"name\": \"{jsonText(player.Nickname)}\"}}"));
                Run("ztescaped", escaped, quoted);
                yield return Timing.WaitForSeconds(0.6f);
                t.Equal(quoted.Nickname, (string)Newtonsoft.Json.Linq.JObject.Parse(hook.Body)["name"], "quotes and backslashes arrive as they are");

                PlainHttp.SetValue(null, true);
                hook.DelayMilliseconds = 1500;
                ZProject flood = Blocks(t, "ztflood", new ZVariableDef[0], t.B("web.request", "Url", hook.Url, "Body", "{{}}"));
                for (int i = 0; i < 20; i++)
                    Run("ztflood", flood, player);
                ProblemsAre(t, "Too many web requests");
                yield return Timing.WaitForSeconds(2.5f);
            }
            finally
            {
                PlainHttp.SetValue(null, false);
                ZNextgen.Settings.AllowWebRequests = allowed;
                hook.Dispose();
            }
        }

        private static string Zamert(string words, ICommandSender sender, out bool ok) => Say("ra", "zamert", words, sender, out ok);

        private static string Zamert(string words, Player player, out bool ok) => Say("ra", "zamert", words, player, out ok);

        [ZTest("zamertcommand.basics", ExpectsProblems = true)]
        public static IEnumerator<float> AdminBasics(Test t) => InEnglish(AdminBasicsSteps(t));

        private static IEnumerator<float> AdminBasicsSteps(Test t)
        {
            Player admin = t.Dummy("Admin");
            yield return Timing.WaitForSeconds(0.5f);
            ICommandSender console = ServerConsole.Scs;

            t.True(Handler("ra").TryGetCommand("zamert", out ICommand ra) && Handler("console").TryGetCommand("zamert", out ICommand typed) && Handler("ra").TryGetCommand("zm", out _), "found in the remote admin, the server console and by its alias");

            string answer = Zamert("", console, out bool ok);
            t.True(ok && answer.StartsWith("ZAMERT ", StringComparison.Ordinal) && answer.Contains("Nextgen:"), "no sub-command is the status: " + answer);
            t.True(answer.Contains("schematics") && answer.Contains("round vars"), "what the status said before is still there: " + answer);
            answer = Zamert("help", console, out ok);
            foreach (string sub in new[] { "status", "packages", "reload", "errors", "trace", "vars", "signal", "give", "role", "items", "roles", "catalog", "data", "prefabs", "audio" })
                t.True(answer.Contains("  " + sub), "help lists " + sub);
            answer = Zamert("statu", console, out ok);
            t.True(!ok && answer.Contains("Did you mean 'status'"), "a typo suggests the sub-command: " + answer);
            answer = ServerConsole.EnterCommand("zamert status");
            t.True(answer != null && answer.StartsWith("ZAMERT ", StringComparison.Ordinal), "typed into the server console: " + answer);

            ZProject project = t.Start(new ZBundle { Name = "AdminProject", Kind = ZBundle.PackageKind, Version = "1.2", Scripts = { new ZScriptDef { Id = "s", Name = "s" } }, Variables = { Test.Var("count", "number", "4"), Test.Var("savedA", "number", null, false, true), Test.Var("savedB", "number", null, false, true) } });
            answer = Zamert("status", console, out ok);
            t.True(answer.Contains("packages"), "status counts packages: " + answer);
            answer = Zamert("packages", admin, out ok);
            t.True(ok && answer.Contains("Packages in"), "packages: " + answer);

            ZVariableDef count = project.Bundle.Variables[0];
            project.Variables.Write(count, null, null, 9d, out _);
            answer = Zamert("vars AdminProject", admin, out ok);
            t.True(ok && answer.Contains("count = 9"), "variables of a project: " + answer);
            answer = Zamert("vars AdminProjct", admin, out ok);
            t.True(!ok && answer.Contains("Did you mean 'AdminProject'"), "an unknown project suggests the closest: " + answer);
            t.True(Zamert("vars", admin, out ok).Contains("AdminProject:") && ok, "variables of everything");

            ZProject broken = Blocks(t, "ztbroken", new ZVariableDef[0], t.B("command.reply", "Text", "x"));
            Run("ztbroken", broken);
            answer = Zamert("errors", admin, out ok);
            t.True(ok && answer.Contains("only works under"), "errors lists problems: " + answer);
            answer = Zamert("errors clear", admin, out ok);
            t.True(!ok && answer.Contains("zamert.errors"), "clearing needs the permission: " + answer);
            t.True(ZLog.Recent.Count == 1, "so nothing was cleared");
            answer = Zamert("errors clear", console, out ok);
            t.True(ok && ZLog.Recent.Count == 0, "the server console clears: " + answer);
            t.True(Zamert("errors", admin, out ok).Contains("No problems"), "no problems");

            bool tracing = ZNextgen.Tracing;
            t.True(!Zamert("trace on", admin, out ok).Contains("Tracing is on") && !ZNextgen.Tracing, "tracing needs the permission");
            Zamert("trace on", console, out ok);
            t.True(ZNextgen.Tracing, "trace on");
            Zamert("trace off", console, out ok);
            t.True(!ZNextgen.Tracing, "trace off");
            answer = Zamert("trace maybe", console, out ok);
            t.True(!ok && answer.Contains("on|off"), "trace needs on or off: " + answer);
            ZNextgen.Tracing = tracing;

            ZBundle listener = t.Bundle("Signal.Received", t.B("var.set", "Target", "who", "Value", "player"), t.B("var.set", "Target", "name", "Value", "signal"));
            listener.Scripts[0].Triggers[0].Args["Name"] = new ZArg("ztadmin");
            listener.Variables.AddRange(new[] { Test.Var("who", "Player"), Test.Var("name", "text") });
            ZProject heard = t.Start(listener);
            answer = Zamert("signal ztadmin admin", console, out ok);
            t.True(ok && Test.Value(heard, "who") == admin && ZValues.ToText(Test.Value(heard, "name")) == "ztadmin", "a signal with a player: " + answer);
            answer = Zamert("signal", console, out ok);
            t.True(!ok && answer.Contains("Missing: name"), "a signal needs a name: " + answer);

            t.True(Zamert("items", admin, out ok).Contains("custom items") && ok, "items");
            t.True(Zamert("roles", admin, out ok).Contains("custom roles") && ok, "roles");
            answer = Zamert("catalog", admin, out ok);
            t.True(ok && answer.Contains("zamert-catalog.json"), "catalog: " + answer);
            answer = Zamert("prefabs Pickup", admin, out ok);
            t.True(ok && answer.Contains("network prefabs"), "prefabs: " + answer);
            t.True(!Zamert("audio", admin, out ok).Contains("Cleared"), "audio needs the permission");
            t.True(Zamert("audio", console, out ok).Contains("Cleared") && ok, "audio");

            project.Variables.Write(project.Bundle.Variables[1], null, null, 5d, out _);
            project.Variables.Write(project.Bundle.Variables[2], null, null, 6d, out _);
            answer = Zamert("data delete AdminProject " + admin.UserId, admin, out ok);
            t.True(!ok && answer.Contains("zamert.data"), "deleting needs the permission: " + answer);
            answer = Zamert("data delete AdminProject someone", console, out ok);
            t.True(ok && answer.Contains("Deleted 0 saved values"), "nothing of somebody who has nothing: " + answer);
            answer = Zamert("data delete AdminProject", console, out ok);
            t.True(ok && answer.Contains("Deleted 2 saved values"), "saved values deleted: " + answer);
            answer = Zamert("data delete Nothing", console, out ok);
            t.True(!ok && answer.Contains("no saved data"), "unknown project: " + answer);
            answer = Zamert("data", console, out ok);
            t.True(!ok && answer.Contains("Use:"), "usage: " + answer);

            answer = Zamert("data delete AdminProject 76561198000000001", console, out ok);
            t.True(ok && answer.Contains("76561198000000001@steam"), "a bare Steam number gets its ending: " + answer);
            answer = Zamert("data", admin, out ok);
            t.True(!ok && answer.Contains("Use:"), "looking at the usage needs no permission: " + answer);
            answer = Zamert("trace", admin, out ok);
            t.True(!ok && answer.Contains("on|off"), "asking whether tracing is on needs no permission: " + answer);

            answer = Zamert("reload NoSuchProject", console, out ok);
            t.True(!ok && answer.Contains("no running project"), "reload of an unknown project: " + answer);
            answer = Zamert("reload AdminProject", console, out ok);
            t.True(!ok && answer.Contains("not loaded from a file") && project.Running, "a project without a file is not thrown away: " + answer);

            ZText.Turkish = true;
            try
            {
                answer = Zamert("help", console, out ok);
                t.True(answer.Contains("  audio") && answer.EndsWith("izni gerekir.", StringComparison.Ordinal), "help in Turkish, not cut off: " + answer.Length);
                t.True(Zamert("status", console, out ok).Contains("raunt"), "status in Turkish");
                t.True(Zamert("audio", console, out ok).Contains("bellekten"), "audio in Turkish");
            }
            finally
            {
                ZText.Turkish = false;
            }

            ZLog.ClearProblems();
        }

        [ZTest("zamertcommand.reload", ExpectsProblems = true, Timeout = 90f)]
        public static IEnumerator<float> AdminReload(Test t) => InEnglish(AdminReloadSteps(t));

        private static IEnumerator<float> AdminReloadSteps(Test t)
        {
            string file = Path.Combine(ZPaths.Packages, "ZtReload.json");
            ZBundle bundle = new ZBundle { Name = "ZtReload", Kind = ZBundle.PackageKind, Version = "7", Variables = { Test.Var("n", "number", "1") } };
            ICommandSender console = ServerConsole.Scs;
            try
            {
                File.WriteAllText(file, bundle.ToJson());
                bool ok;
                string answer = Zamert("reload", console, out ok);
                t.True(ok && answer.Contains("again"), "reload everything: " + answer);
                ZProject project = ZNextgen.Projects.FirstOrDefault(x => x.Name == "ZtReload");
                t.True(project != null && project.Running, "the package runs after the reload");
                t.True(Zamert("packages", console, out ok).Contains("ZtReload v7"), "the package is listed with its version");

                bundle.Version = "8";
                File.WriteAllText(file, bundle.ToJson());
                File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(5));
                answer = Zamert("reload ZtReload", console, out ok);
                t.True(ok && answer.Contains("'ZtReload'"), "reload one: " + answer);
                yield return Timing.WaitForSeconds(0.3f);
                ZProject fresh = ZNextgen.Projects.FirstOrDefault(x => x.Name == "ZtReload");
                t.True(fresh != null && fresh != project && fresh.Bundle.Version == "8", "the new file is what runs now");
            }
            finally
            {
                File.Delete(file);
                ZNextgen.LoadPackages();
            }

            ZLog.ClearProblems();
            yield return Timing.WaitForSeconds(0.2f);
            t.True(!ZNextgen.Projects.Any(x => x.Name == "ZtReload"), "the package is gone after its file was removed");
        }

        [ZTest("zamertcommand.players", ExpectsProblems = true)]
        public static IEnumerator<float> AdminPlayers(Test t) => InEnglish(AdminPlayersSteps(t));

        private static IEnumerator<float> AdminPlayersSteps(Test t)
        {
            if (ZPlayers.All().Count == 0)
            {
                string nobody = Zamert("give all Coin", ServerConsole.Scs, out bool found);
                t.True(!found && nobody.Contains("Nobody is on the server"), "give with nobody there: " + nobody);
            }

            Player admin = t.Dummy("Admin");
            Player ayse = t.Dummy("Ayşe");
            Player dead = t.Dummy("Dead");
            yield return Timing.WaitForSeconds(0.5f);
            dead.Kill();
            yield return Timing.WaitForSeconds(0.3f);
            ICommandSender console = ServerConsole.Scs;

            int medkits = ayse.Items.Count(x => x.Type == ItemType.Medkit);
            string answer = Zamert("give Ayşe Medkit", admin, out bool ok);
            t.True(!ok && answer.Contains("zamert.give") && ayse.Items.Count(x => x.Type == ItemType.Medkit) == medkits, "giving needs the permission: " + answer);
            answer = Zamert("give Ayşe Medkit", console, out ok);
            t.True(ok && ayse.Items.Count(x => x.Type == ItemType.Medkit) == medkits + 1, "the server console gives an item: " + answer);
            try
            {
                admin.AddPermissions("zamert.give");
                answer = Zamert("give Ayşe Medkit", admin, out ok);
                t.True(ok && ayse.Items.Count(x => x.Type == ItemType.Medkit) == medkits + 2, "with the permission it works: " + answer);
                answer = Zamert("role Ayşe Scientist", admin, out ok);
                t.True(!ok && ayse.Role == RoleTypeId.ClassD, "another sub-command needs its own permission: " + answer);
            }
            finally
            {
                admin.RemovePermissions("zamert.give");
            }

            try
            {
                admin.AddPermissions("zamert.*");
                answer = Zamert("role Ayşe Scientist", admin, out ok);
                t.True(ok && ayse.Role == RoleTypeId.Scientist, "zamert.* allows everything: " + answer);
            }
            finally
            {
                admin.RemovePermissions("zamert.*");
            }

            answer = Zamert("give Ayşe Medkt", console, out ok);
            t.True(!ok && answer.Contains("Did you mean 'Medkit'"), "an unknown item: " + answer);
            answer = Zamert("give Nobody Medkit", console, out ok);
            t.True(!ok && answer.Contains("no player called 'Nobody'"), "an unknown player: " + answer);
            answer = Zamert("give Dead Medkit", console, out ok);
            t.True(!ok && answer.Contains("cannot get it now"), "a dead player gets nothing: " + answer);
            answer = Zamert("give all Coin", console, out ok);
            t.True(!ok && ayse.Items.Any(x => x.Type == ItemType.Coin), "all players, one of them cannot: " + answer);
            answer = Zamert("give Ayşe Ammo556x45", console, out ok);
            t.True(ok, "ammo counts as given: " + answer);
            answer = Zamert("role Ayşe ClassX", console, out ok);
            t.True(!ok && answer.Contains("is not a role"), "an unknown role: " + answer);
            answer = Zamert("give Ayşe", console, out ok);
            t.True(!ok && answer.Contains("Missing: item") && answer.Contains("zamert give <player> <item>"), "a missing item shows the usage: " + answer);

            ZLog.ClearProblems();
        }
    }
}
