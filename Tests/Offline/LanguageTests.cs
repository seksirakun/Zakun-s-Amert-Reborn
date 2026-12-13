using System.Collections.Generic;
using System.Linq;

namespace ZamertNext.Tests
{
    internal static class LanguageTests
    {
        private static void Good(string text, string type, ZType expected = null)
        {
            ZNode node = Sample.Bind(text, expected ?? ZType.Any, out ZDiagnostics diagnostics);
            Check.True(node != null && !diagnostics.HasErrors, "'" + text + "' should work but: " + string.Join(" | ", diagnostics.Items));
            if (node != null)
                Check.Equal(type, node.Type.ToString(), "type of '" + text + "'");
        }

        private static void Bad(string text, string part, ZType expected = null, string suggestion = null)
        {
            ZNode node = Sample.Bind(text, expected ?? ZType.Any, out ZDiagnostics diagnostics);
            Check.True(node == null && diagnostics.HasErrors, "'" + text + "' should be refused");
            if (!diagnostics.HasErrors)
                return;

            ZDiagnostic first = diagnostics.Items.First(x => x.Severity == ZSeverity.Error);
            Check.True(first.Message.En.Contains(part), "'" + text + "' says '" + first.Message.En + "', expected it to mention '" + part + "'");
            Check.True(!string.IsNullOrEmpty(first.Message.Tr), "'" + text + "' has no Turkish message");
            Check.True(first.Start >= 0 && first.Start + first.Length <= System.Math.Max(1, text.Length) + 1, "'" + text + "' marks " + first.Start + "+" + first.Length);
            if (suggestion != null)
                Check.Equal(suggestion, first.Suggestion, "suggestion for '" + text + "'");
        }

        public static void Literals()
        {
            Good("5", "number");
            Good("1.5", "number");
            Good(".5", "number");
            Good("-3", "number");
            Good("\"hi\"", "text");
            Good("'hi'", "text");
            Good("“curly”", "text");
            Good("true", "bool");
            Good("evet", "bool");
            Good("#FF0000", "color");
            Good("#FF000080", "color");
            Good("[1, 2, 3]", "list:number");
            Good("[]", "list:any");
            Good("null", "any");
            Good("1,5", "number", ZType.Number);
        }

        public static void Operators()
        {
            Good("1 + 2 * 3 - 4 / 2 % 5 ^ 2", "number");
            Good("-score ^ 2", "number");
            Good("2 ^ -1", "number");
            Good("score > 3 and score < 10 or not player.IsAlive", "bool");
            Good("score > 3 && score < 10 || !player.IsAlive", "bool");
            Good("score > 3 ve score < 10 veya değil player.IsAlive", "bool");
            Good("player.Position + vec(0, 1, 0)", "vector");
            Good("player.Position * 2", "vector");
            Good("2 * player.Position", "vector");
            Good("-player.Position", "vector");
            Good("\"a\" + 5", "text");
            Good("score = 5", "bool");
            Good("score == 5 ? \"a\" : \"b\"", "text");
            Good("attacker ?? player", "Player");
            Good("player.IsAlive ? 1 : score > 3 ? 2 : 3", "number");
            Good("[1] + [2]", "list:number");
        }

