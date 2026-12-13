using System;
using System.Collections.Generic;
using System.Linq;
using ZamertNext.Studio;

namespace ZamertNext.Tests
{
    internal static class StudioTests
    {
        private static readonly ZCatalog Catalog = Sample.Catalog();

        public static void Conditions()
        {
            foreach (string text in new[]
            {
                "player.Role == ClassD", "player.Role == ClassD and player.Health < 50", "player.IsAlive or score >= 3 or not attacker.IsAlive",
                "player.Role in [ClassD, Scientist]", "player.Role not in [ClassD]", "names contains \"a\"", "distance(player, attacker) < 5 and (score + 1) * 2 > 3",
            })
            {
                ZConditionModel model = ZConditionModel.TryParse(text);
                Check.True(model != null, "rows for " + text);
                if (model == null)
                    continue;
                Check.Equal(text, model.ToString(), "round trip");
                Check.True(Sample.Bind(model.ToString(), ZType.Bool, out ZDiagnostics diagnostics) != null, "still valid: " + string.Join("|", diagnostics.Items));
            }

            foreach (string text in new[] { "score > 1 and (player.IsAlive or attacker.IsAlive)", "score > 1 ? true : false", "score >", "not (score > 1)" })
                Check.True(ZConditionModel.TryParse(text) == null, "stays a formula: " + text);
            ZConditionModel empty = ZConditionModel.TryParse("");
            Check.True(empty != null && empty.Rows.Count == 0 && empty.ToString() == "", "empty");
            foreach (KeyValuePair<string, int> pair in new Dictionary<string, int> { { "true", 0 }, { "score > 1 and true", 1 }, { "score > 1 or false", 1 } })
            {
                ZConditionModel blank = ZConditionModel.TryParse(pair.Key);
                Check.True(blank.Rows[pair.Value].IsBlank && blank.Rows.Count(x => x.IsBlank) == 1, "a blank line in " + pair.Key);
                Check.Equal(pair.Key, blank.ToString(), "blank lines are kept");
            }

            foreach (string text in new[] { "false", "score > 1 or true", "score > 1 and false" })
                Check.True(ZConditionModel.TryParse(text).Rows.All(x => !x.IsBlank) && ZConditionModel.TryParse(text).ToString() == text, "meant as written: " + text);
            ZConditionModel switched = ZConditionModel.TryParse("score > 1 and true");
            switched.Any = true;
            Check.Equal("score > 1 or false", switched.ToString(), "a blank line never decides");
            empty.Rows.Add(new ZConditionRow { Left = "player.IsAlive", Operator = ZConditionRow.IsFalse });
            empty.Rows.Add(new ZConditionRow { Left = "score", Operator = ">", Right = "3" });
            empty.Any = true;
            Check.Equal("not player.IsAlive or score > 3", empty.ToString(), "built from rows");
        }

        public static void Fields()
        {
            ZParamDef number = new ZParamDef { Name = "n", Type = "number" };
            Check.Equal(ZWidget.Number, ZFieldModel.WidgetOf(number, Catalog));
            Check.True(ZFieldModel.FitsSimple(ZWidget.Number, number, "1.5", Catalog) && !ZFieldModel.FitsSimple(ZWidget.Number, number, "score", Catalog), "number field");
            Check.Equal("1.5", ZFieldModel.Number(1.5f));
            Check.Equal("0.1", ZFieldModel.Number(0.1f));
            Check.Equal("vec(1, -2.5, 0)", ZFieldModel.Vector(1, -2.5, 0));
            Check.True(ZFieldModel.TryVector("vec(1, -2.5, 0)", out double x, out double y, out double z) && x == 1 && y == -2.5 && z == 0, "vector");
            Check.True(!ZFieldModel.TryVector("vec(1, score, 0)", out _, out _, out _), "vector with a formula");
            Check.Equal("#FF0000", ZFieldModel.Color(1, 0, 0, 1));
            Check.Equal("#FF000080", ZFieldModel.Color(1, 0, 0, 0.5f));
            ZParamDef flags = new ZParamDef { Name = "f", Type = "enum:DoorPermissionFlags" };
            Check.Equal(ZWidget.Flags, ZFieldModel.WidgetOf(flags, Catalog));
            Check.True(ZFieldModel.TryFlags("[Checkpoints, Intercom]", Catalog.FindEnum("DoorPermissionFlags"), out List<string> values) && values.Count == 2, "flags");
            Check.Equal("[Checkpoints, Intercom]", ZFieldModel.Flags(values));
            Check.Equal("Checkpoints", ZFieldModel.Flags(new[] { "Checkpoints" }));
            Check.Equal(ZWidget.Players, ZFieldModel.WidgetOf(new ZParamDef { Name = "p", Type = "list:Player" }, Catalog));
            Check.True(ZFieldModel.PlayerChoices(Sample.Scope(), true).Any(c => c.Value == "attacker"), "attacker is offered");
            Check.True(ZFieldModel.PlayerChoices(new ZScope(), true).All(c => c.Value != "player"), "no player, no choice");
        }

