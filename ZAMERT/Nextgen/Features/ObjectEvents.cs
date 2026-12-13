using System;
using System.Collections.Generic;
using System.Linq;
using AdminToys;
using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using UnityEngine;
using ZamertNext.Library;

namespace ZamertNext.Features
{
    internal static class ZWatch
    {
        public static List<Player> Players()
        {
            List<Player> players = new List<Player>();
            foreach (Player player in ZPlayers.All())
                if (HasBody(player))
                    players.Add(player);
            return players;
        }

        public static bool HasBody(Player player) => player != null && !player.IsDestroyed && player.IsAlive && player.ReferenceHub.roleManager.CurrentRole is IFpcRole;

        public static bool Gone(Player player) => player.IsDestroyed || player.Role == RoleTypeId.Destroyed;

        public static bool Is(ZTriggerInstance trigger, ZObject target)
        {
            ZObject own = trigger.Script.Object;
            return own != null && own.Equals(target);
        }
    }

    public abstract class ObjectSweepEvent : ZEventSource
    {
        private float _next;

        protected virtual float Interval => 0.1f;

        protected override void Activate() => StaticUnityMethods.OnUpdate += Tick;

        protected override void Deactivate() => StaticUnityMethods.OnUpdate -= Tick;

        private void Tick()
        {
            if (!ZNextgen.Active || !NetworkServer.active || Time.time < _next)
                return;

            _next = Time.time + Interval;
            List<Player> players = ZWatch.Players();
            foreach (ZTriggerInstance trigger in Triggers.ToArray())
            {
                try
                {
                    Sweep(trigger, players);
                }
                catch (Exception error)
                {
                    ZLog.Problem(trigger.Project, trigger.Code.Place, error);
                }
            }
        }

        protected abstract void Sweep(ZTriggerInstance trigger, List<Player> players);

        protected void Raise(ZTriggerInstance trigger, Player player)
        {
            Dispatch(new ZEventInstance(Definition, null, new Dictionary<string, object>(ZNames.Comparer) { ["player"] = player }), x => x == trigger);
        }

        protected static ZParamDef Metres(string name, string en, string tr, string defaultValue)
        {
            return new ZParamDef { Name = name, Type = "number", Default = defaultValue, Min = 0.1, Label = new ZText(en, tr) };
        }

        protected static ZValueDef PlayerValue(string en, string tr) => new ZValueDef { Name = "player", Type = "Player", Help = new ZText(en, tr) };
    }

    public abstract class ObjectPresenceEvent : ObjectSweepEvent
    {
        protected abstract bool OnEnter { get; }

        protected abstract object Measure(ZTriggerInstance trigger, ZObject target);

        protected abstract bool IsInside(object measured, Player player);

        protected override void Added(ZTriggerInstance trigger) => trigger.State = new HashSet<Player>();

        protected override void Sweep(ZTriggerInstance trigger, List<Player> players)
        {
            HashSet<Player> inside = (HashSet<Player>)trigger.State;
            ZObject target = trigger.Script.Object;
            if (target == null)
            {
                inside.Clear();
                return;
            }

            object measured = Measure(trigger, target);
            HashSet<Player> now = new HashSet<Player>();
            foreach (Player player in players)
                if (IsInside(measured, player))
                    now.Add(player);

            foreach (Player player in inside.ToArray())
            {
                if (now.Contains(player))
                    continue;
                inside.Remove(player);
                if (!OnEnter && !ZWatch.Gone(player))
                    Raise(trigger, player);
            }

            foreach (Player player in now)
                if (inside.Add(player) && OnEnter)
                    Raise(trigger, player);
        }
    }

    internal sealed class DistanceCheck
    {
        public Vector3 Center;
        public float Metres;

        public bool Holds(Player player) => (player.Position - Center).sqrMagnitude <= Metres * Metres;
    }