        public static void Enums()
        {
            Good("player.Role == ClassD", "bool");
            Good("ClassD == player.Role", "bool");
            Good("player.Role == \"classd\"", "bool");
            Good("player.Role is ClassD", "bool");
            Good("player.Role is not ClassD", "bool");
            Good("player.Role in [ClassD, Scientist]", "bool");
            Good("player.Role not in [ClassD, Scientist]", "bool");
            Good("[ClassD, Scientist] contains player.Role", "bool");
            Good("RoleTypeId.ClassD", "enum:RoleTypeId");
            Good("ClassD", "enum:RoleTypeId", ZType.Enum("RoleTypeId"));
            Good("player.IsAlive ? ClassD : Scientist", "enum:RoleTypeId", ZType.Enum("RoleTypeId"));
            Good("player.HasItem(KeycardO5)", "bool");
            Good("[Checkpoints, Intercom]", "list:enum:DoorPermissionFlags", ZType.Enum("DoorPermissionFlags"));
            Bad("player.Role == ClasD", "Did you mean ClassD", null, "ClassD");
            Bad("player.Role == \"ClasD\"", "ClassD", null, "ClassD");
            Bad("RoleTypeId.Clasd", "ClassD", null, "ClassD");
            Bad("player.HasItem(KeycardO6)", "KeycardO5", null, "KeycardO5");
            Bad("player.Role == ClassD or Scientist", "in [ClassD, Scientist]");
            Bad("[ClassD, Scientist]", "needs a role", ZType.Enum("RoleTypeId"));
        }

        private static ZDiagnostics Problems(string text, ZType expected = null, ZScope scope = null, ZCatalog catalog = null)
        {
            ZDiagnostics diagnostics = new ZDiagnostics();
            new ZBinder(catalog ?? Sample.Catalog(), scope ?? Sample.Scope(), diagnostics, new ZPlace()).Expression(text, expected ?? ZType.Any);
            return diagnostics;
        }

        private static string All(ZDiagnostics diagnostics) => string.Join(" | ", diagnostics.Items.Select(x => x.Severity + ": " + x.Message.En));

        private static void Says(string text, string part, ZType expected = null, ZScope scope = null, ZCatalog catalog = null)
        {
            ZDiagnostics diagnostics = Problems(text, expected, scope, catalog);
            Check.True(diagnostics.Items.Any(x => x.Message.En.Contains(part)), "'" + text + "' says: " + All(diagnostics) + ", expected it to mention '" + part + "'");
            Check.True(diagnostics.Items.All(x => !string.IsNullOrEmpty(x.Message.Tr)), "'" + text + "' has no Turkish message");
        }

        private static void Warns(string text, string part, ZType expected = null, ZScope scope = null)
        {
            ZDiagnostics diagnostics = Problems(text, expected, scope);
            Check.True(!diagnostics.HasErrors, "'" + text + "' still works: " + All(diagnostics));
            Check.True(diagnostics.Items.Any(x => x.Severity == ZSeverity.Warning && x.Message.En.Contains(part)), "'" + text + "' warns: " + All(diagnostics) + ", expected '" + part + "'");
        }

        private static void Quiet(string text, ZType expected = null)
        {
            ZDiagnostics diagnostics = Problems(text, expected);
            Check.True(diagnostics.Items.Count == 0, "'" + text + "' has nothing to say: " + All(diagnostics));
        }

        private static void Fixes(string text, string result, ZType expected = null)
        {
            ZDiagnostics diagnostics = Problems(text, expected);
            ZDiagnostic first = diagnostics.Items.FirstOrDefault(x => x.Suggestion != null);
            Check.True(first != null && first.Start >= 0 && first.Length > 0 && first.Start + first.Length <= text.Length, "'" + text + "' offers a fix: " + All(diagnostics));
            if (first == null || first.Start + first.Length > text.Length)
                return;
            string repaired = text.Substring(0, first.Start) + first.Suggestion + text.Substring(first.Start + first.Length);
            Check.Equal(result, repaired, "the fix button on '" + text + "'");
        }

