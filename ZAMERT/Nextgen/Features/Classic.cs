using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LabApi.Features.Wrappers;
using ProjectMER.Features.Objects;
using UnityEngine;
using ZAMERT;
using ZAMERT.Events.Arguments;

namespace ZamertNext
{
    internal static class ClassicEvents
    {
        public static ZParamDef WhoseParam() => new ZParamDef
        {
            Name = "Whose", Type = "text", Default = "own", Label = new ZText("About", "Hangisi"),
            Help = new ZText("'This object' only reacts to components on the object this script sits on (or below it, or the object above it). In a package it means every object of the schematic the script belongs to, or any object when there is none.",
                "'Bu obje' sadece bu scriptin durduğu objedeki (ya da altındaki, ya da üstündeki) bileşenlere tepki verir. Pakette scriptin ait olduğu schematic'teki ya da schematic yoksa her objeye tepki verir."),
            Choices = new List<ZChoice> { new ZChoice("own", "This object", "Bu obje"), new ZChoice("any", "Any object", "Herhangi bir obje") },
        };

        public static ZParamDef NameParam() => new ZParamDef
        {
            Name = "Name", Type = "text", Picker = "objectname", Optional = true, Label = new ZText("Object name", "Obje adı"),
            Help = new ZText("Only the object with this name. Empty means every object.", "Sadece bu adlı obje. Boş bırakırsan her obje."),
        };

        public static List<ZValueDef> Values(bool damage)
        {
            List<ZValueDef> values = new List<ZValueDef>
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who did it, empty when there was none.", "Yapan oyuncu, yoksa boş.") },
                new ZValueDef { Name = "name", Type = "text", Help = new ZText("Name of the object.", "Objenin adı.") },
                new ZValueDef { Name = "schematic", Type = "text", Help = new ZText("Name of the schematic the object belongs to.", "Objenin ait olduğu schematic'in adı.") },
            };

            if (damage)
            {
                values.Add(new ZValueDef { Name = "damage", Type = "number", Help = new ZText("How much damage it took.", "Aldığı hasar.") });
                values.Add(new ZValueDef { Name = "health", Type = "number", Help = new ZText("Health it has left, 0 when it broke.", "Kalan canı, kırıldıysa 0.") });
            }

            return values;
        }

        public static bool Suits(ZTriggerInstance trigger, Transform where, SchematicObject schematic, string name)
        {
            string wanted = trigger.ArgText("Name");
            if (!string.IsNullOrEmpty(wanted) && !ZNames.Same(wanted, name))
                return false;
            if (ZNames.Same(trigger.ArgText("Whose"), "any"))
                return true;

            if (trigger.Script.Def.Object != null)
            {
                ZObject own = trigger.Script.Object;
                return own != null && where != null && (where.IsChildOf(own.Transform) || own.Transform.IsChildOf(where));
            }

            if (trigger.Project.Schematic != null)
                return schematic != null && ReferenceEquals(schematic, trigger.Project.Schematic);
            return true;
        }
    }

    public sealed class ClassicUsedEvent : ZSimpleEvent
    {
        public static ClassicUsedEvent Instance { get; private set; }

        public ClassicUsedEvent() : base(new ZEventDef
        {
            Id = "Classic.Used", Category = ZCategories.Classic,
            Title = new ZText("When an Interactable Object is used", "Etkileşimli Obje kullanılınca"),
            Sentence = new ZText("When a player uses {Whose} {Name}", "Bir oyuncu {Whose} {Name} kullanınca"),
            Help = new ZText("Runs after the actions of the classic component were done. It does not run when the player was denied, for example for lacking the keycard.", "Klasik bileşenin eylemleri yapıldıktan sonra çalışır. Oyuncu reddedildiyse, örneğin kartı yoksa, çalışmaz."),
            Keywords = "interactable object used press interact classic etkileşim kullan klasik",
            Params = { ClassicEvents.WhoseParam(), ClassicEvents.NameParam() },
            Values = ClassicEvents.Values(false),
        })
        {
            Instance = this;
        }
    }

    public sealed class ClassicDamagedEvent : ZSimpleEvent
    {
        public static ClassicDamagedEvent Instance { get; private set; }

        public ClassicDamagedEvent() : base(new ZEventDef
        {
            Id = "Classic.Damaged", Category = ZCategories.Classic,
            Title = new ZText("When a Health Object is damaged", "Can Objesi hasar alınca"),
            Sentence = new ZText("When {Whose} {Name} takes damage", "{Whose} {Name} hasar alınca"),
            Help = new ZText("Also runs for the hit that breaks it. Hits that were stopped do not count.", "Onu kıran vuruş için de çalışır. Engellenen vuruşlar sayılmaz."),
            Keywords = "health object damaged hurt hit classic can obje hasar vuruş klasik",
            Params = { ClassicEvents.WhoseParam(), ClassicEvents.NameParam() },
            Values = ClassicEvents.Values(true),
        })
        {
            Instance = this;
        }
    }

    public sealed class ClassicBrokenEvent : ZSimpleEvent
    {
        public static ClassicBrokenEvent Instance { get; private set; }

        public ClassicBrokenEvent() : base(new ZEventDef
        {
            Id = "Classic.Broken", Category = ZCategories.Classic,
            Title = new ZText("When a Health Object breaks", "Can Objesi kırılınca"),
            Sentence = new ZText("When {Whose} {Name} breaks", "{Whose} {Name} kırılınca"),
            Help = new ZText("Runs right after the 'damaged' event of the same hit.", "Aynı vuruşun 'hasar aldı' olayından hemen sonra çalışır."),
            Keywords = "health object broken destroyed dead classic can obje kırıl ölü klasik",
            Params = { ClassicEvents.WhoseParam(), ClassicEvents.NameParam() },
            Values = ClassicEvents.Values(true),
        })
        {
            Instance = this;
        }
    }
}

