using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using LabApi.Features.Wrappers;
using MapGeneration;
using MER.Features.Objects;
using PlayerRoles.Voice.LandlinePhones;
using UnityEngine;

namespace ZamertNext
{
    public static class ZValues
    {
        public static object FromGame(object value)
        {
            switch (value)
            {
                case null:
                    return null;
                case string _:
                case bool _:
                case double _:
                case Vector3 _:
                case Color _:
                case List<object> _:
                    return value;
                case float number:
                    return Widen(number);
                case Enum _:
                    return value;
                case Player player:
                    return player.IsDestroyed ? null : player;
                case ZObject scene:
                    return scene.Exists ? scene : null;
                case Vector2 flat:
                    return new Vector3(flat.x, flat.y, 0f);
                case Quaternion rotation:
                    return rotation.eulerAngles;
                case Color32 color:
                    return (Color)color;
                case TimeSpan span:
                    return span.TotalSeconds;
                case char letter:
                    return letter.ToString();
                case DateTime moment:
                    return moment.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                case ReferenceHub hub:
                    return hub == null ? null : FromGame(Player.Get(hub));
                case ItemBase item:
                    return item == null ? null : FromGame(Item.Get(item));
                case ItemPickupBase pickup:
                    return pickup == null ? null : FromGame(Pickup.Get(pickup));
                case DoorVariant door:
                    return door == null ? null : FromGame(Door.Get(door));
                case RoomIdentifier room:
                    return room == null ? null : FromGame(Room.Get(room));
                case ZPhone phone:
                    return phone.Exists ? phone : null;
                case LandlinePhone landline:
                    return ZPhone.Of(landline);
                case SchematicObject schematic:
                    return schematic == null ? null : ZObject.Of(schematic.gameObject);
                case GameObject gameObject:
                    return gameObject == null ? null : ZObject.Of(gameObject);
                case Component component:
                    return component == null ? null : ZObject.Of(component.gameObject);
                case UnityEngine.Object unity:
                    return unity == null ? null : unity;
                case IConvertible convertible:
                    return convertible.ToDouble(CultureInfo.InvariantCulture);
                case IDictionary dictionary:
                    return ToObjects(dictionary.Keys);
                case IEnumerable sequence:
                    return ToObjects(sequence);
                default:
                    return Alive(value) ? value : null;
            }
        }

        public static double Widen(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return 0d;
            double wide = value;
            return Math.Abs(wide) < 1e7 ? Math.Round(wide, 5) : wide;
        }

        private static List<object> ToObjects(IEnumerable sequence)
        {
            List<object> list = new List<object>();
            foreach (object item in sequence)
            {
                object value = FromGame(item);
                if (value != null)
                    list.Add(value);
            }

            return list;
        }

        public static bool Alive(object value)
        {
            switch (value)
            {
                case null: return false;
                case Player player: return !player.IsDestroyed;
                case ZObject scene: return scene.Exists;
                case ZPhone phone: return phone.Exists;
                case Item item: return item.Base != null;
                case Pickup pickup: return !pickup.IsDestroyed;
                case Door door: return !door.IsDestroyed;
                case Room room: return !room.IsDestroyed;
                case AdminToy toy: return !toy.IsDestroyed;
                case Ragdoll ragdoll: return !ragdoll.IsDestroyed;
                case Structure structure: return !structure.IsDestroyed;
                case UnityEngine.Object unity: return unity != null;
                default: return true;
            }
        }

        public static bool IsNothing(object value) => !Alive(value);

        public static bool ToBool(object value)
        {
            switch (value)
            {
                case null: return false;
                case bool flag: return flag;
                case double number: return Math.Abs(number) > 1e-9;
                case string text:
                    if (ZParser.IsFalse(text) || text == "0")
                        return false;
                    return text.Length > 0;
                case List<object> list: return list.Count > 0;
                case Enum constant: return Convert.ToInt64(constant, CultureInfo.InvariantCulture) != 0L;
                default: return Alive(value);
            }
        }

        public static double ToNumber(object value)
        {
            switch (value)
            {
                case null: return 0d;
                case double number: return double.IsNaN(number) || double.IsInfinity(number) ? 0d : number;
                case bool flag: return flag ? 1d : 0d;
                case string text: return ZNames.TryNumber(text, out double parsed) ? parsed : 0d;
                case Enum constant: return Convert.ToDouble(constant, CultureInfo.InvariantCulture);
                case List<object> list: return list.Count;
                case Vector3 vector: return vector.magnitude;
                case IConvertible convertible:
                    try { return convertible.ToDouble(CultureInfo.InvariantCulture); }
                    catch (Exception) { return 0d; }
                default: return 0d;
            }
        }