        public static void FixButtons()
        {
            Fixes("player.Nickname.Uper()", "player.Nickname.Upper()");
            Fixes("player.Nickname.Uper() + \"a\"", "player.Nickname.Upper() + \"a\"");
            Fixes("\"You have {scor} points\"", "\"You have {score} points\"");
            Fixes("\"a\" + \"{player.Nicknme}\"", "\"a\" + \"{player.Nickname}\"");
            Fixes("RoleTypeId.Clasd == player.Role", "RoleTypeId.ClassD == player.Role");
            Fixes("score * 1,5", "score * 1.5");
            Fixes("(1,5 + score)", "(1.5 + score)");
            Fixes("5 saniye", "5", ZType.Number);
            Fixes("50%", "50", ZType.Number);
            Fixes("x.Upper() + y", "\"x\".Upper() + y");

            foreach (string text in new[] { "1.5,2", "1,5.5", ".1,5", "(50)%" })
            {
                ZDiagnostics refused = Problems(text);
                Check.True(refused.HasErrors && refused.Items.All(x => x.Suggestion == null), "no button for '" + text + "': " + All(refused));
            }

            ZDiagnostics diagnostics = Problems("\"\\\"{scor}\"");
            Check.True(diagnostics.HasErrors && diagnostics.Items.All(x => x.Suggestion == null), "no button after an escape: " + All(diagnostics));
            Check.True(diagnostics.Items[0].Start == 0 && diagnostics.Items[0].Length == 10, "the whole text is marked: " + diagnostics.Items[0].Start + "+" + diagnostics.Items[0].Length);
        }

        public static void SpecialCharacters()
        {
            Good("player​.Health﻿", "number");
            Good("sco​re + 1", "number");
            Says("score \U0001F600", "'\U0001F600' does not belong");
            Says("score \u0001", "'?' does not belong");
            Says("{score} > 5", "Braces { } are only for texts");
            Says("score > }", "Braces { } are only for texts");
            Says("ÇĞŞİÜÖ + 1", "not known");
        }

        public static void Numbers()
        {
            Bad(new string('9', 400), "number is too big");
            Good("1,5", "number");
            Good("-1,5", "number");
            Says("score * 1,5", "Write decimals with a point");
            Says("(1,5)", "Write decimals with a point");
            Says("5 saniye", "Write only the number", ZType.Number);
            Says("50 %", "without %", ZType.Number);
            Good("score % 5", "number");
            Good("random(1,5)", "number");
            Good("[1,5]", "list:number");
        }

        public static void TurkishMessages()
        {
            ZDiagnostics diagnostics = Problems("score player");
            Check.True(diagnostics.Items[0].Message.Tr.Contains("veya") && !diagnostics.Items[0].Message.Tr.Contains(" or "), "Turkish words: " + diagnostics.Items[0].Message.Tr);
            diagnostics = Problems("1 < 2 < 3");
            Check.True(diagnostics.Items[0].Message.Tr.Contains("b < c") && diagnostics.Items[0].Message.Tr.Contains(" ve "), "Turkish words: " + diagnostics.Items[0].Message.Tr);
            diagnostics = Problems("player.Role == ClasD");
            Check.True(!diagnostics.Items[0].Message.En.Contains("RoleTypeId"), "no code words: " + diagnostics.Items[0].Message.En);
            diagnostics = Problems("player.CurrentItem + 1");
            Check.True(diagnostics.Items[0].Message.Tr.Contains("eşya") && !diagnostics.Items[0].Message.Tr.Contains("Item"), "Turkish words: " + diagnostics.Items[0].Message.Tr);
            Says("player.CurrentItem.Nothing", "An item has no");
            Says("player.CurrentItem", "needs a number, but it is an item", ZType.Number);
            Says("player.Role == \"Zzz\"", "There is no role called");
        }

