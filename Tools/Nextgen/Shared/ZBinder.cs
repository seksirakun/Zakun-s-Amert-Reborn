using System;
using System.Collections.Generic;
using System.Linq;

namespace ZamertNext
{
    public sealed class ZScope
    {
        private readonly Dictionary<string, ZSymbol> _symbols = new Dictionary<string, ZSymbol>(ZNames.Comparer);

        public ZScope(ZScope parent = null)
        {
            Parent = parent;
        }

        public ZScope Parent { get; }

        internal HashSet<string> Elsewhere;

        internal bool DeclaredElsewhere(string name)
        {
            for (ZScope scope = this; scope != null; scope = scope.Parent)
                if (scope.Elsewhere != null && scope.Elsewhere.Contains(name))
                    return true;
            return false;
        }

        internal bool Function;

        internal bool InFunction
        {
            get
            {
                for (ZScope scope = this; scope != null; scope = scope.Parent)
                    if (scope.Function)
                        return true;
                return false;
            }
        }

        public ZSymbol Find(string name)
        {
            for (ZScope scope = this; scope != null; scope = scope.Parent)
                if (scope._symbols.TryGetValue(name, out ZSymbol symbol))
                    return symbol;
            return null;
        }

        public bool HasOwn(string name) => _symbols.ContainsKey(name);

        public ZSymbol Declare(ZSymbol symbol)
        {
            _symbols[symbol.Name] = symbol;
            return symbol;
        }

        public ZSymbol DeclareLocal(string name, ZType type, ZText help = null)
        {
            return Declare(new ZSymbol { Name = name, Type = type ?? ZType.Any, Kind = ZSymbolKind.Local, Writable = true, Help = help });
        }

        public IEnumerable<ZSymbol> Visible()
        {
            HashSet<string> seen = new HashSet<string>(ZNames.Comparer);
            for (ZScope scope = this; scope != null; scope = scope.Parent)
                foreach (ZSymbol symbol in scope._symbols.Values)
                    if (seen.Add(symbol.Name))
                        yield return symbol;
        }

        internal bool Hides(ZSymbol symbol)
        {
            bool beyond = false;
            for (ZScope scope = this; scope != null; scope = scope.Parent)
            {
                if (!scope._symbols.TryGetValue(symbol.Name, out ZSymbol found))
                    continue;
                if (beyond && (found.Kind == ZSymbolKind.Variable || found.Kind == ZSymbolKind.Setting))
                    return true;
                beyond |= found == symbol;
            }

            return false;
        }

        internal ZScope Snapshot()
        {
            ZScope copy = new ZScope(Parent?.Snapshot()) { Function = Function };
            foreach (ZSymbol symbol in _symbols.Values)
                copy.Declare(symbol.Clone());
            return copy;
        }
    }

    public sealed class ZBinder
    {
        public const string PlayerSymbol = "player";

        private const int MaxQuoted = 4;

        private sealed class Lambda
        {
            public ZSymbol Parameter;

            public readonly List<ZName> PerPlayer = new List<ZName>();
        }

        private readonly ZCatalog _catalog;
        private readonly ZDiagnostics _diagnostics;
        private readonly List<Lambda> _lambdas = new List<Lambda>();
        private ZScope _scope;
        private ZPlace _place;

        private string _source = string.Empty;

        private int _quoted;
        private bool _tooHigh;

        public ZBinder(ZCatalog catalog, ZScope scope, ZDiagnostics diagnostics, ZPlace place)
        {
            _catalog = catalog;
            _scope = scope;
            _diagnostics = diagnostics;
            _place = place;
        }

        public ZNode Expression(string text, ZType expected)
        {
            expected = expected ?? ZType.Any;
            int before = Begin(text);
            try
            {
                if ((expected.Kind == ZKind.Number || expected.IsAny) && _source.IndexOf(',') > 0 && ZNames.TryNumber(_source, out double typed))
                    return new ZLiteral { Value = typed, Type = ZType.Number, Start = 0, Length = _source.Length };

                ZNode node = Bind(ZParser.ParseExpression(_source), expected);
                if (_diagnostics.Errors == before)
                    RequireConvertible(node, expected);
                return _diagnostics.Errors > before ? null : node;
            }
            catch (ZSyntaxException error)
            {
                Error(error);
                return null;
            }
        }

        public ZTemplate Template(string text)
        {
            int before = Begin(text);
            try
            {
                ZTemplate template = ZParser.ParseTemplate(_source);
                BindParts(template);
                return _diagnostics.Errors > before ? null : template;
            }
            catch (ZSyntaxException error)
            {
                Error(error);
                return null;
            }
        }

        public ZNode Target(string text)
        {
            int before = Begin(text);
            ZNode node;
            try
            {
                node = ZParser.ParseExpression(_source);

                if (node is ZBinary assignment && assignment.Operator == "==" && (assignment.Left is ZName || assignment.Left is ZMember || assignment.Left is ZIndex))
                {
                    string only = _source.Substring(assignment.Left.Start, assignment.Left.Length);
                    Error(ZText.F("Write only the name of what to change here, such as {0}. The new value goes into its own field.", ZNames.Short(only)),
                        ZText.FTr("Buraya sadece neyin değişeceğinin adını yaz, örneğin {0}. Yeni değer kendi alanına yazılır.", ZNames.Short(only)), node.Start, node.Length, only);
                    return null;
                }

                if (node is ZName name && _scope.Find(name.Name) == null)
                    return NewName(name);

                node = Bind(node, ZType.Any);
            }
            catch (ZSyntaxException error)
            {
                Error(error);
                return null;
            }

            if (_diagnostics.Errors > before)
                return null;

            if (IsWritable(node))
                return node;

            Error("This can be read but not changed.", "Bu okunabilir ama değiştirilemez.", node.Start, node.Length);
            return null;
        }

        public static bool IsWritable(ZNode node)
        {
            switch (node)
            {
                case ZName name: return name.Symbol != null && name.Symbol.Writable;
                case ZIndex index: return index.PerPlayer;
                case ZMember member: return member.Symbol == null && !member.ReadOnly && (member.Member == null || member.Member.Writable);
                default: return false;
            }
        }

        private ZNode NewName(ZName name)
        {
            string shown = ZNames.Short(name.Name);
            if (ZNames.Same(name.Name, ZCompiler.ThisSymbol))
            {
                Error("'this' is the object the script sits on, it cannot be a variable. Pick another name.",
                    "'this' scriptin üzerinde durduğu objedir, değişken olamaz. Başka bir isim seç.", name.Start, name.Length);
                return null;
            }

            if (_catalog.FindGlobal(name.Name) != null || _catalog.FindType(name.Name) is ZTypeDef type && HasStatics(type) || ZParser.IsReserved(name.Name))
            {
                Error(ZText.F("'{0}' is built in and cannot be changed. Pick another name.", shown),
                    ZText.FTr("'{0}' hazır bir isim, değiştirilemez. Başka bir isim seç.", shown), name.Start, name.Length);
                return null;
            }

            string close = ZNames.LikelyTypo(name.Name, _scope.Visible().Where(x => x.Writable).Select(x => x.Name));
            if (close != null)
            {
                Warn(ZText.F("'{0}' is new here. Did you mean '{1}'? Otherwise a temporary variable is created.", shown, close),
                    ZText.FTr("'{0}' burada yeni. '{1}' mi demek istedin? Değilse geçici bir değişken açılır.", shown, close), name.Start, name.Length, close);
            }

            return name;
        }

