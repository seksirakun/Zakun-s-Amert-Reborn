using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration;
using UnityEngine;

namespace ZamertNext.Features
{
    internal struct ZoneVolume
    {
        public string Shape;
        public Vector3 Center;
        public Quaternion Rotation;
        public Vector3 Size;

        public bool Contains(Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(Rotation) * (point - Center);
            switch (Shape)
            {
                case "sphere":
                    return local.sqrMagnitude <= Mathf.Pow(Mathf.Max(Size.x, Size.y, Size.z) / 2f, 2f);
                case "cylinder":
                    float radius = Mathf.Max(Size.x, Size.z) / 2f;
                    return local.x * local.x + local.z * local.z <= radius * radius && Mathf.Abs(local.y) <= Size.y / 2f;
                default:
                    return Mathf.Abs(local.x) <= Size.x / 2f && Mathf.Abs(local.y) <= Size.y / 2f && Mathf.Abs(local.z) <= Size.z / 2f;
            }
        }
    }

    public sealed class ZoneRuntime
    {
        private ZObject _object;

        internal ZoneRuntime(ZProject project, ZZoneDef definition)
        {
            Project = project;
            Definition = definition;
            Enabled = !definition.Disabled;
        }

        public ZProject Project { get; }
        public ZZoneDef Definition { get; }
        public string Id => Definition.Id;
        public bool Enabled { get; internal set; }

        internal HashSet<Player> Inside { get; } = new HashSet<Player>();
        internal Dictionary<ZTriggerInstance, Dictionary<Player, float>> Timers { get; } = new Dictionary<ZTriggerInstance, Dictionary<Player, float>>();

        internal List<ZoneVolume> Volumes()
        {
            List<ZoneVolume> volumes = new List<ZoneVolume>();
            string shape = (Definition.Shape ?? "box").ToLowerInvariant();
            Vector3 center = ZPlaces.ToVector(Definition.Center);
            Vector3 size = ZPlaces.ToVector(Definition.Size);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            Quaternion turn = Quaternion.Euler(ZPlaces.ToVector(Definition.Rotation));

            if (Definition.Object != null)
            {
                if (_object == null || !_object.Exists)
                    _object = Project.FindObject(Definition.Object);
                if (_object == null)
                    return volumes;

                Transform transform = _object.Transform;
                Vector3 world = new Vector3(
                    transform.TransformVector(turn * Vector3.right * size.x).magnitude,
                    transform.TransformVector(turn * Vector3.up * size.y).magnitude,
                    transform.TransformVector(turn * Vector3.forward * size.z).magnitude);
                volumes.Add(new ZoneVolume { Shape = shape, Center = transform.TransformPoint(center), Rotation = transform.rotation * turn, Size = world });
            }
            else if (!string.IsNullOrEmpty(Definition.Room))
            {
                if (!ZValues.TryEnum(Definition.Room, typeof(RoomName), out object name))
                    return volumes;
                foreach (Room room in Room.List.ToArray())
                    if (room != null && !room.IsDestroyed && room.Name == (RoomName)name)
                        volumes.Add(new ZoneVolume { Shape = shape, Center = room.Transform.TransformPoint(center), Rotation = room.Rotation * turn, Size = size });
            }
            else
            {
                volumes.Add(new ZoneVolume { Shape = shape, Center = center, Rotation = turn, Size = size });
            }

            return volumes;
        }

        public bool Contains(Vector3 point) => Enabled && Volumes().Any(x => x.Contains(point));

        internal List<Player> Players(List<ZoneVolume> volumes = null)
        {
            List<Player> inside = new List<Player>();
            if (!Enabled)
                return inside;

            volumes = volumes ?? Volumes();
            if (volumes.Count == 0)
                return inside;

            foreach (Player player in ZWatch.Players())
                if (volumes.Any(x => x.Contains(player.Position)))
                    inside.Add(player);
            return inside;
        }
    }

    public sealed class ZoneEnteredEvent : ZSimpleEvent
    {
        public static ZoneEnteredEvent Instance { get; private set; }

        public ZoneEnteredEvent() : base(new ZEventDef
        {
            Id = "Zone.Entered", Category = ZCategories.Zone, Owner = "zone", Frequent = true,
            Title = new ZText("When a player enters a zone", "Oyuncu bölgeye girince"),
            Sentence = new ZText("When a player enters the zone {Zone}", "Bir oyuncu {Zone} bölgesine girince"),
            Help = new ZText("Zones are drawn in Unity. Leave the zone empty to listen to every zone of this project, or put the script next to a zone. A player who is inside when the project starts counts as entering. It runs again when the player comes back to life inside the zone.",
                "Bölgeler Unity'de çizilir. Bu projenin bütün bölgelerini dinlemek için bölgeyi boş bırak, ya da scripti bir bölgenin yanına koy. Proje başlarken içeride olan oyuncu girmiş sayılır. Oyuncu bölgenin içinde yeniden dirilirse tekrar çalışır."),
            Keywords = "area region enter inside trigger alan bölge gir",
            Params = { ZoneEvents.ZoneParam() },
            Values = ZoneEvents.Values(),
        })
        {
            Instance = this;
        }
    }