        public static void Huge()
        {
            foreach (string text in new[]
            {
                "1" + string.Concat(Enumerable.Repeat("+1", 100000)),
                "player" + string.Concat(Enumerable.Repeat(".x", 100000)),
                "names" + string.Concat(Enumerable.Repeat("[0]", 100000)),
                "true" + string.Concat(Enumerable.Repeat(" or true", 100000)),
                "attacker" + string.Concat(Enumerable.Repeat("??attacker", 100000)),
                "\"a\"" + string.Concat(Enumerable.Repeat(".Upper()", 100000)),
                new string('(', 100000),
                new string('[', 100000),
                string.Concat(Enumerable.Repeat("x=>", 100000)),
            })
            {
                System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
                ZNode node = Sample.Bind(text, ZType.Any, out ZDiagnostics diagnostics);
                Check.True(node == null && diagnostics.HasErrors && watch.ElapsedMilliseconds < 2000, "too long is refused quickly: " + text.Substring(0, 20));
                Check.True(diagnostics.Items[0].Message.En.Length < 300, "a short message: " + diagnostics.Items[0].Message.En.Length);
            }

            Good("1" + string.Concat(Enumerable.Repeat("+1", 150)), "number");
            Good("score in [" + string.Join(", ", Enumerable.Range(0, 5000)) + "]", "bool");
            foreach (string text in new[] { "score " + new string('a', 5000), "a" + new string('b', 5000), "player." + new string('c', 5000), new string('d', 5000) + "()" })
                Check.True(Problems(text).Items.All(x => x.Message.En.Length < 300 && x.Message.Tr.Length < 300), "a long name is shortened: " + text.Substring(0, 12));

            string nested = "{score}";
            for (int i = 0; i < 12; i++)
                nested = "{\"" + nested.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"" + string.Concat(Enumerable.Repeat(" + 1", 150)) + "}";
            Check.True(Template(nested, out _) == null, "too deep is refused");
        }

        public static void Fuzzing()
        {
            string[] pieces =
            {
                "player", "score", "money", "everyone", "where", "random", "Round", "RoleTypeId", "ClassD", "Coin", "Health", "Upper", "x", "this",
                ".", ".", "(", "(", ")", ")", "[", "]", "{", "}", ",", ",", "+", "-", "*", "/", "%", "^", "=", "==", "!=", "<", ">=", "&&", "||", "!", "??", "?", ":", "=>",
                " ", " ", " ", "and", "or", "not", "is", "in", "contains", "ve", "veya", "değil", "true", "boş",
                "\"", "'", "“", "”", "‘", "’", "\\", "#", "#FF", "1", "1,5", ".5", "999999999999999999999", "İ", "ı", "ş", "\U0001F600", "​", "\n", "\0",
            };
            ZType[] expected = { ZType.Any, ZType.Number, ZType.Bool, ZType.Text, ZType.Vector, ZType.Player, ZType.Players, ZType.Enum("RoleTypeId"), ZType.List(ZType.Enum("DoorPermissionFlags")) };
            System.Random random = new System.Random(12345);
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            ZCatalog catalog = Sample.Catalog();
            int failures = 0;
            for (int i = 0; i < 4000 && failures < 3; i++)
            {
                System.Text.StringBuilder built = new System.Text.StringBuilder();
                for (int length = random.Next(1, 20); length > 0; length--)
                    built.Append(pieces[random.Next(pieces.Length)]);
                string text = built.ToString();
                try
                {
                    ZDiagnostics diagnostics = new ZDiagnostics();
                    ZNode node = new ZBinder(catalog, Sample.Scope(), diagnostics, new ZPlace()).Expression(text, expected[random.Next(expected.Length)]);
                    Check.True(node != null || diagnostics.HasErrors, "refused without saying why: " + text);
                    new ZBinder(catalog, Sample.Scope(), diagnostics, new ZPlace()).Template(text);
                    new ZBinder(catalog, Sample.Scope(), diagnostics, new ZPlace()).Target(text);
                    foreach (ZDiagnostic item in diagnostics.Items)
                        Check.True(item.Suggestion == null || item.Start >= 0 && item.Start + item.Length <= text.Length, "a fix outside the text: " + text);
                }
                catch (System.Exception error)
                {
                    failures++;
                    Check.True(false, "'" + text + "' threw " + error);
                }
            }

            Check.True(watch.ElapsedMilliseconds < 10000, "fuzzing took " + watch.ElapsedMilliseconds);
        }