        public static float ToSingle(object value)
        {
            double number = ToNumber(value);
            if (number > float.MaxValue)
                return float.MaxValue;
            return number < float.MinValue ? float.MinValue : (float)number;
        }

        public static int ToInt(object value)
        {
            double number = Math.Round(ToNumber(value), MidpointRounding.AwayFromZero);
            if (number >= int.MaxValue)
                return int.MaxValue;
            return number <= int.MinValue ? int.MinValue : (int)number;
        }

        public static string ToText(object value, string format = null)
        {
            switch (value)
            {
                case null: return string.Empty;
                case string text: return text;
                case bool flag: return flag ? ZText.Pick("yes", "evet") : ZText.Pick("no", "hayır");
                case double number: return FormatNumber(number, format);
                case Vector3 vector: return ZNames.Number(vector.x) + ", " + ZNames.Number(vector.y) + ", " + ZNames.Number(vector.z);
                case Color color: return "#" + ColorUtility.ToHtmlStringRGBA(color);
                case Player player: return player.IsDestroyed ? string.Empty : player.DisplayName ?? player.Nickname;
                case ZObject scene: return scene.Name;
                case ZPhone phone: return phone.Name;
                case Item item: return item.Type.ToString();
                case Pickup pickup: return pickup.Type.ToString();
                case Room room: return room.Name.ToString();
                case Door door: return door.DoorName.ToString();
                case List<object> list: return string.Join(", ", list.Select(x => ToText(x)));
                case IFormattable formattable when !string.IsNullOrEmpty(format):
                    try { return formattable.ToString(format, CultureInfo.InvariantCulture); }
                    catch (FormatException) { return formattable.ToString(); }
                default: return value.ToString();
            }
        }

        public static string FormatNumber(double number, string format)
        {
            if (string.IsNullOrEmpty(format))
                return ZNames.Number(number);

            if (format.IndexOf(':') >= 0 && format.Trim('h', 'm', 's', ':').Length == 0)
            {
                long total = (long)Math.Max(0d, Math.Floor(number + 1e-6));
                string[] units = format.Split(':');
                StringBuilder text = new StringBuilder();
                for (int i = 0; i < units.Length; i++)
                {
                    long value;
                    switch (units[i].Length > 0 ? units[i][0] : ' ')
                    {
                        case 'h': value = total / 3600; break;
                        case 'm': value = i == 0 ? total / 60 : total / 60 % 60; break;
                        case 's': value = total % 60; break;
                        default: continue;
                    }

                    if (text.Length > 0)
                        text.Append(':');
                    text.Append(value.ToString(units[i].Length > 1 ? "00" : "0", CultureInfo.InvariantCulture));
                }

                return text.ToString();
            }

            try { return number.ToString(format, CultureInfo.InvariantCulture); }
            catch (FormatException) { return ZNames.Number(number); }
        }

        public static Vector3 ToVector(object value)
        {
            switch (value)
            {
                case Vector3 vector: return vector;
                case null: return Vector3.zero;
                case Player player: return player.IsDestroyed ? Vector3.zero : player.Position;
                case ZObject scene: return scene.Exists ? scene.Position : Vector3.zero;
                case ZPhone phone: return phone.Position;
                case Pickup pickup: return pickup.IsDestroyed ? Vector3.zero : pickup.Position;
                case Room room: return room.IsDestroyed ? Vector3.zero : room.Position;
                case Door door: return door.IsDestroyed ? Vector3.zero : door.Position;
                case AdminToy toy: return toy.IsDestroyed ? Vector3.zero : toy.Transform.position;
                case Ragdoll ragdoll: return ragdoll.IsDestroyed ? Vector3.zero : ragdoll.Position;
                case string text: return ParseVector(text);
                case List<object> list when list.Count > 0: return ToVector(list[0]);
                default:
                    object position = ZRegistry.ReadMember(value, "Position");
                    return position is Vector3 found ? found : Vector3.zero;
            }
        }

        private static Vector3 ParseVector(string text)
        {
            string[] parts = text.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3)
                return Vector3.zero;
            return new Vector3(ToSingle(parts[0]), ToSingle(parts[1]), ToSingle(parts[2]));
        }