    public sealed class ZoneLeftEvent : ZSimpleEvent
    {
        public static ZoneLeftEvent Instance { get; private set; }

        public ZoneLeftEvent() : base(new ZEventDef
        {
            Id = "Zone.Left", Category = ZCategories.Zone, Owner = "zone", Frequent = true,
            Title = new ZText("When a player leaves a zone", "Oyuncu bölgeden çıkınca"),
            Sentence = new ZText("When a player leaves the zone {Zone}", "Bir oyuncu {Zone} bölgesinden çıkınca"),
            Help = new ZText("Runs when a living player walks out of the zone, dies inside it, or when the zone is switched off while the player is inside. It does not run when a player disconnects or when the project ends, because nobody can answer then. It never runs twice for one visit.",
                "Yaşayan bir oyuncu bölgeden çıkınca, bölgenin içinde ölünce ya da oyuncu içindeyken bölge kapatılınca çalışır. Oyuncu oyundan çıkınca ya da proje bitince çalışmaz, çünkü o zaman kimse karşılık veremez. Bir ziyaret için asla iki kez çalışmaz."),
            Keywords = "area region leave exit alan bölge çık",
            Params = { ZoneEvents.ZoneParam() },
            Values = ZoneEvents.Values(),
        })
        {
            Instance = this;
        }
    }

    public sealed class ZoneInsideEvent : ZSimpleEvent
    {
        public static ZoneInsideEvent Instance { get; private set; }

        public ZoneInsideEvent() : base(new ZEventDef
        {
            Id = "Zone.Inside", Category = ZCategories.Zone, Owner = "zone", Frequent = true,
            Title = new ZText("While a player is inside a zone", "Oyuncu bölgenin içindeyken"),
            Sentence = new ZText("Every {Seconds} seconds for each player inside the zone {Zone}", "{Zone} bölgesinin içindeki her oyuncu için {Seconds} saniyede bir"),
            Help = new ZText("Runs for each player separately, the first time {Seconds} seconds after the player came in. Good for damage, healing or a counter.",
                "Her oyuncu için ayrı çalışır; ilki oyuncu girdikten {Seconds} saniye sonra. Hasar, iyileştirme ya da sayaç için uygun."),
            Keywords = "area region loop repeat damage heal alan bölge tekrar hasar",
            Params = { ZoneEvents.ZoneParam(), new ZParamDef { Name = "Seconds", Type = "number", Default = "1", Min = 0.1, Label = new ZText("Seconds", "Saniye") } },
            Values = ZoneEvents.Values(),
        })
        {
            Instance = this;
        }
    }

    internal static class ZoneEvents
    {
        public static ZParamDef ZoneParam()
        {
            return new ZParamDef
            {
                Name = "Zone", Type = "text", Picker = "zone", Optional = true, Label = new ZText("Zone", "Bölge"),
                Help = new ZText("Empty: every zone of this project, or the zone this script sits next to.", "Boşsa: bu projenin bütün bölgeleri ya da scriptin yanında durduğu bölge."),
            };
        }

        public static List<ZValueDef> Values()
        {
            return new List<ZValueDef>
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player.", "Oyuncu.") },
                new ZValueDef { Name = "zone", Type = "text", Help = new ZText("The id of the zone.", "Bölgenin kimliği.") },
            };
        }

        public static bool About(ZTriggerInstance trigger, ZoneRuntime zone)
        {
            if (trigger.Project != zone.Project)
                return false;
            string wanted = trigger.Subject("zone", "Zone");
            return string.IsNullOrEmpty(wanted) || ZNames.Same(wanted, zone.Id);
        }

