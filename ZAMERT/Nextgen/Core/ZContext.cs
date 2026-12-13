using System;
using System.Collections.Generic;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext
{
    public sealed class ZContext
    {
        private Dictionary<string, object> _locals;

        public ZContext(ZProject project, ZScriptInstance script = null, ZEventInstance source = null)
        {
            Project = project;
            Script = script;
            Event = source;
            _locals = new Dictionary<string, object>(ZNames.Comparer);
        }

        public ZProject Project { get; }

        public ZScriptInstance Script { get; }

        public ZEventInstance Event { get; }

        public ZRun Run { get; internal set; }

        public object Result { get; set; }

        public ZPlace Place { get; set; }

        internal int Depth { get; private set; }

        public Player Player
        {
            get
            {
                if (_locals.TryGetValue(ZBinder.PlayerSymbol, out object local))
                    return ZValues.ToPlayer(local);
                return Depth == 0 && Event != null ? ZValues.ToPlayer(Event.Get(ZBinder.PlayerSymbol)) : null;
            }
        }

        public ZObject This => Script?.Object;

        public bool HasLocal(string name) => name != null && _locals.ContainsKey(name);

        public object ReadLocal(string name)
        {
            if (name == null)
                return null;
            if (_locals.TryGetValue(name, out object value))
                return ZValues.IsNothing(value) ? null : value;
            return ZNames.Same(name, ZCompiler.ThisSymbol) ? This : null;
        }

        public void WriteLocal(string name, object value)
        {
            if (name != null)
                _locals[name] = value;
        }

        public void RemoveLocal(string name)
        {
            if (name != null)
                _locals.Remove(name);
        }

        internal T WithLocal<T>(string name, object value, Func<T> body)
        {
            bool existed = _locals.TryGetValue(name, out object before);
            _locals[name] = value;
            try
            {
                return body();
            }
            finally
            {
                if (existed)
                    _locals[name] = before;
                else
                    _locals.Remove(name);
            }
        }

        internal ZContext Copy()
        {
            return new ZContext(Project, Script, Event) { _locals = new Dictionary<string, object>(_locals, ZNames.Comparer), Depth = Depth, Place = Place };
        }

        internal Dictionary<string, object> EnterRoutine(Dictionary<string, object> inputs)
        {
            Dictionary<string, object> outer = _locals;
            _locals = inputs;
            Depth++;
            return outer;
        }

        internal void LeaveRoutine(Dictionary<string, object> outer)
        {
            _locals = outer;
            Depth--;
        }

        public object ReadVariable(ZVariableDef variable, Player player) => Project.Variables.Read(variable, Script, player);

        public bool WriteVariable(ZVariableDef variable, Player player, object value, out ZText problem)
            => Project.Variables.Write(variable, Script, player, value, out problem);

        public object ReadEvent(string name) => Event?.Get(name);

        public bool WriteEvent(string name, object value, out ZText problem)
        {
            if (Event != null)
                return Event.Set(this, name, value, out problem);
            problem = new ZText("There is no event here.", "Burada bir olay yok.");
            return false;
        }

        public void SetAllowed(bool allowed)
        {
            if (Event == null)
                return;
            if (Event.Over)
                Report(ZText.Pick("The event is already over, it cannot be cancelled any more.", "Olay çoktan bitti, artık iptal edilemez."));
            else
                Event.IsAllowed = allowed;
        }

        public ZObject FindObject(ZObjectRef reference) => Project.FindObject(reference);

        public void Report(string message) => ZLog.Problem(Project, Place, message);

        public void Report(Exception error) => ZLog.Problem(Project, Place, error);
    }

    public sealed class ZEventInstance
    {
        private readonly object _arguments;
        private readonly Dictionary<string, object> _values;

        public ZEventInstance(ZEventDef definition, object arguments = null, Dictionary<string, object> values = null)
        {
            Definition = definition;
            _arguments = arguments;
            _values = values ?? new Dictionary<string, object>(ZNames.Comparer);
            _allowed = true;
        }

        public ZEventDef Definition { get; }

        public object Arguments => _arguments;

        public bool Over { get; internal set; }

        private bool _allowed;

        public bool IsAllowed
        {
            get => _arguments is LabApi.Events.Arguments.Interfaces.ICancellableEvent cancellable ? cancellable.IsAllowed : _allowed;
            set
            {
                if (_arguments is LabApi.Events.Arguments.Interfaces.ICancellableEvent cancellable)
                    cancellable.IsAllowed = value;
                else
                    _allowed = value;
            }
        }

        public object Get(string name)
        {
            if (_values.TryGetValue(name, out object value))
                return ZValues.IsNothing(value) ? null : value;
            return Definition.FindValue(name)?.Binding is ZAccessor accessor ? accessor.Get(null, _arguments) : null;
        }

        public bool Set(ZContext context, string name, object value, out ZText problem)
        {
            problem = null;
            if (Over)
            {
                problem = new ZText(ZText.F("The event is already over, changing '{0}' has no effect.", name),
                    ZText.FTr("Olay çoktan bitti, '{0}' değişikliğinin etkisi yok.", name));
                return false;
            }

            if (Definition.FindValue(name)?.Binding is ZAccessor accessor)
                return accessor.Set(context, _arguments, value, out problem);
            _values[name] = value;
            return true;
        }
    }

    public sealed class ZVariables
    {
        private readonly ZProject _project;
        private readonly Dictionary<string, object> _values = new Dictionary<string, object>(ZNames.Comparer);
        private static readonly Dictionary<string, object> ServerValues = new Dictionary<string, object>(ZNames.Comparer);

        internal ZVariables(ZProject project)
        {
            _project = project;
        }

        internal event Action<ZVariableDef, ZScriptInstance, Player, object> Changed;

        private static string PlayerKey(Player player)
        {
            return player.IsDummy || string.IsNullOrEmpty(player.UserId) ? "#" + player.NetworkId : player.UserId;
        }

        private static string Key(ZVariableDef variable, ZScriptInstance script, Player player)
        {
            string key = ZNames.Same(variable.Scope, ZScopes.Script) && script != null ? script.Def.Id + "/" + variable.Name : variable.Name;
            return variable.PerPlayer ? key + "@" + PlayerKey(player) : key;
        }

        private Dictionary<string, object> StoreOf(ZVariableDef variable) => ZNames.Same(variable.Scope, ZScopes.Server) ? ServerValues : _values;

        private string FileOf(ZVariableDef variable) => ZNames.Same(variable.Scope, ZScopes.Server) ? ZStorage.ServerFile : _project.Name;

        public object Read(ZVariableDef variable, ZScriptInstance script, Player player)
        {
            if (variable.PerPlayer && (player == null || player.IsDestroyed))
                return Initial(variable);

            string key = Key(variable, script, player);
            if (StoreOf(variable).TryGetValue(key, out object value))
                return value is List<object> || !ZValues.IsNothing(value) ? value : null;

            if (variable.Saved && ZStorage.TryRead(FileOf(variable), key, variable.ValueType, out value))
            {
                StoreOf(variable)[key] = value;
                return value;
            }

            object initial = Initial(variable);
            if (initial is List<object>)
                StoreOf(variable)[key] = initial;
            return initial;
        }

        public bool Write(ZVariableDef variable, ZScriptInstance script, Player player, object value, out ZText problem)
        {
            problem = null;
            if (variable.PerPlayer && (player == null || player.IsDestroyed))
                return true;

            if (!TryFit(variable.ValueType, value, out object fitted))
            {
                problem = new ZText(ZText.F("'{0}' holds a {1}, not a {2}.", variable.Name, variable.ValueType.Label(), ZValues.FriendlyName(value)),
                    ZText.FTr("'{0}' {1} tutar, {2} değil.", variable.Name, variable.ValueType.Label(), ZValues.FriendlyName(value)));
                return false;
            }

            string key = Key(variable, script, player);
            Dictionary<string, object> store = StoreOf(variable);
            bool same = store.TryGetValue(key, out object before) && ZValues.Same(before, fitted);
            store[key] = fitted;

            if (variable.Saved && (!variable.PerPlayer || !player.DoNotTrack && !player.IsDummy))
                ZStorage.Write(FileOf(variable), key, fitted);

            if (!same)
                Changed?.Invoke(variable, script, variable.PerPlayer ? player : null, fitted);
            return true;
        }

        internal static bool TryFit(ZType type, object value, out object fitted)
        {
            fitted = value;
            switch (type.Kind)
            {
                case ZKind.Number:
                    if (value is string text && !ZNames.TryNumber(text, out _) || value is List<object> || value is Player || value is ZObject)
                        return false;
                    fitted = ZValues.ToNumber(value);
                    return true;
                case ZKind.Bool:
                    fitted = ZValues.ToBool(value);
                    return true;
                case ZKind.Text:
                    fitted = ZValues.ToText(value);
                    return true;
                case ZKind.Vector:
                    fitted = value == null ? (object)null : ZValues.ToVector(value);
                    return true;
                case ZKind.Color:
                    fitted = value == null ? (object)null : ZValues.ToColor(value);
                    return true;
                case ZKind.List:
                    fitted = new List<object>(ZValues.ToList(value));
                    return true;
                case ZKind.Enum:
                    if (value == null)
                        return true;
                    return ZRegistry.Catalog.FindEnum(type.Name)?.Binding is Type enumeration && ZValues.TryEnum(value, enumeration, out fitted);
                case ZKind.Object:
                    if (value == null)
                        return true;
                    if (type == ZType.Player)
                        fitted = ZValues.ToPlayer(value);
                    else if (type == ZType.SceneObject)
                        fitted = ZValues.ToSceneObject(value);
                    else if (value is List<object> list)
                        fitted = list.Count > 0 ? list[0] : null;
                    return fitted != null || ZValues.IsNothing(value);
                default:
                    return true;
            }
        }

        private object Initial(ZVariableDef variable)
        {
            ZNode node = null;
            _project.Program.Defaults.TryGetValue(variable, out node);
            if (node != null)
            {
                object value = ZEvaluator.Evaluate(node, new ZContext(_project));
                return TryFit(variable.ValueType, value, out object fitted) ? fitted : value;
            }

            switch (variable.ValueType.Kind)
            {
                case ZKind.Number: return 0d;
                case ZKind.Bool: return false;
                case ZKind.Text: return string.Empty;
                case ZKind.Vector: return Vector3.zero;
                case ZKind.Color: return Color.white;
                case ZKind.List: return new List<object>();
                default: return null;
            }
        }

        internal void Reset() => _values.Clear();

        internal static void ResetServer() => ServerValues.Clear();

        internal IEnumerable<KeyValuePair<string, object>> Dump() => _values;

        internal static IEnumerable<KeyValuePair<string, object>> DumpServer() => ServerValues;

        internal Dictionary<string, object> AllPlayers(ZVariableDef variable, ZScriptInstance script)
        {
            string prefix = (ZNames.Same(variable.Scope, ZScopes.Script) && script != null ? script.Def.Id + "/" + variable.Name : variable.Name) + "@";
            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal);
            if (variable.Saved)
                foreach (KeyValuePair<string, object> pair in ZStorage.ReadAll(FileOf(variable), prefix, variable.ValueType))
                    result[pair.Key.Substring(prefix.Length)] = pair.Value;
            foreach (KeyValuePair<string, object> pair in StoreOf(variable))
                if (pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    result[pair.Key.Substring(prefix.Length)] = pair.Value;
            return result;
        }
    }
}