        public static Color ToColor(object value)
        {
            switch (value)
            {
                case Color color: return color;
                case ZColorValue literal: return new Color(literal.R, literal.G, literal.B, literal.A);
                case string text:
                    ZColorValue parsed = ZParser.ReadColor(text);
                    if (parsed != null)
                        return new Color(parsed.R, parsed.G, parsed.B, parsed.A);
                    return ColorUtility.TryParseHtmlString(text, out Color named) ? named : Color.white;
                default: return Color.white;
            }
        }

        public static List<object> ToList(object value)
        {
            switch (value)
            {
                case null: return new List<object>();
                case List<object> list: return list;
                case string text: return new List<object> { text };
                case IEnumerable sequence: return ToObjects(sequence);
                default: return Alive(value) ? new List<object> { value } : new List<object>();
            }
        }

        public static List<Player> ToPlayers(object value)
        {
            List<Player> players = new List<Player>();
            foreach (object item in ToList(value))
            {
                Player player = ToPlayer(item);
                if (player != null && !players.Contains(player))
                    players.Add(player);
            }

            return players;
        }

        public static Player ToPlayer(object value)
        {
            switch (value)
            {
                case Player player: return player.IsDestroyed ? null : player;
                case string text: return FindPlayer(text);
                case Item item: return item.Base != null ? ToPlayer(item.CurrentOwner) : null;
                case double id: return ToPlayer(Player.Get((int)id));
                case ZObject scene: return scene.Exists ? ToPlayer(Player.Get(scene.GameObject)) : null;
                case List<object> list: return list.Count > 0 ? ToPlayer(list[0]) : null;
                default: return null;
            }
        }