    public sealed class ObjectApproachedEvent : ObjectPresenceEvent
    {
        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Approached", Category = ZCategories.Object, Owner = "object", Frequent = true,
            Title = new ZText("When a player comes near the object", "Oyuncu objeye yaklaşınca"),
            Sentence = new ZText("When a player comes within {Distance} metres of this object", "Bir oyuncu bu objenin {Distance} metre yakınına gelince"),
            Help = new ZText("Distance is measured from the middle of the object. It runs once for every player who comes in, also when the player was already near when the project started or just came back to life. SCP-079 has no body and does not count.",
                "Mesafe objenin ortasından ölçülür. İçeri giren her oyuncu için bir kez çalışır; proje başlarken zaten yakında olan ya da yeni dirilen oyuncu için de. SCP-079'un bedeni olmadığı için sayılmaz."),
            Keywords = "near close enter proximity yaklaş yakın mesafe",
            Params = { Metres("Distance", "Distance (metres)", "Mesafe (metre)", "3") },
            Values = { PlayerValue("The player who came near.", "Yaklaşan oyuncu.") },
        };

        protected override bool OnEnter => true;

        protected override object Measure(ZTriggerInstance trigger, ZObject target) => new DistanceCheck { Center = target.Position, Metres = trigger.ArgNumber("Distance") };

