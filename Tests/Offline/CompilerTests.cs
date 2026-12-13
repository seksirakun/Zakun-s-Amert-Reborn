using System.Collections.Generic;
using System.Linq;

namespace ZamertNext.Tests
{
    internal static class CompilerTests
    {
        private static ZProgram Compile(ZBundle bundle) => ZCompiler.Compile(Sample.Catalog(), bundle);

        private static void Good(string what, string ev, params ZBlockDef[] blocks)
        {
            ZProgram program = Compile(Sample.Bundle(ev, blocks));
            Check.True(program.Diagnostics.Items.Count == 0, what + ": " + string.Join(" | ", program.Diagnostics.Items));
        }

        private static void Bad(string what, string part, string ev, params ZBlockDef[] blocks)
        {
            ZProgram program = Compile(Sample.Bundle(ev, blocks));
            Check.True(program.Diagnostics.HasErrors, what + " should be an error");
            Check.True(program.Diagnostics.Items.Any(x => x.Message.En.Contains(part)), what + " says: " + string.Join(" | ", program.Diagnostics.Items));
            Check.True(program.Scripts[0].Triggers[0].Broken, what + " must stop the trigger");
        }

        private static void Warns(string what, string part, string ev, params ZBlockDef[] blocks)
        {
            ZProgram program = Compile(Sample.Bundle(ev, blocks));
            Check.True(!program.Diagnostics.HasErrors, what + " should only warn: " + string.Join(" | ", program.Diagnostics.Items));
            Check.True(program.Diagnostics.Items.Any(x => x.Severity == ZSeverity.Warning && x.Message.En.Contains(part)), what + " says: " + string.Join(" | ", program.Diagnostics.Items));
            Check.True(!program.Scripts[0].Triggers[0].Broken, what + " must still run");
        }

        private static ZBlockDef With(ZBlockDef block, params ZBlockDef[] body)
        {
            block.Body.AddRange(body);
            return block;
        }

        private static ZBlockDef Otherwise(ZBlockDef block, params ZBlockDef[] blocks)
        {
            block.Else.AddRange(blocks);
            return block;
        }

        private static ZBlockDef B(string type, params string[] pairs) => Sample.Block(type, pairs);

        public static void Basics()
        {
            Good("defaults fill in", "Player.Joined", B("player.heal"));
            Good("explicit values", "Player.Joined", B("player.heal", "Players", "player", "Amount", "player.MaxHealth / 2"));
            Good("text with values", "Player.Joined", B("ui.hint", "Text", "Hi {player.Nickname}!"));
            Good("hidden for everyone", "Server.RoundStarted", B("ui.hint", "Players", "everyone", "Text", "Go!"));
            Bad("no player in this event", "There is no player here", "Server.RoundStarted", B("player.heal"));
            Bad("required text is empty", "must be filled in", "Player.Joined", B("ui.hint"));
            Bad("unknown block", "does not exist", "Player.Joined", B("player.hea"));
            Bad("unknown event", "no event called", "Player.Join", B("player.heal", "Players", "everyone"));
            Bad("wrong type", "needs a number", "Player.Joined", B("player.heal", "Amount", "player"));
            Warns("out of range", "biggest useful value", "Player.Joined", B("player.heal", "Amount", "5000"));
            Warns("unknown item", "Did you mean KeycardO5", "Player.Joined", B("item.give", "Item", "KeycardO6"));
            Good("known item", "Player.Joined", B("item.give", "Item", "KeycardO5"));
        }

        public static void Disabled()
        {
            ZBlockDef broken = B("nothing.like.this");
            broken.Disabled = true;
            Good("a disabled block is not checked", "Player.Joined", broken);
        }

        public static void OneBrokenTriggerLeavesOthers()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined", B("player.heal"));
            bundle.Scripts[0].Triggers.Add(new ZTriggerDef { Id = "t2", Event = "Player.Joined", Blocks = { B("player.hea") } });
            ZProgram program = Compile(bundle);
            Check.True(!program.Scripts[0].Triggers[0].Broken, "first still works");
            Check.True(program.Scripts[0].Triggers[1].Broken, "second is broken");
        }

        public static void Variables()
        {
            Good("new temporary variable", "Player.Joined",
                B("var.set", "Target", "bonus", "Value", "10"),
                B("player.heal", "Amount", "bonus * 2"),
                B("var.add", "Target", "bonus", "Amount", "1"));
            Good("property", "Player.Joined", B("var.set", "Target", "player.Health", "Value", "100"));
            Good("enum property", "Player.Joined", B("var.set", "Target", "player.Role", "Value", "ClassD"));
            Good("static property", "Player.Joined", B("var.set", "Target", "Round.IsLocked", "Value", "true"));
            Good("a temporary variable may change its type", "Player.Joined",
                B("var.set", "Target", "thing", "Value", "player.Role"), B("var.set", "Target", "thing", "Value", "Scientist"),
                B("var.set", "Target", "thing", "Value", "5"), B("var.set", "Target", "thing", "Value", "player"), B("ui.hint", "Text", "{thing.Nickname}"));
            Good("names of types are free", "Player.Joined", B("var.set", "Target", "item", "Value", "player.CurrentItem"), B("ui.hint", "Text", "{item.Type}"));
            Bad("static types are taken", "built in", "Player.Joined", B("var.set", "Target", "round", "Value", "5"));
            Bad("read-only property", "can be read but not changed", "Player.Joined", B("var.set", "Target", "player.Nickname", "Value", "\"x\""));
            Bad("built-in name", "built in", "Player.Joined", B("var.set", "Target", "everyone", "Value", "5"));
            Bad("add to nothing", "no variable called", "Player.Joined", B("var.add", "Target", "points"));
            Bad("enum typo in value", "ClassD", "Player.Joined", B("var.set", "Target", "player.Role", "Value", "ClasD"));
            Bad("used before it exists", "not known here", "Player.Joined", B("player.heal", "Amount", "later"), B("var.set", "Target", "later", "Value", "1"));
        }