        public static void Comparisons()
        {
            Warns("player == \"Ali\"", "never equal to a text");
            Warns("\"Ali\" != attacker", "never equal to a text");
            Warns("player.CurrentItem == \"Coin\"", ".Type");
            Warns("player in [\"Ali\", \"Veli\"]", "never equal to a text");
            Warns("player.Role == [ClassD, Scientist]", "in [A, B]");
            Warns("everyone != player", "one is a list");
            Warns("player.Role in [1, 2]", "never be equal");
            Warns("[1, 2] contains player", "never be equal");
            Quiet("player.Nickname == \"Ali\"");
            Quiet("score == \"5\"");
            Quiet("player == attacker");
            Quiet("player in everyone");
            Quiet("everyone == scps");
            Quiet("names contains \"a\"");
            Quiet("player.Role in [ClassD, Scientist]");
            Quiet("attacker == nothing");
            Says("\"ClasD\"", "There is no role called", ZType.List(ZType.Enum("RoleTypeId")));
        }

        public static void Guidance()
        {
            ZScope empty = new ZScope();
            Says("Player", "no player here", null, empty);
            Says("Player.Nickname", "no player here", null, empty);
            ZCatalog catalog = Sample.Catalog();
            catalog.Types.Add(new ZTypeDef { Name = "Door", Members = { Sample.Value("IsOpened", "bool", true), new ZValueDef { Name = "Total", Type = "number", Static = true } } });
            catalog.Invalidate();
            Says("Door.IsOpened", "belongs to one door", null, null, catalog);
            Says("everyone.HasItem(Coin)", "This is a list");
            Says("this.Position", "'this' is the object", null, empty);
            Says("sortby(everyone, 1)", "no function called");

            Check.Equal(1, Problems("unknownThing.Upper()").Errors, "one problem, not a second one about it");
            Check.Equal(1, Problems("player.Helth.Upper()").Errors, "one problem, not a second one about it");

            Says("where(everyone, Health < 50)", "Write it.Health");
            Says("where(everyone, x => Health < 50)", "Write x.Health");
            Warns("where(everyone, money > 5)", "money[it]");
            Warns("map(everyone, p => money)", "money[p]");
            Quiet("where(everyone, x => money[x] > money)");
            Quiet("where(everyone, player => money > 5)");
            Quiet("where(everyone, x => x.Health > money)");

            Says("money[everyone]", "For each player");
            Says("names[player]", "one list for everyone");
            ZScope bags = Sample.Scope();
            bags.Declare(new ZSymbol { Name = "bag", Type = ZType.List(ZType.Text), Kind = ZSymbolKind.Variable, Writable = true, Definition = new ZVariableDef { Name = "bag", PerPlayer = true } });
            Says("bag[0]", "chooses the player", null, bags);

            ZScope named = Sample.Scope();
            named.Declare(new ZSymbol { Name = "round", Type = ZType.Number, Kind = ZSymbolKind.Variable, Writable = true, Definition = new ZVariableDef { Name = "round" } });
            Check.True(Sample.Bind("Round.IsStarted and round > 1", ZType.Bool, out ZDiagnostics diagnostics, named) != null, "a variable named like a part of the game: " + All(diagnostics));

            ZScope shadow = new ZScope();
            shadow.Declare(new ZSymbol { Name = "damage", Type = ZType.Number, Kind = ZSymbolKind.Variable, Writable = true, Definition = new ZVariableDef { Name = "damage" } });
            ZScope ev = new ZScope(shadow);
            ev.Declare(new ZSymbol { Name = "damage", Type = ZType.Number, Kind = ZSymbolKind.Event });
            Warns("damage > 1", "is the event's value here", null, ev);

            ZCatalog events = Sample.Catalog();
            ZDiagnostics unknown = Problems("damage", null, empty, events);
            Check.True(unknown.Items[0].Message.En.Contains("only some events have"), "a value of another event: " + All(unknown));

            ZDiagnostics target = new ZDiagnostics();
            Check.True(new ZBinder(Sample.Catalog(), Sample.Scope(), target, new ZPlace()).Target("score = 5") == null && target.Items[0].Message.En.Contains("Write only the name"), "a whole assignment in the name field: " + All(target));
            target = new ZDiagnostics();
            Check.True(new ZBinder(Sample.Catalog(), new ZScope(), target, new ZPlace()).Target("this") == null && target.HasErrors, "'this' is not a new variable");
        }

