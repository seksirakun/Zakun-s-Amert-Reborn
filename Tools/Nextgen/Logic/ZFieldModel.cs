using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ZamertNext.Studio
{
    public enum ZWidget
    {
        Formula,
        Number,
        Toggle,
        Enum,
        Flags,
        Choice,
        Text,
        MultilineText,
        Vector,
        Color,
        SceneObject,
        Players,
        Player,
        Name,
        Target,
        Condition,
        LocalName,
    }

    public static class ZFieldModel
    {
        public static ZWidget WidgetOf(ZParamDef param, ZCatalog catalog)
        {
            switch (param.Type)
            {
                case ZParamKind.Condition: return ZWidget.Condition;
                case ZParamKind.Target: return ZWidget.Target;
                case ZParamKind.LocalName: return ZWidget.LocalName;
                case "text":
                    if (param.Choices != null && param.Choices.Count > 0)
                        return ZWidget.Choice;
                    if (param.Picker == "multiline")
                        return ZWidget.MultilineText;
                    return string.IsNullOrEmpty(param.Picker) ? ZWidget.Text : ZWidget.Name;
            }

            ZType type = param.ValueType;
            switch (type.Kind)
            {
                case ZKind.Number: return ZWidget.Number;
                case ZKind.Bool: return ZWidget.Toggle;
                case ZKind.Vector: return ZWidget.Vector;
                case ZKind.Color: return ZWidget.Color;
                case ZKind.Enum:
                    ZEnumDef enumeration = catalog.FindEnum(type.Name);
                    return enumeration == null ? ZWidget.Formula : enumeration.Flags ? ZWidget.Flags : ZWidget.Enum;
                default:
                    if (type == ZType.Players)
                        return ZWidget.Players;
                    if (type == ZType.Player)
                        return ZWidget.Player;
                    return type == ZType.SceneObject ? ZWidget.SceneObject : ZWidget.Formula;
            }
        }

        public static bool FitsSimple(ZWidget widget, ZParamDef param, string text, ZCatalog catalog)
        {
            if (string.IsNullOrEmpty(text))
                return true;

            switch (widget)
            {
                case ZWidget.Number: return ZNames.TryNumber(text, out _);
                case ZWidget.Toggle: return ZParser.IsTrue(text.Trim()) || ZParser.IsFalse(text.Trim());
                case ZWidget.Enum: return catalog.FindEnum(param.ValueType.Name)?.FindValue(text.Trim()) != null;
                case ZWidget.Flags: return TryFlags(text, catalog.FindEnum(param.ValueType.Name), out _);
                case ZWidget.Choice: return param.Choices.Any(x => ZNames.Same(x.Value, text));
                case ZWidget.Vector: return TryVector(text, out _, out _, out _) || PlaceLabel(text) != null;
                case ZWidget.Color: return text.TrimStart().StartsWith("#", StringComparison.Ordinal) && ZParser.ReadColor(text) != null;
                case ZWidget.Players:
                case ZWidget.Player: return PlayerChoices(null, widget == ZWidget.Players).Any(x => x.Value == text.Trim()) || IsNpc(param) && (IsThisNpc(text) || TryNpc(text, out _));
                case ZWidget.Condition: return ZConditionModel.TryParse(text) != null;
                case ZWidget.Formula: return false;
                default: return true;
            }
        }

        public static string Number(double value) => Math.Abs(value) < 1e15 ? Math.Round(value, 5).ToString("0.#####", CultureInfo.InvariantCulture) : value.ToString("R", CultureInfo.InvariantCulture);

        public static string StartValue(ZType type, ZCatalog catalog)
        {
            switch (type?.Kind)
            {
                case null:
                case ZKind.Number: return "0";
                case ZKind.Bool: return "true";
                case ZKind.Text: return "\"\"";
                case ZKind.Enum: return catalog.FindEnum(type.Name)?.Values.FirstOrDefault(x => x != "None") ?? "0";
                default: return "null";
            }
        }

        public static string Typed(string input, ZType type, bool many, ZScope scope, ZCatalog catalog)
        {
            string text = (input ?? string.Empty).Trim();
            if (text.Length == 0)
                return text;
            if (!many)
                return One(text, type, scope, catalog);
            if (Bracketed(text, out string inner))
                return "[" + string.Join(", ", SplitItems(inner).Select(x => One(x, type, scope, catalog))) + "]";

            if (IsList(text, scope, catalog))
                return text;
            return "[" + string.Join(", ", SplitItems(text).Select(x => One(x, type, scope, catalog))) + "]";
        }

        public static string TypedCase(string input, ZType type, ZScope scope, ZCatalog catalog)
        {
            string text = (input ?? string.Empty).Trim();
            return Typed(text, type, Bracketed(text, out _) || SplitItems(text).Count > 1, scope, catalog);
        }

        private static string One(string text, ZType type, ZScope scope, ZCatalog catalog)
        {
            switch (type?.Kind)
            {
                case ZKind.Number:
                    return !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _) && ZNames.TryNumber(text, out double number) ? Number(number) : text;
                case ZKind.Enum:
                    return catalog.FindEnum(type.Name)?.FindValue(text) ?? text;
                case ZKind.Text:
                    return IsQuoted(text) || IsFormula(text, scope, catalog) ? text : Quote(text);
                default:
                    return text;
            }
        }

        public static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        private static bool IsQuoted(string text) => "\"'“”‘’".IndexOf(text[0]) >= 0;

        private static bool Bracketed(string text, out string inner)
        {
            bool list = text.Length > 1 && text[0] == '[' && text[text.Length - 1] == ']';
            inner = list ? text.Substring(1, text.Length - 2) : null;
            return list;
        }

        private static bool IsFormula(string text, ZScope scope, ZCatalog catalog)
        {
            try
            {
                if (ZParser.ParseExpression(text) is ZLiteral)
                    return false;
            }
            catch (ZSyntaxException)
            {
                return false;
            }

            return new ZBinder(catalog, scope ?? new ZScope(), new ZDiagnostics(), new ZPlace()).Expression(text, ZType.Any) != null;
        }

        private static bool IsList(string text, ZScope scope, ZCatalog catalog)
        {
            return new ZBinder(catalog, scope ?? new ZScope(), new ZDiagnostics(), new ZPlace()).Expression(text, ZType.Any)?.Type.IsList == true;
        }

        public static bool Fits(string text, ZType type, bool many, ZScope scope, ZCatalog catalog)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
                return false;
            if (type == null || type.IsAny)
                return true;

            bool One(string item)
            {
                if (type.IsEnum && catalog.FindEnum(type.Name)?.FindValue(item) != null)
                    return true;
                if (type.Kind == ZKind.Number && IsQuoted(item))
                    return false;
                ZType found = new ZBinder(catalog, scope ?? new ZScope(), new ZDiagnostics(), new ZPlace()).Expression(item, type)?.Type;
                return found != null && catalog.CanConvert(found, type);
            }

            if (many && Bracketed(value, out string inner))
                return SplitItems(inner).All(One);
            return many && IsList(value, scope, catalog) || One(value);
        }

        public static List<string> SplitItems(string text)
        {
            List<string> items = new List<string>();
            int start = 0;
            int depth = 0;
            char quote = '\0';
            text = text ?? string.Empty;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quote != '\0')
                {
                    if (c == '\\')
                        i++;
                    else if (c == quote || quote == '“' && c == '”' || quote == '‘' && c == '’')
                        quote = '\0';
                    continue;
                }

                if ("\"'“‘".IndexOf(c) >= 0 && text.Substring(start, i - start).Trim().Length == 0)
                    quote = c;
                else if (c == '(' || c == '[' || c == '{')
                    depth++;
                else if (c == ')' || c == ']' || c == '}')
                    depth--;
                else if (c == ',' && depth == 0)
                {
                    items.Add(text.Substring(start, i - start).Trim());
                    start = i + 1;
                }
            }

            items.Add(text.Substring(Math.Min(start, text.Length)).Trim());
            items.RemoveAll(x => x.Length == 0);
            return items;
        }

        public static string Vector(double x, double y, double z) => "vec(" + Number(x) + ", " + Number(y) + ", " + Number(z) + ")";

        public static bool TryVector(string text, out double x, out double y, out double z)
        {
            x = y = z = 0d;
            string value = (text ?? string.Empty).Trim();
            if (!value.StartsWith("vec(", StringComparison.OrdinalIgnoreCase) || !value.EndsWith(")", StringComparison.Ordinal))
                return false;
            string[] parts = value.Substring(4, value.Length - 5).Split(',');
            return parts.Length == 3 && Plain(parts[0], out x) && Plain(parts[1], out y) && Plain(parts[2], out z);
        }

        private static bool Plain(string text, out double value) => double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        public static string Color(float r, float g, float b, float a)
        {
            int Byte(float part) => Math.Max(0, Math.Min(255, (int)Math.Round(part * 255f)));
            string text = "#" + Byte(r).ToString("X2", CultureInfo.InvariantCulture) + Byte(g).ToString("X2", CultureInfo.InvariantCulture) + Byte(b).ToString("X2", CultureInfo.InvariantCulture);
            return Byte(a) == 255 ? text : text + Byte(a).ToString("X2", CultureInfo.InvariantCulture);
        }

        public static string Flags(IEnumerable<string> values)
        {
            List<string> chosen = values.ToList();
            return chosen.Count == 1 ? chosen[0] : "[" + string.Join(", ", chosen) + "]";
        }

        public static bool TryFlags(string text, ZEnumDef enumeration, out List<string> values)
        {
            values = new List<string>();
            if (enumeration == null)
                return false;

            string inner = (text ?? string.Empty).Trim();
            if (inner.StartsWith("[", StringComparison.Ordinal) && inner.EndsWith("]", StringComparison.Ordinal))
                inner = inner.Substring(1, inner.Length - 2);
            foreach (string part in inner.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string value = enumeration.FindValue(part.Trim());
                if (value == null)
                    return false;
                if (!values.Contains(value))
                    values.Add(value);
            }

            return true;
        }

        public static List<ZChoice> PlayerChoices(ZScope scope, bool many)
        {
            List<ZChoice> choices = new List<ZChoice>();
            void Local(string name, string en, string tr)
            {
                if (scope == null || scope.Find(name) is ZSymbol symbol && symbol.Type == ZType.Player)
                    choices.Add(new ZChoice(name, en, tr));
            }

            Local("player", "the player", "oyuncu");
            Local("attacker", "the attacker", "saldıran");
            Local("target", "the target", "hedef");
            if (scope != null)
                foreach (ZSymbol symbol in scope.Visible())
                    if (symbol.Type == ZType.Player && choices.All(x => !ZNames.Same(x.Value, symbol.Name)))
                        choices.Add(new ZChoice(symbol.Name, symbol.Name, symbol.Name));
            if (!many)
                return choices;

            choices.Add(new ZChoice("everyone", "everyone", "herkes"));
            choices.Add(new ZChoice("alive", "everyone alive", "yaşayan herkes"));
            choices.Add(new ZChoice("spectators", "all spectators", "bütün izleyiciler"));
            choices.Add(new ZChoice("humans", "all humans", "bütün insanlar"));
            choices.Add(new ZChoice("scps", "all SCPs", "bütün SCP'ler"));
            choices.Add(new ZChoice("classD", "all Class-D", "bütün D Sınıfı"));
            choices.Add(new ZChoice("scientists", "all scientists", "bütün bilim insanları"));
            choices.Add(new ZChoice("guards", "all guards", "bütün korumalar"));
            choices.Add(new ZChoice("mtf", "all MTF", "bütün MTF'ler"));
            choices.Add(new ZChoice("chaos", "all Chaos", "bütün Kaos İsyanı"));
            if (scope == null || scope.Find("player") != null)
            {
                choices.Add(new ZChoice("without(everyone, [player])", "everyone else", "diğer herkes"));
                choices.Add(new ZChoice("playersNear(player, 10)", "players within 10 m", "10 m içindeki oyuncular"));
            }

            return choices;
        }

        public static string EmptyWord(ZParamDef param)
        {
            if (IsNpc(param))
                return ZText.Pick("this NPC", "bu");
            ZType type = param.ValueType;
            if (type == ZType.Player)
                return param.Name == "For" ? ZText.Pick("everyone together", "herkes ortak") : ZText.Pick("nobody", "kimse");
            if ((type.IsList ? type.Element : type) == ZType.SceneObject)
                return ZText.Pick("this object", "bu obje");
            switch (param.Picker)
            {
                case "menuentry": return ZText.Pick("(any)", "(herhangi biri)");
                case "npc": return ZText.Pick("this NPC", "bu NPC");
                case "customitem": return ZText.Pick("this item", "bu eşya");
                case "customrole": return ZText.Pick("this role", "bu rol");
                case "command":
                case "zone": return ZText.Pick("this one", "bu");
                default: return type == ZType.Vector ? ZText.Pick("(default)", "(varsayılan)") : ZText.Pick("(empty)", "(boş)");
            }
        }

        private static readonly ZChoice[] Places =
        {
            new ZChoice("player", "where the player is", "oyuncunun olduğu yer"),
            new ZChoice("this", "where this object is", "bu objenin olduğu yer"),
            new ZChoice("attacker", "where the attacker is", "saldıranın olduğu yer"),
            new ZChoice("target", "where the target is", "hedefin olduğu yer"),
            new ZChoice("player.LookDirection", "the way the player looks", "oyuncunun baktığı yön"),
        };

        private static readonly ZChoice[] Things =
        {
            new ZChoice("player", "the player", "oyuncu"),
            new ZChoice("this", "this object", "bu obje"),
            new ZChoice("attacker", "the attacker", "saldıran"),
            new ZChoice("target", "the target", "hedef"),
            new ZChoice("player.LookDirection", "where the player looks", "oyuncunun baktığı yön"),
        };

        public static string PlaceLabel(string text) => Named(Places, text);

        public static string ThingLabel(string text) => Named(Things, text);

        private static string Named(ZChoice[] choices, string text)
        {
            string value = (text ?? string.Empty).Trim();
            if (ZNames.Same(value, "player.Position") || ZNames.Same(value, "this.Position"))
                value = value.Substring(0, value.IndexOf('.'));
            return choices.FirstOrDefault(x => ZNames.Same(x.Value, value))?.Label.ToString();
        }

        public static List<ZChoice> PlaceChoices(ZParamDef param, ZScope scope)
        {
            if (param.Default == "player.LookDirection")
                return Places.Where(x => x.Value == param.Default && scope?.Find("player") != null).ToList();
            if (param.Name != "Position" && PlaceLabel(param.Default) == null)
                return new List<ZChoice>();
            return Places.Where(x => x.Value != "player.LookDirection" && scope?.Find(x.Value) != null).ToList();
        }

        public static bool IsNpc(ZParamDef param) => param.ValueType == ZType.Player && (param.Picker == "npc" || ZNames.Same(param.Name, "Npc"));

        public static bool IsThisNpc(string text) => ZNames.Same((text ?? string.Empty).Trim(), "thisNpc");

        public static string NpcValue(string id) => "npc(" + Quote(id) + ")";

        public static bool TryNpc(string text, out string id)
        {
            id = null;
            try
            {
                if (ZParser.ParseExpression(text ?? string.Empty) is ZCall call && call.Target == null && ZNames.Same(call.Name, "npc")
                    && call.Arguments.Count == 1 && call.Arguments[0] is ZLiteral literal && literal.Value is string value)
                    id = value;
            }
            catch (ZSyntaxException)
            {
                return false;
            }

            return id != null;
        }

        public static ZText WhyEmpty(string picker)
        {
            switch (picker)
            {
                case "point": return new ZText("First make a Point: + Add… > Point.", "Önce bir Nokta yap: + Ekle… > Nokta.");
                case "zone": return new ZText("First make a Zone: + Add… > Zone.", "Önce bir Bölge yap: + Ekle… > Bölge.");
                case "command": return new ZText("First make a Command: + Add… > Command.", "Önce bir Komut yap: + Ekle… > Komut.");
                case "menu":
                case "menuentry": return new ZText("First make a settings menu: + Add… > Settings menu and keys.", "Önce bir ayar menüsü yap: + Ekle… > Ayar menüsü ve tuşlar.");
                case "hud": return new ZText("First make a HUD text: + Add… > HUD text.", "Önce bir HUD yazısı yap: + Ekle… > HUD yazısı.");
                case "npc": return new ZText("First make an NPC: + Add… > NPC.", "Önce bir NPC yap: + Ekle… > NPC.");
                case "loot": return new ZText("First make a loot table: + Add… > Loot table.", "Önce bir ganimet tablosu yap: + Ekle… > Ganimet tablosu.");
                case "customitem": return new ZText("First make a custom item: + Add… > Custom item.", "Önce bir özel eşya yap: + Ekle… > Özel eşya.");
                case "customrole": return new ZText("First make a custom role: + Add… > Custom role.", "Önce bir özel rol yap: + Ekle… > Özel rol.");
                case "function": return new ZText("First make a function: + New function, below.", "Önce bir fonksiyon yap: aşağıdaki + Yeni fonksiyon.");
                case "variable": return new ZText("First make a variable: + variable.", "Önce bir değişken yap: + değişken.");
                case "signal": return new ZText("No signal is used yet. Type a new name.", "Henüz hiç sinyal yok. Yeni bir ad yaz.");
                case "animation": return new ZText("No object of this schematic has an animation.", "Bu schematic'teki hiçbir objede animasyon yok.");
                case "audio": return new ZText("Put .ogg files into the LabAPI/audio folder of your server.", ".ogg dosyalarını sunucunun LabAPI/audio klasörüne koy.");
                case "map": return new ZText("The server has no maps in LabAPI/configs/ProjectMER/Maps.", "Sunucuda LabAPI/configs/ProjectMER/Maps içinde harita yok.");
                case "schematic": return new ZText("No other schematic was found. Type its name.", "Başka bir schematic bulunamadı. Adını yaz.");
                case "classicfunction": return new ZText("No Function Executor of this schematic has a function name. Add one to an object and name its function.", "Bu schematic'te adı olan bir Function Executor fonksiyonu yok. Bir objeye ekleyip fonksiyonuna ad ver.");
                case "groovynoise": return new ZText("No Groovy Noise of this schematic has a group name. Write one into its Script Group field.", "Bu schematic'te grup adı olan bir Groovy Noise yok. Script Group alanına bir ad yaz.");
                case "cassie": return new ZText("Type English words C.A.S.S.I.E. can say.", "C.A.S.S.I.E.'nin söyleyebildiği İngilizce kelimeleri yaz.");
                case "prefab": return new ZText("There is no list of prefabs. Type the name as the game writes it.", "Prefab listesi yok. Adını oyunda yazıldığı gibi yaz.");
                default: return new ZText("There is no list for this. Type the name.", "Bunun için bir liste yok. Adını yaz.");
            }
        }

        public static List<ZChoice> NamesFor(string picker, ZCatalog catalog, ZBundle bundle, ZScriptDef script, ZKnownNames known)
        {
            List<ZChoice> names = new List<ZChoice>();
            void Own(IEnumerable<string> ids)
            {
                foreach (string id in ids)
                    if (!string.IsNullOrEmpty(id) && names.All(x => !ZNames.Same(x.Value, id)))
                        names.Add(new ZChoice(id, id, id));
            }

            switch (picker)
            {
                case "anyitem":
                case "outcome":
                case "lootitem":
                    if (picker == "outcome")
                    {
                        names.Add(new ZChoice("Same", "Same (leave it as it is)", "Aynı kalsın"));
                        names.Add(new ZChoice("None", "None (destroys it)", "Yok et"));
                    }
                    else if (picker == "lootitem")
                    {
                        names.Add(new ZChoice("None", "Nothing (an empty draw)", "Hiçbir şey (boş çıkar)"));
                    }

                    Own(bundle.Items.Select(x => x.Id));
                    if (known != null)
                        Own(known.Items);
                    ZEnumDef items = catalog.FindEnum("ItemType");
                    if (items != null)
                        foreach (string item in items.Values)
                            if (item != "None")
                                names.Add(new ZChoice(item, items.LabelOf(item), items.LabelOf(item)));
                    break;
                case "customitem":
                    Own(bundle.Items.Select(x => x.Id));
                    if (known != null)
                        Own(known.Items);
                    break;
                case "customrole":
                    Own(bundle.Roles.Select(x => x.Id));
                    if (known != null)
                        Own(known.Roles);
                    break;
                case "command":
                    foreach (ZCommandDef command in bundle.Commands)
                        if (!string.IsNullOrEmpty(command.Id) && names.All(x => !ZNames.Same(x.Value, command.Id)))
                        {
                            string word = string.IsNullOrEmpty(command.Name) ? command.Id : command.Name;
                            names.Add(new ZChoice(command.Id, word, word));
                        }

                    break;
                case "menu": Own(bundle.Menus.Select(x => x.Id)); break;
                case "menuentry": Own(bundle.Menus.SelectMany(x => x.Entries).Select(x => x.Id)); break;
                case "zone": Own(bundle.Zones.Select(x => x.Id)); break;
                case "point": Own(bundle.Points.Select(x => x.Id)); break;
                case "hud": Own(bundle.Huds.Select(x => x.Id)); break;
                case "loot": Own(bundle.Loot.Select(x => x.Id)); break;
                case "npc": Own(bundle.Npcs.Select(x => x.Id)); break;
                case "variable":
                    Own(bundle.Variables.Select(x => x.Name));
                    if (script != null)
                        Own(script.Variables.Select(x => x.Name));
                    break;
                case "function":
                    if (script != null)
                        Own(script.Functions.Select(x => x.Name));
                    Own(bundle.Functions.Select(x => x.Name));
                    break;
                case "signal": Own(SignalsOf(bundle)); break;
                case "method":
                    foreach (ZTypeDef type in catalog.Types)
                        Own(type.Calls.Select(x => type.Name + "." + x.Name));
                    break;
                case "key":
                    if (catalog.Lists.TryGetValue("keys", out List<string> keys))
                        Own(keys);
                    break;
                case "prefab":
                case "cassie":
                    if (catalog.Lists.TryGetValue(picker, out List<string> words) || catalog.Lists.TryGetValue(picker + "s", out words))
                        Own(words);
                    break;
                default:
                    if (picker != null && picker.StartsWith("list:", StringComparison.Ordinal) && catalog.Lists.TryGetValue(picker.Substring(5), out List<string> list))
                        Own(list);
                    break;
            }

            return names;
        }

        public static IEnumerable<string> SignalsOf(ZBundle bundle)
        {
            HashSet<string> names = new HashSet<string>(ZNames.Comparer);
            void Walk(IEnumerable<ZBlockDef> blocks)
            {
                foreach (ZBlockDef block in blocks)
                {
                    if (block == null)
                        continue;
                    if (block.Type == "signal.send" && !string.IsNullOrEmpty(block.Arg("Name")?.Value))
                        names.Add(block.Arg("Name").Value);
                    Walk(block.Body);
                    Walk(block.Else);
                }
            }

            foreach (ZScriptDef script in bundle.Scripts)
            {
                foreach (ZTriggerDef trigger in script.Triggers)
                {
                    if (trigger.Event == "Signal.Received" && trigger.Args.TryGetValue("Name", out ZArg name) && !string.IsNullOrEmpty(name?.Value))
                        names.Add(name.Value);
                    Walk(trigger.Blocks);
                }

                foreach (ZRoutineDef routine in script.Functions)
                    Walk(routine.Blocks);
            }

            foreach (ZRoutineDef routine in bundle.Functions)
                Walk(routine.Blocks);
            return names.OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
        }
    }
}
