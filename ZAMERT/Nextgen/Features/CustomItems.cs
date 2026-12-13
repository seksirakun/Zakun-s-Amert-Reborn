using System;
using System.Collections.Generic;
using System.Linq;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext.Features
{
    public sealed partial class ZCustomItems : ZFeature, ZItems.ICustomItems
    {
        public sealed class Definition
        {
            internal Definition(ZItemDef def, ZProject project, ItemType type)
            {
                Def = def;
                Project = project;
                Base = type;
                ZVec size = def.Scale;
                Scale = size == null ? Vector3.one : new Vector3(Side(size.X), Side(size.Y), Side(size.Z));
            }

            public ZItemDef Def { get; }
            public ZProject Project { get; }
            public ItemType Base { get; }
            public Vector3 Scale { get; }

            public string Id => Def.Id.Trim();

            public string Title => string.IsNullOrWhiteSpace(Def.Name) ? Def.Id : Def.Name;

            private static float Side(float value) => value > 0f ? Mathf.Min(value, 50f) : 1f;
        }

        public sealed class State
        {
            public Definition Definition { get; internal set; }
            public int UsesLeft { get; internal set; }
            internal float ReadyAt;
            internal bool Loaded;

            internal int GroundRounds = -1;

            internal int Missing;
        }

        private readonly Dictionary<string, Definition> _definitions = new Dictionary<string, Definition>(ZNames.Comparer);
        private readonly Dictionary<ushort, State> _states = new Dictionary<ushort, State>();

        private readonly Dictionary<string, int> _made = new Dictionary<string, int>(ZNames.Comparer);

        private readonly List<KeyValuePair<ushort, State>> _released = new List<KeyValuePair<ushort, State>>();
        private int _releasedFrame = -1;

        private readonly HashSet<ushort> _deleted = new HashSet<ushort>();
        private int _deletedFrame = -1;

        private float _nextUpkeep;
        private float _nextSweep;

        public static ZCustomItems Current => ZItems.Custom as ZCustomItems;

        public override int Order => 20;

        public IEnumerable<string> Ids => _definitions.Keys.ToList();

        public override void Enable()
        {
            ZItems.Custom = this;
            Subscribe();
        }

        public override void Disable()
        {
            Unsubscribe();
            if (ZItems.Custom == this)
                ZItems.Custom = null;
            _definitions.Clear();
            ForgetEverything();
        }

        public override void Start(ZProject project)
        {
            Register(project, true);
            TakeBack();
            if (ZNextgen.MapReady)
            {
                ZNextgen.Later(0.05f, () => SpawnWhenFilled(project, Time.time + FillSeconds));
            }
        }

        public override void Stop(ZProject project)
        {
            List<Definition> removed = _definitions.Values.Where(x => x.Project == project).ToList();
            if (removed.Count == 0)
                return;

            foreach (Definition definition in removed)
                _definitions.Remove(definition.Id);

            foreach (ZProject other in ZNextgen.Projects.ToArray())
                if (other != project && other.Running)
                    Register(other, false);

            foreach (KeyValuePair<ushort, State> pair in _states.Where(x => removed.Contains(x.Value.Definition)).ToList())
            {
                Definition next = Find(pair.Value.Definition.Id);
                if (next != null && next.Base == pair.Value.Definition.Base)
                    Adopt(pair.Key, pair.Value, next);
                else
                    Release(pair.Key, pair.Value);
            }
        }

        public override void RoundReady()
        {
            foreach (ZProject project in ZNextgen.Projects.ToArray())
                if (project.Running)
                    SpawnWhenFilled(project, Time.time + FillSeconds);
        }

        public override void RoundOver() => ForgetEverything();

        public override void Tick()
        {
            if (Time.time >= _nextUpkeep)
            {
                _nextUpkeep = Time.time + 0.25f;
                ChargeHeld();
                LandLateShots();
            }

            if (Time.time >= _nextSweep)
            {
                _nextSweep = Time.time + 10f;
                Sweep();
            }
        }

        private void Register(ZProject project, bool report)
        {
            foreach (ZItemDef item in project.Bundle.Items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Id))
                    continue;

                string id = item.Id.Trim();
                ZPlace place = new ZPlace { Label = ZText.Pick("Item ", "Eşya ") + id };
                if (_definitions.TryGetValue(id, out Definition existing))
                {
                    if (report && !ZNames.Same(existing.Project.Name, project.Name))
                        ZLog.Problem(project, place, ZText.Pick(ZText.F("Another project already defines the item '{0}' ('{1}'). That one is used.", id, existing.Project.Name),
                            ZText.FTr("'{0}' eşyasını başka bir proje ('{1}') zaten tanımlıyor. Onunki kullanılıyor.", id, existing.Project.Name)));
                    continue;
                }

                if (!ZItems.TryType(item.BaseItem, out ItemType type) || ZItems.IsAmmo(type))
                {
                    if (report)
                        ZLog.Problem(project, place, ZText.Pick(ZText.F("'{0}' cannot be the base of an item. Pick an item that can be held, not ammo.", item.BaseItem),
                            ZText.FTr("'{0}' bir eşyanın temeli olamaz. Elde tutulabilen bir eşya seç, mermi olmaz.", item.BaseItem)));
                    continue;
                }

                if (report && ZItems.TryType(id, out _))
                    ZLog.Problem(project, place, ZText.Pick(ZText.F("'{0}' is also the name of a game item. Blocks that say {0} now mean your item.", id),
                        ZText.FTr("'{0}' aynı zamanda bir oyun eşyasının adı. {0} yazan bloklar artık senin eşyanı kasteder.", id)));

                _definitions[id] = new Definition(item, project, type);
            }
        }

        public Definition Find(string id) => !string.IsNullOrWhiteSpace(id) && _definitions.TryGetValue(id.Trim(), out Definition definition) ? definition : null;

        public bool Knows(string id) => Find(id) != null;

        public bool TryGetState(ushort serial, out State state) => _states.TryGetValue(serial, out state);

        public string IdOf(ushort serial) => _states.TryGetValue(serial, out State state) ? state.Definition.Id : null;

        public string NameOf(ushort serial, ItemType type) => IdOf(serial) ?? type.ToString();

        public bool CanCreate(string name)
        {
            Definition definition = Find(name);
            return definition == null || definition.Def.RoundLimit <= 0 || Made(definition.Id) < definition.Def.RoundLimit;
        }

        private int Made(string id) => _made.TryGetValue(id, out int count) ? count : 0;

        private void Claim(ushort serial, Definition definition)
        {
            _states[serial] = new State { Definition = definition, UsesLeft = definition.Def.Uses };
            _made[definition.Id] = Made(definition.Id) + 1;
        }

        public void Forget(ushort serial)
        {
            _states.Remove(serial);
            DestroyGlow(serial);
        }

        private void Release(ushort serial, State state)
        {
            Forget(serial);
            Undress(serial, state);
            if (_releasedFrame != Time.frameCount)
            {
                _released.Clear();
                _releasedFrame = Time.frameCount;
            }

            _released.Add(new KeyValuePair<ushort, State>(serial, state));
        }

        private void TakeBack()
        {
            if (_releasedFrame != Time.frameCount)
                return;

            for (int i = _released.Count - 1; i >= 0; i--)
            {
                ushort serial = _released[i].Key;
                State state = _released[i].Value;
                Definition next = Find(state.Definition.Id);
                if (next == null || next.Base != state.Definition.Base || _states.ContainsKey(serial))
                    continue;

                _released.RemoveAt(i);
                _states[serial] = state;
                Adopt(serial, state, next);
            }
        }

        private void Adopt(ushort serial, State state, Definition next)
        {
            int before = state.Definition.Def.Uses;
            state.Definition = next;
            if (next.Def.Uses > 0 && (before <= 0 || state.UsesLeft > next.Def.Uses))
                state.UsesLeft = next.Def.Uses;

            if (Pickup.TryGet(serial, out Pickup pickup) && Here(pickup))
            {
                DestroyGlow(serial);
                Resize(pickup, next.Scale);
                AttachGlow(pickup);
            }
            else if (Item.TryGet(serial, out Item item) && item.Base != null)
            {
                Restore(item.Base);
                Prepare(item.Base);
            }
        }

        private void Undress(ushort serial, State state)
        {
            if (Item.TryGet(serial, out Item item) && item.Base != null)
                Restore(item.Base);
            else if (ZNextgen.MapReady && state.Definition.Scale != Vector3.one && Pickup.TryGet(serial, out Pickup pickup) && Here(pickup))
                Resize(pickup, Vector3.one);
        }

        private void ForgetEverything()
        {
            foreach (LightSourceToy glow in _glows.Values)
                DestroyToy(glow);
            _glows.Clear();
            _states.Clear();
            _made.Clear();
            _released.Clear();
            _deleted.Clear();
            _spawned.Clear();
            ForgetMoments();
        }

        private void Sweep()
        {
            foreach (ushort serial in _states.Keys.ToList())
            {
                State state = _states[serial];
                bool alive = Pickup.TryGet(serial, out Pickup pickup) && !pickup.IsDestroyed || Item.TryGet(serial, out Item item) && item.Base != null;
                state.Missing = alive ? 0 : state.Missing + 1;

                if (state.Missing >= 3)
                    Forget(serial);
            }

            foreach (ushort serial in _glows.Where(x => x.Value == null || x.Value.IsDestroyed || !_states.ContainsKey(x.Key)).Select(x => x.Key).ToList())
                DestroyGlow(serial);

            foreach (long key in _refusedAt.Where(x => x.Value < Time.time - 5f).Select(x => x.Key).ToList())
                _refusedAt.Remove(key);
        }

        public Item Give(Player player, string id)
        {
            Definition definition = Find(id);
            if (definition == null || player == null || player.IsDestroyed || !player.IsAlive || player.IsInventoryFull || !CanCreate(definition.Id))
                return null;

            ushort serial = ItemSerialGenerator.GenerateNext();
            Claim(serial, definition);
            Item item = AddItem(player, definition.Base, serial);
            if (item == null)
            {
                Forget(serial);
                _made[definition.Id]--;
            }

            return item;
        }

        private Item AddItem(Player player, ItemType type, ushort serial)
        {
            ItemBase added = player.Inventory.ServerAddItem(type, ItemAddReason.AdminCommand, serial);
            if (added == null)
                return null;

            Prepare(added);
            return Item.Get(added);
        }

        public Pickup Spawn(string id, Vector3 position, Quaternion rotation)
        {
            Definition definition = Find(id);
            if (definition == null || !CanCreate(definition.Id))
                return null;

            Pickup pickup = CreatePickup(definition, position, rotation, false);
            if (pickup != null)
                Show(pickup);
            return pickup;
        }

        public static Pickup SpawnNamed(string name, Vector3 position, Quaternion rotation)
        {
            if (Current != null && Current.Knows(name))
                return Current.Spawn(name, position, rotation);
            return ZItems.TryType(name, out ItemType type) ? Pickup.Create(type, position, rotation) : null;
        }

        private Pickup CreatePickup(Definition definition, Vector3 position, Quaternion rotation, bool distributed)
        {
            Pickup pickup = Pickup.Create(definition.Base, position, rotation, definition.Scale, false);
            if (pickup == null)
                return null;

            Claim(pickup.Serial, definition);
            if (distributed)
                (pickup.Base as IPickupDistributorTrigger)?.OnDistributed();

            LoadPickup(pickup.Base, _states[pickup.Serial]);
            return pickup;
        }

        private void Show(Pickup pickup)
        {
            pickup.Spawn();
            AttachGlow(pickup);
        }

        public void Delete(Pickup pickup)
        {
            if (!Here(pickup))
                return;

            if (_deletedFrame != Time.frameCount)
            {
                _deleted.Clear();
                _deletedFrame = Time.frameCount;
            }

            _deleted.Add(pickup.Serial);
            Forget(pickup.Serial);
            pickup.Destroy();
        }

        public static bool Here(Pickup pickup)
        {
            if (pickup == null || pickup.IsDestroyed)
                return false;
            ZCustomItems items = Current;
            return items == null || items._deletedFrame != Time.frameCount || !items._deleted.Contains(pickup.Serial);
        }

        public static string DisplayName(object what)
        {
            ZCustomItems items = Current;
            switch (what)
            {
                case Item item when item.Base != null:
                    return items?.Find(items.IdOf(item.Serial))?.Title ?? TypeName(item.Type);
                case Pickup pickup when !pickup.IsDestroyed:
                    return items?.Find(items.IdOf(pickup.Serial))?.Title ?? TypeName(pickup.Type);
                case ItemType type:
                    return TypeName(type);
                case Enum value:
                    return ZNames.Humanize(value.ToString());
                case string text:
                    return items?.Find(text)?.Title ?? (ZItems.TryType(text, out ItemType named) ? TypeName(named) : ZNames.Humanize(text.Trim()));
                default:
                    return string.Empty;
            }
        }

        private static string TypeName(ItemType type)
        {
            Dictionary<string, ZText> labels = ZRegistry.Catalog.FindEnum("ItemType")?.Labels;
            return labels != null && labels.TryGetValue(type.ToString(), out ZText label) ? label.ToString() : ZNames.Humanize(type.ToString());
        }
    }
}