        private int Begin(string text)
        {
            _source = text ?? string.Empty;
            _tooHigh = false;
            return _diagnostics.Errors;
        }

        private void Error(string en, string tr, int start, int length, string suggestion = null)
        {
            _diagnostics.Error(_place, en, tr, start, length, suggestion);
        }

        internal void ReportElsewhere(ZName name)
        {
            string shown = ZNames.Short(name.Name);
            Error(ZText.F("'{0}' is a variable of another script. To use it here too, set its sharing to 'whole schematic' (in a package: 'whole package').", shown),
                ZText.FTr("'{0}' başka bir scriptin değişkeni. Burada da kullanmak için paylaşımını 'bütün schematic' (pakette 'bütün paket') yap.", shown), name.Start, name.Length);
        }

        private void Error(ZSyntaxException error) => Error(error.Text.En, error.Text.Tr, error.Start, error.Length, error.Suggestion);

        private void Warn(string en, string tr, int start, int length, string suggestion = null)
        {
            _diagnostics.Warn(_place, en, tr, start, length, suggestion);
        }

        private void RequireConvertible(ZNode node, ZType expected)
        {
            if (node == null || _catalog.CanConvert(node.Type, expected))
                return;

            Error(ZText.F("This needs {0}, but it is {1}.", A(English(expected)), A(English(node.Type))),
                ZText.FTr("Buraya {0} gerekiyor, ama bu {1}.", Turkish(expected), Turkish(node.Type)), node.Start, node.Length);
        }

        private static string English(ZType type)
        {
            ZLanguage before = ZText.Language;
            ZText.Language = ZLanguage.En;
            string label = type.Label();
            ZText.Language = before;
            return label;
        }

        private static string Turkish(ZType type)
        {
            ZLanguage before = ZText.Language;
            ZText.Language = ZLanguage.Tr;
            string label = type.Label();
            ZText.Language = before;
            return label;
        }

        private static string A(string word) => (word.Length > 0 && "aeiouAEIOU".IndexOf(word[0]) >= 0 ? "an " : "a ") + word;

        private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

        private ZNode Bind(ZNode node, ZType expected)
        {
            ZNode bound = BindNode(node, expected);

            bound.Height = 1 + ZParser.Highest(bound);
            if (bound.Height > ZParser.MaxHeight && !_tooHigh)
            {
                _tooHigh = true;
                Error("This formula is too long. Split it with variables.", "Bu formül çok uzun. Değişkenlerle böl.", bound.Start, bound.Length);
            }

            return bound;
        }

        private ZNode BindNode(ZNode node, ZType expected)
        {
            switch (node)
            {
                case ZLiteral literal: return BindLiteral(literal, expected);
                case ZName name: return BindName(name, expected);
                case ZMember member: return BindMember(member);
                case ZCall call: return BindCall(call);
                case ZIndex index: return BindIndex(index);
                case ZUnary unary: return BindUnary(unary);
                case ZBinary binary: return BindBinary(binary, expected);
                case ZConditional conditional: return BindConditional(conditional, expected);
                case ZListNode list: return BindList(list, expected);
                case ZLambda lambda:
                    Error("x => … only works inside functions such as where(list, x => …).", "x => … sadece where(liste, x => …) gibi fonksiyonların içinde çalışır.", lambda.Start, lambda.Length);
                    return lambda;
                default: return node;
            }
        }

        private void BindParts(ZTemplate template)
        {
            foreach (ZTemplatePart part in template.Parts)
                if (part.Expression != null)
                    part.Expression = Bind(part.Expression, ZType.Any);
            template.Height = 1 + ZParser.Highest(template);
        }

        private ZNode BindQuotedTemplate(ZLiteral literal, string text)
        {
            if (_quoted >= MaxQuoted)
            {
                Error("Too many texts inside texts. Split this with variables.", "İç içe çok fazla yazı var. Değişkenlerle böl.", literal.Start, literal.Length);
                return literal;
            }

            string outer = _source;

            bool exact = literal.Length == text.Length + 2 && literal.Start >= 0 && literal.Start + literal.Length <= outer.Length
                && string.CompareOrdinal(outer, literal.Start + 1, text, 0, text.Length) == 0;
            int first = _diagnostics.Items.Count;
            _source = text;
            _quoted++;
            try
            {
                ZTemplate template = ZParser.ParseTemplate(text);
                if (template.IsPlain)
                {
                    literal.Value = template.PlainText();
                    return literal;
                }

                BindParts(template);
                template.Start = literal.Start;
                template.Length = literal.Length;
                return template;
            }
            catch (ZSyntaxException error)
            {
                Error(error);
                return literal;
            }
            finally
            {
                _source = outer;
                _quoted--;
                Relocate(first, literal, exact);
            }
        }

        private void Relocate(int first, ZLiteral literal, bool exact)
        {
            for (int i = first; i < _diagnostics.Items.Count; i++)
            {
                ZDiagnostic item = _diagnostics.Items[i];
                if (!exact)
                {
                    item.Start = literal.Start;
                    item.Length = literal.Length;
                    item.Suggestion = null;
                    continue;
                }

                item.Start += literal.Start + 1;

                char quote = _source[literal.Start];
                char[] closing = quote == '“' || quote == '”' ? new[] { '“', '”' } : quote == '‘' || quote == '’' ? new[] { '‘', '’' } : new[] { quote };
                if (item.Suggestion != null && item.Suggestion.IndexOfAny(closing) >= 0)
                    item.Suggestion = null;
            }
        }

        private ZNode BindLiteral(ZLiteral literal, ZType expected)
        {
            if (literal.Value is string quoted && quoted.IndexOf('{') >= 0)
                return BindQuotedTemplate(literal, quoted);

            ZType wanted = EnumTypeOf(expected);
            if (literal.Value is string text && wanted != null)
            {
                ZEnumDef enumeration = _catalog.FindEnum(wanted.Name);
                if (enumeration != null && text.IndexOf(',') < 0)
                {
                    string value = enumeration.FindValue(text);
                    if (value != null)
                        return EnumValue(enumeration, value, literal);
                    UnknownEnumValue(enumeration, text, literal.Start, literal.Length);
                }
            }

            return literal;
        }

        private static ZLiteral EnumValue(ZEnumDef enumeration, string value, ZNode source)
        {
            return new ZLiteral { Value = value, Enum = enumeration, Type = ZType.Enum(enumeration.Name), Start = source.Start, Length = source.Length };
        }

