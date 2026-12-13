using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdminToys;
using InventorySystem.Items.Pickups;
using LabApi.Features.Wrappers;
using Mirror;
using ProjectMER.Features.Objects;
using UnityEngine;
using LightSourceToy = AdminToys.LightSourceToy;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;
using TextToy = AdminToys.TextToy;

namespace ZamertNext
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Enum)]
    public sealed class ZHelpAttribute : Attribute
    {
        public ZHelpAttribute(string help, string helpTr)
        {
            Help = help;
            HelpTr = helpTr;
        }

        public string Help { get; }
        public string HelpTr { get; }

        public string Name { get; set; }
    }

    [ZHelp("An object of a schematic, or the object of a player, item or door.", "Bir schematic objesi ya da bir oyuncunun, eşyanın, kapının objesi.")]
    public sealed class ZObject : IEquatable<ZObject>
    {
        private ZObject(GameObject gameObject)
        {
            GameObject = gameObject;
        }

        public static ZObject Of(GameObject gameObject) => gameObject == null ? null : new ZObject(gameObject);

        public static ZObject Of(Transform transform) => transform == null ? null : new ZObject(transform.gameObject);

        public static ZObject Of(Component component) => component == null ? null : new ZObject(component.gameObject);

        public GameObject GameObject { get; }

        public Transform Transform => GameObject.transform;

        [ZHelp("False once the object has been removed.", "Obje silindiyse hayır olur.")]
        public bool Exists => GameObject != null;

        [ZHelp("Name in the Unity hierarchy.", "Unity hiyerarşisindeki adı.")]
        public string Name => Exists ? GameObject.name : string.Empty;

        [ZHelp("Position in the world.", "Dünyadaki konumu.")]
        public Vector3 Position
        {
            get => Exists ? Transform.position : Vector3.zero;
            set
            {
                if (!Exists)
                    return;
                Transform.position = value;
                Moved();
            }
        }

        [ZHelp("Position relative to the parent object.", "Üst objeye göre konumu.")]
        public Vector3 LocalPosition
        {
            get => Exists ? Transform.localPosition : Vector3.zero;
            set
            {
                if (!Exists)
                    return;
                Transform.localPosition = value;
                Moved();
            }
        }

        [ZHelp("Rotation in degrees.", "Derece olarak dönüşü.")]
        public Vector3 Rotation
        {
            get => Exists ? Transform.eulerAngles : Vector3.zero;
            set
            {
                if (!Exists)
                    return;
                Transform.eulerAngles = value;
                Moved();
            }
        }

        [ZHelp("Rotation relative to the parent object, in degrees.", "Üst objeye göre dönüşü, derece.")]
        public Vector3 LocalRotation
        {
            get => Exists ? Transform.localEulerAngles : Vector3.zero;
            set
            {
                if (!Exists)
                    return;
                Transform.localEulerAngles = value;
                Moved();
            }
        }

        [ZHelp("Size relative to the parent object.", "Üst objeye göre boyutu.")]
        public Vector3 Scale
        {
            get => Exists ? Transform.localScale : Vector3.one;
            set
            {
                if (!Exists)
                    return;
                Transform.localScale = value;
                Moved();
            }
        }

        [ZHelp("The direction the front of the object points to.", "Objenin ön yüzünün baktığı yön.")]
        public Vector3 Forward => Exists ? Transform.forward : Vector3.forward;

        [ZHelp("Upwards as seen by the object.", "Objeye göre yukarı yönü.")]
        public Vector3 Up => Exists ? Transform.up : Vector3.up;

        [ZHelp("Sideways as seen by the object.", "Objeye göre sağ yönü.")]
        public Vector3 Right => Exists ? Transform.right : Vector3.right;

        [ZHelp("Whether players can see it. Hiding also hides its children.", "Oyuncular görebiliyor mu. Gizlemek altındakileri de gizler.")]
        public bool Visible
        {
            get => Exists && ZVisibility.IsVisible(GameObject);
            set
            {
                if (Exists)
                    ZVisibility.Set(GameObject, value);
            }
        }

        [ZHelp("Whether players bump into it.", "Oyuncular ona çarpar mı.")]
        public bool Solid
        {
            get => Exists && GameObject.TryGetComponent(out PrimitiveObjectToy toy) && toy.PrimitiveFlags.HasFlag(PrimitiveFlags.Collidable);
            set
            {
                if (!Exists)
                    return;
                foreach (PrimitiveObjectToy toy in GameObject.GetComponentsInChildren<PrimitiveObjectToy>(true))
                    if (ZVisibility.HasShape(toy))
                        ZVisibility.SetSolid(toy, value);
            }
        }

        [ZHelp("Colour of a primitive or a light. Setting it on a group paints everything inside.", "Bir şeklin ya da ışığın rengi. Grupta kullanılırsa içindeki her şeyi boyar.")]
        public Color Color
        {
            get
            {
                if (!Exists)
                    return Color.white;
                if (GameObject.TryGetComponent(out LightSourceToy light))
                    return light.LightColor;
                PrimitiveObjectToy toy = GameObject.GetComponentsInChildren<PrimitiveObjectToy>(true).FirstOrDefault(ZVisibility.HasShape);
                return toy != null ? toy.MaterialColor : Color.white;
            }
            set
            {
                if (!Exists)
                    return;
                if (GameObject.TryGetComponent(out LightSourceToy own))
                {
                    own.NetworkLightColor = value;
                    return;
                }

                if (GameObject.TryGetComponent(out PrimitiveObjectToy self) && ZVisibility.HasShape(self))
                {
                    self.NetworkMaterialColor = value;
                    return;
                }

                foreach (PrimitiveObjectToy toy in GameObject.GetComponentsInChildren<PrimitiveObjectToy>(true))
                    if (ZVisibility.HasShape(toy))
                        toy.NetworkMaterialColor = value;
            }
        }

        [ZHelp("Brightness of a light. 0 turns it off.", "Işığın parlaklığı. 0 kapatır.")]
        public float Intensity
        {
            get => Exists && GameObject.TryGetComponent(out LightSourceToy light) ? light.LightIntensity : 0f;
            set
            {
                if (!Exists)
                    return;
                foreach (LightSourceToy light in GameObject.GetComponentsInChildren<LightSourceToy>(true))
                    light.NetworkLightIntensity = Mathf.Max(0f, value);
            }
        }

        [ZHelp("How far a light reaches, in metres.", "Işığın ulaştığı mesafe, metre.")]
        public float Range
        {
            get => Exists && GameObject.TryGetComponent(out LightSourceToy light) ? light.LightRange : 0f;
            set
            {
                if (!Exists)
                    return;
                foreach (LightSourceToy light in GameObject.GetComponentsInChildren<LightSourceToy>(true))
                    light.NetworkLightRange = Mathf.Max(0f, value);
            }
        }

        [ZHelp("Text of a Text object.", "Text objesinin yazısı.")]
        public string Text
        {
            get => Exists && GameObject.TryGetComponent(out TextToy toy) ? toy.TextFormat ?? string.Empty : string.Empty;
            set
            {
                if (!Exists)
                    return;
                foreach (TextToy toy in GameObject.GetComponentsInChildren<TextToy>(true))
                    toy.TextFormat = value ?? string.Empty;
            }
        }

        [ZHelp("The object above it in the hierarchy.", "Hiyerarşide üstündeki obje.")]
        public ZObject Parent => Exists ? Of(Transform.parent) : null;

        [ZHelp("The objects directly below it.", "Hemen altındaki objeler.")]
        public List<ZObject> Children
        {
            get
            {
                List<ZObject> children = new List<ZObject>();
                if (Exists)
                    foreach (Transform child in Transform)
                        children.Add(Of(child));
                return children;
            }
        }

        [ZHelp("The schematic it belongs to.", "Ait olduğu schematic.")]
        public ZObject Schematic
        {
            get
            {
                SchematicObject schematic = SchematicObject;
                return schematic != null ? Of(schematic.gameObject) : null;
            }
        }

        [ZHelp("Name of the schematic it belongs to.", "Ait olduğu schematic'in adı.")]
        public string SchematicName => SchematicObject != null ? SchematicObject.Name ?? string.Empty : string.Empty;

        [ZHelp("The player it belongs to, if any.", "Varsa ait olduğu oyuncu.")]
        public Player Player => Exists ? Player.Get(ReferenceHub.TryGetHub(GameObject, out ReferenceHub hub) ? hub : null) : null;

        [ZHelp("The room it is in.", "İçinde bulunduğu oda.")]
        public Room Room => Exists && Room.TryGetRoomAtPosition(Position, out Room room) ? room : null;

        internal SchematicObject SchematicObject => Exists ? GameObject.GetComponentInParent<SchematicObject>() : null;

        internal Bounds Bounds
        {
            get
            {
                Bounds bounds = new Bounds(Position, Vector3.zero);
                bool any = false;
                foreach (Collider collider in GameObject.GetComponentsInChildren<Collider>())
                {
                    if (!collider.enabled || collider.isTrigger)
                        continue;
                    if (any)
                        bounds.Encapsulate(collider.bounds);
                    else
                        bounds = collider.bounds;
                    any = true;
                }

                if (any)
                    return bounds;

                foreach (PrimitiveObjectToy toy in GameObject.GetComponentsInChildren<PrimitiveObjectToy>(true))
                {
                    if (!ZVisibility.HasShape(toy))
                        continue;
                    Bounds own = new Bounds(toy.transform.position, Vector3.zero);
                    for (int corner = 0; corner < 8; corner++)
                    {
                        Vector3 local = new Vector3((corner & 1) == 0 ? -0.5f : 0.5f, (corner & 2) == 0 ? -0.5f : 0.5f, (corner & 4) == 0 ? -0.5f : 0.5f);
                        own.Encapsulate(toy.transform.TransformPoint(local));
                    }

                    if (any)
                        bounds.Encapsulate(own);
                    else
                        bounds = own;
                    any = true;
                }

                return bounds;
            }
        }

        internal void Moved()
        {
            if (GameObject.TryGetComponent(out AdminToyBase toy))
            {
                if (toy.IsStatic)
                    toy.NetworkIsStatic = false;
                return;
            }

            if (GameObject.TryGetComponent(out ItemPickupBase pickup))
            {
                pickup.Position = Transform.position;
                pickup.Rotation = Transform.rotation;
                return;
            }

            if (ReferenceHub.TryGetHub(GameObject, out ReferenceHub hub))
            {
                Player player = Player.Get(hub);
                if (player != null)
                    player.Position = Transform.position;
                return;
            }

            if (NetworkServer.active && GameObject.TryGetComponent(out NetworkIdentity identity) && identity.netId != 0)
            {
                NetworkServer.UnSpawn(GameObject);
                GameObject.SetActive(true);
                NetworkServer.Spawn(GameObject);
            }
        }

        public bool Equals(ZObject other) => !(other is null) && ReferenceEquals(GameObject, other.GameObject);

        public override bool Equals(object obj) => obj is ZObject other && Equals(other);

        public override int GetHashCode() => GameObject is null ? 0 : GameObject.GetHashCode();

        public override string ToString() => Name;
    }

    public sealed class ZVisibility : MonoBehaviour
    {
        private bool _hidden;
        private PrimitiveFlags _flags;
        private float _intensity;
        private string _text;

        public static bool HasShape(PrimitiveObjectToy toy)
        {
            if (toy == null)
                return false;
            return toy.PrimitiveFlags != PrimitiveFlags.None || toy.TryGetComponent(out ZVisibility memory) && memory._hidden && memory._flags != PrimitiveFlags.None;
        }

        public static void SetSolid(PrimitiveObjectToy toy, bool solid)
        {
            if (toy.TryGetComponent(out ZVisibility memory) && memory._hidden)
                memory._flags = Change(memory._flags, solid);
            else
                toy.NetworkPrimitiveFlags = Change(toy.PrimitiveFlags, solid);
        }

        private static PrimitiveFlags Change(PrimitiveFlags flags, bool solid)
        {
            return solid ? flags | PrimitiveFlags.Collidable : flags & ~PrimitiveFlags.Collidable;
        }

        public static bool IsVisible(GameObject target)
        {
            foreach (ZVisibility memory in target.GetComponentsInChildren<ZVisibility>(true))
                if (memory._hidden)
                    return false;
            return true;
        }

        public static void Set(GameObject target, bool visible)
        {
            foreach (AdminToyBase toy in target.GetComponentsInChildren<AdminToyBase>(true))
            {
                if (!(toy is PrimitiveObjectToy) && !(toy is LightSourceToy) && !(toy is TextToy))
                    continue;

                ZVisibility memory = toy.GetComponent<ZVisibility>();
                if (visible && (memory == null || !memory._hidden))
                    continue;
                if (!visible && memory != null && memory._hidden)
                    continue;

                if (memory == null)
                    memory = toy.gameObject.AddComponent<ZVisibility>();
                if (visible)
                    memory.Show(toy);
                else
                    memory.Hide(toy);
            }
        }

        private void Hide(AdminToyBase toy)
        {
            _hidden = true;
            switch (toy)
            {
                case PrimitiveObjectToy primitive:
                    _flags = primitive.PrimitiveFlags;
                    primitive.NetworkPrimitiveFlags = PrimitiveFlags.None;
                    break;
                case LightSourceToy light:
                    _intensity = light.LightIntensity;
                    light.NetworkLightIntensity = 0f;
                    break;
                case TextToy text:
                    _text = text.TextFormat;
                    text.TextFormat = string.Empty;
                    break;
            }
        }

        private void Show(AdminToyBase toy)
        {
            _hidden = false;
            switch (toy)
            {
                case PrimitiveObjectToy primitive:
                    primitive.NetworkPrimitiveFlags = _flags;
                    break;
                case LightSourceToy light:
                    light.NetworkLightIntensity = _intensity;
                    break;
                case TextToy text:
                    text.TextFormat = _text;
                    break;
            }
        }
    }

    public static class ZObjectFinder
    {
        private static readonly FieldInfo ObjectFromId = typeof(SchematicObject).GetField("ObjectFromId", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static Transform Find(SchematicObject schematic, ZObjectRef reference)
        {
            if (schematic == null || reference == null)
                return null;
            if (reference.IsEmpty)
                return schematic.transform;

            string[] names = SplitPath(reference.Path);
            if (reference.Id != 0 && ObjectFromId?.GetValue(schematic) is Dictionary<int, Transform> ids && ids.TryGetValue(reference.Id, out Transform byId))
            {
                if (byId == null)
                    return null;
                if (names.Length == 0 || byId == schematic.transform || ZNames.Same(byId.name, WithoutOrdinal(names[names.Length - 1], out _)))
                    return byId;
            }

            return names.Length == 0 ? null : FindPath(schematic.transform, names);
        }

        private static Transform FindPath(Transform root, string[] names)
        {
            Transform current = root;
            foreach (string part in names)
            {
                string name = WithoutOrdinal(part, out int ordinal);
                Transform next = null;
                int seen = 0;
                foreach (Transform child in current)
                {
                    if (!string.Equals(child.name, name, StringComparison.Ordinal))
                        continue;
                    if (seen++ == ordinal)
                    {
                        next = child;
                        break;
                    }
                }

                if (next == null)
                    return null;
                current = next;
            }

            return current;
        }

        private static string WithoutOrdinal(string part, out int ordinal)
        {
            ordinal = 0;
            int hash = part.LastIndexOf('#');
            if (hash <= 0 || !int.TryParse(part.Substring(hash + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int parsed))
                return part;
            ordinal = parsed;
            return part.Substring(0, hash);
        }

        public static string[] SplitPath(string path)
        {
            return string.IsNullOrEmpty(path) ? new string[0] : ZAMERT.ZAMERTEventHandlers.SplitEscapedNamePath(path) ?? new string[0];
        }
    }
}
