using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MER.Features.Objects;
using UnityEngine;

namespace ZamertNext
{
    public abstract class ZFeature
    {
        public virtual int Order => 100;

        public virtual void Enable()
        {
        }

        public virtual void Disable()
        {
        }

        public virtual void Start(ZProject project)
        {
        }

        public virtual void Stop(ZProject project)
        {
        }

        public virtual void Tick()
        {
        }

        public virtual void RoundReady()
        {
        }

        public virtual void RoundOver()
        {
        }
    }

    public sealed class ZProject
    {
        private readonly Dictionary<string, float> _cooldowns = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly HashSet<string> _once = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<object, int> _keys = new Dictionary<object, int>();
        private readonly Dictionary<string, object> _settings = new Dictionary<string, object>(ZNames.Comparer);
        private readonly List<Action> _cleanup = new List<Action>();

        internal ZProject(ZProgram program, SchematicObject schematic)
        {
            Program = program;
            Schematic = schematic;
            Variables = new ZVariables(this);
            Scripts = program.Scripts.Where(x => !x.Def.Disabled).Select(x => new ZScriptInstance(this, x)).ToList();
        }

        public ZProgram Program { get; }
        public ZBundle Bundle => Program.Bundle;
        public string Name => Bundle.Name ?? "?";

        public SchematicObject Schematic { get; }

        public bool IsPackage => Schematic is null;
        public ZVariables Variables { get; }
        public IReadOnlyList<ZScriptInstance> Scripts { get; }
        public bool Running { get; private set; }

        internal string SourceFile { get; set; }

        public string Mod { get; internal set; }

        internal void Start()
        {
            if (Running)
                return;

            Running = true;
            LoadSettings();
            foreach (ZFeature feature in ZNextgen.Features)
                Guard(() => feature.Start(this), feature.GetType().Name);
            foreach (ZScriptInstance script in Scripts)
                script.Attach();
        }

        internal void Stop()
        {
            if (!Running)
                return;

            foreach (ZScriptInstance script in Scripts)
                script.Detach();
            ZScheduler.KillWhere(x => x.Context.Project == this);
            foreach (ZFeature feature in ZNextgen.Features.Reverse())
                Guard(() => feature.Stop(this), feature.GetType().Name);
            for (int i = _cleanup.Count - 1; i >= 0; i--)
                Guard(_cleanup[i], "cleanup");

            _cleanup.Clear();
            _cooldowns.Clear();
            _once.Clear();
            Variables.Reset();
            Running = false;
        }