namespace ZamertNext.Features
{
    public sealed class ClassicBridge : ZFeature
    {
        private const string PatchId = "ZAMERT.Nextgen.Classic";

        private sealed class Hit
        {
            public HealthObject Target;
            public float Before;
            public float? After;
            public bool Broke;
            public object[] Values;

            public List<ZTriggerInstance> Damaged;
            public List<ZTriggerInstance> Broken;
        }

        private static readonly List<Hit> Hits = new List<Hit>();

        private static readonly Stack<InteractableObject> Running = new Stack<InteractableObject>();

        private static bool _flushing;
        private static GameObject _usedObject;
        private static Player _usedBy;
        private static int _usedFrame;
        private Harmony _harmony;

        public override void Enable()
        {
            ZAMERTApi.InteractableObjectInteracted += OnUsed;
            ZAMERTApi.HealthObjectTakingDamage += OnTakingDamage;
            ZAMERTApi.HealthObjectDied += OnDied;

            _harmony = new Harmony(PatchId);
            foreach (Type type in new[] { typeof(InteractableObject), typeof(FInteractableObject) })
                _harmony.Patch(AccessTools.DeclaredMethod(type, nameof(InteractableObject.RunProcess)),
                    prefix: new HarmonyMethod(typeof(ClassicBridge), nameof(Enter)),
                    finalizer: new HarmonyMethod(typeof(ClassicBridge), nameof(Leave)));
            _harmony.Patch(AccessTools.DeclaredMethod(typeof(LuaScriptService), nameof(LuaScriptService.ExecuteEvent)),
                postfix: new HarmonyMethod(typeof(ClassicBridge), nameof(AfterLuaEvent)));
        }

        public override void Disable()
        {
            ZAMERTApi.InteractableObjectInteracted -= OnUsed;
            ZAMERTApi.HealthObjectTakingDamage -= OnTakingDamage;
            ZAMERTApi.HealthObjectDied -= OnDied;
            _harmony?.UnpatchAll(PatchId);
            _harmony = null;
            RoundOver();
        }

        public override void RoundOver()
        {
            Hits.Clear();
            Running.Clear();
            _flushing = false;
            _usedObject = null;
            _usedBy = null;
        }

        private static void Enter(InteractableObject __instance) => Running.Push(__instance);

        private static void Leave(InteractableObject __instance)
        {
            if (Running.Count > 0 && ReferenceEquals(Running.Peek(), __instance))
                Running.Pop();
        }

        private static void AfterLuaEvent(ZAMERTInteractable interactable, string eventName, LuaExecutionContext context)
        {
            if (interactable is FInteractableObject used && eventName == "interacted" && Running.Count > 0 && ReferenceEquals(Running.Peek(), used))
                Used(used, context?.Player);
        }

