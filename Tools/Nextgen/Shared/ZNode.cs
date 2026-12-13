using System.Collections.Generic;
using System.Text;

namespace ZamertNext
{
    public abstract class ZNode
    {
        public int Start;
        public int Length;
        public ZType Type = ZType.Any;

        internal int Height = 1;
    }

    public sealed class ZLiteral : ZNode
    {
        public object Value;

        public ZEnumDef Enum;
    }

    public sealed class ZColorValue
    {
        public float R;
        public float G;
        public float B;
        public float A = 1f;
    }

    public sealed class ZName : ZNode
    {
        public string Name;
        public ZSymbol Symbol;
    }

    public sealed class ZMember : ZNode
    {
        public ZNode Target;
        public string Name;

        public int NameStart;

        public ZValueDef Member;

        public ZSymbol Symbol;

        public bool ReadOnly;
    }

    public sealed class ZCall : ZNode
    {
        public ZNode Target;

        public string Name;

        public int NameStart;

        internal int NameLength;

        public List<ZNode> Arguments = new List<ZNode>();
        public ZFunctionDef Function;
    }

    public sealed class ZIndex : ZNode
    {
        public ZNode Target;
        public ZNode Key;

        public bool PerPlayer;
    }

    public sealed class ZUnary : ZNode
    {
        public string Operator;
        public ZNode Operand;
    }

    public sealed class ZBinary : ZNode
    {
        public string Operator;
        public ZNode Left;
        public ZNode Right;
    }

    public sealed class ZConditional : ZNode
    {
        public ZNode Condition;
        public ZNode Then;
        public ZNode Else;
    }

    public sealed class ZListNode : ZNode
    {
        public List<ZNode> Items = new List<ZNode>();
    }

    public sealed class ZLambda : ZNode
    {
        public string Parameter;
        public ZNode Body;
        public ZSymbol Symbol;
    }

    public sealed class ZTemplate : ZNode
    {
        public List<ZTemplatePart> Parts = new List<ZTemplatePart>();

        public bool IsPlain
        {
            get
            {
                foreach (ZTemplatePart part in Parts)
                    if (part.Expression != null)
                        return false;
                return true;
            }
        }

        public string PlainText()
        {
            StringBuilder text = new StringBuilder();
            foreach (ZTemplatePart part in Parts)
                text.Append(part.Text);
            return text.ToString();
        }
    }

    public sealed class ZTemplatePart
    {
        public string Text;
        public ZNode Expression;

        public string Format;
    }

    public sealed class ZObjectNode : ZNode
    {
        public ZObjectRef Object;
    }

    public enum ZSymbolKind
    {
        Variable,

        Local,

        Event,

        Setting,

        Global,

        TypeName,
    }

    public sealed class ZSymbol
    {
        public string Name;
        public ZType Type = ZType.Any;
        public ZSymbolKind Kind;
        public bool Writable;

        public object Definition;

        public ZText Help;

        internal bool Used;

        public bool PerPlayer => Definition is ZVariableDef variable && variable.PerPlayer;

        internal ZSymbol Clone() => (ZSymbol)MemberwiseClone();
    }
}