        private void UnknownEnumValue(ZEnumDef enumeration, string text, int start, int length)
        {
            ZText noun = ZType.NounOfEnum(enumeration.Name);
            string shown = ZNames.Short(text);
            string close = ZNames.Closest(text, enumeration.Values);
            Error(ZText.F("There is no {0} called '{1}'.{2}", noun, shown, close != null ? ZText.F(" Did you mean {0}?", close) : string.Empty),
                ZText.FTr("'{0}' adında bir {1} yok.{2}", shown, noun, close != null ? ZText.FTr(" {0} mi demek istedin?", close) : string.Empty), start, length, close);
        }

        private static ZType EnumTypeOf(ZType expected)
        {
            if (expected.IsEnum)
                return expected;
            return expected.IsList && expected.Element.IsEnum ? expected.Element : null;
        }

        private ZNode BindName(ZName name, ZType expected)
        {
            ZType enumType = EnumTypeOf(expected);
            ZEnumDef enumeration = enumType != null ? _catalog.FindEnum(enumType.Name) : null;
            string enumValue = enumeration?.FindValue(name.Name);

            ZSymbol symbol = _scope.Find(name.Name);
            if (symbol != null && (enumValue == null || _catalog.CanConvert(symbol.Type, expected) && !symbol.Type.IsAny))
            {
                Read(name, symbol);
                return name;
            }

            if (enumValue != null)
                return EnumValue(enumeration, enumValue, name);

            ZValueDef global = _catalog.FindGlobal(name.Name);
            if (global != null)
            {
                name.Symbol = new ZSymbol { Name = global.Name, Type = global.ValueType, Kind = ZSymbolKind.Global, Definition = global, Help = global.Help };
                name.Type = global.ValueType;
                return name;
            }

            if (!ZNames.Same(name.Name, PlayerSymbol))
            {
                ZTypeDef type = _catalog.FindType(name.Name);
                if (type != null && !HasStatics(type))
                    type = null;
                ZEnumDef named = type == null ? _catalog.FindEnum(name.Name) : null;
                if (type != null || named != null)
                {
                    Error(ZText.F("'{0}' needs something after it, for example {0}.{1}.", name.Name, FirstMember(type, named)),
                        ZText.FTr("'{0}' tek başına olmaz, örneğin {0}.{1} yaz.", name.Name, FirstMember(type, named)), name.Start, name.Length);
                    return name;
                }
            }

            UnknownName(name, enumeration);
            return name;
        }

        private void Read(ZName name, ZSymbol symbol)
        {
            name.Symbol = symbol;
            name.Type = symbol.Type;
            symbol.Used = true;

            if (symbol.Kind == ZSymbolKind.Event && _scope.Hides(symbol))
            {
                Warn(ZText.F("'{0}' is the event's value here, not your variable. Give the variable another name to use it.", symbol.Name),
                    ZText.FTr("'{0}' burada olayın değeri, senin değişkenin değil. Değişkeni kullanmak için ona başka bir isim ver.", symbol.Name), name.Start, name.Length);
            }

            if (!symbol.PerPlayer)
                return;

            if (!HasPlayer())
                NoCurrentPlayer(name);
            else if (_lambdas.Count > 0)
                _lambdas[_lambdas.Count - 1].PerPlayer.Add(name);
        }

        private void NoCurrentPlayer(ZName name)
        {
            string variable = name.Symbol.Name;
            Lambda checking = _lambdas.LastOrDefault(x => x.Parameter.Type == ZType.Player);
            if (checking != null)
            {
                string written = name.Name + "[" + checking.Parameter.Name + "]";
                Error(ZText.F("Every player has their own '{0}'. For the one being checked write {1}.", variable, written),
                    ZText.FTr("'{0}' her oyuncu için ayrı. Bakılan oyuncununki için {1} yaz.", variable, written), name.Start, name.Length, written);
            }
            else if (_scope.InFunction)
            {
                Error(ZText.F("Every player has their own '{0}', and there is no player here. A function only knows its inputs: add an input called player, or write {0}[someone].", variable),
                    ZText.FTr("'{0}' her oyuncu için ayrı ve burada oyuncu yok. Fonksiyon sadece kendi girdilerini bilir: player adında bir girdi ekle ya da {0}[oyuncu] diye yaz.", variable), name.Start, name.Length);
            }
            else
            {
                Error(ZText.F("Every player has their own '{0}', and there is no player here. Write {0}[someone].", variable),
                    ZText.FTr("'{0}' her oyuncu için ayrı ve burada oyuncu yok. {0}[oyuncu] diye yaz.", variable), name.Start, name.Length);
            }
        }

        private static bool HasStatics(ZTypeDef type)
        {
            return type.Static || type.Members.Any(x => x.Static) || type.Methods.Any(x => x.Static);
        }

        private bool HasOwn(string typeName, string member)
        {
            return _catalog.FindMember(typeName, member) != null || _catalog.MethodsOf(typeName).Any(x => ZNames.Same(x.Name, member));
        }

        private static string FirstMember(ZTypeDef type, ZEnumDef enumeration)
        {
            if (enumeration != null && enumeration.Values.Count > 0)
                return enumeration.Values[0];
            return type?.Members.FirstOrDefault(x => x.Static)?.Name ?? "Name";
        }

        private bool HasPlayer()
        {
            ZSymbol player = _scope.Find(PlayerSymbol);
            return player != null && player.Type == ZType.Player;
        }