        public static void Menu()
        {
            List<ZValueChoice> roles = ZValueMenu.Build(Catalog, Sample.Scope(), ZType.Enum("RoleTypeId"));
            Check.True(roles.Any(x => x.Insert == "ClassD" && x.Fits) && roles.Any(x => x.Insert == "player.Role" && x.Fits), "roles");
            Check.True(roles.All(x => x.Insert != "player.Health"), "only things that fit");
            List<ZValueChoice> all = ZValueMenu.Build(Catalog, Sample.Scope(), ZType.Any);
            foreach (ZValueChoice choice in all.Where(x => !x.IsFunction))
                Check.True(Sample.Bind(choice.Insert, ZType.Any, out ZDiagnostics diagnostics) != null, choice.Path + " inserts " + choice.Insert + ": " + string.Join("|", diagnostics.Items));
            Check.True(all.Any(x => x.Insert == "player.CurrentItem.Type") && all.Any(x => x.Insert == "Round.IsStarted") && all.Any(x => x.Insert == "money"), "deep members");
            Check.True(all.All(x => x.Path.Split('/').All(p => p.Length > 0)), "no empty steps");
            Check.True(all.Any(x => x.Insert == "player.CurrentItem.Levels" && x.Path.Contains("only KeycardItem")), "what only a keycard has");
            foreach (ZValueChoice target in ZValueMenu.Targets(Catalog, Sample.Scope(), false))
                Check.True(new ZBinder(Catalog, Sample.Scope(), new ZDiagnostics(), new ZPlace()).Target(target.Insert) != null, "can be set: " + target.Insert);
            Check.True(ZValueMenu.Targets(Catalog, Sample.Scope(), true).Single().Insert == "names", "lists only");
        }

        public static void InsertedCalls()
        {
            ZCatalog shipped = ZCatalog.FromJson(System.IO.File.ReadAllText(System.IO.Path.Combine(Repository(), "Tools", "Nextgen", "Catalog", "zamert-catalog.json")));
            foreach (bool onObject in new[] { true, false })
            {
                ZScope scope = new ZScope();
                if (onObject)
                {
                    scope.Declare(new ZSymbol { Name = "player", Type = ZType.Player, Kind = ZSymbolKind.Event });
                    scope.Declare(new ZSymbol { Name = "this", Type = ZType.SceneObject, Kind = ZSymbolKind.Event });
                }

                foreach (ZValueChoice choice in ZValueMenu.Build(shipped, scope, ZType.Any).Where(x => x.IsFunction))
                {
                    if (!onObject && choice.Insert.StartsWith("player.", StringComparison.Ordinal))
                        continue;
                    foreach (string text in choice.Ask == null ? new[] { choice.Insert } : new[] { choice.Insert, choice.Complete(choice.Ask.StartsWith("enum:", StringComparison.Ordinal) ? shipped.FindEnum(choice.Ask.Substring(5)).Values[1] : "Ali \"Veli\"") })
                    {
                        ZDiagnostics diagnostics = new ZDiagnostics();
                        ZNode bound = new ZBinder(shipped, scope, diagnostics, new ZPlace()).Expression(text, ZType.Any);
                        Check.True(bound != null && diagnostics.Items.Count == 0, choice.Path + " inserts " + text + ": " + string.Join(" | ", diagnostics.Items));
                    }
                }
            }

            ZScope player = new ZScope();
            player.Declare(new ZSymbol { Name = "player", Type = ZType.Player, Kind = ZSymbolKind.Event });
            List<ZValueChoice> all = ZValueMenu.Build(shipped, player, ZType.Any);
            ZValueChoice door = all.Single(x => x.Insert.StartsWith("doorNamed(", StringComparison.Ordinal));
            Check.True(door.Ask == "enum:DoorName" && door.Complete("GateA") == "doorNamed(GateA)", "a game list is asked for: " + door.Ask);
            ZValueChoice point = all.Single(x => x.Insert.StartsWith("point(", StringComparison.Ordinal));
            Check.True(point.Ask == "point" && point.Complete("spawn") == "point(\"spawn\")", "a point is asked for: " + point.Ask);
            Check.True(all.Any(x => x.Insert == "player.HasPermission(\"\")"), "no argument is left as its name");
        }