        private void Guard(Action action, string what)
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                ZLog.Problem(this, new ZPlace { Label = what }, error);
            }
        }

        public void OnStop(Action action)
        {
            if (action != null)
                _cleanup.Add(action);
        }

        public void Own(GameObject gameObject)
        {
            OnStop(() =>
            {
                if (gameObject != null)
                    Mirror.NetworkServer.Destroy(gameObject);
            });
        }

        private void LoadSettings()
        {
            _settings.Clear();
            Dictionary<string, object> chosen = ZStorage.ReadSettings(this);
            foreach (ZSettingDef setting in Bundle.Settings)
            {
                ZType type = ZType.Parse(setting.Type);
                if (chosen.TryGetValue(setting.Name ?? string.Empty, out object value) && ZVariables.TryFit(type, value, out object fitted))
                    _settings[setting.Name] = fitted;
                else if (setting.Name != null)
                    _settings[setting.Name] = DefaultSetting(setting, type);
            }
        }

        internal object DefaultSetting(ZSettingDef setting, ZType type)
        {
            object value = Program.Defaults.TryGetValue(setting, out ZNode node) && node != null ? ZEvaluator.Evaluate(node, new ZContext(this)) : null;
            return ZVariables.TryFit(type, value, out object fitted) ? fitted : value;
        }

        public object Setting(string name) => _settings.TryGetValue(name, out object value) ? value : null;

        private string KeyOf(object owner, Player player)
        {
            if (!_keys.TryGetValue(owner, out int number))
                _keys[owner] = number = _keys.Count + 1;
            return player == null ? number.ToString(System.Globalization.CultureInfo.InvariantCulture) : number + "@" + player.NetworkId;
        }

        public float Cooldown(object owner, Player player, float seconds)
        {
            string key = KeyOf(owner, player);
            if (_cooldowns.TryGetValue(key, out float until) && until > Time.time)
                return until - Time.time;
            _cooldowns[key] = Time.time + Mathf.Max(0f, seconds);
            return 0f;
        }

        public float CooldownLeft(object owner, Player player)
        {
            return _cooldowns.TryGetValue(KeyOf(owner, player), out float until) ? Mathf.Max(0f, until - Time.time) : 0f;
        }

        public bool FirstTime(object owner, Player player) => _once.Add(KeyOf(owner, player));

        public ZObject FindObject(ZObjectRef reference)
        {
            if (reference == null)
                return null;

            SchematicObject schematic = Schematic;
            if (!string.IsNullOrEmpty(reference.Schematic) && (schematic == null || !ZNames.Same(schematic.Name, reference.Schematic)))
                schematic = ZNextgen.FindSchematic(reference.Schematic);
            return ZObject.Of(ZObjectFinder.Find(schematic, reference));
        }

        public string Text(object definition, string field, Player player)
        {
            if (!(Program.Field(definition, field) is ZTemplate template))
                return string.Empty;
            ZContext context = new ZContext(this) { Place = new ZPlace { Label = field } };
            context.WriteLocal(ZBinder.PlayerSymbol, player);
            return ZEvaluator.Text(template, context);
        }

        public object Value(object definition, string field, Player player)
        {
            ZNode node = Program.Field(definition, field);
            if (node == null)
                return null;
            ZContext context = new ZContext(this) { Place = new ZPlace { Label = field } };
            context.WriteLocal(ZBinder.PlayerSymbol, player);
            return ZEvaluator.Evaluate(node, context);
        }

        public bool Test(object definition, string field, Player player)
        {
            ZNode node = Program.Field(definition, field);
            if (node == null)
                return true;
            ZContext context = new ZContext(this) { Place = new ZPlace { Label = field } };
            context.WriteLocal(ZBinder.PlayerSymbol, player);
            return ZEvaluator.Test(node, context);
        }
    }

    public sealed class ZScriptInstance
    {
        internal ZScriptInstance(ZProject project, ZScriptCode code)
        {
            Project = project;
            Code = code;
            Triggers = code.Triggers.Where(x => !x.Def.Disabled && !x.Broken && x.Event?.Binding is ZEventSource).Select(x => new ZTriggerInstance(this, x)).ToList();
        }

        public ZProject Project { get; }
        public ZScriptCode Code { get; }
        public ZScriptDef Def => Code.Def;
        public string Name => string.IsNullOrEmpty(Def.Name) ? Def.Id : Def.Name;
        public IReadOnlyList<ZTriggerInstance> Triggers { get; }

        public ZObject Object
        {
            get
            {
                if (_object == null && !_searched)
                {
                    _searched = true;
                    _object = Def.Object == null ? null : Project.FindObject(Def.Object);
                    if (_object == null && Def.Object != null)
                        ZLog.Problem(Project, new ZPlace { Script = Def.Id, Label = Name }, ZText.Pick(ZText.F("The object '{0}' is not in the schematic. Export the schematic and the logic together.", Def.Object),
                            ZText.FTr("'{0}' objesi schematic'te yok. Schematic ile mantığı birlikte dışa aktar.", Def.Object)));
                }

                return _object != null && _object.Exists ? _object : null;
            }
        }

        private ZObject _object;
        private bool _searched;

        public string OwnerId(string kind)
        {
            foreach (string owner in Def.Owners)
                if (owner != null && owner.Length > kind.Length + 1 && owner[kind.Length] == ':' && owner.StartsWith(kind, StringComparison.OrdinalIgnoreCase))
                    return owner.Substring(kind.Length + 1);
            return null;
        }

        internal void Attach()
        {
            foreach (ZTriggerInstance trigger in Triggers)
                trigger.Attach();
        }

        internal void Detach()
        {
            foreach (ZTriggerInstance trigger in Triggers)
                trigger.Detach();
        }
    }

    public sealed class ZTriggerInstance
    {
        private readonly List<ZRun> _active = new List<ZRun>();
        private object[] _arguments = new object[0];
        private bool _attached;
        private int _runs;

        internal ZTriggerInstance(ZScriptInstance script, ZTriggerCode code)
        {
            Script = script;
            Code = code;
        }

        public ZScriptInstance Script { get; }
        public ZProject Project => Script.Project;
        public ZTriggerCode Code { get; }
        public ZTriggerDef Def => Code.Def;

        public object State { get; set; }

        internal void Attach()
        {
            if (_attached)
                return;

            _runs = 0;
            ZContext context = new ZContext(Project, Script) { Place = Code.Place };
            _arguments = new object[Code.Args.Length];
            for (int i = 0; i < _arguments.Length; i++)
                _arguments[i] = ZEvaluator.Evaluate(Code.Args[i], context);

            _attached = true;
            try
            {
                ((ZEventSource)Code.Event.Binding).Attach(this);
            }
            catch (Exception error)
            {
                ZLog.Problem(Project, Code.Place, error);
            }
        }

        internal void Detach()
        {
            if (!_attached)
                return;

            _attached = false;
            _active.Clear();
            try
            {
                ((ZEventSource)Code.Event.Binding).Detach(this);
            }
            catch (Exception error)
            {
                ZLog.Problem(Project, Code.Place, error);
            }
        }

        public object Arg(string name)
        {
            for (int i = 0; i < _arguments.Length; i++)
                if (ZNames.Same(Code.Event.Params[i].Name, name))
                    return _arguments[i];
            return null;
        }

        public string ArgText(string name) => ZValues.ToText(Arg(name));

        public float ArgNumber(string name) => ZValues.ToSingle(Arg(name));

        public bool ArgBool(string name) => ZValues.ToBool(Arg(name));

        public string Subject(string kind, string param)
        {
            string named = ArgText(param);
            return string.IsNullOrEmpty(named) ? Script.OwnerId(kind) : named;
        }

        public void Fire(ZEventInstance source)
        {
            if (!_attached || !Project.Running)
                return;

            ZContext context = new ZContext(Project, Script, source) { Place = Code.Place };
            try
            {
                foreach (ZNode condition in Code.Conditions)
                    if (!ZEvaluator.Test(condition, context))
                        return;
            }
            catch (Exception error)
            {
                context.Report(error);
                return;
            }

            if (Def.MaxRuns > 0 && _runs >= Def.MaxRuns)
                return;

            _active.RemoveAll(x => !x.Alive);
            if (_active.Count > 0 && ZNames.Same(Def.Overlap, ZOverlap.Ignore))
                return;

            if (Def.Cooldown > 0f && Project.Cooldown(this, Def.CooldownPerPlayer ? context.Player : null, Def.Cooldown) > 0f)
                return;

            if (_active.Count > 0 && ZNames.Same(Def.Overlap, ZOverlap.Restart))
            {
                foreach (ZRun old in _active)
                    ZScheduler.KillWhere(x => x.IsDescendantOf(old));
                _active.Clear();
            }

            _runs++;
            ZRun run = new ZRun(context, this);
            run.Stack.Push(ZInterpreter.Blocks(Code.Blocks, context));
            ZScheduler.Start(run);
            if (run.Alive)
                _active.Add(run);
        }
    }
}
