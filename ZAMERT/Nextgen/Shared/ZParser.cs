using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ZamertNext
{
    public sealed class ZSyntaxException : Exception
    {
        public ZSyntaxException(string en, string tr, int start, int length, string suggestion = null) : base(en)
        {
            Text = new ZText(en, tr);
            Start = Math.Max(0, start);
            Length = Math.Max(1, length);
            Suggestion = suggestion;
        }

        public ZText Text { get; }
        public int Start { get; }
        public int Length { get; }

        public string Suggestion { get; }
    }

    internal enum ZTokenKind
    {
        End,
        Number,
        Text,
        Name,
        Color,
        Symbol,
    }

    internal struct ZToken
    {
        public ZTokenKind Kind;
        public string Text;
        public double Number;
        public int Start;
        public int Length;
    }

    public sealed class ZParser
    {
        private const int MaxDepth = 64;

        internal const int MaxHeight = 250;

        private static readonly string[] TwoCharacterSymbols = { "==", "!=", "<>", "<=", ">=", "&&", "||", "??", "=>" };

        private readonly string _source;
        private readonly int _end;
        private readonly List<ZToken> _tokens = new List<ZToken>();
        private int _position;
        private int _depth;

        private ZParser(string source, int start, int end, bool template)
        {
            _source = source;
            _end = end;
            Tokenize(start, template);
        }

        public static ZNode ParseExpression(string text)
        {
            text = text ?? string.Empty;
            ZParser parser = new ZParser(text, 0, text.Length, false);
            if (parser.Current.Kind == ZTokenKind.End)
                throw new ZSyntaxException("Nothing is written here.", "Burası boş.", 0, 1);

            ZNode node = parser.ParseArgument();
            parser.ExpectEnd();
            return node;
        }

        public static ZTemplate ParseTemplate(string text)
        {
            text = text ?? string.Empty;
            ZTemplate template = new ZTemplate { Start = 0, Length = text.Length, Type = ZType.Text };
            StringBuilder plain = new StringBuilder();
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '{' && i + 1 < text.Length && text[i + 1] == '{')
                {
                    plain.Append('{');
                    i += 2;
                    continue;
                }

                if (c == '}')
                {
                    plain.Append('}');
                    i += i + 1 < text.Length && text[i + 1] == '}' ? 2 : 1;
                    continue;
                }

                if (c != '{')
                {
                    plain.Append(c);
                    i++;
                    continue;
                }

                int close = FindClose(text, i + 1);
                if (close < 0)
                    throw new ZSyntaxException("This { is never closed. Write {{ for a plain brace.", "Bu { kapatılmamış. Düz süslü parantez için {{ yaz.", i, text.Length - i);

                if (plain.Length > 0)
                {
                    template.Parts.Add(new ZTemplatePart { Text = plain.ToString() });
                    plain.Length = 0;
                }

                ZParser parser = new ZParser(text, i + 1, close, true);
                if (parser.Current.Kind == ZTokenKind.End)
                    throw new ZSyntaxException("The curly brackets {} are empty.", "Süslü parantezler {} boş.", i, close - i + 1);

                ZTemplatePart part = new ZTemplatePart { Expression = parser.ParseConditional() };
                if (parser.IsSymbol(":"))
                {
                    part.Format = text.Substring(parser.Current.Start + 1, close - parser.Current.Start - 1).Trim();

                    if (part.Format.IndexOf('{') >= 0 || part.Expression is ZLiteral literal && literal.Value is string)
                        throw new ZSyntaxException("After : comes a number or time format, such as {score:0} or {time:mm:ss}. For a plain brace write {{.",
                            "İki noktadan sonra sayı ya da süre biçimi gelir, örneğin {score:0} ya da {time:mm:ss}. Düz süslü parantez için {{ yaz.", i, close - i + 1);
                }
                else
                {
                    parser.ExpectEnd();
                }

                template.Parts.Add(part);
                i = close + 1;
            }

            if (plain.Length > 0)
                template.Parts.Add(new ZTemplatePart { Text = plain.ToString() });
            return template;
        }

        private static int FindClose(string text, int from)
        {
            char quote = '\0';
            for (int i = from; i < text.Length; i++)
            {
                char c = text[i];
                if (quote != '\0')
                {
                    if (c == '\\')
                        i++;
                    else if (Closes(quote, c))
                        quote = '\0';
                    continue;
                }

                if (IsQuote(c))
                    quote = c;
                else if (c == '}')
                    return i;
            }

            return quote == '\0' ? -1 : text.IndexOf('}', from);
        }

        private ZToken Current => _tokens[_position];

        private void Tokenize(int start, bool template)
        {
            int i = start;
            int nesting = 0;
            int questions = 0;
            while (i < _end)
            {
                char c = _source[i];
                if (char.IsWhiteSpace(c) || IsInvisible(c))
                {
                    i++;
                    continue;
                }

                int from = i;
                if (IsDigit(c) || c == '.' && i + 1 < _end && IsDigit(_source[i + 1]))
                {
                    while (i < _end && IsDigit(_source[i]))
                        i++;
                    if (i + 1 < _end && _source[i] == '.' && IsDigit(_source[i + 1]))
                    {
                        i++;
                        while (i < _end && IsDigit(_source[i]))
                            i++;
                    }

                    string digits = _source.Substring(from, i - from);
                    if (i < _end && (char.IsLetter(_source[i]) || _source[i] == '_'))
                        throw new ZSyntaxException("A name cannot start with a number.", "İsim sayıyla başlayamaz.", from, i - from + 1);
                    if (!double.TryParse(digits, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) || double.IsInfinity(number))
                        throw new ZSyntaxException("This number is too big.", "Bu sayı çok büyük.", from, i - from);
                    Add(ZTokenKind.Number, digits, from, i - from, number);
                    continue;
                }

                if (char.IsLetter(c) || c == '_')
                {
                    while (i < _end && (char.IsLetterOrDigit(_source[i]) || _source[i] == '_' || IsInvisible(_source[i])))
                        i++;
                    Add(ZTokenKind.Name, string.Concat(_source.Substring(from, i - from).Where(x => !IsInvisible(x))), from, i - from);
                    continue;
                }

                if (IsQuote(c))
                {
                    i = ReadText(i);
                    continue;
                }

                if (c == '#')
                {
                    i++;
                    while (i < _end && IsHex(_source[i]))
                        i++;
                    int digits = i - from - 1;
                    if (digits != 6 && digits != 8 && digits != 3)
                        throw new ZSyntaxException("A colour is written as #RRGGBB, for example #FF0000.", "Renk #RRGGBB diye yazılır, örneğin #FF0000.", from, i - from);
                    Add(ZTokenKind.Color, _source.Substring(from + 1, digits), from, i - from);
                    continue;
                }

                string symbol = null;
                if (i + 1 < _end)
                {
                    foreach (string candidate in TwoCharacterSymbols)
                        if (candidate[0] == c && candidate[1] == _source[i + 1])
                            symbol = candidate;
                }

                if (symbol == null && "+-*/%^()[],.?:<>=!".IndexOf(c) >= 0)
                    symbol = c.ToString();

                if (symbol == null)
                {
                    if (c == '{' || c == '}')
                        throw new ZSyntaxException("Braces { } are only for texts with values in them. Here write the name without them.",
                            "Süslü parantez { } sadece içinde değer olan yazılar içindir. Burada ismi parantezsiz yaz.", i, 1);

                    int width = char.IsHighSurrogate(c) && i + 1 < _end && char.IsLowSurrogate(_source[i + 1]) ? 2 : 1;
                    string shown = char.IsControl(c) || width == 1 && char.IsSurrogate(c) ? "?" : _source.Substring(i, width);
                    throw new ZSyntaxException(ZText.F("'{0}' does not belong here.", shown), ZText.FTr("'{0}' burada kullanılamaz.", shown), i, width);
                }

                i += symbol.Length;
                Add(ZTokenKind.Symbol, symbol, from, symbol.Length);

                if (symbol == "(" || symbol == "[")
                    nesting++;
                else if (symbol == ")" || symbol == "]")
                    nesting--;
                else if (symbol == "?")
                    questions++;
                else if (symbol == ":" && questions > 0)
                    questions--;
                else if (symbol == ":" && template && nesting == 0)
                    break;
            }

            Add(ZTokenKind.End, string.Empty, _end, 0);
        }

        private int ReadText(int i)
        {
            int from = i;
            char open = _source[i];
            StringBuilder text = new StringBuilder();
            i++;
            while (i < _end)
            {
                char c = _source[i];
                if (c == '\\' && i + 1 < _end)
                {
                    char next = _source[i + 1];
                    text.Append(next == 'n' ? '\n' : next == 't' ? '\t' : next);
                    i += 2;
                    continue;
                }

                if (Closes(open, c))
                {
                    Add(ZTokenKind.Text, text.ToString(), from, i + 1 - from);
                    return i + 1;
                }

                text.Append(c);
                i++;
            }

            throw new ZSyntaxException("This text is missing its closing quote.", "Bu yazının kapanış tırnağı eksik.", from, _end - from);
        }

        private static bool Closes(char open, char c)
        {
            switch (open)
            {
                case '“':
                case '”':
                    return c == '“' || c == '”';
                case '‘':
                case '’':
                    return c == '‘' || c == '’';
                default:
                    return c == open;
            }
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        private static bool IsQuote(char c) => c == '"' || c == '\'' || c == '“' || c == '”' || c == '‘' || c == '’';

        private static bool IsInvisible(char c) => c > 127 && char.GetUnicodeCategory(c) == UnicodeCategory.Format;

        private static bool IsHex(char c) => IsDigit(c) || c >= 'a' && c <= 'f' || c >= 'A' && c <= 'F';

        private void Add(ZTokenKind kind, string text, int start, int length, double number = 0d)
        {
            _tokens.Add(new ZToken { Kind = kind, Text = text, Number = number, Start = start, Length = length });
        }

        private bool IsSymbol(string text) => Current.Kind == ZTokenKind.Symbol && Current.Text == text;

        private bool IsWord(string en, string tr = null)
        {
            return Current.Kind == ZTokenKind.Name && (ZNames.Same(Current.Text, en) || tr != null && ZNames.Same(Current.Text, tr));
        }

        private bool Accept(string symbol)
        {
            if (!IsSymbol(symbol))
                return false;
            _position++;
            return true;
        }

        private void Expect(string symbol, string en, string tr)
        {
            if (!Accept(symbol))
                throw NumberSlip() ?? Unexpected(en, tr);
        }

        private ZSyntaxException Unexpected(string en, string tr)
        {
            ZToken token = Current;
            if (token.Kind == ZTokenKind.End)
                return new ZSyntaxException(ZText.F("{0} The expression ends too early.", en), ZText.FTr("{0} İfade erken bitiyor.", tr), token.Start - 1, 1);
            string found = ZNames.Short(token.Text);
            return new ZSyntaxException(ZText.F("{0} Found '{1}'.", en, found), ZText.FTr("{0} Burada '{1}' var.", tr, found), token.Start, token.Length);
        }

        private void ExpectEnd()
        {
            if (Current.Kind != ZTokenKind.End)
            {
                string left = ZNames.Short(Current.Text);
                throw NumberSlip() ?? new ZSyntaxException(ZText.F("'{0}' is left over. Put and, or, or an operator before it.", left),
                    ZText.FTr("'{0}' fazladan. Önüne ve, veya ya da bir işlem koy.", left), Current.Start, Current.Length);
            }
        }

        private ZSyntaxException NumberSlip()
        {
            if (_position == 0 || _tokens[_position - 1].Kind != ZTokenKind.Number)
                return null;

            ZToken before = _tokens[_position - 1];
            ZToken here = Current;
            string number = _source.Substring(before.Start, before.Length);
            if (here.Kind == ZTokenKind.Symbol && here.Text == "," && here.Start == before.Start + before.Length)
            {
                ZToken next = _tokens[_position + 1];
                if (next.Kind != ZTokenKind.Number || next.Start != here.Start + 1)
                    return null;
                number += "." + _source.Substring(next.Start, next.Length);

                if (number.IndexOf('.') != number.LastIndexOf('.'))
                    return null;
                return new ZSyntaxException(ZText.F("Write decimals with a point, not a comma: {0}.", number),
                    ZText.FTr("Ondalık sayıyı virgülle değil noktayla yaz: {0}.", number),
                    before.Start, next.Start + next.Length - before.Start, number);
            }

            if (here.Kind != ZTokenKind.Name || IsReserved(here.Text))
                return null;

            string word = ZNames.Short(here.Text);
            return new ZSyntaxException(ZText.F("Write only the number here, without '{0}'.", word), ZText.FTr("Buraya sadece sayıyı yaz, '{0}' olmadan.", word),
                before.Start, here.Start + here.Length - before.Start, number);
        }

        private void Enter()
        {
            if (++_depth > MaxDepth)
                throw new ZSyntaxException("This expression is nested too deeply. Split it with variables.", "Bu ifade çok iç içe. Değişkenlerle böl.", Current.Start, 1);
        }

        private T At<T>(T node, int start) where T : ZNode
        {
            node.Start = start;
            ZToken last = _tokens[Math.Max(0, _position - 1)];
            node.Length = Math.Max(1, last.Start + last.Length - start);
            node.Height = 1 + Highest(node);
            if (node.Height > MaxHeight)
                throw new ZSyntaxException("This formula is too long. Split it with variables, or use x in [A, B] for many values.",
                    "Bu formül çok uzun. Değişkenlerle böl; çok sayıda değer için x in [A, B] kullan.", start, node.Length);
            return node;
        }

        internal static int Highest(ZNode node)
        {
            switch (node)
            {
                case ZTemplate template:
                    int highest = 0;
                    foreach (ZTemplatePart part in template.Parts)
                        highest = Math.Max(highest, part.Expression?.Height ?? 0);
                    return highest;
                case ZMember member: return member.Target.Height;
                case ZCall call: return Math.Max(call.Target?.Height ?? 0, Highest(call.Arguments));
                case ZIndex index: return Math.Max(index.Target.Height, index.Key.Height);
                case ZUnary unary: return unary.Operand.Height;
                case ZBinary binary: return Math.Max(binary.Left.Height, binary.Right.Height);
                case ZConditional choice: return Math.Max(choice.Condition.Height, Math.Max(choice.Then.Height, choice.Else.Height));
                case ZListNode list: return Highest(list.Items);
                case ZLambda lambda: return lambda.Body.Height;
                default: return 0;
            }
        }

        private static int Highest(List<ZNode> nodes)
        {
            int height = 0;
            foreach (ZNode node in nodes)
                height = Math.Max(height, node.Height);
            return height;
        }

        private ZNode ParseConditional()
        {
            Enter();
            int start = Current.Start;
            ZNode condition = ParseCoalesce();
            if (Accept("?"))
            {
                ZNode then = ParseConditional();
                Expect(":", "A ? B : C needs a : here.", "A ? B : C yazımında burada : olmalı.");
                ZNode otherwise = ParseConditional();
                condition = At(new ZConditional { Condition = condition, Then = then, Else = otherwise }, start);
            }

            _depth--;
            return condition;
        }

        private ZNode ParseCoalesce()
        {
            int start = Current.Start;
            ZNode left = ParseOr();
            while (Accept("??"))
            {
                ZNode right = ParseOr();
                left = At(new ZBinary { Operator = "??", Left = left, Right = right }, start);
            }

            return left;
        }

        private ZNode ParseOr()
        {
            int start = Current.Start;
            ZNode left = ParseAnd();
            while (IsSymbol("||") || IsWord("or", "veya"))
            {
                _position++;
                ZNode right = ParseAnd();
                left = At(new ZBinary { Operator = "or", Left = left, Right = right }, start);
            }

            return left;
        }

        private ZNode ParseAnd()
        {
            int start = Current.Start;
            ZNode left = ParseNot();
            while (IsSymbol("&&") || IsWord("and", "ve"))
            {
                _position++;
                ZNode right = ParseNot();
                left = At(new ZBinary { Operator = "and", Left = left, Right = right }, start);
            }

            return left;
        }

        private ZNode ParseNot()
        {
            int start = Current.Start;
            if (IsSymbol("!") || IsWord("not", "değil"))
            {
                _position++;
                Enter();
                ZNode operand = ParseNot();
                _depth--;
                return At(new ZUnary { Operator = "not", Operand = operand }, start);
            }

            return ParseComparison();
        }

        private string ReadComparison()
        {
            if (Current.Kind == ZTokenKind.Symbol)
            {
                switch (Current.Text)
                {
                    case "=":
                    case "==":
                        _position++;
                        return "==";
                    case "!=":
                    case "<>":
                        _position++;
                        return "!=";
                    case "<":
                    case "<=":
                    case ">":
                    case ">=":
                        return _tokens[_position++].Text;
                    default:
                        return null;
                }
            }

            if (IsWord("is"))
            {
                _position++;
                if (!IsWord("not"))
                    return "==";
                _position++;
                return "!=";
            }

            if (IsWord("in", "içinde"))
            {
                _position++;
                return "in";
            }

            if (IsWord("contains", "içerir"))
            {
                _position++;
                return "contains";
            }

            if (IsWord("not") && _tokens[_position + 1].Kind == ZTokenKind.Name && ZNames.Same(_tokens[_position + 1].Text, "in"))
            {
                _position += 2;
                return "not in";
            }

            return null;
        }

        private ZNode ParseComparison()
        {
            int start = Current.Start;
            ZNode left = ParseSum();
            string symbol = ReadComparison();
            if (symbol == null)
                return left;

            ZNode right = ParseSum();
            ZNode result = symbol == "not in"
                ? (ZNode)At(new ZUnary { Operator = "not", Operand = At(new ZBinary { Operator = "in", Left = left, Right = right }, start) }, start)
                : At(new ZBinary { Operator = symbol, Left = left, Right = right }, start);

            ZToken next = Current;
            if (ReadComparison() != null)
                throw new ZSyntaxException("Compare two things at a time: a < b and b < c.", "Aynı anda iki şeyi karşılaştır: a < b ve b < c.", next.Start, next.Length);

            return result;
        }

        private ZNode ParseSum()
        {
            int start = Current.Start;
            ZNode left = ParseProduct();
            while (IsSymbol("+") || IsSymbol("-"))
            {
                string symbol = _tokens[_position++].Text;
                ZNode right = ParseProduct();
                left = At(new ZBinary { Operator = symbol, Left = left, Right = right }, start);
            }

            return left;
        }

        private ZNode ParseProduct()
        {
            int start = Current.Start;
            ZNode left = ParseUnary();
            while (IsSymbol("*") || IsSymbol("/") || IsSymbol("%"))
            {
                if (IsSymbol("%") && left is ZLiteral literal && literal.Value is double && EndsValue(_tokens[_position + 1]))
                {
                    bool bare = _tokens[_position - 1].Kind == ZTokenKind.Number;
                    throw new ZSyntaxException("Write the number without %. For a part of something multiply, for example player.MaxHealth * 0.5.",
                        "Sayıyı % olmadan yaz. Bir şeyin bir kısmı için çarp, örneğin player.MaxHealth * 0.5.", literal.Start, Current.Start + 1 - literal.Start,
                        bare ? _source.Substring(literal.Start, literal.Length) : null);
                }

                string symbol = _tokens[_position++].Text;
                ZNode right = ParseUnary();
                left = At(new ZBinary { Operator = symbol, Left = left, Right = right }, start);
            }

            return left;
        }

        private static bool EndsValue(ZToken token)
        {
            return token.Kind == ZTokenKind.End || token.Kind == ZTokenKind.Symbol && (token.Text == ")" || token.Text == "]" || token.Text == "," || token.Text == ":");
        }

        private ZNode ParseUnary()
        {
            int start = Current.Start;
            bool minus = IsSymbol("-");
            if (!minus && !IsSymbol("+"))
                return ParsePower();

            _position++;
            Enter();
            ZNode operand = ParseUnary();
            _depth--;
            if (!minus)
                return operand;
            if (operand is ZLiteral literal && literal.Value is double number)
                return At(new ZLiteral { Value = -number, Type = ZType.Number }, start);
            return At(new ZUnary { Operator = "-", Operand = operand }, start);
        }

        private ZNode ParsePower()
        {
            int start = Current.Start;
            ZNode left = ParsePostfix();
            if (!Accept("^"))
                return left;

            Enter();
            ZNode right = ParseUnary();
            _depth--;
            return At(new ZBinary { Operator = "^", Left = left, Right = right }, start);
        }

        private ZNode ParsePostfix()
        {
            int start = Current.Start;
            ZNode node = ParsePrimary();
            while (true)
            {
                if (Accept("."))
                {
                    if (Current.Kind != ZTokenKind.Name)
                        throw Unexpected("A name must follow the dot.", "Noktadan sonra bir isim gelmeli.");
                    ZToken named = _tokens[_position++];
                    if (Accept("("))
                    {
                        List<ZNode> arguments = ParseArguments();
                        node = At(new ZCall { Target = node, Name = named.Text, NameStart = named.Start, NameLength = named.Length, Arguments = arguments }, start);
                    }
                    else
                    {
                        node = At(new ZMember { Target = node, Name = named.Text, NameStart = named.Start }, start);
                    }

                    continue;
                }

                if (Accept("["))
                {
                    ZNode key = ParseConditional();
                    Expect("]", "A ] is missing.", "Bir ] eksik.");
                    node = At(new ZIndex { Target = node, Key = key }, start);
                    continue;
                }

                return node;
            }
        }

        private List<ZNode> ParseArguments()
        {
            List<ZNode> arguments = new List<ZNode>();
            if (Accept(")"))
                return arguments;

            while (true)
            {
                arguments.Add(ParseArgument());
                if (Accept(","))
                    continue;
                Expect(")", "A ) or a comma is missing.", "Bir ) ya da virgül eksik.");
                return arguments;
            }
        }

        private ZNode ParseArgument()
        {
            if (Current.Kind == ZTokenKind.Name && _tokens[_position + 1].Kind == ZTokenKind.Symbol && _tokens[_position + 1].Text == "=>")
            {
                int start = Current.Start;
                string name = Current.Text;
                _position += 2;
                ZNode body = ParseConditional();
                return At(new ZLambda { Parameter = name, Body = body }, start);
            }

            return ParseConditional();
        }

        private ZNode ParsePrimary()
        {
            ZToken token = Current;
            switch (token.Kind)
            {
                case ZTokenKind.Number:
                    _position++;
                    return At(new ZLiteral { Value = token.Number, Type = ZType.Number }, token.Start);
                case ZTokenKind.Text:
                    _position++;
                    return At(new ZLiteral { Value = token.Text, Type = ZType.Text }, token.Start);
                case ZTokenKind.Color:
                    _position++;
                    return At(new ZLiteral { Value = ReadColor(token.Text), Type = ZType.Color }, token.Start);
                case ZTokenKind.Name:
                    _position++;
                    if (IsTrue(token.Text))
                        return At(new ZLiteral { Value = true, Type = ZType.Bool }, token.Start);
                    if (IsFalse(token.Text))
                        return At(new ZLiteral { Value = false, Type = ZType.Bool }, token.Start);
                    if (IsNull(token.Text))
                        return At(new ZLiteral { Value = null, Type = ZType.Any }, token.Start);
                    if (IsReserved(token.Text))
                        throw new ZSyntaxException(ZText.F("Something is missing before '{0}'.", token.Text),
                            ZText.FTr("'{0}' öncesinde bir şey eksik.", token.Text), token.Start, token.Length);
                    if (!Accept("("))
                        return At(new ZName { Name = token.Text }, token.Start);

                    List<ZNode> arguments = ParseArguments();
                    return At(new ZCall { Name = token.Text, NameStart = token.Start, NameLength = token.Length, Arguments = arguments }, token.Start);
            }

            if (Accept("("))
            {
                ZNode inner = ParseConditional();
                Expect(")", "A ) is missing.", "Bir ) eksik.");
                return inner;
            }

            if (Accept("["))
            {
                ZListNode list = new ZListNode();
                if (!Accept("]"))
                {
                    while (true)
                    {
                        list.Items.Add(ParseConditional());
                        if (Accept(","))
                            continue;
                        Expect("]", "A ] or a comma is missing.", "Bir ] ya da virgül eksik.");
                        break;
                    }
                }

                return At(list, token.Start);
            }

            throw Unexpected("A value is missing here.", "Burada bir değer eksik.");
        }

        public static bool IsTrue(string text)
            => ZNames.Same(text, "true") || ZNames.Same(text, "yes") || ZNames.Same(text, "doğru") || ZNames.Same(text, "evet");

        public static bool IsFalse(string text)
            => ZNames.Same(text, "false") || ZNames.Same(text, "no") || ZNames.Same(text, "yanlış") || ZNames.Same(text, "hayır");

        private static bool IsNull(string text)
            => ZNames.Same(text, "null") || ZNames.Same(text, "nothing") || ZNames.Same(text, "boş");

        private static readonly HashSet<string> Operators = new HashSet<string>(ZNames.Comparer)
        {
            "and", "or", "not", "is", "in", "contains", "ve", "veya", "değil", "içinde", "içerir",
        };

        public static bool IsReserved(string text)
        {
            return text != null && (Operators.Contains(text) || IsTrue(text) || IsFalse(text) || IsNull(text));
        }

        public static ZColorValue ReadColor(string hex)
        {
            hex = (hex ?? string.Empty).Trim().TrimStart('#');
            if (hex.Length == 3)
                hex = new string(new[] { hex[0], hex[0], hex[1], hex[1], hex[2], hex[2] });
            if (hex.Length != 6 && hex.Length != 8)
                return null;

            if (!uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
                return null;
            if (hex.Length == 6)
                value = value << 8 | 0xFF;

            return new ZColorValue
            {
                R = (value >> 24 & 0xFF) / 255f,
                G = (value >> 16 & 0xFF) / 255f,
                B = (value >> 8 & 0xFF) / 255f,
                A = (value & 0xFF) / 255f,
            };
        }
    }
}
