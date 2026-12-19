using System.Collections.Generic;
using System.Linq;
using AdminToys;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerStatsSystem;
using UnityEngine;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace ZamertNext.Features
{
    internal sealed class ZHitTarget : MonoBehaviour, IDestructible
    {
        private static uint _fakeIds = 0x80000000u;
        private uint _fakeId;
        private PrimitiveToyType _proxyType;
        private Collider _proxyCollider;

        public readonly List<ZHitState> States = new List<ZHitState>();
        public ZHitTarget Source;
        public GameObject Proxy;

        public uint NetworkId
        {
            get
            {
                NetworkIdentity identity = GetComponentInParent<NetworkIdentity>();
                if (identity != null && identity.netId != 0)
                    return identity.netId;
                if (_fakeId == 0)
                    _fakeId = ++_fakeIds;
                return _fakeId;
            }
        }

        public Vector3 CenterOfMass => transform.position;

        public bool Damage(float damage, DamageHandlerBase handler, Vector3 exactHitPos)
        {
            if (damage <= 0f)
                return false;

            ZHitTarget real = Source != null ? Source : this;
            Player attacker = handler is AttackerDamageHandler attacking && attacking.Attacker.Hub != null ? Player.Get(attacking.Attacker.Hub) : null;
            bool hit = false;
            foreach (ZHitState state in real.States.ToArray())
                hit |= state.Receive(attacker, damage, handler);
            return hit;
        }

        public void Sync(PrimitiveObjectToy toy)
        {
            int layer = LayerMask.NameToLayer("Glass");
            if (layer < 0 || toy == null)
                return;

            if (Proxy == null || _proxyType != toy.PrimitiveType)
            {
                if (Proxy != null)
                    Destroy(Proxy);
                Proxy = new GameObject("ZamertHit") { layer = layer };
                Proxy.transform.SetParent(transform, false);
                _proxyType = toy.PrimitiveType;
                _proxyCollider = Build(Proxy, _proxyType);
                Proxy.AddComponent<ZHitTarget>().Source = this;
            }

            bool solid = toy.PrimitiveFlags.HasFlag(PrimitiveFlags.Collidable);
            if (_proxyCollider != null && _proxyCollider.enabled != solid)
                _proxyCollider.enabled = solid;
        }

        private static Collider Build(GameObject target, PrimitiveToyType type)
        {
            Collider made;
            switch (type)
            {
                case PrimitiveToyType.Sphere:
                    made = target.AddComponent<SphereCollider>();
                    ((SphereCollider)made).radius = 0.5f;
                    break;
                case PrimitiveToyType.Capsule:
                    CapsuleCollider capsule = target.AddComponent<CapsuleCollider>();
                    capsule.radius = 0.5f;
                    capsule.height = 2f;
                    made = capsule;
                    break;
                case PrimitiveToyType.Cylinder:
                    BoxCollider tall = target.AddComponent<BoxCollider>();
                    tall.size = new Vector3(1f, 2f, 1f);
                    made = tall;
                    break;
                case PrimitiveToyType.Plane:
                    BoxCollider flat = target.AddComponent<BoxCollider>();
                    flat.size = new Vector3(10f, 0.02f, 10f);
                    made = flat;
                    break;
                case PrimitiveToyType.Quad:
                case PrimitiveToyType.Triangle:
                case PrimitiveToyType.Triangle90:
                    BoxCollider thin = target.AddComponent<BoxCollider>();
                    thin.size = new Vector3(1f, 1f, 0.02f);
                    made = thin;
                    break;
                default:
                    made = target.AddComponent<BoxCollider>();
                    break;
            }

            made.isTrigger = true;
            return made;
        }
    }

    internal sealed class ZHitState
    {
        private float _damage;
        private Player _attacker;
        private DamageHandlerBase _handler;

        public GameObject Key;
        public ZObject Target;
        public float Max;
        public float Health;
        public bool Broken;
        public bool Waiting;
        public readonly List<ZTriggerInstance> Triggers = new List<ZTriggerInstance>();
        public readonly List<ZHitTarget> Targets = new List<ZHitTarget>();

        public void Recount()
        {
            float max = Triggers.Count == 0 ? 0f : Triggers.Max(x => Mathf.Max(0f, x.ArgNumber("Health")));
            bool full = Health >= Max;
            Max = max;
            Health = full ? max : Mathf.Min(Health, max);
            if (max <= 0f)
                Broken = false;
        }

        public bool Receive(Player attacker, float damage, DamageHandlerBase handler)
        {
            if (!Target.Exists || Broken)
                return false;

            if (handler is ExplosionDamageHandler)
            {
                if (!Waiting)
                {
                    Waiting = true;
                    _damage = damage;
                    _attacker = attacker;
                    _handler = handler;
                    ObjectHits.Waiting.Add(this);
                }
                else if (damage > _damage)
                {
                    _damage = damage;
                    _attacker = attacker;
                    _handler = handler;
                }

                return true;
            }

            Apply(attacker, damage, handler);
            return true;
        }

        public void Flush()
        {
            Waiting = false;
            if (Target.Exists && !Broken)
                Apply(_attacker, _damage, _handler);
            _attacker = null;
            _handler = null;
        }

        private void Apply(Player attacker, float damage, DamageHandlerBase handler)
        {
            float left = Max > 0f ? Mathf.Max(0f, Health - damage) : 0f;
            ZEventInstance hit = ObjectHitEvent.Instance.Raise(this, attacker, damage, left, handler);
            float dealt = Mathf.Max(0f, ZValues.ToSingle(hit.Get("damage")));
            if (!Target.Exists || Max <= 0f || Broken)
                return;

            Health = Mathf.Max(0f, Health - dealt);
            if (Health <= 0f)
                Break(attacker);
        }

        public void Break(Player attacker)
        {
            if (Broken)
                return;

            Broken = true;
            Health = 0f;
            ObjectBrokenEvent.Instance.Raise(this, attacker);
        }
    }

    internal static class ObjectHits
    {
        public static readonly Dictionary<GameObject, ZHitState> States = new Dictionary<GameObject, ZHitState>();
        public static readonly List<ZHitState> Waiting = new List<ZHitState>();

        public static ZHitState Of(ZObject target) => target != null && target.Exists && States.TryGetValue(target.GameObject, out ZHitState state) ? state : null;

        public static float Health(ZObject target) => Of(target)?.Health ?? 0f;

        public static void SetHealth(ZObject target, float value)
        {
            ZHitState state = Of(target);
            if (state == null)
                return;

            value = float.IsNaN(value) ? 0f : Mathf.Clamp(value, 0f, 1000000f);
            state.Max = Mathf.Max(state.Max, value);
            state.Health = value;
            if (value > 0f)
                state.Broken = false;
            else if (state.Max > 0f)
                state.Break(null);
        }

        public static void Repair(ZObject target, float amount)
        {
            ZHitState state = Of(target);
            if (state == null || state.Max <= 0f)
                return;

            state.Health = amount <= 0f ? state.Max : Mathf.Min(state.Max, state.Health + amount);
            state.Broken = state.Health <= 0f;
        }

        public static void Join(ZTriggerInstance trigger)
        {
            ZObject target = trigger.Script.Object;
            if (target == null)
                return;

            if (!States.TryGetValue(target.GameObject, out ZHitState state))
            {
                state = new ZHitState { Key = target.GameObject, Target = target };
                States[target.GameObject] = state;
            }

            state.Triggers.Add(trigger);
            trigger.State = state;
            state.Recount();
            Scan(state);
        }

        public static void Leave(ZTriggerInstance trigger)
        {
            if (!(trigger.State is ZHitState state))
                return;

            state.Triggers.Remove(trigger);
            if (state.Triggers.Count > 0)
            {
                state.Recount();
                return;
            }

            Forget(state);
        }

        public static void Forget(ZHitState state)
        {
            States.Remove(state.Key);
            Waiting.Remove(state);
            foreach (ZHitTarget target in state.Targets)
            {
                if (target == null)
                    continue;
                target.States.Remove(state);
                if (target.States.Count > 0)
                    continue;
                if (target.Proxy != null)
                    Object.Destroy(target.Proxy);
                Object.Destroy(target);
            }

            state.Targets.Clear();
        }

        public static void Scan(ZHitState state)
        {
            if (!state.Target.Exists)
                return;

            foreach (PrimitiveObjectToy toy in state.Target.GameObject.GetComponentsInChildren<PrimitiveObjectToy>(true))
            {
                if (!ZVisibility.HasShape(toy))
                    continue;

                ZHitTarget target = toy.GetComponent<ZHitTarget>();
                if (target == null)
                    target = toy.gameObject.AddComponent<ZHitTarget>();
                if (!target.States.Contains(state))
                {
                    target.States.Add(state);
                    state.Targets.Add(target);
                }

                target.Sync(toy);
            }
        }
    }

    public sealed class ObjectHitsFeature : ZFeature
    {
        private float _syncAt;
        private float _scanAt;

        public override void Tick()
        {
            if (ObjectHits.Waiting.Count > 0)
            {
                foreach (ZHitState state in ObjectHits.Waiting.ToArray())
                    state.Flush();
                ObjectHits.Waiting.Clear();
            }

            if (ObjectHits.States.Count == 0 || Time.time < _syncAt)
                return;

            _syncAt = Time.time + 0.25f;
            bool rescan = Time.time >= _scanAt;
            if (rescan)
                _scanAt = Time.time + 1f;

            foreach (ZHitState state in ObjectHits.States.Values.ToArray())
            {
                if (!state.Target.Exists)
                {
                    ObjectHits.Forget(state);
                    continue;
                }

                if (rescan)
                    ObjectHits.Scan(state);
                foreach (ZHitTarget target in state.Targets.ToArray())
                    if (target != null && target.TryGetComponent(out PrimitiveObjectToy toy))
                        target.Sync(toy);
            }
        }

        public override void RoundOver()
        {
            foreach (ZHitState state in ObjectHits.States.Values.ToArray())
                ObjectHits.Forget(state);
            ObjectHits.States.Clear();
            ObjectHits.Waiting.Clear();
        }
    }

    public sealed class ObjectHitEvent : ZEventSource
    {
        public static ObjectHitEvent Instance { get; private set; }

        public ObjectHitEvent()
        {
            Instance = this;
        }

        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Hit", Category = ZCategories.Object, Owner = "object", Frequent = true,
            Title = new ZText("When the object is hit", "Obje vurulunca"),
            Sentence = new ZText("When this object is hit, shot or caught in an explosion", "Bu obje vurulunca, ateş edilince ya da patlamaya yakalanınca"),
            Help = new ZText("Bullets, explosions and SCP attacks hit it, as long as it is solid. With health above 0 the damage is taken off until it breaks (see 'When the object breaks'); with 0 it never breaks and you decide what happens. You can change 'damage' to make it hurt more or less, or to 0. Explosions count once, with their biggest hit.",
                "Kurşunlar, patlamalar ve SCP saldırıları katı olduğu sürece ona çarpar. Can 0'dan büyükse hasar kırılana kadar candan düşer ('Obje kırılınca'ya bak); 0 ise asla kırılmaz ve ne olacağına sen karar verirsin. 'damage' değerini değiştirerek daha çok ya da az hasar verdirebilir ya da 0 yapabilirsin. Patlamalar en büyük vuruşlarıyla bir kez sayılır."),
            Keywords = "shoot bullet damage explosion health break vur kurşun hasar patlama can kır",
            Params = { new ZParamDef { Name = "Health", Type = "number", Default = "0", Min = 0, Label = new ZText("Health", "Can"), Help = new ZText("0 means it cannot break. If several events of this object give a health, the biggest counts.", "0 kırılamaz demek. Bu objenin birkaç olayı can verirse en büyüğü geçerli.") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("Who hit it. Empty when nobody did.", "Kimin vurduğu. Kimse vurmadıysa boş.") },
                new ZValueDef { Name = "damage", Type = "number", Writable = true, Help = new ZText("How much damage. Can be changed before it is taken off the health.", "Hasar miktarı. Candan düşülmeden önce değiştirilebilir.") },
                new ZValueDef { Name = "health", Type = "number", Help = new ZText("The health that is left after this hit. 0 for objects that cannot break.", "Bu vuruştan sonra kalan can. Kırılamayan objelerde 0.") },
                new ZValueDef { Name = "damageType", Type = "text", Help = new ZText("What hit it: Firearm, Explosion, Scp096, Scp173…", "Neyin vurduğu: Firearm, Explosion, Scp096, Scp173…") },
                new ZValueDef { Name = "weapon", Type = "text", Help = new ZText("Item type of the weapon, empty when there was none.", "Silahın eşya tipi, silah yoksa boş.") },
            },
        };

        protected override void Added(ZTriggerInstance trigger) => ObjectHits.Join(trigger);

        protected override void Removed(ZTriggerInstance trigger) => ObjectHits.Leave(trigger);

        internal ZEventInstance Raise(ZHitState state, Player attacker, float damage, float left, DamageHandlerBase handler)
        {
            Dictionary<string, object> values = new Dictionary<string, object>(ZNames.Comparer)
            {
                ["player"] = attacker, ["damage"] = ZValues.Widen(damage), ["health"] = ZValues.Widen(left),
                ["damageType"] = ZDamage.TypeOf(handler), ["weapon"] = ZDamage.WeaponOf(handler),
            };
            return Dispatch(new ZEventInstance(Definition, null, values), x => state.Triggers.Contains(x));
        }
    }

    public sealed class ObjectBrokenEvent : ZEventSource
    {
        public static ObjectBrokenEvent Instance { get; private set; }

        public ObjectBrokenEvent()
        {
            Instance = this;
        }

        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Object.Broken", Category = ZCategories.Object, Owner = "object",
            Title = new ZText("When the object breaks", "Obje kırılınca"),
            Sentence = new ZText("When this object breaks", "Bu obje kırılınca"),
            Help = new ZText("Runs once when the health has run out. The object stays where it is, so remove or change it yourself. 'Repair an object' makes it breakable again. Leave the health at 0 when 'When the object is hit' on this object already gives it; if several events give a health, the biggest counts.",
                "Can bittiğinde bir kez çalışır. Obje yerinde kalır, onu sen sil ya da değiştir. 'Objeyi onar' tekrar kırılabilir yapar. Bu objedeki 'Obje vurulunca' zaten can veriyorsa canı 0 bırak; birkaç olay can verirse en büyüğü geçerli."),
            Keywords = "destroyed dead die health break shoot yıkıldı öldü kırıldı can",
            Params = { new ZParamDef { Name = "Health", Type = "number", Default = "0", Min = 0, Label = new ZText("Health", "Can") } },
            Values = { new ZValueDef { Name = "player", Type = "Player", Help = new ZText("Who dealt the last hit. Empty when nobody did.", "Son vuruşu kimin yaptığı. Kimse yapmadıysa boş.") } },
        };

        protected override void Added(ZTriggerInstance trigger) => ObjectHits.Join(trigger);

        protected override void Removed(ZTriggerInstance trigger) => ObjectHits.Leave(trigger);

        internal void Raise(ZHitState state, Player attacker)
        {
            Dispatch(new ZEventInstance(Definition, null, new Dictionary<string, object>(ZNames.Comparer) { ["player"] = attacker }), x => state.Triggers.Contains(x));
        }
    }
}