        public static void Braces()
        {
            Check.True(Template("{score > 1 ? “}” : 'x'}", out ZDiagnostics diagnostics) != null, "brace inside curly quotes: " + All(diagnostics));
            Check.True(Template("{\"content\": \"{player.Nickname} joined\"}", out diagnostics) == null && diagnostics.Items[0].Message.En.Contains("{{"), "written like code: " + All(diagnostics));
            Check.True(Template("{score:{0}}", out diagnostics) == null && diagnostics.HasErrors, "a brace in a format");
            Check.True(Template("{{\"content\": \"{player.Nickname} joined\"}}", out diagnostics) != null, "doubled braces write code: " + All(diagnostics));
            Check.True(Template("{roundTime:mm:ss} {score:0.0}", out diagnostics) != null, "formats: " + All(diagnostics));
        }

        public static void Members()
        {
            Good("player.Health", "number");
            Good("PLAYER.health", "number");
            Good("player.CurrentItem.Type == Medkit", "bool");
            Good("player.Room.Name == Lcz914", "bool");
            Good("player.Position.y", "number");
            Good("player.Items.Count", "number");
            Good("player.Items.First.Type", "enum:ItemType");
            Good("player.Nickname.Upper()", "text");
            Good("Round.IsStarted", "bool");
            Good("everyone.Count", "number");
            Bad("player.Helth", "Did you mean Health", null, "Health");
            Bad("player.HasItem", "brackets");
            Bad("player.Nickname.Length()", "no brackets");
            Bad("everyone.Nickname", "This is a list");
            Bad("Round", "needs something after it");
            Bad("player.", "A name must follow the dot");
            Bad("score.x", "has no 'x'");
        }

        public static void SpecialKinds()
        {
            Good("player.CurrentItem.Levels", "number");
            Good("player.CurrentItem.Flashlight", "bool");
            Good("player.CurrentItem.Mode", "any");
            Bad("player.CurrentItem.Nothing", "has no 'Nothing'");
            foreach (KeyValuePair<string, bool> pair in new Dictionary<string, bool> { { "player.CurrentItem.Ammo", true }, { "player.CurrentItem.Flashlight", true }, { "player.CurrentItem.Levels", false }, { "player.CurrentItem.Type", false } })
                Check.Equal(pair.Value, new ZBinder(Sample.Catalog(), Sample.Scope(), new ZDiagnostics(), new ZPlace()).Target(pair.Key) != null, "can be changed: " + pair.Key);
        }

        public static void Functions()
        {
            Good("random(1, 10)", "number");
            Good("max(1, 2, 3, score)", "number");
            Good("distance(player.Position, attacker)", "number");
            Good("where(everyone, x => x.Health < 50)", "list:Player");
            Good("where(everyone, it.Health < 50).Count", "number");
            Good("map(everyone, x => x.Nickname)", "list:text");
            Good("pick(everyone).Nickname", "text");
            Good("count(where(everyone, p => p.Role == ClassD))", "number");
            Bad("randm(1, 2)", "Did you mean random", null, "random");
            Bad("random(1)", "Write it as random(from, to)");
            Bad("random", "is a function");
            Bad("random(\"a\", player)", "needs a number");
            Bad("where(everyone, x => x.Helth < 50)", "Did you mean Health");
            Bad("x => 5", "only works inside");
        }

