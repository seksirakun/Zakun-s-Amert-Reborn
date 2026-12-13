using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace ZamertNext
{
    public sealed class ZCatalog
    {
        public const int CurrentFormat = 1;

        public int Format { get; set; } = CurrentFormat;
        public string ZamertVersion { get; set; }
        public string GameVersion { get; set; }
        public string LabApiVersion { get; set; }

        public List<ZCategoryDef> Categories { get; set; } = new List<ZCategoryDef>();
        public List<ZEventDef> Events { get; set; } = new List<ZEventDef>();
        public List<ZActionDef> Actions { get; set; } = new List<ZActionDef>();
        public List<ZFunctionDef> Functions { get; set; } = new List<ZFunctionDef>();

        public List<ZValueDef> Globals { get; set; } = new List<ZValueDef>();

        public List<ZTypeDef> Types { get; set; } = new List<ZTypeDef>();
        public List<ZEnumDef> Enums { get; set; } = new List<ZEnumDef>();

        public Dictionary<string, List<string>> Lists { get; set; } = new Dictionary<string, List<string>>();

        [JsonIgnore] private Dictionary<string, ZEventDef> _events;
        [JsonIgnore] private Dictionary<string, ZActionDef> _actions;
        [JsonIgnore] private Dictionary<string, List<ZFunctionDef>> _functions;
        [JsonIgnore] private Dictionary<string, ZValueDef> _globals;
        [JsonIgnore] private Dictionary<string, ZTypeDef> _types;
        [JsonIgnore] private Dictionary<string, ZEnumDef> _enums;
        [JsonIgnore] private Dictionary<string, ZCategoryDef> _categories;

        public void Invalidate()
        {
            _events = null;
            _actions = null;
            _functions = null;
            _globals = null;
            _types = null;
            _enums = null;
            _categories = null;
        }

        public ZEventDef FindEvent(string id) => Find(ref _events, Events, x => x.Id, id);

        public ZActionDef FindAction(string id) => Find(ref _actions, Actions, x => x.Id, id);

        public ZValueDef FindGlobal(string name) => Find(ref _globals, Globals, x => x.Name, name);

        public ZTypeDef FindType(string name) => Find(ref _types, Types, x => x.Name, name);

        public ZEnumDef FindEnum(string name) => Find(ref _enums, Enums, x => x.Name, name);

        public ZCategoryDef FindCategory(string id) => Find(ref _categories, Categories, x => x.Id, id);

        public List<ZFunctionDef> FindFunctions(string name)
        {
            if (_functions == null)
            {
                Dictionary<string, List<ZFunctionDef>> map = new Dictionary<string, List<ZFunctionDef>>(ZNames.Comparer);
                foreach (ZFunctionDef function in Functions)
                {
                    if (!map.TryGetValue(function.Name, out List<ZFunctionDef> list))
                        map[function.Name] = list = new List<ZFunctionDef>();
                    list.Add(function);
                }

                _functions = map;
            }

            return name != null && _functions.TryGetValue(name, out List<ZFunctionDef> found) ? found : null;
        }

        public ZValueDef FindMember(string typeName, string member)
        {
            for (ZTypeDef type = FindType(typeName); type != null; type = string.IsNullOrEmpty(type.Base) ? null : FindType(type.Base))
            {
                ZValueDef found = type.FindMember(member);
                if (found != null)
                    return found;
            }

            return null;
        }

        public ZFunctionDef FindMethod(string typeName, string method, int argumentCount)
        {
            ZFunctionDef fallback = null;
            for (ZTypeDef type = FindType(typeName); type != null; type = string.IsNullOrEmpty(type.Base) ? null : FindType(type.Base))
            {
                foreach (ZFunctionDef candidate in type.Methods)
                {
                    if (!ZNames.Same(candidate.Name, method))
                        continue;
                    if (candidate.Accepts(argumentCount))
                        return candidate;
                    fallback = fallback ?? candidate;
                }
            }

            return fallback;
        }

        public ZFunctionDef FindCall(string path, out ZTypeDef owner)
        {
            owner = null;
            int dot = (path ?? string.Empty).IndexOf('.');
            if (dot <= 0)
                return null;
            owner = FindType(path.Substring(0, dot));
            string name = path.Substring(dot + 1);
            return owner?.Calls.FirstOrDefault(x => ZNames.Same(x.Name, name));
        }

        public IEnumerable<ZValueDef> MembersOf(string typeName)
        {
            HashSet<string> seen = new HashSet<string>(ZNames.Comparer);
            for (ZTypeDef type = FindType(typeName); type != null; type = string.IsNullOrEmpty(type.Base) ? null : FindType(type.Base))
                foreach (ZValueDef member in type.Members)
                    if (seen.Add(member.Name))
                        yield return member;
        }

        public IEnumerable<ZTypeDef> KindsOf(string typeName)
        {
            foreach (ZTypeDef type in Types)
                if (type.Members.Count > 0 && !string.Equals(type.Name, typeName, StringComparison.Ordinal) && IsSubtype(type.Name, typeName))
                    yield return type;
        }

        public IEnumerable<ZFunctionDef> MethodsOf(string typeName)
        {
            for (ZTypeDef type = FindType(typeName); type != null; type = string.IsNullOrEmpty(type.Base) ? null : FindType(type.Base))
                foreach (ZFunctionDef method in type.Methods)
                    yield return method;
        }

        public bool IsSubtype(string from, string to)
        {
            int guard = 0;
            for (string name = from; !string.IsNullOrEmpty(name) && guard++ < 32; name = FindType(name)?.Base)
                if (string.Equals(name, to, StringComparison.Ordinal))
                    return true;
            return false;
        }

        public bool CanConvert(ZType from, ZType to)
        {
            if (from == null || to == null || from.IsAny || to.IsAny || from == to)
                return true;

            if (to.IsList)
                return CanConvert(from.IsList ? from.Element : from, to.Element);

            switch (to.Kind)
            {
                case ZKind.Text:
                    return from.Kind != ZKind.Nothing;
                case ZKind.Bool:
                    return from.Kind != ZKind.Nothing;
                case ZKind.Number:
                    return from.Kind == ZKind.Bool || from.Kind == ZKind.Text;
                case ZKind.Enum:
                    if (from.IsList)
                        return (from.Element.IsAny || from.Element == to) && FindEnum(to.Name)?.Flags == true;
                    return from.Kind == ZKind.Text;
                case ZKind.Color:
                case ZKind.Vector:
                    if (from.Kind == ZKind.Text)
                        return true;
                    return to.Kind == ZKind.Vector && from.IsObject && FindMember(from.Name, "Position") != null;
                case ZKind.Object:
                    if (!from.IsObject)
                        return false;
                    return IsSubtype(from.Name, to.Name) || IsSubtype(to.Name, from.Name) || to.Name == ZType.SceneObjectName && FindMember(from.Name, "GameObject") != null;
                default:
                    return false;
            }
        }

        private static T Find<T>(ref Dictionary<string, T> map, List<T> source, Func<T, string> key, string name) where T : class
        {
            if (map == null)
            {
                Dictionary<string, T> built = new Dictionary<string, T>(ZNames.Comparer);
                foreach (T item in source)
                {
                    string id = key(item);
                    if (!string.IsNullOrEmpty(id) && !built.ContainsKey(id))
                        built[id] = item;
                }

                map = built;
            }

            return name != null && map.TryGetValue(name, out T found) ? found : null;
        }

        public string ToJson()
        {
            return JsonConvert.SerializeObject(this, Formatting.None, Settings);
        }

        public static ZCatalog FromJson(string json)
        {
            ZCatalog catalog = JsonConvert.DeserializeObject<ZCatalog>(json, Settings);
            if (catalog == null)
                throw new FormatException("The catalog file is empty.");
            return catalog;
        }

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            DefaultValueHandling = DefaultValueHandling.Ignore,
        };
    }

    public sealed class ZCategoryDef
    {
        public string Id { get; set; }
        public ZText Title { get; set; }

        public string Color { get; set; }

        public string Icon { get; set; }
        public int Order { get; set; }
    }

    public sealed class ZValueDef
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public bool Writable { get; set; }
        public bool Static { get; set; }
        public ZText Help { get; set; }

        [JsonIgnore] public object Binding { get; set; }

        [JsonIgnore] private ZType _type;

        [JsonIgnore] public ZType ValueType => _type ?? (_type = ZType.Parse(Type));
    }

    public sealed class ZParamDef
    {
        public string Name { get; set; }
        public ZText Label { get; set; }
        public ZText Help { get; set; }

        public string Type { get; set; }

        public string Default { get; set; }
        public bool Optional { get; set; }

        public bool Rest { get; set; }

        public string Picker { get; set; }

        public double? Min { get; set; }
        public double? Max { get; set; }

        public List<ZChoice> Choices { get; set; }

        [JsonIgnore] private ZType _type;

        [JsonIgnore]
        public ZType ValueType
        {
            get
            {
                if (_type == null)
                {
                    switch (Type)
                    {
                        case ZParamKind.Condition: _type = ZType.Bool; break;
                        case ZParamKind.Target: _type = ZType.Any; break;
                        case ZParamKind.LocalName: _type = ZType.Text; break;
                        case ZParamKind.LambdaBool: _type = ZType.Bool; break;
                        case ZParamKind.LambdaNumber: _type = ZType.Number; break;
                        case ZParamKind.LambdaAny: _type = ZType.Any; break;
                        default: _type = ZType.Parse(Type); break;
                    }
                }

                return _type;
            }
        }

        [JsonIgnore] public bool IsLambda => Type == ZParamKind.LambdaBool || Type == ZParamKind.LambdaNumber || Type == ZParamKind.LambdaAny;

        public string Title() => Label != null && !Label.IsEmpty ? Label.ToString() : ZNames.Humanize(Name);
    }

    public static class ZParamKind
    {
        public const string Condition = "condition";

        public const string Target = "target";

        public const string LocalName = "local";

        public const string LambdaBool = "lambda:bool";
        public const string LambdaNumber = "lambda:number";
        public const string LambdaAny = "lambda:any";
    }

    public sealed class ZChoice
    {
        public string Value { get; set; }
        public ZText Label { get; set; }

        public ZChoice()
        {
        }

        public ZChoice(string value, string en, string tr)
        {
            Value = value;
            Label = new ZText(en, tr);
        }
    }

    public sealed class ZActionDef
    {
        public string Id { get; set; }
        public string Category { get; set; }
        public ZText Title { get; set; }
        public ZText Help { get; set; }

        public ZText Sentence { get; set; }

        public List<ZParamDef> Params { get; set; } = new List<ZParamDef>();

        public string Returns { get; set; }

        public List<ZBodyLocalDef> BodyLocals { get; set; }

        public bool HasBody { get; set; }

        public bool HasElse { get; set; }

        public ZText BodyLabel { get; set; }
        public ZText ElseLabel { get; set; }

        public List<string> ChildTypes { get; set; }

        public List<string> ParentTypes { get; set; }

        public bool Flow { get; set; }

        public bool Waits { get; set; }

        public bool NeedsEvent { get; set; }

        public string Guard { get; set; }

        public bool Advanced { get; set; }

        public string Keywords { get; set; }

        [JsonIgnore] public object Binding { get; set; }

        public ZParamDef FindParam(string name)
        {
            foreach (ZParamDef param in Params)
                if (ZNames.Same(param.Name, name))
                    return param;
            return null;
        }
    }

    public sealed class ZBodyLocalDef
    {
        public string Name { get; set; }

        public string NameFrom { get; set; }

        public string Type { get; set; }

        public string ElementOf { get; set; }
    }

    public sealed class ZEventDef
    {
        public string Id { get; set; }
        public string Category { get; set; }
        public ZText Title { get; set; }
        public ZText Help { get; set; }
        public ZText Sentence { get; set; }

        public List<ZParamDef> Params { get; set; } = new List<ZParamDef>();
        public List<ZValueDef> Values { get; set; } = new List<ZValueDef>();

        public bool Cancellable { get; set; }

        public string Owner { get; set; }

        public bool Frequent { get; set; }

        public bool Advanced { get; set; }
        public string Keywords { get; set; }

        [JsonIgnore] public object Binding { get; set; }

        public ZValueDef FindValue(string name)
        {
            foreach (ZValueDef value in Values)
                if (ZNames.Same(value.Name, name))
                    return value;
            return null;
        }

        public ZParamDef FindParam(string name)
        {
            foreach (ZParamDef param in Params)
                if (ZNames.Same(param.Name, name))
                    return param;
            return null;
        }
    }

    public sealed class ZFunctionDef
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public ZText Help { get; set; }
        public List<ZParamDef> Params { get; set; } = new List<ZParamDef>();

        public string Returns { get; set; }

        public bool Static { get; set; }

        public string Guard { get; set; }

        [JsonIgnore] public object Binding { get; set; }

        [JsonIgnore] private ZType _returns;

        [JsonIgnore] public ZType ReturnType => _returns ?? (_returns = ZType.Parse(Returns));

        public const string ReturnsSame = "same";
        public const string ReturnsElement = "element";

        public const string ReturnsLambda = "lambda";

        public const string ReturnsLambdaList = "list:lambda";

        public int MinArguments => Params.Count(x => !x.Optional && !x.Rest);

        public int MaxArguments => Params.Any(x => x.Rest) ? int.MaxValue : Params.Count;

        public bool Accepts(int count) => count >= MinArguments && count <= MaxArguments;

        public ZParamDef ParamAt(int index)
        {
            if (index < Params.Count)
                return Params[index];
            return Params.Count > 0 && Params[Params.Count - 1].Rest ? Params[Params.Count - 1] : null;
        }

        public string Signature()
        {
            return Name + "(" + string.Join(", ", Params.Select(x => x.Rest ? x.Name + "…" : x.Optional ? "[" + x.Name + "]" : x.Name)) + ")";
        }
    }

    public sealed class ZTypeDef
    {
        public string Name { get; set; }
        public string Base { get; set; }
        public ZText Help { get; set; }

        public bool Static { get; set; }

        public List<ZValueDef> Members { get; set; } = new List<ZValueDef>();

        public List<ZFunctionDef> Methods { get; set; } = new List<ZFunctionDef>();

        public List<ZFunctionDef> Calls { get; set; } = new List<ZFunctionDef>();

        public ZValueDef FindMember(string name)
        {
            foreach (ZValueDef member in Members)
                if (ZNames.Same(member.Name, name))
                    return member;
            return null;
        }
    }

    public sealed class ZEnumDef
    {
        public string Name { get; set; }
        public bool Flags { get; set; }
        public List<string> Values { get; set; } = new List<string>();

        public Dictionary<string, ZText> Labels { get; set; }

        [JsonIgnore] public object Binding { get; set; }

        public string FindValue(string name)
        {
            foreach (string value in Values)
                if (ZNames.Same(value, name))
                    return value;

            string folded = ZNames.Fold(name);
            foreach (string value in Values)
                if (ZNames.Fold(value) == folded)
                    return value;

            if (Labels != null)
                foreach (KeyValuePair<string, ZText> label in Labels)
                    if (label.Value != null && (ZNames.Fold(label.Value.Tr) == folded || ZNames.Fold(label.Value.En) == folded) && folded.Length > 0)
                        return label.Key;

            return null;
        }

        public string LabelOf(string value)
        {
            if (Labels != null && Labels.TryGetValue(value, out ZText label) && label != null && !label.IsEmpty)
                return label.ToString();
            return ZNames.Humanize(value);
        }
    }
}