        public static void Raise(ZSimpleEvent source, ZoneRuntime zone, Player player)
        {
            source.Fire(x => About(x, zone), "player", player, "zone", zone.Id);
        }
    }

    public sealed class ZoneFeature : ZFeature
    {
        private static readonly Dictionary<ZProject, List<ZoneRuntime>> Zones = new Dictionary<ZProject, List<ZoneRuntime>>();
        private float _next;

        public override void Start(ZProject project)
        {
            List<ZoneRuntime> list = new List<ZoneRuntime>();
            foreach (ZZoneDef definition in project.Bundle.Zones)
                if (!string.IsNullOrEmpty(definition.Id) && !list.Any(x => ZNames.Same(x.Id, definition.Id)))
                    list.Add(new ZoneRuntime(project, definition));
            if (list.Count > 0)
                Zones[project] = list;
        }

        public override void Stop(ZProject project) => Zones.Remove(project);

        public override void RoundOver() => Zones.Clear();

        public static ZoneRuntime Find(ZProject project, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (project != null && Zones.TryGetValue(project, out List<ZoneRuntime> own) && own.FirstOrDefault(x => ZNames.Same(x.Id, id)) is ZoneRuntime found)
                return found;
            return Zones.Values.SelectMany(x => x).FirstOrDefault(x => ZNames.Same(x.Id, id));
        }

        public override void Tick()
        {
            if (Zones.Count == 0 || Time.time < _next)
                return;

            _next = Time.time + 0.1f;
            foreach (ZoneRuntime zone in Zones.Values.SelectMany(x => x).ToArray())
            {
                try
                {
                    Sweep(zone);
                }
                catch (Exception error)
                {
                    ZLog.Problem(zone.Project, new ZPlace { Label = zone.Id }, error);
                }
            }
        }

        private static void Sweep(ZoneRuntime zone)
        {
            bool listened = ZoneEnteredEvent.Instance.Triggers.Any(x => x.Project == zone.Project)
                || ZoneLeftEvent.Instance.Triggers.Any(x => x.Project == zone.Project)
                || ZoneInsideEvent.Instance.Triggers.Any(x => x.Project == zone.Project);
            if (!listened)
            {
                zone.Inside.Clear();
                zone.Timers.Clear();
                return;
            }

            List<ZoneVolume> volumes = zone.Volumes();
            if (zone.Enabled && volumes.Count == 0)
            {
                zone.Inside.Clear();
                zone.Timers.Clear();
                return;
            }

            HashSet<Player> now = new HashSet<Player>(zone.Players(volumes));

            foreach (Player player in zone.Inside.ToArray())
            {
                if (now.Contains(player))
                    continue;
                zone.Inside.Remove(player);
                foreach (Dictionary<Player, float> timers in zone.Timers.Values)
                    timers.Remove(player);
                if (!ZWatch.Gone(player))
                    ZoneEvents.Raise(ZoneLeftEvent.Instance, zone, player);
            }

            foreach (Player player in now)
                if (zone.Inside.Add(player))
                    ZoneEvents.Raise(ZoneEnteredEvent.Instance, zone, player);

            foreach (ZTriggerInstance trigger in ZoneInsideEvent.Instance.Triggers.ToArray())
            {
                if (!ZoneEvents.About(trigger, zone))
                    continue;

                if (!zone.Timers.TryGetValue(trigger, out Dictionary<Player, float> due))
                    zone.Timers[trigger] = due = new Dictionary<Player, float>();
                float seconds = Mathf.Max(0.1f, trigger.ArgNumber("Seconds"));
                foreach (Player player in zone.Inside.ToArray())
                {
                    if (!due.TryGetValue(player, out float when))
                    {
                        due[player] = Time.time + seconds;
                        continue;
                    }

                    if (Time.time < when)
                        continue;
                    due[player] = Time.time + seconds;
                    ZoneInsideEvent.Instance.Fire(x => x == trigger, "player", player, "zone", zone.Id);
                }
            }
        }
    }

    [ZLibrary(ZCategories.Zone)]
    public static class ZoneActions
    {
        [ZAction("zone.switch", "Switch a zone on or off", "Bölgeyi aç ya da kapat",
            Sentence = "Switch the zone {zone}: {state}", SentenceTr = "{zone} bölgesini şuna getir: {state}",
            Help = "A zone that is off holds nobody: nobody enters it, 'inZone' says no, and players who were inside leave it. Zones start on unless they were switched off in Unity.",
            HelpTr = "Kapalı bir bölgede kimse yoktur: kimse giremez, 'inZone' hayır der ve içindeki oyuncular çıkmış sayılır. Bölgeler Unity'de kapatılmadıysa açık başlar.",
            Keywords = "enable disable toggle activate aç kapat etkinleştir")]
        public static void Switch(ZContext context,
            [ZParam("Zone", "Bölge", Picker = "zone")] string zone,
            [ZParam("State", "Durum", Choices = "on=On=Açık|off=Off=Kapalı|toggle=The other way=Tersi")] string state = "on")
        {
            ZoneRuntime found = ZoneFeature.Find(context.Project, zone);
            if (found == null)
            {
                context.Report(ZText.Pick(ZText.F("There is no zone called '{0}'.", zone), ZText.FTr("'{0}' adında bir bölge yok.", zone)));
                return;
            }

            found.Enabled = ZNames.Same(state, "toggle") ? !found.Enabled : !ZNames.Same(state, "off");
        }

        [ZFunction("Yes when the player is alive and inside the zone with this id: inZone(player, \"vault\").", "Oyuncu yaşıyor ve bu kimlikli bölgenin içindeyse evet: inZone(player, \"kasa\").")]
        public static bool InZone(ZContext context, Player player, [ZParam("Zone", "Bölge", Picker = "zone")] string id)
        {
            ZoneRuntime zone = ZoneFeature.Find(context.Project, id);
            return zone != null && player != null && !player.IsDestroyed && player.IsAlive && zone.Contains(player.Position);
        }

        [ZFunction("The living players inside the zone with this id: playersInsideZone(\"vault\").", "Bu kimlikli bölgenin içindeki yaşayan oyuncular: playersInsideZone(\"kasa\").")]
        public static List<Player> PlayersInsideZone(ZContext context, [ZParam("Zone", "Bölge", Picker = "zone")] string id)
        {
            return ZoneFeature.Find(context.Project, id)?.Players() ?? new List<Player>();
        }
    }
}
