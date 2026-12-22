using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LabApi.Features.Wrappers;
using MER.Features.Objects;
using UnityEngine;

namespace ZamertNext.Features
{
    public abstract class TeleportEvent : ZSimpleEvent
    {
        protected TeleportEvent(string id, bool cancellable, ZText title, ZText help) : base(new ZEventDef
        {
            Id = id, Category = ZCategories.Map, Cancellable = cancellable, Title = title, Sentence = title, Help = help, Keywords = "teleport portal mer ışınla geçit",
            Params = { new ZParamDef { Name = "Teleport", Type = "text", Optional = true, Label = new ZText("Id of the teleport", "Işınlayıcının kimliği"), Help = new ZText("Empty means every teleport.", "Boşsa bütün ışınlayıcılar.") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who stepped in.", "İçine giren oyuncu.") },
                new ZValueDef { Name = "teleport", Type = "text", Help = new ZText("Id of the teleport.", "Işınlayıcının kimliği.") },
                new ZValueDef { Name = "target", Type = "text", Help = new ZText("Id of the teleport at the other end.", "Öteki uçtaki ışınlayıcının kimliği.") },
                new ZValueDef { Name = "position", Type = "vector", Help = new ZText("Where the player lands.", "Oyuncunun varacağı yer.") },
            },
        })
        {
        }

        internal static bool Fits(ZTriggerInstance trigger, string id)
        {
            string wanted = trigger.ArgText("Teleport");
            return string.IsNullOrWhiteSpace(wanted) || ZNames.Same(wanted.Trim(), id);
        }
    }

    public sealed class TeleportUsingEvent : TeleportEvent
    {
        public static TeleportUsingEvent Instance { get; private set; }

        public TeleportUsingEvent() : base("Teleport.Using", true,
            new ZText("When a map teleport is about to move a player", "Harita ışınlayıcısı bir oyuncuyu taşımak üzereyken"),
            new ZText("Runs when a player steps into a teleport of MapEditorReborn that is ready, before the player is moved. You can stop it.", "Oyuncu, hazır olan bir MapEditorReborn ışınlayıcısına girdiğinde, taşınmadan önce çalışır. Engelleyebilirsin."))
        {
            Instance = this;
        }
    }

    public sealed class TeleportUsedEvent : TeleportEvent
    {
        public static TeleportUsedEvent Instance { get; private set; }

        public TeleportUsedEvent() : base("Teleport.Used", false,
            new ZText("When a map teleport has moved a player", "Harita ışınlayıcısı bir oyuncuyu taşıyınca"),
            new ZText("Runs after a teleport of MapEditorReborn has moved a player.", "Bir MapEditorReborn ışınlayıcısı oyuncuyu taşıdıktan sonra çalışır."))
        {
            Instance = this;
        }
    }

    public sealed class Teleports : ZFeature
    {
        private static readonly Dictionary<TeleportObject, HashSet<ZProject>> Off = new Dictionary<TeleportObject, HashSet<ZProject>>();
        private static readonly Dictionary<TeleportObject, KeyValuePair<ZProject, List<string>>> Retargeted = new Dictionary<TeleportObject, KeyValuePair<ZProject, List<string>>>();
        private static Player _passenger;
        private static TeleportObject _landing;

        public override int Order => 63;

        public override void Enable()
        {
            ZGamePatches.Patch("Teleport.Used", () => AccessTools.Method(typeof(TeleportObject), nameof(TeleportObject.OnTriggerEnter)), typeof(Teleports), nameof(BeforeEnter), nameof(AfterEnter));
            ZGamePatches.Patch("Teleport.Using", () => AccessTools.Method(typeof(TeleportObject), nameof(TeleportObject.GetRandomTarget)), typeof(Teleports), null, nameof(AfterTarget));
        }

        public override void Disable()
        {
            foreach (TeleportObject teleport in Retargeted.Keys.ToList())
                Restore(teleport);
            Off.Clear();
            _passenger = null;
            _landing = null;
        }

