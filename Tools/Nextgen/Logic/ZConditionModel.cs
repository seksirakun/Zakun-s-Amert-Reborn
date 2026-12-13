using System.Collections.Generic;
using System.Linq;

namespace ZamertNext.Studio
{
    public sealed class ZConditionRow
    {
        public const string IsTrue = "true";
        public const string IsFalse = "false";

        public string Left = string.Empty;

        public string Operator = "==";

        public string Right = string.Empty;

        public bool NeedsRight => Operator != IsTrue && Operator != IsFalse;

        public bool IsBlank => string.IsNullOrWhiteSpace(Left);

        public bool TakesList => Operator == "in" || Operator == "not in";

        public ZType RightType(ZType left) => Operator == "contains" && left?.IsList == true ? left.Element : left;

        public bool LookAt(string left, ZType type, ZScope scope, ZCatalog catalog)
        {
            Left = left;
            if (type != null && type.Kind == ZKind.Bool)
            {
                string word = Right.Trim();
                if (NeedsRight && !ZParser.IsTrue(word) && !ZParser.IsFalse(word))
                    Operator = IsTrue;
                return false;
            }

            if (!NeedsRight && type != null && !type.IsAny)
                Operator = "==";

            if (type?.IsList == true && Operator == "==")
                Operator = "contains";
            else if (Operator == "contains" && type != null && !type.IsList && !type.IsAny && type.Kind != ZKind.Text)
                Operator = "==";

            if (!NeedsRight || ZFieldModel.Fits(Right, RightType(type), TakesList, scope, catalog))
                return false;

            StartOver(type, catalog);
            return true;
        }

        public void StartOver(ZType left, ZCatalog catalog)
        {
            string start = ZFieldModel.StartValue(RightType(left), catalog);
            Right = TakesList ? "[" + start + "]" : start;
        }

        public bool Compare(string symbol, ZType left, ZScope scope, ZCatalog catalog)
        {
            bool list = TakesList;
            string text = Right.Trim();
            bool bracketed = text.StartsWith("[", System.StringComparison.Ordinal) && text.EndsWith("]", System.StringComparison.Ordinal);
            string before = Operator;
            Operator = symbol;
            if (!NeedsRight)
                return true;

            if (text.Length == 0)
            {
                StartOver(left, catalog);
                return true;
            }

            if (TakesList && !list)
            {
                if (!bracketed)
                    Right = ZFieldModel.Typed(text, RightType(left), true, scope, catalog);
                return true;
            }

            if (TakesList || !bracketed)
                return true;

            List<string> items = ZFieldModel.SplitItems(text.Substring(1, text.Length - 2));
            if (items.Count > 1)
            {
                Operator = symbol == "!=" ? "not in" : before;
                return symbol == "!=";
            }

            if (items.Count > 0)
                Right = items[0];
            else
                StartOver(left, catalog);
            return true;
        }

        public override string ToString()
        {
            string left = Left.Trim();
            switch (Operator)
            {
                case IsTrue: return left;
                case IsFalse: return "not " + Wrapped(left);
                default: return ZConditionModel.Guarded(left, true) + " " + Operator + " " + ZConditionModel.Guarded(Right.Trim(), true);
            }
        }

        private static string Wrapped(string text) => text.IndexOf(' ') >= 0 ? "(" + text + ")" : text;
    }

    public sealed class ZConditionModel
    {
        public List<ZConditionRow> Rows = new List<ZConditionRow>();
        public bool Any;

        public static readonly string[] Operators = { "==", "!=", ">", ">=", "<", "<=", "in", "not in", "contains", ZConditionRow.IsTrue, ZConditionRow.IsFalse };

        public static string OperatorLabel(string symbol)
        {
            switch (symbol)
            {
                case "==": return ZText.Pick("is", "eşittir");
                case "!=": return ZText.Pick("is not", "eşit değildir");
                case ">": return ZText.Pick("is more than", "büyüktür");
                case ">=": return ZText.Pick("is at least", "en az");
                case "<": return ZText.Pick("is less than", "küçüktür");
                case "<=": return ZText.Pick("is at most", "en fazla");
                case "in": return ZText.Pick("is one of", "şunlardan biri");
                case "not in": return ZText.Pick("is none of", "şunlardan hiçbiri değil");
                case "contains": return ZText.Pick("contains", "içerir");
                case ZConditionRow.IsTrue: return ZText.Pick("is true", "doğru");
                case ZConditionRow.IsFalse: return ZText.Pick("is not true", "doğru değil");
                default: return symbol;
            }
        }