        private void UnknownName(ZName name, ZEnumDef enumeration)
        {
            string shown = ZNames.Short(name.Name);
            if (BelongsToChecked(name.Name, name.Start, name.Length))
                return;

            if (ZNames.Same(name.Name, ZCompiler.ThisSymbol))
            {
                Error("'this' is the object the script sits on. It only works in a script that is on a schematic object.",
                    "'this' scriptin üzerinde durduğu objedir. Sadece bir schematic objesinde duran scriptte çalışır.", name.Start, name.Length);
                return;
            }

            if (ZNames.Same(name.Name, PlayerSymbol))
            {
                if (_scope.InFunction)
                {
                    Error("There is no player here. A function only knows its inputs: add an input called player.",
                        "Burada bir oyuncu yok. Fonksiyon sadece kendi girdilerini bilir: player adında bir girdi ekle.", name.Start, name.Length);
                }
                else
                {
                    Error("There is no player here. Use everyone, or put this inside For each player.",
                        "Burada bir oyuncu yok. everyone kullan ya da bunu Her oyuncu için bloğunun içine koy.", name.Start, name.Length);
                }

                return;
            }

            List<ZFunctionDef> functions = _catalog.FindFunctions(name.Name);
            if (functions != null)
            {
                Error(ZText.F("'{0}' is a function. Write {1}.", shown, functions[0].Signature()),
                    ZText.FTr("'{0}' bir fonksiyon. {1} diye yaz.", shown, functions[0].Signature()), name.Start, name.Length);
                return;
            }

            if (_scope.DeclaredElsewhere(name.Name))
            {
                ReportElsewhere(name);
                return;
            }

            IEnumerable<string> known = _scope.Visible().Select(x => x.Name).Concat(_catalog.Globals.Select(x => x.Name));
            if (enumeration != null)
                known = enumeration.Values.Concat(known);
            string close = ZNames.Closest(name.Name, known);
            if (close != null)
            {
                Error(ZText.F("'{0}' is not known here. Did you mean {1}?", shown, close),
                    ZText.FTr("'{0}' burada bilinmiyor. {1} mi demek istedin?", shown, close), name.Start, name.Length, close);
                return;
            }

            if (_scope.InFunction)
            {
                Error(ZText.F("'{0}' is not known here. A function only knows its inputs, declared variables and settings. Add an input called {0}.", shown),
                    ZText.FTr("'{0}' burada bilinmiyor. Fonksiyon sadece girdilerini, tanımlı değişkenleri ve ayarları bilir. {0} adında bir girdi ekle.", shown), name.Start, name.Length);
                return;
            }

            ZEventDef other = _catalog.Events.FirstOrDefault(x => x.FindValue(name.Name) != null);
            if (other != null)
            {
                Error(ZText.F("'{0}' is a value only some events have, such as '{1}'. Choose that event, or use a variable.", shown, (object)other.Title ?? other.Id),
                    ZText.FTr("'{0}' sadece bazı olaylarda bulunan bir değer, örneğin '{1}'. O olayı seç ya da bir değişken kullan.", shown, (object)other.Title ?? other.Id), name.Start, name.Length);
                return;
            }

            Error(ZText.F("'{0}' is not known here. Text must be in quotes: \"{0}\".", shown),
                ZText.FTr("'{0}' burada bilinmiyor. Yazı ise tırnak içine al: \"{0}\".", shown), name.Start, name.Length, "\"" + name.Name + "\"");
        }

        private bool BelongsToChecked(string name, int start, int length)
        {
            for (int i = _lambdas.Count - 1; i >= 0; i--)
            {
                ZSymbol parameter = _lambdas[i].Parameter;
                string holder = MemberHolder(parameter.Type);
                if (holder == null)
                    continue;

                ZValueDef member = _catalog.FindMember(holder, name);
                string known = member != null && !member.Static ? member.Name : _catalog.MethodsOf(holder).FirstOrDefault(x => !x.Static && ZNames.Same(x.Name, name))?.Name;
                if (known == null)
                    continue;

                string written = parameter.Name + "." + known;
                Error(ZText.F("'{0}' belongs to each one being checked. Write {1}.", ZNames.Short(name), written),
                    ZText.FTr("'{0}' bakılan her birine ait. {1} yaz.", ZNames.Short(name), written), start, length, written);
                return true;
            }

            return false;
        }

        private static string MemberHolder(ZType type)
        {
            switch (type.Kind)
            {
                case ZKind.Object: return type.Name;
                case ZKind.Any: return null;
                default: return type.Kind.ToString().ToLowerInvariant();
            }
        }

        private bool IsTypeName(ZNode node, string member, out ZTypeDef type, out ZEnumDef enumeration)
        {
            type = null;
            enumeration = null;
            if (!(node is ZName name))
                return false;

            type = _catalog.FindType(name.Name);
            if (type != null && !HasStatics(type))
                type = null;
            enumeration = _catalog.FindEnum(name.Name);
            if (type == null && enumeration == null)
                return false;

            bool part = enumeration?.FindValue(member) != null
                || type != null && (type.Members.Any(x => x.Static && ZNames.Same(x.Name, member)) || type.Methods.Any(x => x.Static && ZNames.Same(x.Name, member)));

            ZSymbol symbol = _scope.Find(name.Name);
            if (symbol != null)
            {
                string holder = MemberHolder(symbol.Type);
                if (!part || holder == null || HasOwn(holder, member))
                    return false;
            }
            else if (!part && ZNames.Same(name.Name, PlayerSymbol) || type == null && _catalog.FindGlobal(name.Name) != null)
            {
                return false;
            }

            name.Symbol = type != null
                ? new ZSymbol { Name = type.Name, Kind = ZSymbolKind.TypeName, Definition = type }
                : new ZSymbol { Name = enumeration.Name, Kind = ZSymbolKind.TypeName, Definition = enumeration };
            return true;
        }

        private bool NamesOnlyAType(ZNode node, string member, out ZTypeDef type)
        {
            type = null;
            if (!(node is ZName name) || _scope.Find(name.Name) != null || _catalog.FindGlobal(name.Name) != null || ZNames.Same(name.Name, PlayerSymbol))
                return false;

            type = _catalog.FindType(name.Name);
            return type != null && char.IsUpper(type.Name[0]) && HasOwn(type.Name, member);
        }

        private void BelongsToOne(ZTypeDef type, string member, int start, int length)
        {
            ZType one = ZType.Object(type.Name);
            Error(ZText.F("'{0}' belongs to one {1}. Say which one first, for example one from the event or from a list.", member, English(one)),
                ZText.FTr("'{0}' tek bir {1} içindir. Önce hangisi olduğunu söyle, örneğin olaydan ya da bir listeden birini al.", member, Turkish(one)), start, length);
        }

        private ZNode BindMember(ZMember member)
        {
            int length = member.Start + member.Length - member.NameStart;
            if (IsTypeName(member.Target, member.Name, out ZTypeDef type, out ZEnumDef enumeration))
            {
                ZValueDef own = type?.Members.FirstOrDefault(x => x.Static && ZNames.Same(x.Name, member.Name));
                if (own != null)
                {
                    member.Member = own;
                    member.Type = own.ValueType;
                    return member;
                }

                string value = enumeration?.FindValue(member.Name);
                if (value != null)
                    return EnumValue(enumeration, value, member);

                if (type == null)
                    UnknownEnumValue(enumeration, member.Name, member.NameStart, length);
                else if (HasOwn(type.Name, member.Name))
                    BelongsToOne(type, member.Name, member.NameStart, length);
                else
                    ReportUnknownMember(ZType.Object(type.Name), type.Members.Where(x => x.Static).Select(x => x.Name), type.Methods.Where(x => x.Static), member.Name, member.NameStart, length);
                return member;
            }

            if (NamesOnlyAType(member.Target, member.Name, out type))
            {
                BelongsToOne(type, member.Name, member.NameStart, length);
                return member;
            }

            int errors = _diagnostics.Errors;
            member.Target = Bind(member.Target, ZType.Any);
            if (_diagnostics.Errors > errors)
                return member;

            string holder = MemberHolder(member.Target.Type);
            if (holder == null)
            {
                member.Type = ZType.Any;
                return member;
            }

            ZValueDef found = _catalog.FindMember(holder, member.Name);
            if (found != null)
            {
                member.Member = found;
                member.Type = Resolve(found.Type, member.Target.Type, null);
                return member;
            }

            if (member.Target.Type.IsList)
            {
                string element = MemberHolder(member.Target.Type.Element);
                if (element != null && HasOwn(element, member.Name))
                {
                    UseOneOfThem(member.Name, member.Start, member.Length);
                    return member;
                }
            }

            List<ZValueDef> special = _catalog.KindsOf(holder).Select(x => x.FindMember(member.Name)).Where(x => x != null && !x.Static).ToList();
            if (special.Count > 0)
            {
                member.Type = special.All(x => x.ValueType == special[0].ValueType) ? special[0].ValueType : ZType.Any;
                member.ReadOnly = special.All(x => !x.Writable);
                return member;
            }

            ReportUnknownMember(member.Target.Type, _catalog.MembersOf(holder).Select(x => x.Name), _catalog.MethodsOf(holder), member.Name, member.NameStart, length);
            return member;
        }