        protected override bool IsInside(object measured, Player player) => ((DistanceCheck)measured).Holds(player);
    }

    public sealed class ObjectDepartedEvent : ObjectPresenceEvent
    {
        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Departed", Category = ZCategories.Object, Owner = "object", Frequent = true,
            Title = new ZText("When a player goes away from the object", "Oyuncu objeden uzaklaşınca"),
            Sentence = new ZText("When a player goes farther than {Distance} metres from this object", "Bir oyuncu bu objeden {Distance} metreden fazla uzaklaşınca"),
            Help = new ZText("Distance is measured from the middle of the object. It also runs when a player dies near it, but not when a player disconnects.",
                "Mesafe objenin ortasından ölçülür. Oyuncu yakınında ölürse de çalışır, ama oyuncu oyundan çıkarsa çalışmaz."),
            Keywords = "away leave exit proximity uzaklaş ayrıl mesafe",
            Params = { Metres("Distance", "Distance (metres)", "Mesafe (metre)", "3") },
            Values = { PlayerValue("The player who went away.", "Uzaklaşan oyuncu.") },
        };

        protected override bool OnEnter => false;

        protected override object Measure(ZTriggerInstance trigger, ZObject target) => new DistanceCheck { Center = target.Position, Metres = trigger.ArgNumber("Distance") };

        protected override bool IsInside(object measured, Player player) => ((DistanceCheck)measured).Holds(player);
    }

    internal sealed class BoxCheck
    {
        public Vector3 Center;
        public Quaternion Rotation;
        public Vector3 Half;
    }

    public sealed class ObjectTouchedEvent : ObjectPresenceEvent
    {
        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Touched", Category = ZCategories.Object, Owner = "object", Frequent = true,
            Title = new ZText("When a player touches the object", "Oyuncu objeye dokununca"),
            Sentence = new ZText("When a player's body overlaps this object", "Bir oyuncunun bedeni bu objeyle çakışınca"),
            Help = new ZText("The box around the object, turned the way the object is turned, is compared with the body of the player; standing on it or against it counts. It also works for things players can walk through, such as an invisible box (neither Visible nor Collidable in Unity) or a hidden one.",
                "Objeyi saran, objeyle aynı yöne dönük kutu oyuncunun bedeniyle karşılaştırılır; üstünde durmak ya da yaslanmak da sayılır. İçinden geçilebilen şeylerde de çalışır; örneğin görünmez bir kutu (Unity'de Visible ve Collidable kapalı) ya da gizlenmiş bir obje."),
            Keywords = "overlap trigger step walk touch dokun bas çarp",
            Values = { PlayerValue("The player who touched it.", "Dokunan oyuncu.") },
        };

        protected override bool OnEnter => true;

        protected override object Measure(ZTriggerInstance trigger, ZObject target) => ObjectTouch.Measure(target);

        protected override bool IsInside(object measured, Player player) => ObjectTouch.Touches((BoxCheck)measured, player);
    }

    public sealed class ObjectUntouchedEvent : ObjectPresenceEvent
    {
        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Untouched", Category = ZCategories.Object, Owner = "object", Frequent = true,
            Title = new ZText("When a player stops touching the object", "Oyuncu objeden ayrılınca"),
            Sentence = new ZText("When a player's body no longer overlaps this object", "Bir oyuncunun bedeni artık bu objeyle çakışmayınca"),
            Help = new ZText("The other half of 'touches the object'. It also runs when a player dies on it, but not when a player disconnects.",
                "'Objeye dokununca'nın diğer yarısı. Oyuncu üstünde ölürse de çalışır, ama oyuncu oyundan çıkarsa çalışmaz."),
            Keywords = "overlap trigger leave touch ayrıl dokun",
            Values = { PlayerValue("The player who stopped touching it.", "Dokunmayı bırakan oyuncu.") },
        };

        protected override bool OnEnter => false;

        protected override object Measure(ZTriggerInstance trigger, ZObject target) => ObjectTouch.Measure(target);

        protected override bool IsInside(object measured, Player player) => ObjectTouch.Touches((BoxCheck)measured, player);
    }

    internal static class ObjectTouch
    {
        public static BoxCheck Measure(ZObject target)
        {
            ZObjectShape.Box(target, out Vector3 center, out Quaternion rotation, out Vector3 half);
            return new BoxCheck { Center = center, Rotation = rotation, Half = half };
        }

        public static bool Touches(BoxCheck box, Player player)
        {
            CharacterController body = player.ReferenceHub.roleManager.CurrentRole is IFpcRole role ? role.FpcModule.CharController : null;
            if (body == null)
                return false;

            Transform transform = body.transform;
            Vector3 scale = transform.lossyScale;
            float radius = body.radius * Mathf.Abs(scale.x);
            float halfLine = Mathf.Max(0f, body.height * Mathf.Abs(scale.y) / 2f - radius);
            return ZObjectShape.Touches(box.Center, box.Rotation, box.Half, transform.TransformPoint(body.center), halfLine, radius + body.skinWidth + 0.04f);
        }
    }

    public sealed class ObjectNearbyEvent : ObjectSweepEvent
    {
        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Nearby", Category = ZCategories.Object, Owner = "object", Frequent = true,
            Title = new ZText("While a player is near the object", "Oyuncu objenin yakınındayken"),
            Sentence = new ZText("Every {Seconds} seconds for each player within {Distance} metres of this object", "Bu objenin {Distance} metre yakınındaki her oyuncu için {Seconds} saniyede bir"),
            Help = new ZText("Runs for each player separately, the first time {Seconds} seconds after the player came near. Distance is measured from the middle of the object.",
                "Her oyuncu için ayrı çalışır; ilki oyuncu yaklaştıktan {Seconds} saniye sonra. Mesafe objenin ortasından ölçülür."),
            Keywords = "near loop repeat proximity yakın tekrar",
            Params = { Metres("Distance", "Distance (metres)", "Mesafe (metre)", "3"), new ZParamDef { Name = "Seconds", Type = "number", Default = "1", Min = 0.1, Label = new ZText("Seconds", "Saniye") } },
            Values = { PlayerValue("The player who is near.", "Yakında olan oyuncu.") },
        };

        protected override void Added(ZTriggerInstance trigger) => trigger.State = new Dictionary<Player, float>();

        protected override void Sweep(ZTriggerInstance trigger, List<Player> players)
        {
            Dictionary<Player, float> due = (Dictionary<Player, float>)trigger.State;
            ZObject target = trigger.Script.Object;
            if (target == null)
            {
                due.Clear();
                return;
            }

            DistanceCheck check = new DistanceCheck { Center = target.Position, Metres = trigger.ArgNumber("Distance") };
            float seconds = Mathf.Max(0.1f, trigger.ArgNumber("Seconds"));
            HashSet<Player> near = new HashSet<Player>(players.Where(check.Holds));

            foreach (Player player in due.Keys.Where(x => !near.Contains(x)).ToArray())
                due.Remove(player);

            foreach (Player player in near)
            {
                if (!due.TryGetValue(player, out float when))
                {
                    due[player] = Time.time + seconds;
                    continue;
                }

                if (Time.time < when)
                    continue;
                due[player] = Time.time + seconds;
                Raise(trigger, player);
            }
        }
    }

    public sealed class ObjectLookedAtEvent : ObjectSweepEvent
    {
        private sealed class Gaze
        {
            public float Since;
            public bool Done;
        }

        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.LookedAt", Category = ZCategories.Object, Owner = "object", Frequent = true,
            Title = new ZText("When a player looks at the object", "Oyuncu objeye bakınca"),
            Sentence = new ZText("When a player looks at this object for {Seconds} seconds from within {Distance} metres", "Bir oyuncu bu objeye {Distance} metre içinden {Seconds} saniye bakınca"),
            Help = new ZText("Runs once for each time a player looks at it; the player has to look away before it can run again. Walls and other solid things in between hide the object, and a hidden object cannot be looked at.",
                "Oyuncu her baktığında bir kez çalışır; yeniden çalışması için oyuncunun bir kez başka yere bakması gerekir. Arada duvar ya da başka katı şeyler varsa obje görünmez sayılır; gizlenmiş objeye bakılamaz."),
            Keywords = "look see watch gaze aim bak gör",
            Params =
            {
                new ZParamDef { Name = "Seconds", Type = "number", Default = "1", Min = 0, Label = new ZText("Seconds to look", "Bakma süresi (saniye)") },
                Metres("Distance", "Distance (metres)", "Mesafe (metre)", "10"),
            },
            Values = { PlayerValue("The player who looks.", "Bakan oyuncu.") },
        };

        protected override void Added(ZTriggerInstance trigger) => trigger.State = new Dictionary<Player, Gaze>();

        protected override void Sweep(ZTriggerInstance trigger, List<Player> players)
        {
            Dictionary<Player, Gaze> gazes = (Dictionary<Player, Gaze>)trigger.State;
            ZObject target = trigger.Script.Object;
            if (target == null || ZParked.IsHidden(target.GameObject))
            {
                gazes.Clear();
                return;
            }

            float seconds = Mathf.Max(0f, trigger.ArgNumber("Seconds"));
            float metres = trigger.ArgNumber("Distance");
            ZObjectShape.Box(target, out Vector3 center, out Quaternion rotation, out Vector3 half);
            HashSet<Player> looking = new HashSet<Player>(players.Where(x => Sees(x, target, center, rotation, half, metres)));

            foreach (Player player in gazes.Keys.Where(x => !looking.Contains(x)).ToArray())
                gazes.Remove(player);

            foreach (Player player in looking)
            {
                if (!gazes.TryGetValue(player, out Gaze gaze))
                    gazes[player] = gaze = new Gaze { Since = Time.time };
                if (gaze.Done || Time.time - gaze.Since < seconds)
                    continue;
                gaze.Done = true;
                Raise(trigger, player);
            }
        }

        private static bool Sees(Player player, ZObject target, Vector3 center, Quaternion rotation, Vector3 half, float metres)
        {
            Transform eyes = player.Camera;
            if (eyes == null)
                return false;

            Ray ray = new Ray(eyes.position, eyes.forward);
            if (!ZObjectShape.Hits(center, rotation, half, ray, metres, out float distance))
                return false;
            if (distance <= 0.06f)
                return true;

            RaycastHit[] hits = Physics.RaycastAll(ray, distance - 0.05f, PlayerRolesUtils.AttackMask, QueryTriggerInteraction.Ignore);
            return hits.All(x => x.collider.transform.IsChildOf(target.Transform));
        }
    }

    public sealed class ObjectMovedEvent : ZSimpleEvent
    {
        public static ObjectMovedEvent Instance { get; private set; }

        public ObjectMovedEvent() : base(new ZEventDef
        {
            Id = "Object.Moved", Category = ZCategories.Object, Owner = "object",
            Title = new ZText("When the object has finished moving", "Obje hareketini bitirince"),
            Sentence = new ZText("When this object has finished moving", "Bu obje hareketini bitirince"),
            Help = new ZText("Runs when 'Move an object by', 'Move an object to' or 'Move along points' has arrived. It does not run when the movement was replaced or stopped on the way.",
                "'Objeyi kaydır', 'Objeyi şuraya götür' ya da 'Noktalar boyunca git' varınca çalışır. Hareket yolda başkasıyla değiştirilirse ya da durdurulursa çalışmaz."),
            Keywords = "arrived finished done slide door vardı bitti kapı",
            Values = { new ZValueDef { Name = "position", Type = "vector", Help = new ZText("Where the object is now.", "Objenin şu anki yeri.") } },
        })
        {
            Instance = this;
        }

        internal void Raise(ZObject target)
        {
            if (HasListeners)
                Fire(x => ZWatch.Is(x, target), "position", target.Position);
        }
    }

    public sealed class ObjectRefusedEvent : ZSimpleEvent
    {
        public static ObjectRefusedEvent Instance { get; private set; }

        public ObjectRefusedEvent() : base(new ZEventDef
        {
            Id = "Object.Refused", Category = ZCategories.Object, Owner = "object",
            Title = new ZText("When a player is refused by the object", "Obje oyuncuyu geri çevirince"),
            Sentence = new ZText("When a player uses this object without the right keycard", "Bir oyuncu bu objeyi doğru kart olmadan kullanınca"),
            Help = new ZText("Runs when a player presses the key on the object, is close enough, but has no keycard or role with the permission that 'When a player uses the object' asks for.",
                "Oyuncu objede tuşa bastığında, yeterince yakınsa ama 'Oyuncu objeyi kullanınca'nın istediği izne sahip kart ya da rolü yoksa çalışır."),
            Keywords = "denied keycard permission access reddedildi kart izin",
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who was refused.", "Geri çevrilen oyuncu.") },
                new ZValueDef { Name = "item", Type = "Item", Help = new ZText("What the player holds.", "Oyuncunun elindeki eşya.") },
                new ZValueDef { Name = "permission", Type = ZRegistry.TypeName(typeof(DoorPermissionFlags)), Help = new ZText("The permission that was missing.", "Eksik olan izin.") },
            },
        })
        {
            Instance = this;
        }

        internal void Raise(ZObject target, Player player, Item held, DoorPermissionFlags missing)
        {
            Fire(x => ZWatch.Is(x, target), "player", player, "item", held, "permission", missing);
        }
    }

    public sealed class ObjectUsedEvent : ZEventSource
    {
        private sealed class Handle
        {
            public GameObject Key;
            public ZObject Target;
            public InteractableToy Toy;
            public bool Made;
            public float Original;
            public readonly List<ZTriggerInstance> Triggers = new List<ZTriggerInstance>();
            public Action<Player> Pressed;
        }

        private static readonly Dictionary<GameObject, Handle> Handles = new Dictionary<GameObject, Handle>();

        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Used", Category = ZCategories.Object, Owner = "object",
            Title = new ZText("When a player uses the object", "Oyuncu objeyi kullanınca"),
            Sentence = new ZText("When a player uses this object", "Bir oyuncu bu objeyi kullanınca"),
            Help = new ZText("Runs when a player presses the interaction key on the object. An invisible area that follows the object is made for it. With a hold time the key must be held. With a permission, the player needs a keycard (or a role, or bypass mode) that has it, like for a door. A hidden object cannot be used. Several events on one object share the longest hold time. Very big objects can only be used close to their middle.",
                "Oyuncu objede etkileşim tuşuna bastığında çalışır. Bunun için objeyi takip eden görünmez bir alan yapılır. Basılı tutma süresi varsa tuş basılı tutulmalı. İzin varsa oyuncunun, tıpkı kapılardaki gibi, bu izne sahip bir kartı (ya da rolü ya da bypass modu) olmalı. Gizli obje kullanılamaz. Bir objedeki birkaç olay en uzun basılı tutma süresini paylaşır. Çok büyük objeler sadece ortasına yakın yerden kullanılabilir."),
            Keywords = "interact press button use key e etkileşim bas kullan düğme kart",
            Params =
            {
                new ZParamDef { Name = "HoldSeconds", Type = "number", Default = "0", Min = 0, Label = new ZText("Seconds to hold the key", "Tuşu basılı tutma (saniye)"), Help = new ZText("0 runs it at once.", "0 hemen çalıştırır.") },
                new ZParamDef { Name = "Distance", Type = "number", Default = "2.5", Min = 0.1, Label = new ZText("Distance (metres)", "Mesafe (metre)"), Help = new ZText("From the player's eyes to the edge of the object. The game itself allows about 2.4 metres.", "Oyuncunun gözünden objenin kenarına. Oyunun kendisi yaklaşık 2,4 metreye izin verir.") },
                new ZParamDef { Name = "Permission", Type = ZRegistry.TypeName(typeof(DoorPermissionFlags)), Optional = true, Label = new ZText("Keycard permission", "Kart izni"), Help = new ZText("Empty lets everyone use it.", "Boş bırakırsan herkes kullanır.") },
                new ZParamDef { Name = "NeedAll", Type = "bool", Default = "false", Label = new ZText("Needs every chosen permission", "Seçilen her izin gerekli"), Help = new ZText("Off: one of them is enough.", "Kapalıysa biri yeter.") },
            },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who used it.", "Kullanan oyuncu.") },
                new ZValueDef { Name = "item", Type = "Item", Help = new ZText("What the player holds.", "Oyuncunun elindeki eşya.") },
            },
        };

        protected override void Added(ZTriggerInstance trigger)
        {
            ZObject target = trigger.Script.Object;
            if (target == null)
                return;

            if (!Handles.TryGetValue(target.GameObject, out Handle handle))
            {
                handle = Create(target);
                Handles[target.GameObject] = handle;
            }

            handle.Triggers.Add(trigger);
            trigger.State = handle;
            Refresh(handle);
        }

        protected override void Removed(ZTriggerInstance trigger)
        {
            if (!(trigger.State is Handle handle))
                return;

            handle.Triggers.Remove(trigger);
            if (handle.Triggers.Count > 0)
            {
                Refresh(handle);
                return;
            }

            Handles.Remove(handle.Key);
            if (handle.Toy.IsDestroyed)
                return;
            handle.Toy.OnInteracted -= handle.Pressed;
            handle.Toy.OnSearched -= handle.Pressed;
            if (handle.Made)
                handle.Toy.Destroy();
            else
                handle.Toy.InteractionDuration = handle.Original;
        }

        private Handle Create(ZObject target)
        {
            GameObject go = target.GameObject;
            Handle handle = new Handle { Key = go, Target = target };
            if (go.TryGetComponent(out InvisibleInteractableToy own))
            {
                handle.Toy = InteractableToy.Get(own);
                handle.Original = handle.Toy.InteractionDuration;
            }
            else
            {
                Bounds local = ZObjectShape.LocalBounds(target);
                Vector3 scale = go.transform.lossyScale;
                Vector3 size = new Vector3(Padded(local.size.x, scale.x), Padded(local.size.y, scale.y), Padded(local.size.z, scale.z));
                handle.Toy = InteractableToy.Create(go.transform.position, go.transform.rotation, Vector3.one, null, false);
                handle.Toy.Shape = InvisibleInteractableToy.ColliderShape.Box;
                handle.Toy.GameObject.name = "ZamertUse";
                ZAMERT.ZamertFollow.Attach(handle.Toy.GameObject, go.transform, local.center, size);
                handle.Toy.IsStatic = false;
                handle.Toy.Spawn();
                handle.Made = true;
            }

            handle.Pressed = player => Press(handle, player);
            handle.Toy.OnInteracted += handle.Pressed;
            handle.Toy.OnSearched += handle.Pressed;
            return handle;
        }

        private static float Padded(float length, float scale)
        {
            float metre = 1f / Mathf.Max(Mathf.Abs(scale), 0.001f);
            return Mathf.Max(length + 0.02f * metre, 0.2f * metre);
        }

        private static void Refresh(Handle handle)
        {
            if (handle.Toy.IsDestroyed)
                return;

            float hold = handle.Triggers.Max(x => Mathf.Max(0f, x.ArgNumber("HoldSeconds")));
            handle.Toy.InteractionDuration = handle.Made || hold > 0f ? hold : handle.Original;
        }

        private void Press(Handle handle, Player player)
        {
            try
            {
                if (player == null || player.IsDestroyed || !player.IsAlive || handle.Toy.IsDestroyed || !handle.Target.Exists)
                    return;

                handle = Aimed(handle, player);
                if (handle.Toy.IsLocked || ZParked.IsHidden(handle.Target.GameObject))
                    return;

                Item held = player.CurrentItem;
                Vector3 eyes = player.Camera != null ? player.Camera.position : player.Position;
                Transform box = handle.Toy.Transform;
                float away = ZObjectShape.Distance(box.position, box.rotation, HalfOf(handle.Toy), eyes);
                DoorPermissionFlags missing = DoorPermissionFlags.None;
                foreach (ZTriggerInstance trigger in handle.Triggers.ToArray())
                {
                    if (away > trigger.ArgNumber("Distance"))
                        continue;

                    DoorPermissionFlags needed = Needed(trigger);
                    if (needed != DoorPermissionFlags.None && !Allows(player, needed, trigger.ArgBool("NeedAll")))
                    {
                        missing |= needed;
                        continue;
                    }

                    Dispatch(new ZEventInstance(Definition, null, new Dictionary<string, object>(ZNames.Comparer) { ["player"] = player, ["item"] = held }), x => x == trigger);
                }

                if (missing != DoorPermissionFlags.None && handle.Target.Exists)
                    ObjectRefusedEvent.Instance?.Raise(handle.Target, player, held, missing);
            }
            catch (Exception error)
            {
                ZLog.Problem(null, null, error);
            }
        }

        private static Vector3 HalfOf(InteractableToy toy)
        {
            Vector3 scale = toy.Transform.lossyScale;
            Vector3 half = toy.Shape == InvisibleInteractableToy.ColliderShape.Capsule ? new Vector3(0.5f, 1f, 0.5f) : new Vector3(0.5f, 0.5f, 0.5f);
            return new Vector3(Mathf.Abs(scale.x) * half.x, Mathf.Abs(scale.y) * half.y, Mathf.Abs(scale.z) * half.z);
        }

        private static Handle Aimed(Handle pressed, Player player)
        {
            Transform eyes = player.Camera;
            if (eyes == null)
                return pressed;

            Ray ray = new Ray(eyes.position, eyes.forward);
            Handle best = pressed;
            float nearest = 4f;
            foreach (Handle other in Handles.Values)
            {
                if (other == pressed || other.Toy.IsDestroyed || !other.Target.Exists || !other.Target.Transform.IsChildOf(pressed.Target.Transform)
                    || other.Toy.InteractionDuration > pressed.Toy.InteractionDuration)
                    continue;

                Transform box = other.Toy.Transform;
                if (!ZObjectShape.Hits(box.position, box.rotation, HalfOf(other.Toy), ray, nearest, out float distance))
                    continue;
                if (Physics.Raycast(ray, out RaycastHit hit, distance, PlayerRolesUtils.AttackMask, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(other.Target.Transform))
                    continue;

                best = other;
                nearest = distance;
            }

            return best;
        }

        private static DoorPermissionFlags Needed(ZTriggerInstance trigger)
        {
            return ZValues.TryEnum(trigger.Arg("Permission"), typeof(DoorPermissionFlags), out object flags) ? (DoorPermissionFlags)flags : DoorPermissionFlags.None;
        }

        private static bool Allows(Player player, DoorPermissionFlags needed, bool all)
        {
            return new DoorPermissionsPolicy(needed, all).CheckPermissions(player.ReferenceHub, null, out PermissionUsed _);
        }
    }
}