        public static ZConditionModel TryParse(string text)
        {
            ZConditionModel model = new ZConditionModel();
            if (string.IsNullOrWhiteSpace(text))
                return model;

            ZNode root;
            try { root = ZParser.ParseExpression(text); }
            catch (ZSyntaxException) { return null; }

            string joiner = root is ZBinary top && (top.Operator == "and" || top.Operator == "or") ? top.Operator : null;
            model.Any = joiner == "or";
            List<ZNode> parts = new List<ZNode>();
            Flatten(root, joiner, parts);
            foreach (ZNode part in parts)
            {
                ZConditionRow row = Row(part, text);
                if (row == null)
                    return null;

                if (row.Operator == ZConditionRow.IsTrue && row.Left == model.Neutral)
                    row = new ZConditionRow();
                model.Rows.Add(row);
            }

            return model;
        }

        private string Neutral => Any ? "false" : "true";

        private static void Flatten(ZNode node, string joiner, List<ZNode> parts)
        {
            if (joiner != null && node is ZBinary binary && binary.Operator == joiner)
            {
                Flatten(binary.Left, joiner, parts);
                Flatten(binary.Right, joiner, parts);
                return;
            }

            parts.Add(node);
        }

        private static ZConditionRow Row(ZNode node, string text)
        {
            switch (node)
            {
                case ZUnary unary when unary.Operator == "not" && unary.Operand is ZBinary inside && inside.Operator == "in":
                    return new ZConditionRow { Left = Side(inside.Left, text), Operator = "not in", Right = Side(inside.Right, text) };
                case ZUnary unary when unary.Operator == "not":
                    return unary.Operand is ZBinary ? null : new ZConditionRow { Left = Source(unary.Operand, text), Operator = ZConditionRow.IsFalse };
                case ZBinary binary when Operators.Contains(binary.Operator):
                    return new ZConditionRow { Left = Side(binary.Left, text), Operator = binary.Operator, Right = Side(binary.Right, text) };
                case ZBinary binary when binary.Operator == "and" || binary.Operator == "or" || binary.Operator == "??":
                case ZConditional _:
                    return null;
                default:
                    return new ZConditionRow { Left = Source(node, text), Operator = ZConditionRow.IsTrue };
            }
        }

        private static string Side(ZNode node, string text)
        {
            string part = Source(node, text);
            return Loose(node) && !Enclosed(part) ? "(" + part + ")" : part;
        }

        private static bool Joins(ZNode node) => node is ZConditional || node is ZBinary binary && (binary.Operator == "and" || binary.Operator == "or" || binary.Operator == "??");

        private static bool Loose(ZNode node) => Joins(node) || node is ZUnary unary && unary.Operator == "not" || node is ZBinary binary && Operators.Contains(binary.Operator);

        internal static string Guarded(string text, bool side)
        {
            if (Enclosed(text))
                return text;

            ZNode node;
            try { node = ZParser.ParseExpression(text); }
            catch (ZSyntaxException) { return text; }

            return (side ? Loose(node) : Joins(node)) ? "(" + text + ")" : text;
        }

        private static bool Enclosed(string text)
        {
            if (text.Length < 2 || text[0] != '(' || text[text.Length - 1] != ')')
                return false;
            int depth = 0;
            for (int i = 0; i < text.Length - 1; i++)
            {
                if (text[i] == '(')
                    depth++;
                else if (text[i] == ')' && --depth == 0)
                    return false;
            }

            return true;
        }

        private static string Source(ZNode node, string text)
        {
            string part = text.Substring(node.Start, System.Math.Min(node.Length, text.Length - node.Start)).Trim();
            bool operation = node is ZBinary || node is ZConditional || node is ZUnary;
            return operation && !Balanced(part) || node is ZConditional ? "(" + part + ")" : part;
        }

        private static bool Balanced(string text)
        {
            int depth = 0;
            foreach (char c in text)
            {
                if (c == '(')
                    depth++;
                else if (c == ')' && --depth < 0)
                    return false;
            }

            return depth == 0;
        }

        public override string ToString()
        {
            bool joined = Rows.Count > 1;
            string blank = joined ? Neutral : "true";
            return string.Join(Any ? " or " : " and ", Rows.Select(x => x.IsBlank ? blank : joined ? Guarded(x.ToString(), false) : x.ToString()));
        }
    }
}