        private void UseOneOfThem(string member, int start, int length)
        {
            Error(ZText.F("This is a list. Use For each, or pick one with .First or .Random before .{0}.", member),
                ZText.FTr("Bu bir liste. Her biri için bloğunu kullan ya da .{0} öncesinde .First ya da .Random ile birini seç.", member), start, length);
        }

        private void ReportUnknownMember(ZType owner, IEnumerable<string> members, IEnumerable<ZFunctionDef> methods, string name, int start, int length)
        {
            List<ZFunctionDef> functions = methods.ToList();
            ZFunctionDef method = functions.FirstOrDefault(x => ZNames.Same(x.Name, name));
            string shown = ZNames.Short(name);
            if (method != null)
            {
                Error(ZText.F("'{0}' needs brackets: {1}.", shown, method.Signature()), ZText.FTr("'{0}' parantez ister: {1}.", shown, method.Signature()), start, length);
                return;
            }

            string close = ZNames.Closest(name, members.Concat(functions.Select(x => x.Name)));
            Error(ZText.F("{0} has no '{1}'.{2}", Capital(A(English(owner))), shown, close != null ? ZText.F(" Did you mean {0}?", close) : string.Empty),
                ZText.FTr("{0} içinde '{1}' yok.{2}", Turkish(owner), shown, close != null ? ZText.FTr(" {0} mi demek istedin?", close) : string.Empty), start, length, close);
        }

        private static ZType Resolve(string declared, ZType first, ZType lambda)
        {
            switch (declared)
            {
                case ZFunctionDef.ReturnsSame: return first ?? ZType.Any;
                case ZFunctionDef.ReturnsElement: return first != null && first.IsList ? first.Element : first ?? ZType.Any;
                case ZFunctionDef.ReturnsLambda: return lambda ?? ZType.Any;
                case ZFunctionDef.ReturnsLambdaList: return ZType.List(lambda ?? ZType.Any);
                default: return ZType.Parse(declared);
            }
        }

        private ZNode BindCall(ZCall call)
        {
            ZFunctionDef function;
            ZType first = null;

            if (call.Target == null)
            {
                List<ZFunctionDef> overloads = _catalog.FindFunctions(call.Name);
                if (overloads == null)
                {
                    if (BelongsToChecked(call.Name, call.NameStart, call.NameLength))
                        return call;
                    string close = ZNames.Closest(call.Name, _catalog.Functions.Select(x => x.Name));
                    Error(ZText.F("There is no function called '{0}'.{1}", ZNames.Short(call.Name), close != null ? ZText.F(" Did you mean {0}?", close) : string.Empty),
                        ZText.FTr("'{0}' adında bir fonksiyon yok.{1}", ZNames.Short(call.Name), close != null ? ZText.FTr(" {0} mi demek istedin?", close) : string.Empty), call.NameStart, call.NameLength, close);
                    return call;
                }

                function = overloads.FirstOrDefault(x => x.Accepts(call.Arguments.Count)) ?? overloads[0];
            }
            else if (IsTypeName(call.Target, call.Name, out ZTypeDef type, out _) && type != null)
            {
                List<ZFunctionDef> named = type.Methods.Where(x => x.Static && ZNames.Same(x.Name, call.Name)).ToList();
                function = named.FirstOrDefault(x => x.Accepts(call.Arguments.Count)) ?? named.FirstOrDefault();
                if (function == null)
                {
                    if (HasOwn(type.Name, call.Name))
                        BelongsToOne(type, call.Name, call.NameStart, call.NameLength);
                    else
                        ReportUnknownMember(ZType.Object(type.Name), Enumerable.Empty<string>(), type.Methods.Where(x => x.Static), call.Name, call.NameStart, call.NameLength);
                    return call;
                }
            }
            else if (NamesOnlyAType(call.Target, call.Name, out ZTypeDef kind))
            {
                BelongsToOne(kind, call.Name, call.NameStart, call.NameLength);
                return call;
            }
            else
            {
                int errors = _diagnostics.Errors;
                call.Target = Bind(call.Target, ZType.Any);
                if (_diagnostics.Errors > errors)
                    return call;

                first = call.Target.Type;
                string holder = MemberHolder(first);
                if (holder == null)
                {
                    Error(ZText.F("It is not known what this is before the script runs, so '{0}' cannot be used on it. Store it in a variable with a type first.", ZNames.Short(call.Name)),
                        ZText.FTr("Bunun ne olduğu script çalışmadan bilinmiyor, '{0}' kullanılamaz. Önce tipi belli bir değişkene koy.", ZNames.Short(call.Name)), call.Start, call.Length);
                    return call;
                }

                function = _catalog.FindMethod(holder, call.Name, call.Arguments.Count);
                if (function == null)
                {
                    if (_catalog.FindMember(holder, call.Name) != null)
                        Error(ZText.F("'{0}' takes no brackets.", ZNames.Short(call.Name)), ZText.FTr("'{0}' parantez istemez.", ZNames.Short(call.Name)), call.Start, call.Length);
                    else if (first.IsList && HasOwn(MemberHolder(first.Element), call.Name))
                        UseOneOfThem(call.Name, call.Start, call.Length);
                    else
                        ReportUnknownMember(first, _catalog.MembersOf(holder).Select(x => x.Name), _catalog.MethodsOf(holder), call.Name, call.NameStart, call.NameLength);
                    return call;
                }
            }

            call.Function = function;
            if (!function.Accepts(call.Arguments.Count))
            {
                Error(ZText.F("Write it as {0}.", function.Signature()), ZText.FTr("Şöyle yaz: {0}.", function.Signature()), call.Start, call.Length);
                return call;
            }

            ZType lambdaType = null;
            for (int i = 0; i < call.Arguments.Count; i++)
            {
                ZParamDef param = function.ParamAt(i);
                if (param == null)
                    break;

                if (param.IsLambda)
                {
                    lambdaType = BindLambda(call, i, param, first);
                    continue;
                }

                if (call.Arguments[i] is ZLambda misplaced)
                {
                    Error(ZText.F("x => … does not belong in '{0}'.", param.Title()),
                        ZText.FTr("x => … '{0}' için kullanılamaz.", param.Title()), misplaced.Start, misplaced.Length);
                    continue;
                }

                ZType wanted = param.ValueType;
                if (param.Type == ZFunctionDef.ReturnsSame)
                    wanted = first ?? ZType.Any;
                else if (param.Type == ZFunctionDef.ReturnsElement)
                    wanted = first != null && first.IsList ? first.Element : ZType.Any;

                int errors = _diagnostics.Errors;
                call.Arguments[i] = Bind(call.Arguments[i], wanted);
                if (_diagnostics.Errors == errors)
                    RequireConvertible(call.Arguments[i], wanted);
                if (first == null)
                    first = call.Arguments[i].Type;
            }

            call.Type = Resolve(function.Returns, first, lambdaType);
            return call;
        }