        private static void OnUsed(InteractableObjectInteractedEventArgs args)
        {
            if (args == null)
                return;

            if (Running.Count > 0 && Running.Peek() != null && Running.Peek().gameObject.name == args.ObjectName)
            {
                Used(Running.Peek(), args.Player);
                return;
            }

            foreach (InteractableObject source in ZAMERTApi.GetInteractableObjects().ToArray())
                if (source != null && source.gameObject.name == args.ObjectName
                    && string.Equals(((ZAMERTInteractable)source).Base?.ObjectId, args.IODTO?.ObjectId, StringComparison.Ordinal))
                    Used(source, args.Player);
        }

        private static void Used(InteractableObject source, Player player)
        {
            ClassicUsedEvent used = ClassicUsedEvent.Instance;
            if (used == null || !used.HasListeners)
                return;

            if (ReferenceEquals(source.gameObject, _usedObject) && player == _usedBy && Time.frameCount == _usedFrame)
                return;
            _usedObject = source.gameObject;
            _usedBy = player;
            _usedFrame = Time.frameCount;

            Transform where = source.transform;
            SchematicObject schematic = source.OSchematic;
            string name = source.gameObject.name;
            used.Fire(x => ClassicEvents.Suits(x, where, schematic, name),
                "player", player, "name", name, "schematic", schematic == null ? string.Empty : schematic.Name);
        }

        private static void OnTakingDamage(HealthObjectTakingDamageEventArgs args)
        {
            if (args == null || !Listening())
                return;

            string id = args.HealthObject?.ObjectId;
            foreach (HealthObject target in ZAMERTApi.GetHealthObjects())
            {
                if (target == null || !target.IsAlive || !string.Equals(((ZAMERTInteractable)target).Base?.ObjectId, id, StringComparison.Ordinal))
                    continue;

                foreach (Hit earlier in Hits)
                    if (earlier.After == null && ReferenceEquals(earlier.Target, target))
                        earlier.After = target.Health;

                Transform where = target.transform;
                SchematicObject schematic = target.OSchematic;
                string name = target.gameObject.name;
                Hit hit = new Hit
                {
                    Target = target,
                    Before = target.Health,
                    Damaged = Listeners(ClassicDamagedEvent.Instance, where, schematic, name),
                    Broken = Listeners(ClassicBrokenEvent.Instance, where, schematic, name),
                    Values = new object[] { "player", args.Player, "name", name, "schematic", schematic == null ? string.Empty : schematic.Name },
                };
                if (hit.Damaged.Count > 0 || hit.Broken.Count > 0)
                    Hits.Add(hit);
            }

            if (Hits.Count > 0 && !_flushing)
            {
                _flushing = true;
                ZNextgen.Later(0f, Flush);
            }
        }

        private static void OnDied(HealthObjectDiedEventArgs args)
        {
            foreach (Hit hit in Hits)
            {
                if (hit.After != null || hit.Target.IsAlive)
                    continue;

                hit.Broke = true;
                hit.After = hit.Target.Health;
            }
        }

        private static bool Listening()
        {
            return ClassicDamagedEvent.Instance != null && ClassicDamagedEvent.Instance.HasListeners
                || ClassicBrokenEvent.Instance != null && ClassicBrokenEvent.Instance.HasListeners;
        }

        private static List<ZTriggerInstance> Listeners(ZSimpleEvent source, Transform where, SchematicObject schematic, string name)
        {
            return source == null ? new List<ZTriggerInstance>() : source.Triggers.Where(x => ClassicEvents.Suits(x, where, schematic, name)).ToList();
        }

        private static void Flush()
        {
            _flushing = false;
            Hit[] hits = Hits.ToArray();
            Hits.Clear();
            foreach (Hit hit in hits)
            {
                float after = hit.After ?? hit.Target.Health;
                float damage = hit.Before - after;
                if (damage <= 0f)
                    continue;

                object[] values = hit.Values.Concat(new object[] { "damage", (double)damage, "health", (double)Mathf.Max(0f, after) }).ToArray();
                ClassicDamagedEvent.Instance?.Fire(hit.Damaged.Contains, values);
                if (hit.Broke)
                    ClassicBrokenEvent.Instance?.Fire(hit.Broken.Contains, values);
            }
        }
    }
}