        public static void Variables()
        {
            Good("score", "number");
            Good("money", "number");
            Good("money[attacker]", "number");
            Good("names[0]", "text");
            Bad("scor", "Did you mean score", null, "score");
            Bad("score[player]", "one value for everyone");
            Bad("money[5]", "needs a player");
            Bad("hello", "must be in quotes", null, "\"hello\"");

            ZScope empty = new ZScope();
            empty.Declare(new ZSymbol { Name = "money", Type = ZType.Number, Kind = ZSymbolKind.Variable, Writable = true, Definition = new ZVariableDef { Name = "money", PerPlayer = true } });
            Check.True(Sample.Bind("money", ZType.Any, out ZDiagnostics diagnostics, empty) == null && diagnostics.Items[0].Message.En.Contains("no player here"), "per-player variable without a player");
            Check.True(Sample.Bind("player.Health", ZType.Any, out diagnostics, empty) == null && diagnostics.Items[0].Message.En.Contains("There is no player here"), "player without a player event");
            foreach (string text in new[] { "player", "money[player]", "player.Nickname" })
            {
                Check.True(Sample.Bind(text, ZType.Any, out diagnostics, empty) == null && diagnostics.Items.Any(x => x.Message.En.Contains("no player here")), "no player for " + text);
            }

            Check.True(Sample.Bind("Player.Count", ZType.Number, out diagnostics, empty) != null, "the class itself still works: " + string.Join("|", diagnostics.Items));
        }

        public static void Syntax()
        {
            Bad("", "Nothing is written");
            Bad("1 +", "missing");
            Bad("(1 + 2", ") is missing");
            Bad("[1, 2", "] or a comma");
            Bad("\"open", "closing quote");
            Bad("1 < 2 < 3", "two things at a time");
            Bad("score player", "left over");
            Bad("and 5", "missing before");
            Bad("5abc", "cannot start with a number");
            Bad("#12", "#RRGGBB");
            Bad("score ~ 3", "does not belong");
            Bad("random(1,", "missing");
            Bad("score ? 1", "needs a :");
            Bad("5 > \"a\" > 3", "two things");
            Bad(new string('(', 200) + "1" + new string(')', 200), "nested too deeply");
            Bad(new string('-', 200) + "score", "nested too deeply");
            Bad("player - 5", "does not work between");
            Bad("player + 5", "does not work between");
            Bad("not", "missing");
        }

        public static void NeverThrows()
        {
            string[] samples =
            {
                "player.Role in [ClassD, Scientist] and distance(player.Position, attacker.Position) < 1.5 ? \"a {score:0}\" : 'b'",
                "where(everyone, x => x.Health < 50 || x.Role == ClassD).Count >= max(1, 2) ?? #FF00FF",
                "money[attacker] ^ 2 - -3 * (1 + 2) % 4 is not null",
            };
            foreach (string sample in samples)
            {
                for (int i = 0; i <= sample.Length; i++)
                {
                    Sample.Bind(sample.Substring(0, i), ZType.Any, out _);
                    if (i < sample.Length)
                        Sample.Bind(sample.Remove(i, 1), ZType.Any, out _);
                    foreach (char extra in "(){}[]\"'.,:?<>=!#")
                        Sample.Bind(sample.Insert(i, extra.ToString()), ZType.Any, out _);
                }
            }

            Check.True(true, "survived");
        }

        private static ZTemplate Template(string text, out ZDiagnostics diagnostics)
        {
            diagnostics = new ZDiagnostics();
            return new ZBinder(Sample.Catalog(), Sample.Scope(), diagnostics, new ZPlace()).Template(text);
        }