        private ZType BindLambda(ZCall call, int index, ZParamDef param, ZType list)
        {
            ZType element = list != null && list.IsList ? list.Element : ZType.Any;

            ZLambda lambda = call.Arguments[index] as ZLambda;
            if (lambda == null)
                lambda = new ZLambda { Parameter = "it", Body = call.Arguments[index], Start = call.Arguments[index].Start, Length = call.Arguments[index].Length };

            ZScope outer = _scope;
            _scope = new ZScope(outer);
            lambda.Symbol = _scope.DeclareLocal(lambda.Parameter, element);
            lambda.Symbol.Writable = false;
            Lambda frame = new Lambda { Parameter = lambda.Symbol };
            _lambdas.Add(frame);
            try
            {
                int errors = _diagnostics.Errors;
                lambda.Body = Bind(lambda.Body, param.ValueType);
                if (_diagnostics.Errors == errors)
                    RequireConvertible(lambda.Body, param.ValueType);
            }
            finally
            {
                _lambdas.RemoveAt(_lambdas.Count - 1);
                _scope = outer;
            }

            lambda.Type = lambda.Body.Type;
            lambda.Height = 1 + lambda.Body.Height;
            call.Arguments[index] = lambda;
            WarnCurrentPlayer(frame);
            return lambda.Type;
        }

        private void WarnCurrentPlayer(Lambda lambda)
        {
            ZSymbol parameter = lambda.Parameter;
            if (lambda.PerPlayer.Count == 0 || parameter.Used || parameter.Type != ZType.Player)
                return;
            if (ZNames.Same(parameter.Name, PlayerSymbol) || _lambdas.Any(x => ZNames.Same(x.Parameter.Name, PlayerSymbol)))
                return;

            ZName name = lambda.PerPlayer[0];
            string written = name.Name + "[" + parameter.Name + "]";
            Warn(ZText.F("'{0}' here is the current player's, the same for every one checked. For each one's own write {1}.", name.Symbol.Name, written),
                ZText.FTr("Buradaki '{0}' şu anki oyuncununki, bakılan herkes için aynı. Her birinin kendisininki için {1} yaz.", name.Symbol.Name, written), name.Start, name.Length, written);
        }

        private ZNode BindIndex(ZIndex index)
        {
            if (index.Target is ZName name && _scope.Find(name.Name) is ZSymbol symbol && symbol.PerPlayer)
            {
                name.Symbol = symbol;
                name.Type = symbol.Type;
                symbol.Used = true;
                index.PerPlayer = true;
                index.Type = symbol.Type;
                BindWhose(index, symbol);
                return index;
            }

            int errors = _diagnostics.Errors;
            index.Target = Bind(index.Target, ZType.Any);
            if (_diagnostics.Errors > errors)
                return index;

            ZSymbol target = (index.Target as ZName)?.Symbol;
            bool declared = target != null && (target.Kind == ZSymbolKind.Variable || target.Kind == ZSymbolKind.Setting);
            if (index.Target.Type.IsList || index.Target.Type.IsAny)
            {
                index.Type = index.Target.Type.IsList ? index.Target.Type.Element : ZType.Any;
                index.Key = Bind(index.Key, ZType.Number);
                if (_diagnostics.Errors > errors)
                    return index;

                if (declared && index.Key.Type.IsObject)
                {
                    Error(ZText.F("'{0}' is one list for everyone, so [ ] takes the position of an element, counting from 0. For a list per player turn on Per player.", target.Name),
                        ZText.FTr("'{0}' herkes için tek liste, bu yüzden [ ] içine elemanın sırası yazılır, 0'dan başlar. Oyuncu başına liste için Oyuncu başına seçeneğini aç.", target.Name), index.Start, index.Length);
                }
                else
                {
                    RequireConvertible(index.Key, ZType.Number);
                }

                return index;
            }

            if (declared && target.Kind == ZSymbolKind.Variable)
            {
                Error(ZText.F("'{0}' has one value for everyone. Turn on Per player for it, or remove the [ ].", target.Name),
                    ZText.FTr("'{0}' herkes için tek değer. Oyuncu başına seçeneğini aç ya da [ ] kısmını sil.", target.Name), index.Start, index.Length);
                return index;
            }

            Error("[ ] works on lists and per-player variables.", "[ ] sadece listelerde ve oyuncu başına değişkenlerde çalışır.", index.Start, index.Length);
            return index;
        }

        private void BindWhose(ZIndex index, ZSymbol symbol)
        {
            int errors = _diagnostics.Errors;
            index.Key = Bind(index.Key, ZType.Player);
            if (_diagnostics.Errors > errors)
                return;

            string variable = symbol.Name;
            if (index.Key.Type.IsList)
            {
                Error(ZText.F("{0}[…] needs one player. For each player use the For each player block.", variable),
                    ZText.FTr("{0}[…] tek bir oyuncu ister. Oyuncuları tek tek işlemek için Her oyuncu için bloğunu kullan.", variable), index.Key.Start, index.Key.Length);
            }
            else if (index.Key.Type.Kind == ZKind.Number && symbol.Type.IsList)
            {
                Error(ZText.F("In {0}[…], [ ] chooses the player. For one element write {0}[player][0].", variable),
                    ZText.FTr("{0}[…] içindeki parantez oyuncuyu seçer. Tek bir eleman için {0}[player][0] yaz.", variable), index.Start, index.Length);
            }
            else
            {
                RequireConvertible(index.Key, ZType.Player);
            }
        }

        private ZNode BindUnary(ZUnary unary)
        {
            if (unary.Operator == "not")
            {
                unary.Operand = Bind(unary.Operand, ZType.Bool);
                RequireConvertible(unary.Operand, ZType.Bool);
                unary.Type = ZType.Bool;
                return unary;
            }

            int errors = _diagnostics.Errors;
            unary.Operand = Bind(unary.Operand, ZType.Number);
            if (_diagnostics.Errors > errors)
                return unary;

            if (unary.Operand.Type.Kind == ZKind.Vector)
            {
                unary.Type = ZType.Vector;
                return unary;
            }

            RequireConvertible(unary.Operand, ZType.Number);
            unary.Type = ZType.Number;
            return unary;
        }