        public static void ShadowedParts()
        {
            ZScope scope = Sample.Scope();
            Check.True(ZValueMenu.Build(Catalog, scope, ZType.Any).Any(x => x.Insert == "Round.IsStarted"), "parts of the game are offered");
            scope.Declare(new ZSymbol { Name = "round", Type = ZType.Number, Kind = ZSymbolKind.Variable });
            Check.True(ZValueMenu.Build(Catalog, scope, ZType.Any).All(x => !x.Insert.StartsWith("Round.", StringComparison.Ordinal)), "hidden by something of that name");
            Check.True(ZValueMenu.Targets(Catalog, scope, false).All(x => !x.Insert.StartsWith("Round.", StringComparison.Ordinal)), "also where values are changed");
        }

        public static void Rows()
        {
            ZScope scope = Sample.Scope();
            ZConditionRow row = new ZConditionRow();
            Check.True(!row.LookAt("player.IsAlive", ZType.Bool, scope, Catalog) && row.ToString() == "player.IsAlive", "yes or no needs nothing else: " + row);
            Check.True(row.LookAt("player.Role", ZType.Enum("RoleTypeId"), scope, Catalog), "a value is made up");
            Check.Equal("player.Role == ClassD", row.ToString());
            Check.True(row.Compare("in", ZType.Enum("RoleTypeId"), scope, Catalog), "one of");
            Check.Equal("player.Role in [ClassD]", row.ToString());
            row.Right = "[ClassD, Scientist]";
            Check.True(!row.Compare("==", ZType.Enum("RoleTypeId"), scope, Catalog), "several values are not dropped");
            Check.Equal("player.Role in [ClassD, Scientist]", row.ToString());
            Check.True(!row.Compare("contains", ZType.Enum("RoleTypeId"), scope, Catalog) && row.TakesList, "nor for another operator");
            Check.True(!row.LookAt("player.Role", ZType.Enum("RoleTypeId"), scope, Catalog), "the list stays");
            Check.True(row.Compare("!=", ZType.Enum("RoleTypeId"), scope, Catalog), "is not any of them");
            Check.Equal("player.Role not in [ClassD, Scientist]", row.ToString());

            row = new ZConditionRow();
            Check.True(row.LookAt("names", ZType.List(ZType.Text), scope, Catalog), "a list");
            Check.Equal("names contains \"\"", row.ToString());
            Check.True(row.LookAt("score", ZType.Number, scope, Catalog), "back to a number");
            Check.Equal("score == 0", row.ToString());

            row = new ZConditionRow { Left = "player.IsAlive", Operator = ZConditionRow.IsTrue };
            Check.True(row.Compare("==", ZType.Bool, scope, Catalog), "a comparison on purpose");
            Check.Equal("player.IsAlive == true", row.ToString());

            foreach (string text in new[] { "(not player.IsAlive) == true", "(score > 5) == false", "(score > 1 and player.IsAlive) != false" })
                Check.Equal(text, ZConditionModel.TryParse(text).ToString(), "brackets stay");
            ZConditionModel model = new ZConditionModel();
            model.Rows.Add(new ZConditionRow { Left = "score > 1 or score < 0", Operator = ZConditionRow.IsTrue });
            model.Rows.Add(new ZConditionRow { Left = "player.IsAlive", Operator = ZConditionRow.IsTrue });
            Check.Equal("(score > 1 or score < 0) and player.IsAlive", model.ToString(), "a typed or stays together");
            Check.Equal("score > ", new ZConditionRow { Left = "score", Operator = ">" }.ToString(), "an empty side stays empty");
            model.Rows[0] = new ZConditionRow { Left = "not player.IsAlive", Operator = "==", Right = "score > 1" };
            Check.Equal("(not player.IsAlive) == (score > 1) and player.IsAlive", model.ToString(), "typed sides stay sides");
        }

        public static void TypedValues()
        {
            ZScope scope = Sample.Scope();
            string Typed(string text, ZType type, bool many = false) => ZFieldModel.Typed(text, type, many, scope, Catalog);
            Check.Equal("\"evet\"", Typed("evet", ZType.Text));
            Check.Equal("\"Ali Veli\"", Typed("Ali Veli", ZType.Text));
            Check.Equal("player.Nickname", Typed("player.Nickname", ZType.Text));
            Check.Equal("\"x\"", Typed("\"x\"", ZType.Text));
            Check.Equal("1.5", Typed("1,5", ZType.Number));
            Check.Equal("score + 1", Typed("score + 1", ZType.Number));
            Check.Equal("[ClassD, Scientist]", Typed("classd, scientist", ZType.Enum("RoleTypeId"), true));
            Check.Equal("[\"Ali\", \"Veli\"]", Typed("Ali, Veli", ZType.Text, true));
            Check.Equal("names", Typed("names", ZType.Text, true));
            Check.Equal("\"evet\"", ZFieldModel.TypedCase("evet", ZType.Text, scope, Catalog));
            Check.Equal("[\"a\", \"b\"]", ZFieldModel.TypedCase("a, b", ZType.Text, scope, Catalog));
        }