        public static Player FindPlayer(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            string wanted = text.Trim();
            if (int.TryParse(wanted, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
            {
                Player byId = Player.Get(id);
                if (byId != null && !byId.IsDestroyed)
                    return byId;
            }

            List<Player> all = Player.ReadyList.Where(x => x != null && !x.IsDestroyed).ToList();
            Player exact = all.FirstOrDefault(x => string.Equals(x.UserId, wanted, StringComparison.OrdinalIgnoreCase))
                ?? all.FirstOrDefault(x => ZNames.Same(x.Nickname, wanted) || ZNames.Same(x.DisplayName, wanted));
            if (exact != null)
                return exact;

            string folded = ZNames.Fold(wanted);
            List<Player> partial = all.Where(x => ZNames.Fold(x.Nickname).StartsWith(folded, StringComparison.Ordinal) || ZNames.Fold(x.DisplayName).StartsWith(folded, StringComparison.Ordinal)).ToList();
            if (partial.Count == 0)
                partial = all.Where(x => ZNames.Fold(x.Nickname).Contains(folded)).ToList();
            return partial.Count == 1 ? partial[0] : null;
        }

        public static bool Same(object a, object b)
        {
            bool noA = IsNothing(a);
            bool noB = IsNothing(b);
            if (noA || noB)
                return noA && noB;

            if (a is double x && b is double y)
                return Math.Abs(x - y) <= 1e-6 * Math.Max(1d, Math.Max(Math.Abs(x), Math.Abs(y)));
            if (a is string s && b is string t)
                return ZNames.Same(s, t);
            if (a is Enum e && b is Enum f)
                return e.Equals(f) || e.GetType() != f.GetType() && ZNames.Same(e.ToString(), f.ToString());
            if (a is Enum named && b is string name)
                return ZNames.Same(named.ToString(), name.Trim());
            if (b is Enum && a is string)
                return Same(b, a);
            if (a is Vector3 v && b is Vector3 w)
                return (v - w).sqrMagnitude < 1e-6f;
            if (a is Color c && b is Color d)
                return Mathf.Abs(c.r - d.r) + Mathf.Abs(c.g - d.g) + Mathf.Abs(c.b - d.b) + Mathf.Abs(c.a - d.a) < 0.01f;
            if (a is bool || b is bool)
                return ToBool(a) == ToBool(b);
            if (a is double || b is double)
                return (a is string || b is string || a is Enum || b is Enum) && Math.Abs(ToNumber(a) - ToNumber(b)) < 1e-6 && (!(a is string left) || ZNames.TryNumber(left, out _)) && (!(b is string right) || ZNames.TryNumber(right, out _));
            if (a is List<object> first && b is List<object> second)
                return first.Count == second.Count && !first.Where((item, i) => !Same(item, second[i])).Any();
            return a.Equals(b);
        }

        public static bool TryConvert(object value, Type wanted, out object result, out ZText problem)
        {
            problem = null;
            Type type = Nullable.GetUnderlyingType(wanted) ?? wanted;
            bool nullable = type != wanted || !type.IsValueType;

            if (value == null || IsNothing(value))
            {
                if (type == typeof(string))
                    result = string.Empty;
                else if (type == typeof(List<Player>) || type == typeof(IReadOnlyList<Player>) || type == typeof(IEnumerable<Player>))
                    result = new List<Player>();
                else if (type == typeof(List<object>))
                    result = new List<object>();
                else
                    result = nullable ? null : Activator.CreateInstance(type);
                return true;
            }

            if (type == typeof(object) || type.IsInstanceOfType(value) && type != typeof(List<object>))
            {
                result = value;
                return true;
            }

            if (type == typeof(string)) { result = ToText(value); return true; }
            if (type == typeof(bool)) { result = ToBool(value); return true; }
            if (type == typeof(float)) { result = ToSingle(value); return true; }
            if (type == typeof(double)) { result = ToNumber(value); return true; }
            if (type == typeof(int)) { result = ToInt(value); return true; }
            if (type == typeof(Vector3)) { result = ToVector(value); return true; }
            if (type == typeof(Vector2)) { Vector3 flat = ToVector(value); result = new Vector2(flat.x, flat.y); return true; }
            if (type == typeof(Quaternion)) { result = Quaternion.Euler(ToVector(value)); return true; }
            if (type == typeof(Color)) { result = ToColor(value); return true; }
            if (type == typeof(Color32)) { result = (Color32)ToColor(value); return true; }
            if (type == typeof(TimeSpan)) { result = TimeSpan.FromSeconds(Math.Min(ToNumber(value), 1e9)); return true; }
            if (type == typeof(Player)) { result = ToPlayer(value); return true; }
            if (type == typeof(List<object>)) { result = ToList(value); return true; }
            if (type.IsAssignableFrom(typeof(List<Player>)) && type != typeof(object)) { result = ToPlayers(value); return true; }

            if (type.IsEnum)
            {
                if (TryEnum(value, type, out result))
                    return true;
                problem = new ZText(ZText.F("'{0}' is not a {1}.", ToText(value), type.Name), ZText.FTr("'{0}' bir {1} değil.", ToText(value), type.Name));
                return false;
            }

            if (type.IsPrimitive)
            {
                result = Clamp(ToNumber(value), type);
                return true;
            }

            if (type == typeof(ZObject))
            {
                result = ToSceneObject(value);
                return true;
            }

            if (type == typeof(GameObject)) { result = ToSceneObject(value)?.GameObject; return true; }
            if (type == typeof(Transform)) { result = ToSceneObject(value)?.GameObject.transform; return true; }

            if (type.IsGenericType && type.GetGenericArguments().Length == 1 && typeof(IEnumerable).IsAssignableFrom(type))
                return TryConvertList(ToList(value), type, out result, out problem);
            if (type.IsArray && type.GetArrayRank() == 1)
            {
                if (!TryConvertList(ToList(value), typeof(List<>).MakeGenericType(type.GetElementType()), out object list, out problem))
                {
                    result = null;
                    return false;
                }

                IList items = (IList)list;
                Array array = Array.CreateInstance(type.GetElementType(), items.Count);
                items.CopyTo(array, 0);
                result = array;
                return true;
            }

            if (value is List<object> many && many.Count > 0 && type.IsInstanceOfType(many[0]))
            {
                result = many[0];
                return true;
            }

            result = null;
            problem = new ZText(ZText.F("A {0} cannot be used where a {1} is needed.", FriendlyName(value), type.Name),
                ZText.FTr("{0}, {1} gereken yerde kullanılamaz.", FriendlyName(value), type.Name));
            return false;
        }

        private static bool TryConvertList(List<object> items, Type type, out object result, out ZText problem)
        {
            problem = null;
            result = null;
            Type element = type.GetGenericArguments()[0];
            Type listType = typeof(List<>).MakeGenericType(element);
            if (!type.IsAssignableFrom(listType))
            {
                problem = new ZText("This list cannot be used here.", "Bu liste burada kullanılamaz.");
                return false;
            }

            IList list = (IList)Activator.CreateInstance(listType);
            foreach (object item in items)
            {
                if (!TryConvert(item, element, out object converted, out problem))
                    return false;
                if (converted != null)
                    list.Add(converted);
            }

            result = list;
            return true;
        }

        private static object Clamp(double number, Type type)
        {
            double rounded = Math.Round(number, MidpointRounding.AwayFromZero);
            if (type == typeof(byte)) return (byte)Math.Max(byte.MinValue, Math.Min(byte.MaxValue, rounded));
            if (type == typeof(sbyte)) return (sbyte)Math.Max(sbyte.MinValue, Math.Min(sbyte.MaxValue, rounded));
            if (type == typeof(short)) return (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, rounded));
            if (type == typeof(ushort)) return (ushort)Math.Max(ushort.MinValue, Math.Min(ushort.MaxValue, rounded));
            if (type == typeof(uint)) return (uint)Math.Max(uint.MinValue, Math.Min(uint.MaxValue, rounded));
            if (type == typeof(long)) return (long)Math.Max(-9e18, Math.Min(9e18, rounded));
            if (type == typeof(ulong)) return (ulong)Math.Max(0d, Math.Min(1.8e19, rounded));
            if (type == typeof(char)) return (char)Math.Max(char.MinValue, Math.Min(char.MaxValue, rounded));
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, rounded));
        }

        public static bool TryEnum(object value, Type type, out object result)
        {
            result = null;
            switch (value)
            {
                case Enum same when same.GetType() == type:
                    result = same;
                    return true;
                case Enum other:
                    return TryEnum(other.ToString(), type, out result);
                case double number:
                    result = Enum.ToObject(type, (long)number);
                    return true;
                case List<object> list:
                    ulong bits = 0;
                    foreach (object item in list)
                    {
                        if (!TryEnum(item, type, out object part))
                            return false;
                        bits |= unchecked((ulong)Convert.ToInt64(part, CultureInfo.InvariantCulture));
                    }

                    result = Enum.ToObject(type, unchecked((long)bits));
                    return true;
                case string text:
                    if (text.IndexOf(',') >= 0)
                        return TryEnum(text.Split(',').Select(x => (object)x.Trim()).ToList(), type, out result);
                    string wanted = text.Trim();
                    if (type == typeof(MapGeneration.RoomName) && ZNames.Same(wanted, "Outside"))
                        wanted = nameof(MapGeneration.RoomName.SzExterior);
                    foreach (string name in Enum.GetNames(type))
                    {
                        if (ZNames.Same(name, wanted))
                        {
                            result = Enum.Parse(type, name);
                            return true;
                        }
                    }

                    return false;
                default:
                    return false;
            }
        }

        public static ZObject ToSceneObject(object value)
        {
            switch (value)
            {
                case ZObject scene: return scene.Exists ? scene : null;
                case Player player: return player.IsDestroyed ? null : ZObject.Of(player.GameObject);
                case AdminToy toy: return toy.IsDestroyed ? null : ZObject.Of(toy.GameObject);
                case Pickup pickup: return pickup.IsDestroyed ? null : ZObject.Of(pickup.GameObject);
                case Door door: return door.IsDestroyed ? null : ZObject.Of(door.GameObject);
                case Room room: return room.IsDestroyed ? null : ZObject.Of(room.GameObject);
                case ZPhone phone: return phone.Exists ? ZObject.Of(phone.Base.gameObject) : null;
                case List<object> list: return list.Count > 0 ? ToSceneObject(list[0]) : null;
                default:
                    return ZRegistry.ReadMember(value, "GameObject") as ZObject;
            }
        }

        public static string FriendlyName(object value)
        {
            switch (value)
            {
                case null: return ZText.Pick("nothing", "hiçbir şey");
                case double _: return ZType.Number.Label();
                case bool _: return ZType.Bool.Label();
                case string _: return ZType.Text.Label();
                case Vector3 _: return ZType.Vector.Label();
                case Color _: return ZType.Color.Label();
                case List<object> _: return ZText.Pick("list", "liste");
                case Player _: return ZType.Player.Label();
                case ZObject _: return ZType.SceneObject.Label();
                case ZPhone _: return ZType.Object(ZType.PhoneName).Label();
                default: return value.GetType().Name;
            }
        }
    }
}