        private ZNode BindBinary(ZBinary binary, ZType expected)
        {
            int errors = _diagnostics.Errors;
            switch (binary.Operator)
            {
                case "and":
                case "or":
                    binary.Left = Bind(binary.Left, ZType.Bool);
                    if (ReportForgottenIn(binary))
                        return binary;
                    binary.Right = Bind(binary.Right, ZType.Bool);
                    RequireConvertible(binary.Left, ZType.Bool);
                    RequireConvertible(binary.Right, ZType.Bool);
                    WarnLooseOr(binary);
                    binary.Type = ZType.Bool;
                    return binary;

                case "??":
                    binary.Left = Bind(binary.Left, expected);
                    binary.Right = Bind(binary.Right, binary.Left.Type.IsAny ? expected : binary.Left.Type);
                    binary.Type = Unify(binary.Left.Type, binary.Right.Type);
                    return binary;

                case "==":
                case "!=":
                    BindPair(binary);
                    if (_diagnostics.Errors == errors)
                        CheckEquality(binary);
                    binary.Type = ZType.Bool;
                    return binary;

                case "<":
                case "<=":
                case ">":
                case ">=":
                    binary.Left = Bind(binary.Left, ZType.Number);
                    binary.Right = Bind(binary.Right, ZType.Number);
                    RequireConvertible(binary.Left, ZType.Number);
                    RequireConvertible(binary.Right, ZType.Number);
                    binary.Type = ZType.Bool;
                    return binary;

                case "in":
                    binary.Type = ZType.Bool;
                    binary.Left = IsUnresolved(binary.Left) ? binary.Left : Bind(binary.Left, ZType.Any);
                    if (_diagnostics.Errors > errors && NeedsHint(binary.Right))
                        return binary;
                    binary.Right = Bind(binary.Right, ZType.List(binary.Left.Type));
                    if (IsUnresolved(binary.Left))
                        binary.Left = Bind(binary.Left, binary.Right.Type.IsList ? binary.Right.Type.Element : ZType.Any);
                    RequireCollection(binary.Right);
                    if (_diagnostics.Errors == errors && binary.Right.Type.IsList)
                        WarnNeverEqual(binary.Left.Type, binary.Left, binary.Right.Type.Element, null, binary);
                    return binary;

                case "contains":
                    binary.Type = ZType.Bool;
                    if (NeedsHint(binary.Left))
                    {
                        binary.Right = Bind(binary.Right, ZType.Any);
                        if (_diagnostics.Errors > errors)
                            return binary;
                        binary.Left = Bind(binary.Left, ZType.List(binary.Right.Type));
                    }
                    else
                    {
                        binary.Left = Bind(binary.Left, ZType.Any);
                        if (_diagnostics.Errors > errors && NeedsHint(binary.Right))
                            return binary;
                        binary.Right = Bind(binary.Right, binary.Left.Type.IsList ? binary.Left.Type.Element : ZType.Any);
                    }

                    RequireCollection(binary.Left);
                    if (_diagnostics.Errors == errors && binary.Left.Type.IsList)
                        WarnNeverEqual(binary.Left.Type.Element, null, binary.Right.Type, binary.Right, binary);
                    return binary;

                default:
                    return BindArithmetic(binary);
            }
        }

        private void RequireCollection(ZNode node)
        {
            if (node.Type.IsList || node.Type.IsAny || node.Type.Kind == ZKind.Text)
                return;
            Error("This must be a list, for example [ClassD, Scientist], or a text.", "Bu bir liste olmalı, örneğin [ClassD, Scientist], ya da bir yazı.", node.Start, node.Length);
        }

        private bool ReportForgottenIn(ZBinary binary)
        {
            if (!(binary.Left is ZBinary comparison) || comparison.Operator != "==" && comparison.Operator != "in" || !comparison.Left.Type.IsEnum || !IsUnresolved(binary.Right))
                return false;

            string value = _catalog.FindEnum(comparison.Left.Type.Name)?.FindValue(((ZName)binary.Right).Name);
            if (value == null)
                return false;

            Error(ZText.F("To check several values write: x in [A, B]. Here: in [{0}, {1}].", First(comparison.Right), value),
                ZText.FTr("Birden çok değer için x in [A, B] yaz. Burada: in [{0}, {1}].", First(comparison.Right), value), binary.Start, binary.Length);
            return true;
        }

        private static string First(ZNode node) => node is ZLiteral literal && literal.Enum != null ? (string)literal.Value : "…";

        private void WarnLooseOr(ZBinary binary)
        {
            if (binary.Operator != "or" || !(binary.Right is ZLiteral literal))
                return;

            bool word = literal.Enum != null || literal.Value is string;
            bool number = literal.Value is double && binary.Left is ZBinary compared && (compared.Operator == "==" || compared.Operator == "in");
            if (word || number)
            {
                Warn("This side is always true. To check several values write: x in [A, B].",
                    "Bu taraf her zaman doğru. Birden çok değer için şöyle yaz: x in [A, B].", literal.Start, literal.Length);
            }
        }

        private bool IsUnresolved(ZNode node)
        {
            return node is ZName name && name.Symbol == null && _scope.Find(name.Name) == null && _catalog.FindGlobal(name.Name) == null;
        }

        private bool NeedsHint(ZNode node)
        {
            return IsUnresolved(node) || node is ZListNode list && list.Items.Any(IsUnresolved);
        }

        private void BindPair(ZBinary binary)
        {
            int errors = _diagnostics.Errors;
            if (NeedsHint(binary.Left))
            {
                binary.Right = Bind(binary.Right, ZType.Any);
                if (_diagnostics.Errors == errors)
                    binary.Left = Bind(binary.Left, binary.Right.Type);
                return;
            }

            binary.Left = Bind(binary.Left, ZType.Any);
            if (_diagnostics.Errors == errors || !NeedsHint(binary.Right))
                binary.Right = Bind(binary.Right, binary.Left.Type);
        }

        private void CheckEquality(ZBinary binary)
        {
            if (binary.Left is ZLiteral literal && literal.Value is string && binary.Right.Type.IsEnum)
                binary.Left = Bind(binary.Left, binary.Right.Type);
            WarnNeverEqual(binary.Left.Type, binary.Left, binary.Right.Type, binary.Right, binary);
        }