        public static void Sentences()
        {
            ZActionDef move = Catalog.FindAction("object.move");
            ZBlockDef block = ZScriptEdit.NewBlock(move, Catalog);
            string Said(ZParamDef param) => ZScriptEdit.Describe(param, block.Arg(param.Name), Catalog, x => "Door " + x.Id);
            Check.Equal("this object", Said(move.Params[0]));
            block.Args["Object"] = new ZArg(new ZObjectRef { Schematic = "@scene", Id = 2 });
            Check.Equal("Door 2", Said(move.Params[0]), "a picked object goes by its name");

            ZParamDef condition = Catalog.FindAction("flow.if").Params[0];
            string Read(string text) => ZScriptEdit.Describe(condition, new ZArg(text), Catalog);
            Check.Equal("…", Read("true"));
            Check.Equal("never", Read("false or false"));
            Check.Equal("score = 1", Read("score == 1 and true"));
            Check.Equal("not player.IsAlive", Read("not player.IsAlive"));

            ZActionDef say = new ZActionDef
            {
                Title = new ZText("Say", "Söyle"), Sentence = new ZText("Make {Npc} say it at {Position}", "{Npc} söylesin: {Position}"),
                Params = { new ZParamDef { Name = "Npc", Type = "Player", Optional = true }, new ZParamDef { Name = "Position", Type = "vector", Default = "player" } },
            };
            ZBlockDef spoken = new ZBlockDef();
            List<ZSentencePart> parts = ZScriptEdit.Sentence(say, spoken, Catalog);
            Check.Equal("Make this NPC say it at the player", string.Concat(parts.Select(x => x.Text)));
            Check.True(parts.All(x => !x.IsEmpty), "nothing is missing");
            spoken.Args["Npc"] = new ZArg("thisNpc");
            Check.True(ZFieldModel.FitsSimple(ZWidget.Player, say.Params[0], "thisNpc", Catalog), "no code box for it");
            Check.Equal("Make this NPC say it at the player", string.Concat(ZScriptEdit.Sentence(say, spoken, Catalog).Select(x => x.Text)));
            spoken.Args["Npc"] = new ZArg(ZFieldModel.NpcValue("guide"));
            Check.Equal("Make guide say it at the player", string.Concat(ZScriptEdit.Sentence(say, spoken, Catalog).Select(x => x.Text)));
        }

        public static void Naming()
        {
            string[] taken = { "amount", "amount2", "New entry" };
            Check.Equal("amount3", ZScriptEdit.Unique("amount", taken.Contains));
            Check.Equal("New entry 2", ZScriptEdit.Unique("New entry", taken.Contains));
            Check.Equal("free", ZScriptEdit.Unique("free", taken.Contains));

            ZScriptDef script = Sample.Bundle("Player.Joined", Sample.Block(ZFlow.Call, "Function", "Reward"), Sample.Block(ZFlow.Call, "Function", "Other")).Scripts[0];
            Check.Equal(1, ZRenaming.Function(script, "reward", "Prize"));
            Check.Equal("Prize", script.Triggers[0].Blocks[0].Arg("Function").Value);
            Check.Equal("Other", script.Triggers[0].Blocks[1].Arg("Function").Value);
        }

        public static void NewThingsCompile()
        {
            foreach (ZActionDef action in Catalog.Actions.Where(x => x.ParentTypes == null))
            {
                ZBlockDef block = ZScriptEdit.NewBlock(action, Catalog);
                Check.True(action.ChildTypes == null || block.Body.Count == 2, action.Id + " starts with its children");
                Check.True(ZScriptEdit.Sentence(action, block, Catalog).Count > 0, action.Id + " has a sentence");
            }

            foreach (ZEventDef ev in Catalog.Events)
                Check.Equal(ev.Id, ZScriptEdit.NewTrigger(ev).Event);
        }

