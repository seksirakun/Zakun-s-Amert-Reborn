using System;

namespace ZamertNext
{
    public enum ZKind
    {
        Any,
        Nothing,
        Number,
        Bool,
        Text,
        Vector,
        Color,
        Enum,
        Object,
        List,
    }

    public sealed class ZType : IEquatable<ZType>
    {
        public static readonly ZType Any = new ZType(ZKind.Any, null, null);
        public static readonly ZType Nothing = new ZType(ZKind.Nothing, null, null);
        public static readonly ZType Number = new ZType(ZKind.Number, null, null);
        public static readonly ZType Bool = new ZType(ZKind.Bool, null, null);
        public static readonly ZType Text = new ZType(ZKind.Text, null, null);
        public static readonly ZType Vector = new ZType(ZKind.Vector, null, null);
        public static readonly ZType Color = new ZType(ZKind.Color, null, null);

        public const string PlayerName = "Player";
        public const string SceneObjectName = "SceneObject";
        public const string PhoneName = "Phone";

        public static readonly ZType Player = Object(PlayerName);
        public static readonly ZType Players = List(Player);
        public static readonly ZType SceneObject = Object(SceneObjectName);

        private ZType(ZKind kind, string name, ZType element)
        {
            Kind = kind;
            Name = name;
            Element = element;
        }

        public ZKind Kind { get; }

        public string Name { get; }

        public ZType Element { get; }

        public bool IsList => Kind == ZKind.List;
        public bool IsEnum => Kind == ZKind.Enum;
        public bool IsObject => Kind == ZKind.Object;
        public bool IsAny => Kind == ZKind.Any;

        public static ZType Enum(string name) => new ZType(ZKind.Enum, name, null);

        public static ZType Object(string name) => new ZType(ZKind.Object, name, null);

        public static ZType List(ZType element) => new ZType(ZKind.List, null, element ?? Any);

        public static ZType Parse(string text) => Parse(text, 0);

        private static ZType Parse(string text, int depth)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Any;

            string value = text.Trim();
            if (value.StartsWith("list:", StringComparison.OrdinalIgnoreCase))
                return List(depth < 16 ? Parse(value.Substring(5), depth + 1) : Any);
            if (value.StartsWith("enum:", StringComparison.OrdinalIgnoreCase))
                return Enum(value.Substring(5).Trim());

            switch (value.ToLowerInvariant())
            {
                case "any": return Any;
                case "nothing": return Nothing;
                case "number": return Number;
                case "bool": return Bool;
                case "text": return Text;
                case "vector": return Vector;
                case "color": return Color;
                case "list": return List(Any);
                case "player": return Player;
                case "sceneobject": return SceneObject;
                default: return Object(value);
            }
        }

        internal static ZText NounOfEnum(string name)
        {
            switch (name)
            {
                case "RoleTypeId": return new ZText("role", "rol");
                case "ItemType": return new ZText("item", "eşya");
                case "Team": return new ZText("team", "takım");
                case "RoomName": return new ZText("room", "oda");
                case "FacilityZone": return new ZText("facility area", "tesis bölümü");
                case "DoorPermissionFlags": return new ZText("door permission", "kapı yetkisi");
                case "Scp914KnobSetting": return new ZText("914 setting", "914 ayarı");
                default: return new ZText(name, name);
            }
        }

        public override string ToString()
        {
            switch (Kind)
            {
                case ZKind.Enum: return "enum:" + Name;
                case ZKind.Object: return Name;
                case ZKind.List: return "list:" + Element;
                default: return Kind.ToString().ToLowerInvariant();
            }
        }

        public string Label()
        {
            switch (Kind)
            {
                case ZKind.Any: return ZText.Pick("any value", "herhangi bir değer");
                case ZKind.Nothing: return ZText.Pick("nothing", "hiçbir şey");
                case ZKind.Number: return ZText.Pick("number", "sayı");
                case ZKind.Bool: return ZText.Pick("yes/no", "evet/hayır");
                case ZKind.Text: return ZText.Pick("text", "yazı");
                case ZKind.Vector: return ZText.Pick("position", "konum");
                case ZKind.Color: return ZText.Pick("colour", "renk");
                case ZKind.Enum:
                    switch (Name)
                    {
                        case "RoleTypeId": return ZText.Pick("role", "rol");
                        case "ItemType": return ZText.Pick("kind of item", "eşya türü");
                        case "Team": return ZText.Pick("team", "takım");
                        case "RoomName": return ZText.Pick("room name", "oda adı");
                        case "FacilityZone": return ZText.Pick("facility area", "tesis bölümü");
                        case "DoorPermissionFlags": return ZText.Pick("door permission", "kapı yetkisi");
                        default: return Name;
                    }

                case ZKind.List: return ZText.Pick("list of ", "liste: ") + Element.Label();
                default:
                    switch (Name)
                    {
                        case PlayerName: return ZText.Pick("player", "oyuncu");
                        case SceneObjectName: return ZText.Pick("map object", "harita objesi");
                        case PhoneName: return ZText.Pick("phone", "telefon");
                        case "Item": return ZText.Pick("item", "eşya");
                        case "Pickup": return ZText.Pick("item on the ground", "yerdeki eşya");
                        case "Door": return ZText.Pick("door", "kapı");
                        case "Room": return ZText.Pick("room", "oda");
                        case "Elevator": return ZText.Pick("elevator", "asansör");
                        default: return Name;
                    }
            }
        }

        public bool Equals(ZType other)
        {
            if (other is null || other.Kind != Kind)
                return false;
            if (Kind == ZKind.List)
                return Element.Equals(other.Element);
            return string.Equals(Name, other.Name, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is ZType other && Equals(other);

        public override int GetHashCode()
        {
            int hash = (int)Kind * 397;
            if (Name != null)
                hash ^= StringComparer.Ordinal.GetHashCode(Name);
            if (Element != null)
                hash ^= Element.GetHashCode() * 31;
            return hash;
        }

        public static bool operator ==(ZType a, ZType b) => a is null ? b is null : a.Equals(b);

        public static bool operator !=(ZType a, ZType b) => !(a == b);
    }
}