        private void WarnNeverEqual(ZType a, ZNode first, ZType b, ZNode second, ZNode whole)
        {
            if (CanBeEqual(a, first, b, second))
                return;

            if (a.IsList != b.IsList)
            {
                if ((a.IsList ? first : second) is ZListNode && !(a.IsList ? b : a).IsObject)
                {
                    Warn("One value is never equal to a list. To check several values write x in [A, B].",
                        "Tek bir değer hiçbir zaman bir listeye eşit olmaz. Birden çok değer için x in [A, B] yaz.", whole.Start, whole.Length);
                }
                else
                {
                    Warn("These two can never be equal: one is a list and the other is not. To ask whether a list holds something use in or contains.",
                        "Bu ikisi hiçbir zaman eşit olamaz: biri liste, diğeri değil. Listede olup olmadığını sormak için in ya da contains kullan.", whole.Start, whole.Length);
                }

                return;
            }

            ZType thing = a.IsObject ? a : b.IsObject ? b : null;
            if (thing != null && (a.Kind == ZKind.Text || b.Kind == ZKind.Text))
            {
                string name = new[] { "Nickname", "Type", "Name" }.FirstOrDefault(x => _catalog.FindMember(thing.Name, x) != null);
                Warn(ZText.F("{0} is never equal to a text. Compare {1} instead.", Capital(A(English(thing))), name != null ? ZText.F("its .{0}", name) : "one of its values"),
                    ZText.FTr("{0} hiçbir zaman bir yazıya eşit olmaz. Onun yerine {1} karşılaştır.", Capital(Turkish(thing)), name != null ? ZText.FTr(".{0} değerini", name) : "bir değerini"), whole.Start, whole.Length);
                return;
            }

            Warn(ZText.F("These two can never be equal: {0} and {1}.", A(English(a)), A(English(b))),
                ZText.FTr("Bu ikisi hiçbir zaman eşit olamaz: {0} ve {1}.", Turkish(a), Turkish(b)), whole.Start, whole.Length);
        }

        private bool CanBeEqual(ZType a, ZNode first, ZType b, ZNode second)
        {
            if (a.IsAny || b.IsAny || a.Kind == ZKind.Nothing || b.Kind == ZKind.Nothing || a == b)
                return true;
            if (a.IsList || b.IsList)
                return a.IsList && b.IsList && CanBeEqual(a.Element, null, b.Element, null);
            if (a.IsObject && b.IsObject)
                return _catalog.IsSubtype(a.Name, b.Name) || _catalog.IsSubtype(b.Name, a.Name);

            if (a.Kind == ZKind.Bool || b.Kind == ZKind.Bool)
                return true;
            if (a.Kind != ZKind.Text && b.Kind != ZKind.Text)
                return false;

            ZType other = a.Kind == ZKind.Text ? b : a;
            ZNode text = a.Kind == ZKind.Text ? first : second;
            if (other.Kind == ZKind.Number)
                return !(text is ZLiteral literal && literal.Value is string written) || ZNames.TryNumber(written, out _);
            return other.Kind == ZKind.Enum;
        }

        private ZNode BindArithmetic(ZBinary binary)
        {
            binary.Left = Bind(binary.Left, ZType.Any);
            binary.Right = Bind(binary.Right, ZType.Any);
            ZKind left = binary.Left.Type.Kind;
            ZKind right = binary.Right.Type.Kind;

            if (binary.Operator == "+")
            {
                if (left == ZKind.Text || right == ZKind.Text)
                {
                    binary.Type = ZType.Text;
                    return binary;
                }

                if (left == ZKind.List || right == ZKind.List)
                {
                    ZType a = left == ZKind.List ? binary.Left.Type.Element : binary.Left.Type;
                    ZType b = right == ZKind.List ? binary.Right.Type.Element : binary.Right.Type;
                    binary.Type = ZType.List(Unify(a, b));
                    return binary;
                }
            }

            if (binary.Operator == "+" || binary.Operator == "-")
            {
                if (left == ZKind.Vector && (right == ZKind.Vector || right == ZKind.Any) || right == ZKind.Vector && left == ZKind.Any)
                {
                    binary.Type = ZType.Vector;
                    return binary;
                }
            }

            if (binary.Operator == "*" || binary.Operator == "/")
            {
                bool scalesRight = right == ZKind.Number || right == ZKind.Any;
                if ((left == ZKind.Vector || left == ZKind.Color) && scalesRight)
                {
                    binary.Type = binary.Left.Type;
                    return binary;
                }

                if (binary.Operator == "*" && (right == ZKind.Vector || right == ZKind.Color) && (left == ZKind.Number || left == ZKind.Any))
                {
                    binary.Type = binary.Right.Type;
                    return binary;
                }
            }

            if (left == ZKind.Any || right == ZKind.Any)
            {
                binary.Type = left == ZKind.Number || right == ZKind.Number ? ZType.Number : ZType.Any;
                return binary;
            }

            if (Numeric(left) && Numeric(right))
            {
                binary.Type = ZType.Number;
                return binary;
            }

            Error(ZText.F("'{0}' does not work between {1} and {2}.", binary.Operator, English(binary.Left.Type), English(binary.Right.Type)),
                ZText.FTr("'{0}' işlemi {1} ile {2} arasında çalışmaz.", binary.Operator, Turkish(binary.Left.Type), Turkish(binary.Right.Type)), binary.Start, binary.Length);
            return binary;
        }

        private static bool Numeric(ZKind kind) => kind == ZKind.Number || kind == ZKind.Bool || kind == ZKind.Text;

        private ZNode BindConditional(ZConditional conditional, ZType expected)
        {
            conditional.Condition = Bind(conditional.Condition, ZType.Bool);
            RequireConvertible(conditional.Condition, ZType.Bool);
            conditional.Then = Bind(conditional.Then, expected);
            conditional.Else = Bind(conditional.Else, expected.IsAny ? conditional.Then.Type : expected);
            conditional.Type = Unify(conditional.Then.Type, conditional.Else.Type);
            return conditional;
        }

        private ZNode BindList(ZListNode list, ZType expected)
        {
            ZType wanted = expected.IsList ? expected.Element : expected.IsEnum ? expected : ZType.Any;
            ZType element = null;
            for (int i = 0; i < list.Items.Count; i++)
            {
                list.Items[i] = Bind(list.Items[i], wanted);
                element = element == null ? list.Items[i].Type : Unify(element, list.Items[i].Type);
                if (wanted.IsAny && element.IsEnum)
                    wanted = element;
            }

            list.Type = ZType.List(element ?? (wanted.IsAny ? ZType.Any : wanted));
            return list;
        }

        private ZType Unify(ZType a, ZType b)
        {
            if (a == b)
                return a;
            if (a.IsObject && b.IsObject)
            {
                if (_catalog.IsSubtype(a.Name, b.Name))
                    return b;
                if (_catalog.IsSubtype(b.Name, a.Name))
                    return a;
                for (ZTypeDef type = _catalog.FindType(a.Name); type != null && !string.IsNullOrEmpty(type.Base); type = _catalog.FindType(type.Base))
                    if (_catalog.IsSubtype(b.Name, type.Base))
                        return ZType.Object(type.Base);
            }

            return ZType.Any;
        }
    }
}