        public static void Moving()
        {
            ZScriptDef script = Sample.Bundle("Player.Joined", Sample.Block("flow.if", "Condition", "true"), Sample.Block("player.heal"), Sample.Block("flow.switch", "Value", "1"), Sample.Block("flow.stop")).Scripts[0];
            List<ZBlockDef> blocks = script.Triggers[0].Blocks;
            ZBlockDef condition = blocks[0], heal = blocks[1], choose = blocks[2], stop = blocks[3];
            Check.True(ZScriptEdit.Move(script, heal, condition.Body, 0, Catalog, condition), "into the if");
            Check.True(condition.Body.Single() == heal && blocks.Count == 3, "it moved");
            Check.True(!ZScriptEdit.Move(script, condition, condition.Body, 0, Catalog, condition), "not into itself");
            Check.True(!ZScriptEdit.Move(script, heal, choose.Body, 0, Catalog, choose), "only cases in a switch");
            Check.True(ZScriptEdit.Move(script, stop, blocks, 0, Catalog, null) && blocks[0] == stop, "to the top");
            Check.True(ZScriptEdit.Move(script, stop, blocks, 2, Catalog, null) && blocks[1] == stop, "down by one");
            Check.True(!ZScriptEdit.Move(script, stop, blocks, 1, Catalog, null), "same place");

            ZBlockDef copy = ZScriptEdit.Copy(condition);
            Check.True(copy.Id != condition.Id && copy.Body[0].Id != heal.Id && copy.Body[0].Type == heal.Type, "copies get new ids");
            blocks.Add(ZJson.Copy(condition));
            Check.True(ZScriptEdit.RepairIds(script), "double ids are repaired");
            Check.Equal(ZScriptEdit.Lists(script).SelectMany(x => x).Count(), ZScriptEdit.Lists(script).SelectMany(x => x).Select(x => x.Id).Distinct().Count(), "all ids differ");
            Check.True(!ZScriptEdit.RepairIds(script), "nothing left to repair");
        }

        public static void Renaming()
        {
            Check.Equal("points + player.score + \"{points}\" + scores", ZRenaming.InExpression("score + player.score + \"{score}\" + scores", "score", "points"));
            Check.Equal("Your score is {points}, score wins!", ZRenaming.InText("Your score is {score}, score wins!", "score", "points"), "words players read stay");
            Check.Equal("{points:0} {{score}} {money[player]}", ZRenaming.InText("{score:0} {{score}} {money[player]}", "score", "points"), "formats and plain braces");
            Check.Equal("money[points] > points", ZRenaming.InExpression("money[score] > score", "score", "points"), "a key of a variable per player");
            Check.Equal("where(everyone, score => score.Health > 0)", ZRenaming.InExpression("where(everyone, score => score.Health > 0)", "score", "points"), "the name inside x => is another thing");
            Check.Equal("where(everyone, x => x.Health > points)", ZRenaming.InExpression("where(everyone, x => x.Health > score)", "score", "points"));
            Check.Equal("score +", ZRenaming.InExpression("score +", "score", "points"), "a broken formula is left alone");
            Check.Equal("a {score", ZRenaming.InText("a {score", "score", "points"), "a broken text is left alone");
            Check.Equal("Points + 1", ZRenaming.InExpression("SCORE + 1", "score", "Points"), "capital letters do not matter");

            ZScriptDef script = Sample.Bundle("Player.Joined", Sample.Block("var.add", "Target", "score", "Amount", "1"), Sample.Block("ui.hint", "Text", "score: {score:0}")).Scripts[0];
            script.Triggers[0].Conditions.Add("score > 3");
            Check.Equal(3, ZRenaming.InScript(script, "score", "points", Catalog));
            Check.Equal("score: {points:0}", script.Triggers[0].Blocks[1].Args["Text"].Value);
            Check.Equal("points > 3", script.Triggers[0].Conditions[0]);

            ZBlockDef loop = Sample.Block("flow.foreach", "List", "[1, 2]", "Name", "score");
            loop.Body.Add(Sample.Block("ui.hint", "Text", "{score}"));
            script = Sample.Bundle("Player.Joined", loop, Sample.Block("ui.hint", "Text", "{score}")).Scripts[0];
            Check.Equal(1, ZRenaming.InScript(script, "score", "points", Catalog), "only the outer one");
            Check.Equal("{score}", script.Triggers[0].Blocks[0].Body[0].Args["Text"].Value);
            Check.Equal("{points}", script.Triggers[0].Blocks[1].Args["Text"].Value);
        }

        public static void RenamingInputs()
        {
            ZScriptDef script = Sample.Bundle("Player.Joined", Sample.Block(ZFlow.Call, "Function", "Reward", "$amount", "5")).Scripts[0];
            ZRoutineDef routine = new ZRoutineDef { Id = "r", Name = "Reward", Inputs = { new ZFieldDef { Name = "amount", Type = "number" } }, Blocks = { Sample.Block("player.heal", "Amount", "amount * 2"), Sample.Block("ui.hint", "Text", "+{amount}") } };
            script.Functions.Add(routine);
            ZRenaming.Input(script, routine, routine.Inputs[0], "points", Catalog);
            Check.Equal("points * 2", routine.Blocks[0].Args["Amount"].Value);
            Check.Equal("+{points}", routine.Blocks[1].Args["Text"].Value);
            Check.Equal("5", script.Triggers[0].Blocks[0].Arg("$points")?.Value, "the caller follows");
            Check.True(script.Triggers[0].Blocks[0].Arg("$amount") == null, "the old one is gone");
        }

