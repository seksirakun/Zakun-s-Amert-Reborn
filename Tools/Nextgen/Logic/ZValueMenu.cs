using System;
using System.Collections.Generic;
using System.Linq;

namespace ZamertNext.Studio
{
    public sealed class ZValueChoice
    {
        public string Path;

        public string Insert;

        public ZType Type;
        public string Help;

        public bool IsFunction;

        public bool Fits;

        public string Ask;

        public Func<string, string> Complete;
    }

    public static class ZValueMenu
    {
        private const int MaxDepth = 2;

        private static readonly Dictionary<string, string> Lists = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "npc.id", "npc" },
            { "loot.table", "loot" },
            { "playersWithCustomRole.id", "customrole" },
            { "playersWithRole.roleName", "enum:RoleTypeId" },
            { "isItem.id", "anyitem" },
            { "HasItem.name", "anyitem" },
            { "CountItems.name", "anyitem" },
            { "Holds.name", "anyitem" },
            { "HasEffect.name", "list:effects" },
            { "EffectIntensity.name", "list:effects" },
            { "schematic.name", "schematic" },
            { "findObject.name", "objectname" },
            { "findObjects.name", "objectname" },
            { "childOf.name", "objectname" },
        };

        public static List<ZValueChoice> Build(ZCatalog catalog, ZScope scope, ZType expected)
        {
            expected = expected ?? ZType.Any;
            List<ZValueChoice> choices = new List<ZValueChoice>();
            ZType enumType = expected.IsEnum ? expected : expected.IsList && expected.Element.IsEnum ? expected.Element : null;
            if (enumType != null && catalog.FindEnum(enumType.Name) is ZEnumDef enumeration)
            {
                foreach (string value in enumeration.Values)
                    Add(choices, enumeration.Name + "/" + Escape(enumeration.LabelOf(value)), value, enumType, value, expected, catalog);
            }

            if (expected.Kind == ZKind.Bool || expected.IsAny)
            {
                Add(choices, ZText.Pick("Fixed values/yes", "Sabit değerler/evet"), "true", ZType.Bool, null, expected, catalog);
                Add(choices, ZText.Pick("Fixed values/no", "Sabit değerler/hayır"), "false", ZType.Bool, null, expected, catalog);
            }

            foreach (ZSymbol symbol in scope?.Visible() ?? Enumerable.Empty<ZSymbol>())
                AddTree(choices, catalog, scope, Group(symbol) + "/" + symbol.Name, symbol.Name, symbol.Type, symbol.Help?.ToString(), expected, 0);

            foreach (ZValueDef global in catalog.Globals)
                AddTree(choices, catalog, scope, GlobalGroup(global) + "/" + global.Name, global.Name, global.ValueType, global.Help?.ToString(), expected, 0);

            foreach (ZTypeDef type in Parts(catalog, scope))
                foreach (ZValueDef member in type.Members)
                    if (member.Static)
                        AddTree(choices, catalog, scope, ZText.Pick("Server and map/", "Sunucu ve harita/") + type.Name + "/" + member.Name, type.Name + "." + member.Name, member.ValueType, member.Help?.ToString(), expected, 1);

            foreach (ZFunctionDef function in catalog.Functions)
            {
                string category = catalog.FindCategory(function.Category)?.Title?.ToString() ?? ZText.Pick("General", "Genel");
                ZType returns = ReturnOf(function, ZType.Any);
                if (!Useful(catalog, returns, expected))
                    continue;
                ZValueChoice choice = new ZValueChoice
                {
                    Path = ZText.Pick("Functions/", "Fonksiyonlar/") + Escape(category) + "/" + Escape(function.Signature()),
                    Type = returns,
                    Help = function.Help?.ToString(),
                    IsFunction = true,
                    Fits = Exact(catalog, returns, expected),
                };
                Call(choice, function.Name, function, false, catalog, scope, expected);
                choices.Add(choice);
            }

            return choices;
        }

        private static string Group(ZSymbol symbol)
        {
            switch (symbol.Kind)
            {
                case ZSymbolKind.Event: return ZText.Pick("This event", "Bu olay");
                case ZSymbolKind.Variable: return ZText.Pick("Variables", "Değişkenler");
                case ZSymbolKind.Setting: return ZText.Pick("Settings", "Ayarlar");
                default: return ZText.Pick("Here", "Burada");
            }
        }

        private static string GlobalGroup(ZValueDef global)
        {
            ZType type = global.ValueType;
            return type == ZType.Players || type == ZType.Player ? ZText.Pick("Players", "Oyuncular") : ZText.Pick("General", "Genel");
        }

        private static ZType ReturnOf(ZFunctionDef function, ZType first)
        {
            switch (function.Returns)
            {
                case ZFunctionDef.ReturnsSame: return first;
                case ZFunctionDef.ReturnsElement: return first.IsList ? first.Element : ZType.Any;
                case ZFunctionDef.ReturnsLambda: return ZType.Any;
                case ZFunctionDef.ReturnsLambdaList: return ZType.List(ZType.Any);
                default: return function.ReturnType;
            }
        }

        private static void Call(ZValueChoice choice, string start, ZFunctionDef function, bool method, ZCatalog catalog, ZScope scope, ZType expected)
        {
            List<ZParamDef> needed = function.Params.Where(x => !x.Optional && !x.Rest).ToList();
            if (needed.Count == 0 && function.Params.FirstOrDefault(x => x.Rest) is ZParamDef rest)
                needed = new List<ZParamDef> { rest, rest };

            List<string> values = new List<string>();
            int positions = 0;
            foreach (ZParamDef param in needed)
            {
                bool other = method ^ (positions % 2 == 1);
                values.Add(param.ValueType == ZType.Vector && !param.IsLambda ? Position(scope, other) : StandIn(catalog, scope, expected, param));
                positions += param.ValueType == ZType.Vector ? 1 : 0;
            }

            string Written(IEnumerable<string> arguments) => start + "(" + string.Join(", ", arguments) + ")";
            choice.Insert = Written(values);

            for (int i = 0; i < needed.Count && choice.Ask == null; i++)
            {
                int index = i;
                bool bare = needed[i].ValueType.IsEnum;
                choice.Ask = ListFor(function.Name, needed[i]);
                if (choice.Ask != null)
                    choice.Complete = picked => Written(values.Select((value, at) => at != index ? value : bare ? picked : ZFieldModel.Quote(picked)));
            }
        }

        private static string ListFor(string function, ZParamDef param)
        {
            if (!string.IsNullOrEmpty(param.Picker))
                return param.Picker;
            if (param.ValueType.IsEnum)
                return "enum:" + param.ValueType.Name;
            return Lists.TryGetValue(function + "." + param.Name, out string list) ? list : null;
        }

        private static bool HasPlayer(ZScope scope) => scope?.Find(ZBinder.PlayerSymbol)?.Type == ZType.Player;

        private static string Position(ZScope scope, bool ofObject)
        {
            string player = HasPlayer(scope) ? "player.Position" : null;
            string self = scope?.Find(ZCompiler.ThisSymbol) != null ? "this.Position" : null;
            return (ofObject ? self ?? player : player ?? self) ?? "vec(0, 0, 0)";
        }

        private static string StandIn(ZCatalog catalog, ZScope scope, ZType expected, ZParamDef param)
        {
            if (param.IsLambda)
                return param.Type == ZParamKind.LambdaBool ? "x => true" : param.Type == ZParamKind.LambdaNumber ? "x => 0" : "x => x";

            ZType type = param.ValueType;
            switch (type.Kind)
            {
                case ZKind.Number: return Amount(param.Name);
                case ZKind.Text: return param.Name == "wave" ? "\"mtf\"" : param.Name == "separator" ? "\",\"" : "\"\"";
                case ZKind.Enum: return param.Name == "type" && type.Name == "ItemType" ? "Ammo9x19" : First(catalog, type.Name);
                case ZKind.List: return ListValue(scope, expected, param.Name);
            }

            if (type == ZType.Player)
                return HasPlayer(scope) ? "player" : scope?.Visible().FirstOrDefault(x => x.Type == ZType.Player)?.Name ?? "everyone.First";
            if (type == ZType.SceneObject)
                return scope?.Find(ZCompiler.ThisSymbol) != null ? ZCompiler.ThisSymbol : "findObject(\"\")";
            if (type.IsObject && type.Name == "Room")
                return HasPlayer(scope) ? "player.Room" : "roomNamed(" + First(catalog, "RoomName") + ")";
            if (param.Name == "item")
                return HasPlayer(scope) ? "player.CurrentItem" : "\"Medkit\"";
            return "0";
        }

        private static string First(ZCatalog catalog, string enumName) => catalog.FindEnum(enumName)?.Values.FirstOrDefault(x => x != "None" && x != "Unnamed") ?? "0";

        private static string ListValue(ZScope scope, ZType expected, string name)
        {
            if (name == "removed")
                return HasPlayer(scope) ? "[player]" : "[]";
            ZType wanted = expected.IsList ? expected.Element : expected;
            ZSymbol list = wanted.IsAny ? null : scope?.Visible().FirstOrDefault(x => x.Type.IsList && x.Type.Element == wanted);
            return list?.Name ?? "everyone";
        }

        private static string Amount(string name)
        {
            switch (name)
            {
                case "percent": return "50";
                case "seconds":
                case "degrees": return "90";
                case "metres":
                case "radius":
                case "to": return "10";
                case "max": return "100";
                case "part": return "0.5";
                case "count":
                case "from": return "1";
                case "red": return "255";
                default: return "0";
            }
        }

        private static IEnumerable<ZTypeDef> Parts(ZCatalog catalog, ZScope scope) => catalog.Types.Where(x => scope?.Find(x.Name) == null);

        private static string Escape(string text) => (text ?? string.Empty).Replace('/', '∕');

        private static bool Useful(ZCatalog catalog, ZType type, ZType expected) => expected.IsAny || catalog.CanConvert(type, expected);

        private static bool Exact(ZCatalog catalog, ZType type, ZType expected)
        {
            if (expected.IsAny || type == expected)
                return true;
            if (expected.IsList)
                return type == expected.Element || type.IsList && Exact(catalog, type.Element, expected.Element);
            return type.IsObject && expected.IsObject && catalog.IsSubtype(type.Name, expected.Name);
        }

        private static void Add(List<ZValueChoice> choices, string path, string insert, ZType type, string help, ZType expected, ZCatalog catalog)
        {
            choices.Add(new ZValueChoice { Path = path, Insert = insert, Type = type, Help = help, Fits = Exact(catalog, type, expected) });
        }

        private static void AddTree(List<ZValueChoice> choices, ZCatalog catalog, ZScope scope, string path, string insert, ZType type, string help, ZType expected, int depth)
        {
            List<ZValueDef> members = depth >= MaxDepth ? new List<ZValueDef>() : MembersOf(catalog, type).ToList();
            List<ZFunctionDef> methods = depth >= MaxDepth ? new List<ZFunctionDef>() : MethodsOf(catalog, type).ToList();
            bool self = Useful(catalog, type, expected);
            bool branch = members.Count > 0 || methods.Count > 0;
            if (self)
            {
                choices.Add(new ZValueChoice
                {
                    Path = branch ? path + "/" + ZText.Pick("itself", "kendisi") + " (" + Escape(type.Label()) + ")" : path,
                    Insert = insert, Type = type, Help = help, Fits = Exact(catalog, type, expected),
                });
            }

            foreach (ZValueDef member in members)
            {
                ZType memberType = Resolve(member.Type, type);
                AddTree(choices, catalog, scope, path + "/" + member.Name, insert + "." + member.Name, memberType, member.Help?.ToString(), expected, depth + 1);
            }

            if (depth < MaxDepth && type.IsObject)
            {
                foreach (ZTypeDef kind in catalog.KindsOf(type.Name))
                    foreach (ZValueDef member in kind.Members)
                        if (!member.Static && Useful(catalog, member.ValueType, expected))
                            Add(choices, path + "/" + ZText.Pick("only ", "sadece ") + kind.Name + "/" + member.Name, insert + "." + member.Name, member.ValueType, member.Help?.ToString(), expected, catalog);
            }

            foreach (ZFunctionDef method in methods)
            {
                ZType returns = Resolve(method.Returns, type);
                if (!Useful(catalog, returns, expected))
                    continue;
                ZValueChoice choice = new ZValueChoice
                {
                    Path = path + "/" + Escape(method.Signature()), Type = returns, Help = method.Help?.ToString(), IsFunction = true, Fits = Exact(catalog, returns, expected),
                };
                Call(choice, insert + "." + method.Name, method, true, catalog, scope, expected);
                choices.Add(choice);
            }
        }

        private static ZType Resolve(string declared, ZType owner)
        {
            if (declared == ZFunctionDef.ReturnsElement)
                return owner.IsList ? owner.Element : ZType.Any;
            return declared == ZFunctionDef.ReturnsSame ? owner : ZType.Parse(declared);
        }

        private static string Holder(ZType type)
        {
            return type.IsObject ? type.Name : type.Kind == ZKind.Vector || type.Kind == ZKind.List ? type.Kind.ToString().ToLowerInvariant() : null;
        }

        private static IEnumerable<ZValueDef> MembersOf(ZCatalog catalog, ZType type)
        {
            string holder = Holder(type);
            return holder == null ? Enumerable.Empty<ZValueDef>() : catalog.MembersOf(holder).Where(x => !x.Static);
        }

        private static IEnumerable<ZFunctionDef> MethodsOf(ZCatalog catalog, ZType type)
        {
            string holder = Holder(type);
            return holder == null ? Enumerable.Empty<ZFunctionDef>() : catalog.MethodsOf(holder).Where(x => !x.Static);
        }

        public static List<ZValueChoice> Targets(ZCatalog catalog, ZScope scope, bool listsOnly)
        {
            List<ZValueChoice> choices = new List<ZValueChoice>();
            foreach (ZSymbol symbol in scope?.Visible() ?? Enumerable.Empty<ZSymbol>())
            {
                if (symbol.Writable && (!listsOnly || symbol.Type.IsList))
                    choices.Add(new ZValueChoice { Path = Group(symbol) + "/" + symbol.Name, Insert = symbol.Name, Type = symbol.Type, Help = symbol.Help?.ToString(), Fits = true });
                if (listsOnly || !symbol.Type.IsObject)
                    continue;
                foreach (ZValueDef member in MembersOf(catalog, symbol.Type))
                    if (member.Writable)
                        choices.Add(new ZValueChoice { Path = Group(symbol) + "/" + symbol.Name + "/" + member.Name, Insert = symbol.Name + "." + member.Name, Type = member.ValueType, Help = member.Help?.ToString(), Fits = true });
                foreach (ZTypeDef kind in catalog.KindsOf(symbol.Type.Name))
                    foreach (ZValueDef member in kind.Members)
                        if (member.Writable && !member.Static)
                            choices.Add(new ZValueChoice { Path = Group(symbol) + "/" + symbol.Name + "/" + ZText.Pick("only ", "sadece ") + kind.Name + "/" + member.Name, Insert = symbol.Name + "." + member.Name, Type = member.ValueType, Help = member.Help?.ToString(), Fits = true });
            }

            if (!listsOnly)
                foreach (ZTypeDef type in Parts(catalog, scope))
                    foreach (ZValueDef member in type.Members)
                        if (member.Static && member.Writable)
                            choices.Add(new ZValueChoice { Path = ZText.Pick("Server and map/", "Sunucu ve harita/") + type.Name + "/" + member.Name, Insert = type.Name + "." + member.Name, Type = member.ValueType, Help = member.Help?.ToString(), Fits = true });
            return choices;
        }
    }
}