        public override void Stop(ZProject project)
        {
            foreach (KeyValuePair<TeleportObject, HashSet<ZProject>> pair in Off.ToList())
            {
                pair.Value.Remove(project);
                if (pair.Key == null || pair.Value.Count == 0)
                    Off.Remove(pair.Key);
            }

            foreach (TeleportObject teleport in Retargeted.Where(x => x.Value.Key == project).Select(x => x.Key).ToList())
                Restore(teleport);
        }

        public static List<TeleportObject> Find(ZProject project, string id)
        {
            string wanted = (id ?? string.Empty).Trim();
            List<TeleportObject> all = TeleportObject.Instances.Where(x => x != null && ZNames.Same(IdOf(x), wanted)).ToList();
            List<TeleportObject> own = project?.Schematic == null ? new List<TeleportObject>() : all.Where(x => x.Schematic == project.Schematic).ToList();
            return own.Count > 0 ? own : all;
        }

        public static void Turn(ZProject project, TeleportObject teleport, bool on)
        {
            if (!Off.TryGetValue(teleport, out HashSet<ZProject> projects))
            {
                if (on)
                    return;
                Off[teleport] = projects = new HashSet<ZProject>();
            }

            if (on)
                Off.Remove(teleport);
            else
                projects.Add(project);
        }

        public static bool IsOn(TeleportObject teleport) => !Off.ContainsKey(teleport);

        public static void Aim(ZProject project, TeleportObject teleport, string target)
        {
            List<string> before = Retargeted.TryGetValue(teleport, out KeyValuePair<ZProject, List<string>> old) ? old.Value : teleport.Base.Targets.ToList();
            Retargeted[teleport] = new KeyValuePair<ZProject, List<string>>(project, before);
            TeleportObject known = Find(project, target).FirstOrDefault();
            teleport.Base.Targets.Clear();
            teleport.Base.Targets.Add(known != null ? IdOf(known) : target.Trim());
        }

        private static void Restore(TeleportObject teleport)
        {
            if (teleport != null)
            {
                teleport.Base.Targets.Clear();
                teleport.Base.Targets.AddRange(Retargeted[teleport].Value);
            }

            Retargeted.Remove(teleport);
        }

        public static string IdOf(TeleportObject teleport)
        {
            try
            {
                return teleport.Id ?? string.Empty;
            }
            catch (NullReferenceException)
            {
                return string.Empty;
            }
        }

        private static bool BeforeEnter(TeleportObject __instance, Collider other)
        {
            _landing = null;
            _passenger = null;
            if (Off.Count > 0 && Off.ContainsKey(__instance))
                return false;
            return ZGamePatches.Guarded("Teleport.Using", () =>
            {
                if (TeleportUsingEvent.Instance?.HasListeners == true || TeleportUsedEvent.Instance?.HasListeners == true)
                    _passenger = other == null ? null : Player.Get(other.gameObject);
                return true;
            });
        }

        private static void AfterTarget(TeleportObject __instance, ref TeleportObject __result)
        {
            Player player = _passenger;
            TeleportObject target = __result;
            if (player == null || target == null)
                return;

            _passenger = null;
            TeleportUsingEvent ev = TeleportUsingEvent.Instance;
            bool allowed = ev == null || !ev.HasListeners || ZGamePatches.Guarded("Teleport.Using", () =>
                ev.Fire(x => TeleportEvent.Fits(x, IdOf(__instance)), "player", player, "teleport", IdOf(__instance), "target", IdOf(target), "position", target.transform.position).IsAllowed);
            if (allowed)
                _landing = target;
            else
                __result = null;
            if (allowed)
                _passenger = player;
        }

        private static void AfterEnter(TeleportObject __instance)
        {
            Player player = _passenger;
            TeleportObject target = _landing;
            _passenger = null;
            _landing = null;
            TeleportUsedEvent ev = TeleportUsedEvent.Instance;
            if (player == null || target == null || ev == null || !ev.HasListeners)
                return;
            ZGamePatches.Guarded("Teleport.Used", () => { ev.Fire(x => TeleportEvent.Fits(x, IdOf(__instance)), "player", player, "teleport", IdOf(__instance), "target", IdOf(target), "position", target.transform.position); });
        }
    }
}
