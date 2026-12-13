using InventorySystem.Items;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using RelativePositioning;
using System.Collections.Generic;
using System.Linq;
using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext
{
    public static class ZItems
    {
        public interface ICustomItems
        {
            bool Knows(string id);

            IEnumerable<string> Ids { get; }

            Item Give(Player player, string id);

            Pickup Spawn(string id, Vector3 position, Quaternion rotation);

            string IdOf(ushort serial);
        }

        public static ICustomItems Custom { get; set; }

        public static bool TryType(string name, out ItemType type)
        {
            type = ItemType.None;
            if (!ZValues.TryEnum(name ?? string.Empty, typeof(ItemType), out object value))
                return false;
            type = (ItemType)value;
            return type != ItemType.None;
        }

        public static bool Exists(string name) => Custom != null && Custom.Knows(name) || TryType(name, out _);

        public static Item Give(Player player, string name)
        {
            if (player == null || player.IsDestroyed || !player.IsAlive)
                return null;
            if (Custom != null && Custom.Knows(name))
                return Custom.Give(player, name);
            if (!TryType(name, out ItemType type))
                return null;
            if (IsAmmo(type))
            {
                player.AddAmmo(type, AmmoBox(type));
                return null;
            }

            return player.IsInventoryFull ? null : player.AddItem(type);
        }

        public static Pickup Spawn(string name, Vector3 position, Quaternion rotation)
        {
            if (new RelativePosition(position).OutOfRange)
                ZLog.Problem(null, new ZPlace { Label = name }, ZText.Pick("An item was placed too far from the facility, where the game removes it. Add a Waypoint (ProjectMER) to that area.",
                    "Bir eşya tesisten çok uzağa konuldu; oyun orada onu siler. O bölgeye bir Waypoint (ProjectMER) ekle."));

            if (Custom != null && Custom.Knows(name))
                return Custom.Spawn(name, position, rotation);
            if (!TryType(name, out ItemType type))
                return null;
            Pickup pickup = Pickup.Create(type, position, rotation);
            pickup?.Spawn();
            return pickup;
        }

        public static string NameOf(object itemOrPickup)
        {
            switch (itemOrPickup)
            {
                case Item item when item.Base != null: return Custom?.IdOf(item.Serial) ?? item.Type.ToString();
                case Pickup pickup when !pickup.IsDestroyed: return Custom?.IdOf(pickup.Serial) ?? pickup.Type.ToString();
                default: return string.Empty;
            }
        }

        public static bool Matches(object itemOrPickup, string name) => !string.IsNullOrEmpty(name) && ZNames.Same(NameOf(itemOrPickup), name.Trim());

        public static bool IsAmmo(ItemType type)
        {
            return type == ItemType.Ammo12gauge || type == ItemType.Ammo556x45 || type == ItemType.Ammo44cal || type == ItemType.Ammo762x39 || type == ItemType.Ammo9x19;
        }

        private static ushort AmmoBox(ItemType type)
        {
            switch (type)
            {
                case ItemType.Ammo12gauge: return 14;
                case ItemType.Ammo44cal: return 12;
                default: return 30;
            }
        }
    }

    public static class ZPlayers
    {
        public static Func<Player, bool> NpcCheck { get; set; }

        public static bool IsNpc(Player player) => player != null && NpcCheck != null && NpcCheck(player);

        public static List<Player> All()
        {
            List<Player> players = new List<Player>();
            foreach (Player player in Player.ReadyList)
                if (player != null && !player.IsDestroyed && !player.IsHost && !IsNpc(player))
                    players.Add(player);
            return players;
        }
    }

    public static class ZRoles
    {
        public interface ICustomRoles
        {
            bool Knows(string id);

            IEnumerable<string> Ids { get; }

            bool Assign(Player player, string id);

            void Remove(Player player);

            string IdOf(Player player);
        }

        public static ICustomRoles Custom { get; set; }

        public static bool Assign(Player player, string name, bool moveToSpawn = true, bool giveItems = true)
        {
            if (player == null || player.IsDestroyed)
                return false;
            if (Custom != null && Custom.Knows(name))
                return Custom.Assign(player, name);
            if (!ZValues.TryEnum(name ?? string.Empty, typeof(RoleTypeId), out object role))
                return false;

            RoleSpawnFlags flags = RoleSpawnFlags.None;
            if (moveToSpawn)
                flags |= RoleSpawnFlags.UseSpawnpoint;
            if (giveItems)
                flags |= RoleSpawnFlags.AssignInventory;
            player.SetRole((RoleTypeId)role, RoleChangeReason.RemoteAdmin, flags);
            return true;
        }

        public static string NameOf(Player player)
        {
            if (player == null || player.IsDestroyed)
                return string.Empty;
            return Custom?.IdOf(player) ?? player.Role.ToString();
        }
    }

    public static class ZPlaces
    {
        public static bool TryFind(ZProject project, ZSpawnDef spawn, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (spawn == null)
                return false;

            switch ((spawn.Where ?? string.Empty).ToLowerInvariant())
            {
                case "point":
                    return TryPoint(project, spawn.Target, out position, out rotation);
                case "room":
                    return TryRoom(FindRoom(spawn.Target), spawn.Offset, out position, out rotation);
                case "zone":
                    return ZValues.TryEnum(spawn.Target ?? string.Empty, typeof(FacilityZone), out object zone)
                        && TryRoom(RandomRoom((FacilityZone)zone), spawn.Offset, out position, out rotation);
                default:
                    return false;
            }
        }

        public static bool TryPoint(ZProject project, string id, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            ZPointDef point = project?.Bundle.Points.FirstOrDefault(x => ZNames.Same(x.Id, id));
            return point != null && TryPoint(project, point, out position, out rotation);
        }

        public static bool TryPoint(ZProject project, ZPointDef point, out Vector3 position, out Quaternion rotation)
        {
            position = ToVector(point.Position);
            rotation = Quaternion.Euler(ToVector(point.Rotation));
            if (point.Object != null)
            {
                ZObject target = project.FindObject(point.Object);
                if (target == null)
                    return false;
                position = target.Transform.TransformPoint(position);
                rotation = target.Transform.rotation * rotation;
                return true;
            }

            if (string.IsNullOrEmpty(point.Room))
                return true;

            Room room = FindRoom(point.Room);
            if (room == null)
                return false;
            position = room.Transform.TransformPoint(position);
            rotation = room.Rotation * rotation;
            return true;
        }

        private static bool TryRoom(Room room, ZVec offset, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (room == null || room.IsDestroyed)
                return false;

            position = room.Transform.TransformPoint(offset == null ? Vector3.up : ToVector(offset));
            rotation = room.Rotation;
            return true;
        }

        public static Room FindRoom(string name)
        {
            if (!ZValues.TryEnum(name ?? string.Empty, typeof(RoomName), out object value))
                return null;
            List<Room> rooms = Room.List.Where(x => x != null && !x.IsDestroyed && x.Name == (RoomName)value).ToList();
            return rooms.Count == 0 ? null : rooms[Random.Range(0, rooms.Count)];
        }

        public static Room RandomRoom(FacilityZone zone)
        {
            List<Room> rooms = Room.List.Where(x => x != null && !x.IsDestroyed && x.Zone == zone).ToList();
            return rooms.Count == 0 ? null : rooms[Random.Range(0, rooms.Count)];
        }

        public static Vector3 ToVector(ZVec vector) => vector == null ? Vector3.zero : new Vector3(vector.X, vector.Y, vector.Z);
    }

    public static class ZScreen
    {
        public static Action<Player, string, float> HintHandler { get; set; }

        public static void Hint(Player player, string text, float seconds)
        {
            if (player == null || player.IsDestroyed || string.IsNullOrEmpty(text))
                return;
            if (HintHandler != null)
                HintHandler(player, text, seconds);
            else
                player.SendHint(text, Mathf.Max(0.1f, seconds));
        }
    }
}