        public static void Templates()
        {
            ZTemplate template = Template("Hi {player.Nickname}, {{score}} is {score:0.0} at {player.IsAlive ? 1 : 2}", out ZDiagnostics diagnostics);
            Check.True(template != null, "template works: " + string.Join(" | ", diagnostics.Items));
            if (template != null)
            {
                Check.Equal(6, template.Parts.Count, "parts");
                Check.Equal("0.0", template.Parts[3].Format, "format");
                Check.Equal(", {score} is ", template.Parts[2].Text, "escaped braces");
                Check.Equal(null, template.Parts[5].Format, "ternary is not a format");
            }

            Check.Equal("mm:ss", Template("{roundTime:mm:ss}", out _)?.Parts[0].Format, "time format");
            Check.Equal("<b>plain</b> }", Template("<b>plain</b> }", out _)?.PlainText(), "plain text");
            Check.True(Template("{player.Helth}", out diagnostics) == null && diagnostics.Items[0].Suggestion == "Health", "bad name in text");
            Check.True(Template("{score", out diagnostics) == null && diagnostics.Items[0].Message.En.Contains("never closed"), "open brace");
            Check.True(Template("{}", out diagnostics) == null && diagnostics.HasErrors, "empty braces");
            Check.True(Template("it's {score} o'clock", out diagnostics) != null, "apostrophes outside braces");
            Check.True(Template("{score > 1 ? \"}\" : 'x'}", out diagnostics) != null, "brace inside quotes: " + string.Join(" | ", diagnostics.Items));
            Good("\"Hi {player.Nickname}\" + 5", "text");
            Good("\"Hi {player.Nickname}\"", "text");
            Bad("\"Hi {player.Nicknme}\"", "Did you mean Nickname");
        }

        public static void Names()
        {
            Check.Equal("Player hurting", ZNames.Humanize("PlayerHurting"));
            Check.Equal("Scp 173", ZNames.Humanize("Scp173"));
            Check.Equal("Round is started", ZNames.Humanize("RoundIsStarted"));
            Check.Equal("isAllowed", ZNames.Camel("IsAllowed"));
            Check.Equal("itemType", ZNames.Camel("ItemType"));
            Check.Equal("0", ZNames.Number(-0.0001));
            Check.Equal("1.5", ZNames.Number(1.5));
            Check.Equal("0", ZNames.Number(double.NaN));
            Check.Equal("ClassD", ZNames.Closest("clasd", new[] { "ClassD", "Scientist" }));
            Check.Equal("kapi", ZNames.Closest("kapı", new List<string> { "kapi", "pencere" }));
            Check.Equal(null, ZNames.Closest("xyzzy", new[] { "ClassD", "Scientist" }));
            Check.Equal("score", ZNames.LikelyTypo("scre", new[] { "name", "score" }));
            Check.Equal("kapi", ZNames.LikelyTypo("Kapı", new[] { "kapi" }));
            Check.Equal(null, ZNames.LikelyTypo("rest", new[] { "result" }));
            Check.Equal(null, ZNames.LikelyTypo("score2", new[] { "score1" }));
            Check.True(ZNames.TryNumber("1,5", out double comma) && comma == 1.5, "decimal comma");
            Check.True(ZNames.TryNumber("1.5", out double dot) && dot == 1.5, "decimal point");
            Check.True(ZNames.Same("ITEM", "item"), "case without culture");
        }

        public static void Types()
        {
            foreach (string text in new[] { "any", "number", "list:Player", "enum:RoleTypeId", "list:enum:ItemType", "list:list:number", "Player", "vector" })
                Check.Equal(text, ZType.Parse(text).ToString(), "round trip");
            ZType endless = ZType.Parse(string.Concat(Enumerable.Repeat("list:", 100000)) + "number");
            Check.True(endless.IsList && endless.ToString().Length < 500 && endless.GetHashCode() != 0 && endless.Label().Length < 500, "a type of lists without end");
            ZCatalog catalog = Sample.Catalog();
            Check.True(catalog.CanConvert(ZType.Object("KeycardItem"), ZType.Object("Item")), "subtype");
            Check.True(catalog.CanConvert(ZType.Object("Item"), ZType.Object("KeycardItem")), "maybe a subtype");
            Check.True(!catalog.CanConvert(ZType.Object("Room"), ZType.Object("Item")), "unrelated");
            Check.True(catalog.CanConvert(ZType.Player, ZType.Players), "one player where a list is wanted");
            Check.True(catalog.CanConvert(ZType.Player, ZType.Vector), "player as a position");
            Check.True(catalog.CanConvert(ZType.Player, ZType.SceneObject), "player as an object");
            Check.True(!catalog.CanConvert(ZType.Player, ZType.Number), "player is not a number");
        }
    }
}