        public static void RenameRefusals()
        {
            string[] taken = { "money", "toplam" };
            foreach (string name in new[] { "toplam puan", "1puan", "no", "hayır", "and", "this", "player", "everyone", "Round", "money", "MONEY" })
                Check.True(ZRenaming.Refusal("score", name, Catalog, taken) != null, "refused: " + name);
            foreach (string name in new[] { "toplamPuan", "points", "puan2", "Score", "coin" })
                Check.True(ZRenaming.Refusal("score", name, Catalog, taken) == null, "allowed: " + name);
            Check.Equal("toplamPuan", ZRenaming.Tidy(" toplam puan "), "spaces are joined");
            Check.Equal("a+b c", ZRenaming.Tidy("a+b c"), "anything else is left to be refused");

            ZScriptDef script = Sample.Bundle("Player.Hurting", Sample.Block("flow.foreach", "List", "[1]", "Name", "each"), Sample.Block("var.set", "Target", "temporary", "Value", "1")).Scripts[0];
            script.Variables.Add(new ZVariableDef { Name = "score" });
            script.Triggers[0].Blocks[0].Body.Add(Sample.Block("ui.hint", "Text", "{where(everyone, inner => inner.Health > score)}"));
            string[] names = ZRenaming.NamesIn(script, Catalog).ToArray();
            foreach (string name in new[] { "score", "each", "temporary", "attacker", "inner" })
                Check.True(names.Contains(name), "a name of the script: " + name);
        }

        public static void RenamingKeepsGameValues()
        {
            ZScriptDef script = Sample.Bundle("Player.Joined",
                Sample.Block("flow.if", "Condition", "player.CurrentItem.Type == Coin and coin > 2"),
                Sample.Block("item.give", "Item", "Coin"),
                Sample.Block("var.add", "Target", "coin", "Amount", "coin + 1"),
                Sample.Block("ui.hint", "Text", "{coin} {player.CurrentItem.Type == Coin}")).Scripts[0];
            script.Variables.Add(new ZVariableDef { Name = "coin", Type = "number", Scope = ZScopes.Script, Default = new ZArg("0") });
            script.Triggers[0].Conditions.Add("player.CurrentItem.Type in [Coin, Medkit] or coin == 0");
            ZRenaming.InScript(script, "coin", "money", Catalog);
            List<ZBlockDef> blocks = script.Triggers[0].Blocks;
            Check.Equal("player.CurrentItem.Type == Coin and money > 2", blocks[0].Args["Condition"].Value);
            Check.Equal("Coin", blocks[1].Args["Item"].Value);
            Check.Equal("money", blocks[2].Args["Target"].Value);
            Check.Equal("money + 1", blocks[2].Args["Amount"].Value);
            Check.Equal("{money} {player.CurrentItem.Type == Coin}", blocks[3].Args["Text"].Value);
            Check.Equal("player.CurrentItem.Type in [Coin, Medkit] or money == 0", script.Triggers[0].Conditions[0]);

            script = Sample.Bundle("Player.Joined", Sample.Block("flow.if", "Condition", "player.CurrentItem.Type == Coin"), Sample.Block("item.give", "Item", "{Coin}")).Scripts[0];
            script.Variables.Add(new ZVariableDef { Name = "coin", Type = "enum:ItemType", Scope = ZScopes.Script });
            ZRenaming.InScript(script, "coin", "money", Catalog);
            Check.Equal("player.CurrentItem.Type == money", script.Triggers[0].Blocks[0].Args["Condition"].Value);
            Check.Equal("{money}", script.Triggers[0].Blocks[1].Args["Item"].Value);

            script = Sample.Bundle("Player.Hurting", Sample.Block("flow.if", "Condition", "damage > 5")).Scripts[0];
            script.Variables.Add(new ZVariableDef { Name = "damage", Scope = ZScopes.Script });
            Check.Equal(0, ZRenaming.InScript(script, "damage", "total", Catalog), "the event value stays");
        }

