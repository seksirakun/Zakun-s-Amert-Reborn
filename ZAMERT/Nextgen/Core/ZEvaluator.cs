using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext
{
    public static class ZEvaluator
    {
        public static object Evaluate(ZNode node, ZContext context)
        {
            switch (node)
            {
                case null:
                    return null;
                case ZLiteral literal:
                    return Literal(literal);
                case ZTemplate template:
                    return Text(template, context);
                case ZName name:
                    return Name(name, context);
                case ZMember member:
                    return Member(member, context);
                case ZCall call:
                    return Call(call, context);
                case ZIndex index:
                    return Index(index, context);
                case ZUnary unary:
                    return Unary(unary, context);
                case ZBinary binary:
                    return Binary(binary, context);
                case ZConditional conditional:
                    return Evaluate(ZValues.ToBool(Evaluate(conditional.Condition, context)) ? conditional.Then : conditional.Else, context);
                case ZListNode list:
                    return list.Items.Select(x => Evaluate(x, context)).Where(x => x != null).ToList();
                case ZObjectNode picked:
                    return context.FindObject(picked.Object);
                default:
                    return null;
            }
        }

        public static bool Test(ZNode node, ZContext context) => node == null || ZValues.ToBool(Evaluate(node, context));

        public static string Text(ZTemplate template, ZContext context)
        {
            if (template == null)
                return string.Empty;
            if (template.Parts.Count == 1 && template.Parts[0].Expression == null)
                return template.Parts[0].Text ?? string.Empty;

            StringBuilder text = new StringBuilder();
            foreach (ZTemplatePart part in template.Parts)
            {
                if (part.Expression == null)
                    text.Append(part.Text);
                else
                    text.Append(ZValues.ToText(Evaluate(part.Expression, context), part.Format));
            }

            return text.ToString();
        }

        private static object Literal(ZLiteral literal)
        {
            if (literal.Enum != null)
                return literal.Enum.Binding is Type type && ZValues.TryEnum(literal.Value, type, out object value) ? value : literal.Value;
            return literal.Value is ZColorValue color ? (object)new Color(color.R, color.G, color.B, color.A) : literal.Value;
        }

        private static object Name(ZName name, ZContext context)
        {
            ZSymbol symbol = name.Symbol;
            if (symbol == null)
                return null;

            switch (symbol.Kind)
            {
                case ZSymbolKind.Variable:
                    return context.ReadVariable((ZVariableDef)symbol.Definition, context.Player);
                case ZSymbolKind.Setting:
                    return context.Project.Setting(symbol.Name);
                case ZSymbolKind.Event:
                    return context.ReadEvent(symbol.Name);
                case ZSymbolKind.Global:
                    return symbol.Definition is ZValueDef global && global.Binding is ZAccessor accessor ? accessor.Get(context, null) : null;
                default:
                    return context.ReadLocal(symbol.Name);
            }
        }

        private static object Member(ZMember member, ZContext context)
        {
            if (member.Member != null && member.Member.Static)
                return member.Member.Binding is ZAccessor shared ? shared.Get(context, null) : null;

            object target = Evaluate(member.Target, context);
            if (ZValues.IsNothing(target))
                return null;
            if (member.Member != null)
                return member.Member.Binding is ZAccessor accessor ? accessor.Get(context, target) : null;
            return ZRegistry.ReadMember(target, member.Name, context);
        }

        private static object Call(ZCall call, ZContext context)
        {
            if (call.Function == null || !(call.Function.Binding is ZMethod method))
                return null;

            object target = null;
            if (method.HasTarget)
            {
                target = Evaluate(call.Target, context);
                if (ZValues.IsNothing(target))
                    return null;
            }

            object[] values = new object[call.Arguments.Count];
            for (int i = 0; i < values.Length; i++)
                values[i] = call.Arguments[i] is ZLambda lambda ? new ZLambdaValue(lambda, context) : Evaluate(call.Arguments[i], context);

            if (!method.TryInvoke(context, target, values, out object result, out ZText problem, out _))
            {
                context.Report(call.Name + ": " + problem);
                return null;
            }

            return ZValues.FromGame(result);
        }

        private static object Index(ZIndex index, ZContext context)
        {
            if (index.PerPlayer)
            {
                Player player = ZValues.ToPlayer(Evaluate(index.Key, context));
                return player == null ? null : context.ReadVariable((ZVariableDef)((ZName)index.Target).Symbol.Definition, player);
            }

            List<object> list = ZValues.ToList(Evaluate(index.Target, context));
            int position = ZValues.ToInt(Evaluate(index.Key, context));
            if (position < 0)
                position += list.Count;
            return position >= 0 && position < list.Count ? list[position] : null;
        }

        private static object Unary(ZUnary unary, ZContext context)
        {
            object value = Evaluate(unary.Operand, context);
            if (unary.Operator == "not")
                return !ZValues.ToBool(value);
            return value is Vector3 vector ? (object)-vector : -ZValues.ToNumber(value);
        }

        private static object Binary(ZBinary binary, ZContext context)
        {
            object left = Evaluate(binary.Left, context);
            switch (binary.Operator)
            {
                case "and": return ZValues.ToBool(left) && ZValues.ToBool(Evaluate(binary.Right, context));
                case "or": return ZValues.ToBool(left) || ZValues.ToBool(Evaluate(binary.Right, context));
                case "??": return ZValues.IsNothing(left) ? Evaluate(binary.Right, context) : left;
            }

            object right = Evaluate(binary.Right, context);
            switch (binary.Operator)
            {
                case "==": return ZValues.Same(left, right);
                case "!=": return !ZValues.Same(left, right);
                case "in": return Contains(right, left);
                case "contains": return Contains(left, right);
                case "<":
                case "<=":
                case ">":
                case ">=":
                    if (ZValues.IsNothing(left) || ZValues.IsNothing(right))
                        return false;
                    return Compare(binary.Operator, ZValues.ToNumber(left), ZValues.ToNumber(right));
                default:
                    return Arithmetic(binary.Operator, left, right);
            }
        }

        private static bool Compare(string symbol, double a, double b)
        {
            switch (symbol)
            {
                case "<": return a < b;
                case "<=": return a <= b || ZValues.Same(a, b);
                case ">": return a > b;
                default: return a >= b || ZValues.Same(a, b);
            }
        }

        private static bool Contains(object collection, object item)
        {
            if (collection is string text)
                return text.IndexOf(ZValues.ToText(item), StringComparison.OrdinalIgnoreCase) >= 0 && ZValues.ToText(item).Length > 0;
            return ZValues.ToList(collection).Any(x => ZValues.Same(x, item));
        }

        private static object Arithmetic(string symbol, object left, object right)
        {
            if (symbol == "+")
            {
                if (left is string || right is string)
                    return ZValues.ToText(left) + ZValues.ToText(right);
                if (left is List<object> || right is List<object>)
                    return ZValues.ToList(left).Concat(ZValues.ToList(right)).ToList();
            }

            if (left is Vector3 || right is Vector3)
            {
                switch (symbol)
                {
                    case "+": return ZValues.ToVector(left) + ZValues.ToVector(right);
                    case "-": return ZValues.ToVector(left) - ZValues.ToVector(right);
                    case "*": return left is Vector3 scaled ? scaled * ZValues.ToSingle(right) : (Vector3)right * ZValues.ToSingle(left);
                    case "/":
                        float divisor = ZValues.ToSingle(right);
                        return left is Vector3 vector && Mathf.Abs(divisor) > 1e-9f ? vector / divisor : Vector3.zero;
                }
            }

            if (left is Color || right is Color)
            {
                Color color = left is Color first ? first : (Color)right;
                float factor = ZValues.ToSingle(left is Color ? right : left);
                if (symbol == "/")
                    factor = Mathf.Abs(factor) > 1e-9f ? 1f / factor : 0f;
                return new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
            }

            double a = ZValues.ToNumber(left);
            double b = ZValues.ToNumber(right);
            switch (symbol)
            {
                case "+": return a + b;
                case "-": return a - b;
                case "*": return a * b;
                case "/": return Math.Abs(b) < 1e-12 ? 0d : a / b;
                case "%": return Math.Abs(b) < 1e-12 ? 0d : a - b * Math.Floor(a / b);
                case "^":
                    double power = Math.Pow(a, b);
                    return double.IsNaN(power) || double.IsInfinity(power) ? 0d : power;
                default: return 0d;
            }
        }

        public static bool Assign(ZNode target, object value, ZContext context, out ZText problem)
        {
            problem = null;
            switch (target)
            {
                case ZName name when name.Symbol != null:
                    switch (name.Symbol.Kind)
                    {
                        case ZSymbolKind.Variable:
                            return context.WriteVariable((ZVariableDef)name.Symbol.Definition, context.Player, value, out problem);
                        case ZSymbolKind.Event:
                            return context.WriteEvent(name.Symbol.Name, value, out problem);
                        default:
                            context.WriteLocal(name.Symbol.Name, value);
                            return true;
                    }

                case ZIndex index when index.PerPlayer:
                    Player player = ZValues.ToPlayer(Evaluate(index.Key, context));
                    if (player == null)
                        return true;
                    return context.WriteVariable((ZVariableDef)((ZName)index.Target).Symbol.Definition, player, value, out problem);

                case ZMember member:
                    object owner = null;
                    if (member.Member == null || !member.Member.Static)
                    {
                        owner = Evaluate(member.Target, context);
                        if (ZValues.IsNothing(owner))
                            return true;
                    }

                    if (member.Member == null)
                        return ZRegistry.WriteMember(owner, member.Name, value, context, out problem);
                    if (member.Member.Binding is ZAccessor accessor)
                        return accessor.Set(context, owner, value, out problem);
                    break;
            }

            problem = new ZText("This cannot be changed.", "Bu değiştirilemez.");
            return false;
        }
    }
}