        public static void Declared()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined",
                B("var.add", "Target", "money", "Amount", "reward"),
                B("ui.hint", "Text", "{money} / {money[player]} / {top}"));
            bundle.Settings.Add(new ZSettingDef { Name = "reward", Type = "number", Default = "5" });
            bundle.Variables.Add(new ZVariableDef { Name = "money", Type = "number", PerPlayer = true, Saved = true, Default = new ZArg("100") });
            bundle.Variables.Add(new ZVariableDef { Name = "top", Type = "text", Default = new ZArg("nobody") });
            ZProgram program = Compile(bundle);
            Check.True(program.Diagnostics.Items.Count == 0, "declared names: " + string.Join(" | ", program.Diagnostics.Items));
            Check.Equal(3, program.Defaults.Count, "defaults");

            bundle.Variables.Add(new ZVariableDef { Name = "money" });
            bundle.Variables.Add(new ZVariableDef { Name = "player" });
            bundle.Variables.Add(new ZVariableDef { Name = "2fast" });
            bundle.Variables.Add(new ZVariableDef { Name = "who", Type = "Player", Saved = true });
            bundle.Variables.Add(new ZVariableDef { Name = "odd", Type = "Plyer" });
            bundle.Variables.Add(new ZVariableDef { Name = "num", Type = "number", Default = new ZArg("\"abc\" + 1") });
            Check.Equal(5, Compile(bundle).Diagnostics.Errors, "bad declarations");
        }

        public static void Loops()
        {
            Good("repeat with a counter", "Player.Joined", With(B("flow.repeat", "Count", "3", "Counter", "n"), B("ui.hint", "Text", "{n}")));
            Good("for each player", "Server.RoundStarted", With(B("flow.foreachplayer"), B("player.heal"), B("ui.hint", "Text", "{player.Nickname}")));
            Good("for each element knows its type", "Player.Joined", With(B("flow.foreach", "List", "player.Items", "Name", "thing"), B("ui.hint", "Text", "{thing.Type}")));
            Bad("loop variable ends with the loop", "not known here", "Player.Joined", With(B("flow.repeat"), B("flow.comment")), B("ui.hint", "Text", "{i}"));
            Good("leave a loop", "Player.Joined", With(B("flow.while", "Condition", "player.IsAlive"), B("flow.wait"), B("flow.break")));
            Bad("leave without a loop", "inside a loop", "Player.Joined", B("flow.break"));
            Bad("background work is not in the loop", "inside a loop", "Player.Joined", With(B("flow.repeat"), With(B("flow.background"), B("flow.break"))));
            Warns("dead blocks", "ever runs", "Player.Joined", B("flow.stop"), B("player.heal"));
        }

        public static void Branches()
        {
            Good("if else", "Player.Joined", Otherwise(With(B("flow.if", "Condition", "player.Role == ClassD"), B("player.heal")), B("flow.stop")));
            Good("switch", "Player.Joined", With(B("flow.switch", "Value", "player.Role"),
                With(B("flow.case", "Value", "ClassD"), B("player.heal")),
                With(B("flow.case", "Value", "[Scientist, FacilityGuard]"), B("player.heal"))));
            Bad("switch with a typo", "ClassD", "Player.Joined", With(B("flow.switch", "Value", "player.Role"), With(B("flow.case", "Value", "ClasD"))));
            Bad("case alone", "inside Choose by value", "Player.Joined", B("flow.case", "Value", "1"));
            Bad("wrong child", "directly inside", "Player.Joined", With(B("flow.switch", "Value", "1"), B("player.heal")));
            Good("random", "Player.Joined", With(B("flow.random"), With(B("flow.randomcase", "Weight", "3"), B("player.heal")), With(B("flow.randomcase"))));
            Good("cooldown", "Player.Joined", Otherwise(With(B("flow.cooldown", "Seconds", "5", "For", "player"), B("player.heal")), B("ui.hint", "Text", "{remaining:0}")));
        }

        public static void EventAndWaiting()
        {
            Good("cancel", "Player.Hurting", B("event.cancel"));
            Good("change a value", "Player.Hurting", B("var.set", "Target", "damage", "Value", "damage * 2"));
            Bad("cannot cancel", "cannot be cancelled", "Player.Joined", B("event.cancel"));
            Bad("cancel after waiting", "event is over", "Player.Hurting", B("flow.wait"), B("event.cancel"));
            Bad("change after waiting", "event is over", "Player.Hurting", B("flow.wait"), B("var.set", "Target", "damage", "Value", "0"));
            Warns("maybe waited", "event is over", "Player.Hurting", With(B("flow.if", "Condition", "player.IsAlive"), B("flow.wait")), B("event.cancel"));
            Good("waiting in the background changes nothing", "Player.Hurting", With(B("flow.background"), B("flow.wait")), B("event.cancel"));
            Bad("later is too late", "event is over", "Player.Hurting", With(B("flow.after"), B("event.cancel")));
            Warns("second round of a loop", "event is over", "Player.Hurting", With(B("flow.repeat"), B("event.cancel"), B("flow.wait")));
            Good("reading after waiting is fine", "Player.Hurting", B("flow.wait"), B("ui.hint", "Text", "{damage}"));
        }

        public static void Functions()
        {
            ZBlockDef call = B("flow.call", "Function", "Reward", "$amount", "5");
            call.Store = "total";
            ZBundle bundle = Sample.Bundle("Player.Joined", call, B("ui.hint", "Text", "{total + 1}"));
            bundle.Functions.Add(new ZRoutineDef
            {
                Id = "f1", Name = "Reward", Returns = "number",
                Inputs = { new ZFieldDef { Name = "player", Type = "Player" }, new ZFieldDef { Name = "amount", Type = "number" } },
                Blocks = { B("player.heal", "Amount", "amount"), B("flow.return", "Value", "amount * 2") },
            });
            ZProgram program = Compile(bundle);
            Check.True(program.Diagnostics.Items.Count == 0, "function: " + string.Join(" | ", program.Diagnostics.Items));
            Check.Equal(2, program.Scripts[0].Triggers[0].Blocks[0].Inputs.Count, "inputs");

            bundle.Scripts[0].Triggers[0].Blocks[0].Args.Remove("$amount");
            Check.True(Compile(bundle).Diagnostics.HasErrors, "missing input");
            bundle.Scripts[0].Triggers[0].Blocks[0].Args["Function"] = new ZArg("Rewrd");
            Check.True(Compile(bundle).Diagnostics.Items.Any(x => x.Suggestion == "Reward"), "function typo");
            Bad("result outside a function", "Only a function", "Player.Joined", B("flow.return", "Value", "1"));
        }

        public static void ObjectsAndOwners()
        {
            Good("this object", "Object.Interacted", B("object.move"));
            ZBundle bundle = Sample.Bundle("Object.Interacted", B("object.move"));
            bundle.Scripts[0].Object = null;
            Check.Equal(2, Compile(bundle).Diagnostics.Errors, "no object: the event and 'this'");

            ZBlockDef picked = B("object.move");
            picked.Args["Object"] = new ZArg(new ZObjectRef { Id = 7, Path = "Door" });
            Good("picked object", "Player.Joined", picked);
            ZBlockDef wrong = B("player.heal");
            wrong.Args["Amount"] = new ZArg(new ZObjectRef { Id = 7, Path = "Door" });
            Bad("object where a number goes", "does not fit", "Player.Joined", wrong);

            ZBundle command = Sample.Bundle("Command.Used", B("ui.hint", "Text", "{amount} {target.Nickname}"));
            command.Commands.Add(new ZCommandDef { Id = "pay", Name = "pay", Inputs = { new ZFieldDef { Name = "target", Type = "player" }, new ZFieldDef { Name = "amount", Type = "number" } } });
            command.Scripts[0].Owners.Add("command:pay");
            ZProgram program = Compile(command);
            Check.True(program.Diagnostics.Items.Count == 0, "command inputs: " + string.Join(" | ", program.Diagnostics.Items));
            command.Scripts[0].Owners.Clear();
            Check.True(Compile(command).Diagnostics.HasErrors, "command event without a command");
        }

        public static void Definitions()
        {
            ZBundle bundle = new ZBundle { Name = "Defs" };
            bundle.Items.Add(new ZItemDef { Id = "MedGun", BaseItem = "GunCOM15", Spawns = { new ZSpawnDef { Where = "room", Target = "LczArmory" } } });
            bundle.Huds.Add(new ZHudDef { Id = "hp", Text = "HP {player.Health:0}", VisibleWhen = "player.IsAlive" });
            bundle.Roles.Add(new ZRoleDef { Id = "Medic", BaseRole = "ClassD", Items = { "Medkit", "MedGun" }, SpawnHint = "Hi {player.Nickname}" });
            bundle.Loot.Add(new ZLootDef { Id = "crate", Entries = { new ZLootEntryDef { Item = "MedGun" }, new ZLootEntryDef { Item = "None" } } });
            ZProgram program = Compile(bundle);
            Check.True(program.Diagnostics.Items.Count == 0, "definitions: " + string.Join(" | ", program.Diagnostics.Items));
            Check.True(program.Field(bundle.Huds[0], "Text") is ZTemplate, "hud text is compiled");
            Check.True(program.Field(bundle.Roles[0], "SpawnHint") != null && program.Field(bundle.Roles[0], "Info") == null, "role texts");

            bundle.Items.Add(new ZItemDef { Id = "medgun", BaseItem = "GunCOM16" });
            bundle.Huds[0].Text = "{player.Helth}";
            bundle.Roles[0].BaseRole = "ClasD";
            Check.Equal(4, Compile(bundle).Diagnostics.Errors, "bad definitions");
        }

        public static void RoundTrip()
        {
            ZBlockDef picked = B("object.move", "By", "vec(0, 1.5, 0)");
            picked.Args["Object"] = new ZArg(new ZObjectRef { Id = -42, Path = "Kapı/Kanat#1" });
            ZBundle bundle = Sample.Bundle("Player.Joined", Otherwise(With(B("flow.if", "Condition", "player.IsAlive"), picked), B("flow.stop")));
            bundle.Variables.Add(new ZVariableDef { Name = "money", PerPlayer = true, Default = new ZArg("0") });
            bundle.Items.Add(new ZItemDef { Id = "X", HintOnEquip = false, DamageMultiplier = 0f, Scale = new ZVec(1f, 2.5f, 1f) });
            bundle.Zones.Add(new ZZoneDef { Id = "z", Size = new ZVec(0f, 0f, 0f) });
            string json = bundle.ToJson();
            Check.True(!json.Contains(",5"), "numbers use a point");
            ZBundle back = ZBundle.FromJson(json);
            Check.Equal(json, back.ToJson(), "same after reading");
            Check.Equal(false, back.Items[0].HintOnEquip, "false survives a true default");
            Check.Equal(0f, back.Items[0].DamageMultiplier, "zero survives a default of one");
            Check.Equal(0f, back.Zones[0].Size.X, "vector of zeros survives");
            Check.Equal("Kapı/Kanat#1", back.Scripts[0].Triggers[0].Blocks[0].Body[0].Args["Object"].Object.Path, "object path");
            Check.Equal("0", back.Variables[0].Default.Value, "variable default");

            bool refused = false;
            try { ZBundle.FromJson("{\"Format\": 99}"); }
            catch (System.FormatException) { refused = true; }
            Check.True(refused, "newer format is refused");
        }

        public static void CatalogRoundTrip()
        {
            ZCatalog catalog = Sample.Catalog();
            ZCatalog back = ZCatalog.FromJson(catalog.ToJson());
            Check.Equal(catalog.ToJson(), back.ToJson(), "catalog is the same after reading");
            Check.True(back.FindAction("FLOW.IF") != null && back.FindAction("flow.if").HasElse, "lookup ignores case");
            Check.True(back.FindAction("flow.repeat").BodyLocals.Count == 1, "body locals survive");
        }

        public static void ScopeLookup()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined", With(B("flow.repeat", "Counter", "n"), B("player.heal")), B("flow.stop"));
            ZScope inside = ZCompiler.ScopeAt(Sample.Catalog(), bundle, "s1", "t1", bundle.Scripts[0].Triggers[0].Blocks[0].Body[0].Id);
            Check.True(inside?.Find("n") != null && inside.Find("player") != null && inside.Find("this") != null, "names inside the loop");
            ZScope outside = ZCompiler.ScopeAt(Sample.Catalog(), bundle, "s1", "t1", bundle.Scripts[0].Triggers[0].Blocks[1].Id);
            Check.True(outside != null && outside.Find("n") == null, "names after the loop");
        }

        private static ZCatalog Wider()
        {
            ZCatalog catalog = Sample.Catalog();
            foreach (string picker in new[] { "zone", "loot", "npc", "point", "hud" })
                catalog.Actions.Add(new ZActionDef { Id = "use." + picker, Category = "x", Title = new ZText("Use", "Kullan"), Params = { new ZParamDef { Name = "Name", Type = "text", Picker = picker } } });
            catalog.Actions.Add(new ZActionDef { Id = "wait.done", Category = "x", Title = new ZText("Walk", "Yürü"), Waits = true });
            catalog.Events.Add(new ZEventDef
            {
                Id = "Variable.Changed", Category = "data", Title = new ZText("Variable changes", "Değişken değişince"),
                Params = { new ZParamDef { Name = "Name", Type = "text", Picker = "variable" } }, Values = { Sample.Value("value", "any") },
            });
            catalog.Invalidate();
            return catalog;
        }

        private static string All(ZProgram program) => string.Join(" | ", program.Diagnostics.Items.Select(x => x.Severity + ": " + x));

        private static bool Has(ZProgram program, ZSeverity severity, string part) => program.Diagnostics.Items.Any(x => x.Severity == severity && x.Message.En.Contains(part));

        private static void Clean(string what, ZBundle bundle, ZCatalog catalog = null)
        {
            ZProgram program = ZCompiler.Compile(catalog ?? Wider(), bundle);
            Check.True(program.Diagnostics.Items.Count == 0, what + ": " + All(program));
        }

        private static void Reports(string what, ZSeverity severity, string part, ZBundle bundle, ZCatalog catalog = null)
        {
            ZProgram program = ZCompiler.Compile(catalog ?? Wider(), bundle);
            Check.True(Has(program, severity, part), what + " says: " + All(program) + ", expected " + severity + " '" + part + "'");
            Check.True(program.Diagnostics.Items.All(x => !string.IsNullOrEmpty(x.Message.Tr)), what + " has no Turkish message");
        }

        private static ZRoutineDef Routine(string name, string returns, params ZBlockDef[] blocks)
        {
            return new ZRoutineDef { Id = "r-" + name, Name = name, Returns = returns, Blocks = blocks.ToList() };
        }

        private static ZBlockDef Stored(ZBlockDef block, string store)
        {
            block.Store = store;
            return block;
        }

        public static void Notes()
        {
            ZBlockDef note = B("flow.comment", "Text", "Give {reward} to the winner {");
            ZBlockDef group = With(B("flow.group", "Name", "Setup { phase"), B("player.heal"));
            Good("a note is never checked", "Player.Joined", note, group);
        }

        public static void Placement()
        {
            Bad("option outside its block", "only works directly inside", "Player.Joined", With(B("flow.randomcase"), B("player.heal")));
            ZBlockDef off = B("player.heal");
            off.Disabled = true;
            Good("a switched off block inside a choice", "Player.Joined", With(B("flow.random"), off, With(B("flow.randomcase"), B("player.heal"))));
            Warns("dead blocks after a note", "ever runs", "Player.Joined", B("flow.stop"), B("flow.comment"), B("player.heal"));
        }

        public static void WaitingInFunctions()
        {
            ZBundle bundle = Sample.Bundle("Player.Hurting", B("flow.call", "Function", "Check"), B("event.cancel"));
            bundle.Functions.Add(Routine("Check", null, B("ui.hint", "Players", "everyone", "Text", "hit")));
            Clean("a function that never waits", bundle);

            bundle.Functions[0].Blocks.Add(B("flow.wait"));
            Reports("a function that always waits", ZSeverity.Error, "event is over", bundle);

            bundle.Functions[0].Blocks[1] = With(B("flow.if", "Condition", "true"), B("flow.wait"));
            Reports("a function that may wait", ZSeverity.Warning, "event is over", bundle);
            Check.True(!ZCompiler.Compile(Wider(), bundle).Diagnostics.HasErrors, "only a warning");

            bundle.Functions[0].Blocks[1] = B("flow.call", "Function", "Deeper");
            bundle.Functions.Add(Routine("Deeper", null, B("flow.call", "Function", "Check"), B("flow.wait")));
            Reports("waiting through two functions that call each other", ZSeverity.Error, "event is over", bundle);

            bundle.Functions[1].Blocks.RemoveAt(1);
            Clean("two functions that call each other without waiting", bundle);

            ZBundle loop = Sample.Bundle("Player.Hurting", With(B("flow.repeat"), B("event.cancel"), B("flow.call", "Function", "Check")));
            loop.Functions.Add(Routine("Check", null, B("flow.wait")));
            Reports("the second round after a waiting function", ZSeverity.Warning, "event is over", loop);
        }

        public static void Results()
        {
            Good("a result replaces what a temporary held", "Player.Joined",
                B("var.set", "Target", "x", "Value", "5"), Stored(B("item.give", "Item", "Medkit"), "x"), B("ui.hint", "Text", "{x.Type}"));
            Bad("a result that does not fit a property", "does not fit", "Player.Joined", Stored(B("item.give", "Item", "Medkit"), "player.Health"));

            ZBundle bundle = Sample.Bundle("Player.Joined", Stored(B("flow.call", "Function", "Who"), "role"), B("ui.hint", "Text", "{role}"));
            bundle.Functions.Add(Routine("Who", "enum:RoleTypeId", B("flow.return", "Value", "ClassD")));
            Clean("a function that gives back a role", bundle);
            bundle.Functions[0].Blocks[0] = B("flow.return", "Value", "ClasD");
            Reports("a misspelled role given back", ZSeverity.Error, "Did you mean ClassD", bundle);
            bundle.Functions[0] = Routine("Who", "number", B("flow.return", "Value", "everyone"));
            Reports("a list given back as a number", ZSeverity.Error, "needs a number", bundle);
            bundle.Functions[0] = Routine("Who", "nmber", B("flow.return", "Value", "1"));
            Reports("a result type that does not exist", ZSeverity.Error, "There is no type called 'nmber'", bundle);
            bundle.Functions[0] = Routine("Who", null, With(B("flow.background"), B("flow.return", "Value", "1")));
            Reports("giving back from the side", ZSeverity.Warning, "is ignored", bundle);

            bundle.Functions[0] = Routine("Who", null);
            bundle.Functions[0].Inputs.Add(new ZFieldDef { Name = "amount", Type = "numbr" });
            Reports("an input type that does not exist", ZSeverity.Error, "There is no type called 'numbr'", bundle);
        }

        public static void InsideFunctions()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined", B("flow.call", "Function", "Reward"));
            bundle.Functions.Add(Routine("Reward", null, B("player.heal")));
            Reports("the player is not an input", ZSeverity.Error, "A function only knows", bundle);
            bundle.Functions[0] = Routine("Reward", null, B("ui.hint", "Players", "everyone", "Text", "{bonus}"));
            Reports("a temporary of the caller", ZSeverity.Error, "A function only knows", bundle);
            bundle.Functions[0] = Routine("Reward", null, B("var.add", "Target", "money"));
            bundle.Variables.Add(new ZVariableDef { Name = "money", PerPlayer = true });
            Reports("money without a player", ZSeverity.Error, "input called player", bundle);
            bundle.Functions[0].Inputs.Add(new ZFieldDef { Name = "player", Type = "Player" });
            Clean("the input player is filled with the current player", bundle);
        }

        public static void Adding()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined",
                B("var.add", "Target", "spot", "Amount", "vec(0, 1, 0)"),
                B("var.add", "Target", "player.Position", "Amount", "vec(0, 1, 0)"));
            bundle.Variables.Add(new ZVariableDef { Name = "spot", Type = "vector" });
            bundle.Variables.Add(new ZVariableDef { Name = "names", Type = "list:text" });
            Clean("positions can be added to", bundle);

            bundle.Scripts[0].Triggers[0].Blocks = new List<ZBlockDef> { B("var.add", "Target", "names") };
            Reports("adding a number to a list would empty it", ZSeverity.Error, "Use Add to a list", bundle);
            bundle.Scripts[0].Triggers[0].Blocks = new List<ZBlockDef> { B("var.add", "Target", "player.Role") };
            Reports("adding to a role", ZSeverity.Error, "Only numbers and positions", bundle);
            bundle.Variables.Add(new ZVariableDef { Name = "word", Type = "text" });
            bundle.Scripts[0].Triggers[0].Blocks = new List<ZBlockDef> { B("var.add", "Target", "word") };
            Reports("adding to a text", ZSeverity.Warning, "is a text", bundle);
            bundle.Variables.Add(new ZVariableDef { Name = "count", Type = "number" });
            bundle.Scripts[0].Triggers[0].Blocks = new List<ZBlockDef> { B("list.clear", "List", "count") };
            Reports("emptying a number", ZSeverity.Error, "This is not a list", bundle);
        }

        public static void Cascades()
        {
            ZProgram program = Compile(Sample.Bundle("Player.Joined", B("var.set", "Target", "x", "Value", "ClasDD + 1"), B("player.heal", "Amount", "x")));
            Check.Equal(1, program.Diagnostics.Errors, "one mistake, one message: " + All(program));
            program = Compile(Sample.Bundle("Player.Joined", Stored(B("item.give", "Item", "Medkit"), "x"), B("player.heal", "Players", "player", "Amount", "5")));
            Check.Equal(0, program.Diagnostics.Errors, All(program));
        }

        public static void LikelyMistakes()
        {
            Warns("comparing instead of changing", "does not change", "Player.Joined", B("var.set", "Target", "score", "Value", "0"), B("var.set", "Target", "score", "Value", "score = 5"));
            Good("a yes/no value from a comparison", "Player.Joined", B("var.set", "Target", "score", "Value", "0"), B("var.set", "Target", "big", "Value", "score = 5"));

            ZBundle bundle = Sample.Bundle("Player.Hurting", B("ui.hint", "Text", "{damage}"));
            bundle.Scripts[0].Variables.Add(new ZVariableDef { Name = "damage" });
            Reports("an event value hides a variable", ZSeverity.Warning, "is the event's value here", bundle);

            ZBundle command = Sample.Bundle("Command.Used", B("ui.hint", "Text", "{player.Nickname}"));
            command.Commands.Add(new ZCommandDef { Id = "pay", Name = "pay", Inputs = { new ZFieldDef { Name = "player", Type = "player" } } });
            command.Scripts[0].Owners.Add("command:pay");
            Reports("a command input called player", ZSeverity.Error, "Name the input differently", command);
        }

        public static void Commands()
        {
            ZBundle bundle = new ZBundle { Name = "C" };
            bundle.Commands.Add(new ZCommandDef { Id = "a", Name = "say", Inputs = { new ZFieldDef { Name = "words", Type = "rest" }, new ZFieldDef { Name = "amount", Type = "number" } } });
            Reports("rest takes everything, nothing can follow", ZSeverity.Error, "must be last", bundle);
            bundle.Commands[0].Inputs.RemoveAt(1);
            Clean("rest at the end", bundle);
            bundle.Commands.Add(new ZCommandDef { Id = "b", Name = "Say" });
            Reports("two commands with one name", ZSeverity.Error, "Two commands are called", bundle);
            bundle.Commands[1].Name = "shout";
            bundle.Commands[1].Aliases.Add("SAY");
            Reports("an alias that is taken", ZSeverity.Error, "Two commands are called", bundle);
            bundle.Commands[1].Aliases.Clear();
            bundle.Commands[1].Inputs.Add(new ZFieldDef { Name = "x", Type = "numbre" });
            Reports("an input kind that does not exist", ZSeverity.Error, "There is no type called 'numbre'", bundle);
        }

        public static void Definitions2()
        {
            ZBundle bundle = new ZBundle { Name = "D" };
            bundle.Npcs.Add(new ZNpcDef { Id = "n", CustomRole = "Medik" });
            bundle.Roles.Add(new ZRoleDef { Id = "Medic", BaseRole = "ClassD" });
            Reports("an npc with a misspelled custom role", ZSeverity.Warning, "Did you mean Medic", bundle);
            bundle.Npcs[0].CustomRole = "medic";
            Clean("a custom role of the npc", bundle);
            bundle.Zones.Add(new ZZoneDef { Id = "z", Room = "LczArmry" });
            Reports("a zone in a room that does not exist", ZSeverity.Error, "Did you mean LczArmory", bundle);
            bundle.Zones[0].Room = "LczArmory";
            bundle.Points.Add(new ZPointDef { Id = "p", Room = "Nowhere" });
            Reports("a point in a room that does not exist", ZSeverity.Error, "There is no room", bundle);
            bundle.Points[0].Room = null;
            bundle.Roles[0].BaseRole = "Class D";
            Reports("a role written as its label", ZSeverity.Error, "There is no role", bundle);
        }

        public static void OtherPackages()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined", B("use.zone", "Name", "arena"), B("use.loot", "Name", "crate"), B("use.npc", "Name", "guide"));
            ZProgram program = ZCompiler.Compile(Wider(), bundle);
            Check.True(!program.Diagnostics.HasErrors && program.Diagnostics.Warnings == 3, "they may live in another package: " + All(program));

            ZBundle other = new ZBundle { Name = "O", Zones = { new ZZoneDef { Id = "arena" } }, Loot = { new ZLootDef { Id = "crate" } }, Npcs = { new ZNpcDef { Id = "guide" } } };
            program = ZCompiler.Compile(Wider(), ZJson.Copy(bundle), ZKnownNames.From(new[] { other }));
            Check.True(program.Diagnostics.Items.Count == 0, "they do live in another package: " + All(program));

            program = ZCompiler.Compile(Wider(), Sample.Bundle("Player.Joined", B("use.point", "Name", "door"), B("use.hud", "Name", "hp")));
            Check.Equal(2, program.Diagnostics.Errors, "points and HUD elements only work in their own package: " + All(program));
        }

        public static void VariableEvent()
        {
            ZBundle bundle = Sample.Bundle("Variable.Changed", B("ui.hint", "Players", "everyone", "Text", "!"));
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("scroe");
            bundle.Variables.Add(new ZVariableDef { Name = "score" });
            Reports("watching a variable that does not exist", ZSeverity.Warning, "There is no variable called 'scroe'", bundle);
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("score");
            Clean("watching a variable", bundle);
        }

        public static void Blank()
        {
            Good("a space in an optional field", "Player.Joined", B("flow.cooldown", "For", "  "), B("player.heal", "Amount", " "));
            Good("spaces around a counter name", "Player.Joined", With(B("flow.repeat", "Counter", " n "), B("ui.hint", "Text", "{n}")));
        }

        public static void BrokenLists()
        {
            const string json = "{\"Name\":\"n\",\"Settings\":[null],\"Variables\":[null],\"Functions\":[null,{\"Name\":\"f\",\"Inputs\":[null],\"Blocks\":[null]}],"
                + "\"Scripts\":[null,{\"Id\":\"s\",\"Variables\":[null],\"Functions\":[null],\"Owners\":[null],\"Triggers\":[null,{\"Id\":\"t\",\"Event\":\"Player.Joined\",\"Blocks\":[null,{\"Type\":\"flow.if\",\"Args\":{\"Condition\":null},\"Body\":[null],\"Else\":[null]}]}]}],"
                + "\"Items\":[null,{\"Id\":\"i\",\"AllowedRoles\":[null],\"Spawns\":[null]}],\"Roles\":[null,{\"Id\":\"r\",\"Items\":[null],\"Ammo\":[null],\"Effects\":[null],\"Spawns\":[null],\"Replaces\":[null],\"FriendlyTeams\":[null]}],"
                + "\"Commands\":[null,{\"Id\":\"c\",\"Name\":\"c\",\"Aliases\":[null],\"Inputs\":[null]}],\"Menus\":[null,{\"Id\":\"m\",\"Entries\":[null,{\"Id\":\"e\",\"Options\":[null]}]}],"
                + "\"Zones\":[null],\"Points\":[null],\"Huds\":[null],\"Recipes\":[null,{\"Id\":\"x\",\"Input\":\"Coin\",\"Outcomes\":[null]}],\"Loot\":[null,{\"Id\":\"l\",\"Entries\":[null]}],\"Npcs\":[null,{\"Id\":\"npc\",\"Items\":[null],\"Patrol\":[null]}]}";
            ZBundle bundle = ZBundle.FromJson(json);
            Check.True(bundle.Items.Count == 1 && bundle.Settings.Count == 0 && bundle.Scripts.Count == 1 && bundle.Scripts[0].Triggers[0].Blocks.Count == 1, "empty entries are dropped");
            ZCompiler.Compile(Sample.Catalog(), bundle);
            ZKnownNames.From(new[] { bundle });
            ZCompiler.PlayerScope(Sample.Catalog(), bundle);

            ZBundle built = new ZBundle { Name = "b", Items = { null }, Scripts = { new ZScriptDef { Id = "s", Triggers = { new ZTriggerDef { Id = "t", Event = "Player.Joined", Conditions = null, Args = null, Blocks = { new ZBlockDef { Type = "flow.if", Body = null, Else = null, Args = null } } } } } }, Commands = null };
            ZCompiler.Compile(Sample.Catalog(), built);
            Check.True(true, "built in code with missing lists");
        }

        public static void Ids()
        {
            ZBundle bundle = new ZBundle { Name = "ids" };
            bundle.Scripts.Add(new ZScriptDef { Id = "A" });
            bundle.Scripts.Add(new ZScriptDef { Id = "a" });
            bundle.Scripts.Add(new ZScriptDef());
            bundle.Scripts.Add(new ZScriptDef { Id = "" });
            bundle.Scripts.Add(new ZScriptDef { Id = "a-2" });
            ZCompiler.Compile(Sample.Catalog(), bundle);
            Check.Equal(5, bundle.Scripts.Select(x => x.Id.ToLowerInvariant()).Distinct().Count(), "script ids keep their saved values apart: " + string.Join(", ", bundle.Scripts.Select(x => x.Id)));
        }

        public static void TypeNames()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined", B("var.set", "Target", "who", "Value", "player"), B("player.heal", "Players", "who"), B("player.setrole", "Role", "kind"));
            bundle.Variables.Add(new ZVariableDef { Name = "who", Type = "player" });
            bundle.Variables.Add(new ZVariableDef { Name = "kind", Type = "enum:roletypeid" });
            Clean("type names in any case", bundle);
        }

        public static void OwnerMessage()
        {
            ZCatalog catalog = Wider();
            catalog.Events.Add(new ZEventDef { Id = "Item.Used", Owner = "item", Title = new ZText("Item used", "Eşya kullanılınca") });
            catalog.Invalidate();
            ZDiagnostic problem = ZCompiler.Compile(catalog, Sample.Bundle("Item.Used")).Diagnostics.Items.Single();
            Check.True(problem.Message.Tr.Contains("eşya") && !problem.Message.Tr.Contains("item"), "Turkish words: " + problem.Message.Tr);
        }

        public static void DeepNesting()
        {
            ZBlockDef Nested(int levels)
            {
                ZBlockDef outer = B("flow.group");
                for (int i = 1; i < levels; i++)
                    outer = With(B("flow.group"), outer);
                return outer;
            }

            Good("a long chain of blocks inside blocks", "Player.Joined", Nested(90));
            ZBundle deep = Sample.Bundle("Player.Joined", Nested(3000));
            Reports("too many blocks inside each other", ZSeverity.Error, "too many blocks inside each other", deep);
            ZCompiler.ScopeAt(Sample.Catalog(), deep, "s1", "t1", "b3000");

            foreach (int levels in new[] { 130, 600 })
            {
                string json = Sample.Bundle("Player.Joined", Nested(levels)).ToJson();
                bool refused = false;
                try { ZBundle.FromJson(json); }
                catch (System.FormatException error) { refused = error.Message.Contains("inside each other"); }
                Check.True(refused, levels + " levels are refused with a message instead of crashing");
            }

            ZBundle fine = Sample.Bundle("Player.Joined", Nested(100));
            string text = fine.ToJson();
            Check.Equal(text, ZBundle.FromJson(text).ToJson(), "100 levels read back");

            string damaged = text.Replace("\"b100\"", "\"b100\", \"Disabled\": \"perhaps\"");
            bool reported = false;
            try { ZBundle.FromJson(damaged); }
            catch (System.FormatException) { reported = true; }
            Check.True(damaged != text && reported, "a mistake far down is reported instead of crashing");
        }

        public static void Scopes()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined", B("ui.hint", "Text", "a"), B("var.set", "Target", "later", "Value", "1"), B("ui.hint", "Text", "b"));
            bundle.Scripts[0].Triggers[0].Blocks[0].Id = "first";
            bundle.Scripts[0].Triggers[0].Blocks[2].Id = "third";
            ZScope first = ZCompiler.ScopeAt(Sample.Catalog(), ZJson.Copy(bundle), "s1", "t1", "first");
            Check.True(first != null && first.Find("later") == null && first.Find("player") != null, "a name created later is not offered yet");
            ZScope third = ZCompiler.ScopeAt(Sample.Catalog(), ZJson.Copy(bundle), "s1", "t1", "third");
            Check.True(third != null && third.Find("later") != null, "a name created before is offered");

            ZBundle two = ZJson.Copy(bundle);
            ZScriptDef copy = ZJson.Copy(two.Scripts[0]);
            copy.Id = "s2";
            copy.Variables.Add(new ZVariableDef { Name = "mine" });
            two.Scripts.Add(copy);
            ZScope own = ZCompiler.ScopeAt(Sample.Catalog(), two, "s1", "t1", "first");
            Check.True(own != null && own.Find("mine") == null, "the block of the asked script");

            ZBundle off = Sample.Bundle("Player.Joined", With(B("flow.repeat", "Counter", "n"), B("player.heal")));
            off.Scripts[0].Triggers[0].Blocks[0].Disabled = true;
            ZScope disabled = ZCompiler.ScopeAt(Sample.Catalog(), off, "s1", "t1", off.Scripts[0].Triggers[0].Blocks[0].Body[0].Id);
            Check.True(disabled?.Find("n") != null, "completion works inside a switched off block");

            ZBundle functions = Sample.Bundle("Player.Joined");
            functions.Scripts[0].Variables.Add(new ZVariableDef { Name = "score" });
            ZRoutineDef routine = Routine("Reward", null, B("player.heal"));
            routine.Inputs.Add(new ZFieldDef { Name = "amount", Type = "number" });
            functions.Scripts[0].Functions.Add(routine);
            ZScope header = ZCompiler.ScopeAt(Sample.Catalog(), functions, "s1", routine.Id, null);
            Check.True(header?.Find("amount") != null && header.Find("score") != null, "names at the top of a function");
            ZBundle shared = Sample.Bundle("Player.Joined");
            ZRoutineDef global = Routine("Shared", null, B("player.heal"));
            global.Blocks[0].Id = "g1";
            global.Inputs.Add(new ZFieldDef { Name = "amount", Type = "number" });
            shared.Functions.Add(global);
            Check.True(ZCompiler.ScopeAt(Sample.Catalog(), shared, "s1", global.Id, "g1")?.Find("amount") != null, "names in a function of the project");
        }

        public static void Files()
        {
            ZBundle bundle = Sample.Bundle("Player.Joined", B("ui.hint", "Text", "2026-12-31T23:59:59"), B("ui.hint", "Text", "\\/Date(1700000000000)\\/"));
            bundle.Variables.Add(new ZVariableDef { Name = "since", Type = "text", Default = new ZArg("2026-01-01T00:00:00Z") });
            ZBundle back = ZBundle.FromJson(bundle.ToJson());
            Check.Equal("2026-12-31T23:59:59", back.Scripts[0].Triggers[0].Blocks[0].Args["Text"].Value, "a text that looks like a date stays");
            Check.Equal("\\/Date(1700000000000)\\/", back.Scripts[0].Triggers[0].Blocks[1].Args["Text"].Value, "also the old date form");
            Check.Equal("2026-01-01T00:00:00Z", back.Variables[0].Default.Value, "variable start value");
            Check.Equal(bundle.ToJson(), back.ToJson(), "same after reading");
            Check.Equal("2026-12-31T23:59:59", ZJson.Copy(bundle.Scripts[0].Triggers[0].Blocks[0]).Args["Text"].Value, "copy and paste keeps it");

            ZBundle written = ZBundle.FromJson("{\"Variables\":[{\"Name\":\"a\",\"Default\":0.00001},{\"Name\":\"b\",\"Default\":1e21},{\"Name\":\"c\",\"Default\":12345678901234567},{\"Name\":\"d\",\"Default\":-2.5},{\"Name\":\"e\",\"Default\":true},{\"Name\":\"f\",\"Default\":{\"object\":{\"Path\":\"Door\"}}}]}");
            Check.Equal("0.00001", written.Variables[0].Default.Value, "small numbers written by hand");
            Check.Equal("1000000000000000000000", written.Variables[1].Default.Value, "big numbers written by hand");
            Check.Equal("12345678901234567", written.Variables[2].Default.Value, "long whole numbers");
            Check.Equal("-2.5", written.Variables[3].Default.Value, "negative");
            Check.Equal("true", written.Variables[4].Default.Value, "yes/no");
            Check.Equal("Door", written.Variables[5].Default.Object?.Path, "object written in small letters");

            ZText.Turkish = true;
            foreach (string broken in new[] { "", "null", "{\"Format\": 99}" })
            {
                string message = null;
                try { ZBundle.FromJson(broken); }
                catch (System.FormatException error) { message = error.Message; }
                Check.True(message != null && (message.Contains("dosya") || message.Contains("Güncelle")), "Turkish: " + message);
            }

            ZText.Turkish = false;
        }

        public static void ModManifests()
        {
            ZModDef mod = ZModDef.FromJson("{\"Id\":\"arena\",\"Maps\":[null],\"Spawns\":null}");
            Check.True(mod.Name == "arena" && mod.Maps.Count == 0 && mod.Spawns.Count == 0, "missing and empty entries are dropped");

            ZText.Turkish = true;
            foreach (string broken in new[] { "", "{", "{\"Id\":\"a b\"}", "{\"Format\": 99}" })
            {
                string message = null;
                try { ZModDef.FromJson(broken); }
                catch (System.FormatException error) { message = error.Message; }
                Check.True(message != null && (message.Contains("mod.json") || message.Contains("güncelle")), "Turkish: " + message);
            }

            ZText.Turkish = false;
        }

        public static void Fuzzing()
        {
            string[] ids =
            {
                "flow.if", "flow.switch", "flow.case", "flow.repeat", "flow.while", "flow.foreach", "flow.foreachplayer", "flow.break", "flow.continue", "flow.stop", "flow.stopothers", "flow.return",
                "flow.wait", "flow.waituntil", "flow.background", "flow.after", "flow.every", "flow.chance", "flow.random", "flow.randomcase", "flow.cooldown", "flow.once", "flow.group", "flow.comment", "flow.call",
                "var.set", "var.add", "list.add", "list.remove", "list.clear", "api.call", "event.cancel", "event.allow", "player.heal", "ui.hint", "item.give", "object.move", "player.setrole", "nothing.here", null,
            };
            string[] texts = { "player", "score", "money", "x", "[1, 2]", "true", "ClassD", "everyone", "player.Health", "damage", "", "  ", "Reward", "names", "money[player]", "thing", "(", "{", "\"{x}\"", "i", "this", "1,5", "item" };
            string[] events = { "Player.Hurting", "Player.Joined", "Server.RoundStarted", "Timer.Every", "Object.Interacted", "Command.Used", "Nope", null };
            string[] types = { "number", "text", "bool", "Player", "list:Player", "list:text", "vector", "color", "enum:RoleTypeId", "any", "list:list:number", "Plyer", "", null };
            ZCatalog catalog = Sample.Catalog();
            System.Random random = new System.Random(777);
            string Pick(string[] from) => from[random.Next(from.Length)];
            int id = 0;
            ZBlockDef Block(int depth)
            {
                string type = Pick(ids);
                ZBlockDef block = new ZBlockDef { Id = "b" + id++, Type = type, Disabled = random.Next(10) == 0 };
                ZActionDef action = catalog.FindAction(type);
                foreach (ZParamDef param in action?.Params ?? new List<ZParamDef>())
                    if (random.Next(4) != 0)
                        block.Args[param.Name] = random.Next(15) == 0 ? new ZArg(new ZObjectRef { Id = 3, Path = "a" }) : new ZArg(Pick(texts));
                if (random.Next(5) == 0)
                    block.Args["$" + Pick(texts)] = new ZArg(Pick(texts));
                if (random.Next(6) == 0)
                    block.Store = Pick(texts);
                if (depth < 3 && (action?.HasBody == true || random.Next(10) == 0))
                    for (int i = random.Next(3); i > 0; i--)
                        block.Body.Add(Block(depth + 1));
                if (depth < 3 && action?.HasElse == true && random.Next(2) == 0)
                    block.Else.Add(Block(depth + 1));
                return block;
            }

            int failures = 0;
            for (int round = 0; round < 600 && failures < 3; round++)
            {
                id = 0;
                ZBundle bundle = new ZBundle { Name = "f" };
                ZScriptDef script = new ZScriptDef { Id = random.Next(5) == 0 ? null : "s1", Object = random.Next(2) == 0 ? new ZObjectRef { Path = "a" } : null };
                if (random.Next(3) == 0)
                    script.Owners.Add("command:c");
                for (int v = random.Next(3); v > 0; v--)
                    script.Variables.Add(new ZVariableDef { Name = Pick(texts), Type = Pick(types), PerPlayer = random.Next(2) == 0, Saved = random.Next(3) == 0, Default = random.Next(2) == 0 ? new ZArg(Pick(texts)) : null });
                foreach (string name in new[] { "score", "money", "names" })
                    if (random.Next(2) == 0)
                        bundle.Variables.Add(new ZVariableDef { Name = name, Type = Pick(types), PerPlayer = name == "money" });
                if (random.Next(3) == 0)
                    bundle.Settings.Add(new ZSettingDef { Name = Pick(texts), Type = Pick(types), Default = Pick(texts) });
                ZRoutineDef routine = Routine(random.Next(3) == 0 ? Pick(texts) : "Reward", Pick(types));
                for (int k = random.Next(3); k > 0; k--)
                    routine.Inputs.Add(new ZFieldDef { Name = Pick(texts), Type = Pick(types), Default = random.Next(3) == 0 ? Pick(texts) : null, Optional = random.Next(2) == 0 });
                for (int k = random.Next(4); k > 0; k--)
                    routine.Blocks.Add(Block(0));
                bundle.Functions.Add(routine);
                if (random.Next(3) == 0)
                    bundle.Commands.Add(new ZCommandDef { Id = "c", Name = Pick(texts), Inputs = { new ZFieldDef { Name = Pick(texts), Type = Pick(types) }, new ZFieldDef { Name = "amount", Type = "rest" } } });
                if (random.Next(4) == 0)
                    bundle.Items.Add(new ZItemDef { Id = Pick(texts), BaseItem = Pick(texts), Spawns = { new ZSpawnDef { Where = "room", Target = Pick(texts) } } });
                if (random.Next(4) == 0)
                    bundle.Huds.Add(new ZHudDef { Id = "h", Text = Pick(texts), VisibleWhen = Pick(texts) });

                ZTriggerDef trigger = new ZTriggerDef { Id = "t1", Event = Pick(events), Disabled = random.Next(8) == 0 };
                if (random.Next(2) == 0)
                    trigger.Conditions.Add(Pick(texts));
                for (int b = random.Next(1, 6); b > 0; b--)
                    trigger.Blocks.Add(Block(0));
                script.Triggers.Add(trigger);
                bundle.Scripts.Add(script);

                try
                {
                    string json = bundle.ToJson();
                    Check.Equal(json, ZBundle.FromJson(json).ToJson(), "identical after reading");
                    ZCompiler.Compile(catalog, ZBundle.FromJson(json));
                    ZCompiler.ScopeAt(catalog, ZBundle.FromJson(json), "s1", "t1", "b" + random.Next(id + 1));
                }
                catch (System.Exception error)
                {
                    failures++;
                    Check.True(false, "round " + round + " threw " + error);
                }
            }
        }

        public static void FlowCatalogIsComplete()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (ZActionDef action in ZFlow.Definitions())
            {
                Check.True(ids.Add(action.Id), action.Id + " is unique");
                Check.True(!string.IsNullOrEmpty(action.Title?.En) && !string.IsNullOrEmpty(action.Title.Tr), action.Id + " has both titles");
                Check.True(!string.IsNullOrEmpty(action.Sentence?.En) && !string.IsNullOrEmpty(action.Sentence.Tr), action.Id + " has both sentences");
                Check.True(!action.HasElse || action.ElseLabel != null, action.Id + " names its second list");
                foreach (ZParamDef param in action.Params)
                    Check.True(param.Label != null && !string.IsNullOrEmpty(param.Label.Tr), action.Id + "." + param.Name + " has a label");
            }
        }
    }
}