        public static void Placing()
        {
            ZScriptDef script = Sample.Bundle("Player.Joined", Sample.Block("flow.if", "Condition", "true"), Sample.Block("player.heal")).Scripts[0];
            List<ZBlockDef> blocks = script.Triggers[0].Blocks;
            ZBlockDef condition = blocks[0], heal = blocks[1];
            ZBlockDef choose = ZScriptEdit.NewBlock(Catalog.FindAction("flow.switch"), Catalog);
            blocks.Add(choose);
            ZScriptEdit.RepairIds(script);

            void Goes(string selected, string type, List<ZBlockDef> list, int index, string what)
            {
                Check.True(selected == null || selected == script.Triggers[0].Id || ZScriptEdit.FindBlock(script, selected) != null, what + ": selected");
                bool found = ZScriptEdit.FindPlace(script, selected, type, Catalog, out List<ZBlockDef> place, out int at);
                Check.True(found && place == list && at == index, what + ": " + at);
            }

            Goes(condition.Id, "ui.hint", condition.Body, 0, "into the empty if");
            condition.Body.Add(ZScriptEdit.Copy(Sample.Block("ui.hint", "Text", "Hi")));
            Goes(condition.Id, "ui.hint", blocks, 1, "below the filled if");
            Goes(heal.Id, "ui.hint", blocks, 2, "below the selected block");
            Goes(condition.Body[0].Id, "player.heal", condition.Body, 1, "inside the if");
            ZBlockDef first = choose.Body[0];
            Goes(first.Id, "ui.hint", first.Body, 0, "into the empty case");
            first.Body.Add(ZScriptEdit.Copy(Sample.Block("ui.hint", "Text", "Hi")));
            Goes(first.Id, "ui.hint", first.Body, 1, "a case only takes blocks inside");
            Goes(first.Id, first.Type, choose.Body, 1, "another case goes beside it");
            Goes(first.Body[0].Id, first.Type, choose.Body, 1, "a case climbs out to its switch");
            Goes(script.Triggers[0].Id, "ui.hint", blocks, 3, "the event is selected");
            Goes(null, "ui.hint", blocks, 3, "nothing is selected");
            Check.True(!ZScriptEdit.FindPlace(script, heal.Id, first.Type, Catalog, out _, out _), "a case has no place outside a switch");
            Check.True(!ZScriptEdit.FindPlace(new ZScriptDef(), null, "ui.hint", Catalog, out _, out _), "no event, no place");
        }

        public static void Reading()
        {
            ZScriptDef script = Sample.Bundle("Timer.Every", Sample.Block("flow.foreachplayer"), Sample.Block("item.give", "Item", "Medkit")).Scripts[0];
            script.Triggers[0].Blocks[0].Body.Add(Sample.Block("ui.hint", "Text", "Hi"));
            ZText.Turkish = true;
            string text = ZScriptEdit.ToReadable(script, Catalog);
            Check.True(text.Contains("herkes içindeki her oyuncu için"), text);
            ZText.Turkish = false;
        }

        private sealed class Node : IZSceneNode
        {
            public string Name { get; set; }
            public int Id { get; set; }
            public bool IsExported { get; set; } = true;
            public IZSceneNode Parent { get; private set; }
            public List<Node> Kids = new List<Node>();
            public IEnumerable<IZSceneNode> Children => Kids;
            public bool IsSame(IZSceneNode other) => ReferenceEquals(this, other);

            public Node Add(string name, bool exported = true)
            {
                Node node = new Node { Name = name, Id = Math.Abs(name.GetHashCode()) + Kids.Count + 1, IsExported = exported, Parent = this };
                Kids.Add(node);
                return node;
            }
        }

        public static void Paths()
        {
            Node root = new Node { Name = "Map" };
            Node first = root.Add("Cube");
            root.Add("Cube", false);
            Node third = root.Add("Cube");
            Node slash = third.Add("A/B");
            Node hash = third.Add("Door#2");
            Node plain = root.Add("Logic", false);
            Node below = plain.Add("Child");
            Check.Equal("Cube", ZScenePaths.Reference(root, first).Path);
            Check.Equal("Cube#1", ZScenePaths.Reference(root, third).Path, "objects that are not exported do not count");
            Check.Equal("Cube#1/A\\/B", ZScenePaths.Reference(root, slash).Path);
            Check.Equal("Cube#1/Door#2#0", ZScenePaths.Reference(root, hash).Path);
            Check.True(ZScenePaths.Reference(root, root).IsEmpty, "root");
            Check.True(ZScenePaths.Exported(root, plain) == root && ZScenePaths.Exported(root, below) == root && ZScenePaths.Exported(root, third) == third, "nearest exported");
        }

