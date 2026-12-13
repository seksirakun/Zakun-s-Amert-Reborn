using System.Collections.Generic;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext
{
    public sealed class ZProjectStartedEvent : ZSimpleEvent
    {
        public static ZProjectStartedEvent Instance { get; private set; }

        public ZProjectStartedEvent() : base(new ZEventDef
        {
            Id = "Project.Started", Category = ZCategories.Map,
            Title = new ZText("When this starts", "Başlayınca"),
            Sentence = new ZText("When this schematic has spawned or a new round is ready", "Bu schematic doğunca ya da yeni raunt hazır olunca"),
            Help = new ZText("In a schematic: right after it spawned. In a package: at the start of every round.", "Schematic içinde: doğduktan hemen sonra. Pakette: her rauntun başında."),
            Keywords = "start spawn begin load başla yüklen",
        })
        {
            Instance = this;
        }
    }

    public sealed class ZTimerEvent : ZEventSource
    {
        private sealed class Clock
        {
            public float Interval;
            public float Next;
            public int Count;
        }

        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Timer.Every", Category = ZCategories.Flow,
            Title = new ZText("Every few seconds", "Her birkaç saniyede bir"),
            Sentence = new ZText("Every {Seconds} seconds", "Her {Seconds} saniyede bir"),
            Help = new ZText("Runs again and again for as long as the project is there.", "Proje durduğu sürece tekrar tekrar çalışır."),
            Keywords = "interval loop tick zamanlayıcı aralık",
            Params =
            {
                new ZParamDef { Name = "Seconds", Type = "number", Default = "1", Min = 0.1, Label = new ZText("Seconds", "Saniye") },
                new ZParamDef { Name = "OnlyInRound", Type = "bool", Default = "true", Label = new ZText("Only while a round is running", "Sadece raunt sürerken") },
            },
            Values = { new ZValueDef { Name = "tick", Type = "number", Help = new ZText("How many times it has run, starting at 1.", "Kaçıncı çalışması, 1'den başlar.") } },
        };

        protected override void Activate() => StaticUnityMethods.OnUpdate += Tick;

        protected override void Deactivate() => StaticUnityMethods.OnUpdate -= Tick;

        protected override void Added(ZTriggerInstance trigger)
        {
            float interval = Mathf.Max(0.1f, trigger.ArgNumber("Seconds"));
            trigger.State = new Clock { Interval = interval, Next = Time.time + interval };
        }

        private void Tick()
        {
            foreach (ZTriggerInstance trigger in new List<ZTriggerInstance>(Triggers))
            {
                Clock clock = (Clock)trigger.State;
                if (Time.time < clock.Next)
                    continue;

                clock.Next = Mathf.Max(clock.Next + clock.Interval, Time.time);
                if (trigger.ArgBool("OnlyInRound") && !Round.IsRoundInProgress)
                    continue;

                clock.Count++;
                Dispatch(new ZEventInstance(Definition, null, new Dictionary<string, object>(ZNames.Comparer) { ["tick"] = (double)clock.Count }), x => x == trigger);
            }
        }
    }

    public sealed class ZSignalEvent : ZSimpleEvent
    {
        public static ZSignalEvent Instance { get; private set; }

        public ZSignalEvent() : base(new ZEventDef
        {
            Id = "Signal.Received", Category = ZCategories.Flow,
            Title = new ZText("When a signal arrives", "Sinyal gelince"),
            Sentence = new ZText("When the signal {Name} arrives", "{Name} sinyali gelince"),
            Help = new ZText("Signals let scripts talk to each other, also between schematics and packages.", "Sinyaller scriptlerin birbiriyle konuşmasını sağlar; schematic'ler ve paketler arasında da çalışır."),
            Keywords = "message event broadcast mesaj haber",
            Params = { new ZParamDef { Name = "Name", Type = "text", Picker = "signal", Label = new ZText("Signal", "Sinyal") } },
            Values =
            {
                new ZValueDef { Name = "signal", Type = "text", Help = new ZText("Name of the signal.", "Sinyalin adı.") },
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player sent along, if any.", "Varsa birlikte gönderilen oyuncu.") },
                new ZValueDef { Name = "value", Type = "any", Help = new ZText("The value sent along, if any.", "Varsa birlikte gönderilen değer.") },
            },
        })
        {
            Instance = this;
        }
    }

    public sealed class ZVariableEvent : ZEventSource
    {
        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Variable.Changed", Category = ZCategories.Data,
            Title = new ZText("When a variable changes", "Değişken değişince"),
            Sentence = new ZText("When {Name} changes", "{Name} değişince"),
            Help = new ZText("Runs after the value became different. 'player' is set for variables that are separate for every player.", "Değer farklı olduktan sonra çalışır. Oyuncu başına değişkenlerde 'player' doludur."),
            Params = { new ZParamDef { Name = "Name", Type = "text", Picker = "variable", Label = new ZText("Variable", "Değişken") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player" },
                new ZValueDef { Name = "value", Type = "any", Help = new ZText("The new value.", "Yeni değer.") },
            },
        };

        protected override void Added(ZTriggerInstance trigger)
        {
            System.Action<ZVariableDef, ZScriptInstance, Player, object> handler = (variable, script, player, value) =>
            {
                if (!ZNames.Same(variable.Name, trigger.ArgText("Name")) || ZNames.Same(variable.Scope, ZScopes.Script) && script != trigger.Script)
                    return;
                Dispatch(new ZEventInstance(Definition, null, new Dictionary<string, object>(ZNames.Comparer) { ["player"] = player, ["value"] = value }), x => x == trigger);
            };
            trigger.State = handler;
            trigger.Project.Variables.Changed += handler;
        }

        protected override void Removed(ZTriggerInstance trigger)
        {
            trigger.Project.Variables.Changed -= (System.Action<ZVariableDef, ZScriptInstance, Player, object>)trigger.State;
        }
    }
}