        public static void Steps()
        {
            Check.Equal("A/B|Door#2|C", string.Join("|", ZScenePaths.Steps("A\\/B/Door#2/C")), "a slash inside a name");
            ZScenePaths.Step("Door#2#0", out string name, out int ordinal);
            Check.True(name == "Door#2" && ordinal == 0, "a name that contains a number");
            ZScenePaths.Step("Cube#3", out name, out ordinal);
            Check.True(name == "Cube" && ordinal == 3, "the fourth cube");
            ZScenePaths.Step("Cube", out name, out ordinal);
            Check.True(name == "Cube" && ordinal == 0, "the only cube");
            ZScenePaths.Step("Oda #1a", out name, out ordinal);
            Check.True(name == "Oda #1a" && ordinal == 0, "not a number");
        }

        public static void Templates()
        {
            const string json = "{\"Title\":{\"En\":\"Shop\",\"Tr\":\"Market\"},\"Texts\":{\"hi\":{\"En\":\"Hello \\\"you\\\"\",\"Tr\":\"Selam\"}},"
                + "\"Bundle\":{\"Format\":1,\"Kind\":\"package\",\"Name\":\"Shop\",\"Huds\":[{\"Id\":\"a\",\"Text\":\"%hi% {player.Nickname} 50%\"}]}}";
            ZProjectTemplate template = ZProjectTemplate.FromJson(json);
            Check.Equal("Shop", template.Title.ToString());
            Check.Equal("Hello \"you\" {player.Nickname} 50%", template.Open().Huds[0].Text, "English texts");
            ZText.Turkish = true;
            Check.Equal("Selam {player.Nickname} 50%", template.Open().Huds[0].Text, "Turkish texts");
            ZText.Turkish = false;
            Check.Equal(ZProjectTemplate.OnProject, template.On);
        }

        private static string Repository()
        {
            string repo = AppDomain.CurrentDomain.BaseDirectory;
            while (repo != null && !System.IO.Directory.Exists(System.IO.Path.Combine(repo, "Tools", "Nextgen")))
                repo = System.IO.Path.GetDirectoryName(repo);
            return repo;
        }

        public static void ShippedTemplates()
        {
            string nextgen = System.IO.Path.Combine(Repository(), "Tools", "Nextgen");
            ZCatalog catalog = ZCatalog.FromJson(System.IO.File.ReadAllText(System.IO.Path.Combine(nextgen, "Catalog", "zamert-catalog.json")));
            string[] files = System.IO.Directory.GetFiles(System.IO.Path.Combine(nextgen, "Templates"), "*.json");
            Check.True(files.Length >= 10, "templates are there: " + files.Length);
            foreach (string file in files)
            {
                ZProjectTemplate template = ZProjectTemplate.FromJson(System.IO.File.ReadAllText(file));
                string name = System.IO.Path.GetFileNameWithoutExtension(file);
                Check.True(!string.IsNullOrEmpty(template.Title.En) && !string.IsNullOrEmpty(template.Title.Tr) && !string.IsNullOrEmpty(template.Help.En) && !string.IsNullOrEmpty(template.Help.Tr), name + " has texts in both languages");
                foreach (bool turkish in new[] { false, true })
                {
                    ZText.Turkish = turkish;
                    ZBundle bundle = template.Open();
                    Check.True(!bundle.ToJson().Contains("%"), name + " has a text that was not filled in");

                    if (!bundle.IsPackage)
                        foreach (ZScriptDef script in bundle.Scripts)
                            script.Object = new ZObjectRef { Path = "Object" };
                    ZProgram program = ZCompiler.Compile(catalog, bundle);
                    Check.True(program.Diagnostics.Items.Count == 0, name + (turkish ? " (tr)" : " (en)") + ": " + string.Join(" | ", program.Diagnostics.Items));
                    foreach (ZScriptDef script in bundle.Scripts)
                        foreach (ZBlockDef block in ZScriptEdit.Lists(script).SelectMany(x => x))
                            Check.True(catalog.FindAction(block.Type) != null, name + " uses the unknown block " + block.Type);
                }
            }

            ZText.Turkish = false;
        }

        public static void ClosedSharedCopyIsCurrent()
        {
            string repo = Repository();
            Check.True(repo != null, "repository found");
            if (repo == null)
                return;
            string plugin = System.IO.Path.Combine(repo, "ZAMERT", "Nextgen", "Shared");
            string unity = System.IO.Path.Combine(repo, "Tools", "Nextgen", "Shared");
            foreach (string file in System.IO.Directory.GetFiles(plugin, "*.cs"))
            {
                string copy = System.IO.Path.Combine(unity, System.IO.Path.GetFileName(file));
                Check.True(System.IO.File.Exists(copy) && System.IO.File.ReadAllText(copy) == System.IO.File.ReadAllText(file), System.IO.Path.GetFileName(file) + " in Tools/Nextgen/Shared is out of date. Build the plugin once.");
            }
        }
    }
}
