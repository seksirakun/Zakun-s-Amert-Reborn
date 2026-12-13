using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InventorySystem.Items.Pickups;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using MapGeneration.Distributors;
using UnityEngine;
using Locker = LabApi.Features.Wrappers.Locker;
using LockerChamber = LabApi.Features.Wrappers.LockerChamber;
using Random = UnityEngine.Random;

namespace ZamertNext.Features
{
    public sealed partial class ZCustomItems
    {
        private const float FillSeconds = 15f;

        private static readonly FieldInfo DistributorPlaced = typeof(SpawnablesDistributorBase).GetField("_placed", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly HashSet<object> _spawned = new HashSet<object>();
        private readonly Dictionary<uint, int> _spawnNumbers = new Dictionary<uint, int>();
        private int _spawnNumber;

        private void SpawnWhenFilled(ZProject project, float until)
        {
            if (!project.Running)
                return;

            if (Time.time < until && !MapFilled())
            {
                ZNextgen.Later(0.2f, () => SpawnWhenFilled(project, until));
                return;
            }

            SpawnFor(project);
        }

        private static bool MapFilled()
        {
            foreach (SpawnablesDistributorBase distributor in UnityEngine.Object.FindObjectsByType<SpawnablesDistributorBase>(FindObjectsSortMode.None))
                if (DistributorPlaced?.GetValue(distributor) is bool placed && !placed)
                    return false;
            return true;
        }

        private void SpawnFor(ZProject project)
        {
            object key = project.IsPackage ? (object)("package:" + project.Name) : project.Schematic;
            if (!_spawned.Add(key))
                return;

            foreach (Definition definition in _definitions.Values.Where(x => x.Project == project).ToList())
            {
                foreach (ZSpawnDef spawn in definition.Def.Spawns)
                {
                    try
                    {
                        Place(project, definition, spawn);
                    }
                    catch (Exception error)
                    {
                        Fail(error);
                    }
                }
            }
        }

        private static bool Roll(ZSpawnDef spawn) => spawn.Chance >= 100f || Random.value * 100f < spawn.Chance;

        private void Place(ZProject project, Definition definition, ZSpawnDef spawn)
        {
            string where = (spawn?.Where ?? string.Empty).ToLowerInvariant();

            if (where == "role" || spawn == null || !Roll(spawn))
                return;

            int count = Mathf.Clamp(spawn.Count, 1, 100);
            switch (where)
            {
                case "pickup":
                    Replace(definition, spawn, count);
                    break;
                case "locker":
                    for (int i = 0; i < count && CanCreate(definition.Id); i++)
                    {
                        LockerChamber chamber = ChambersFor(definition.Base, spawn.Target, null, 0f).FirstOrDefault();
                        if (chamber == null || PlaceInChamber(definition.Id, chamber) == null)
                            break;
                    }

                    break;
                default:
                    for (int i = 0; i < count && CanCreate(definition.Id); i++)
                    {
                        if (!ZPlaces.TryFind(project, spawn, out Vector3 position, out Quaternion rotation))
                            break;
                        Spawn(definition.Id, position, rotation);
                    }

                    break;
            }
        }

        private void Replace(Definition definition, ZSpawnDef spawn, int count)
        {
            if (!ZItems.TryType(spawn.Target, out ItemType type))
                return;

            List<Pickup> candidates = Pickup.List.Where(x => Here(x) && x.Type == type && !x.IsInUse && !_states.ContainsKey(x.Serial)).ToList();
            int replaced = 0;
            foreach (Pickup old in candidates.OrderBy(x => Random.value))
            {
                if (replaced >= count || !CanCreate(definition.Id))
                    break;
                if (!Roll(spawn))
                    continue;
                if (!Swap(definition, old))
                    break;
                replaced++;
            }
        }

        private bool Swap(Definition definition, Pickup old)
        {
            Pickup made = CreatePickup(definition, old.Position, old.Rotation, false);
            if (made == null)
                return false;

            made.IsLocked = old.IsLocked;
            made.Transform.SetParent(old.Transform.parent, true);
            LockerChamber chamber = Locker.List.SelectMany(x => x.Chambers).FirstOrDefault(x => x.Base != null && x.Base.Content.Contains(old.Base));
            if (chamber != null)
            {
                chamber.Base.Content.Remove(old.Base);
                chamber.Base.ToBeSpawned.Remove(old.Base);
                chamber.Base.Content.Add(made.Base);
            }

            Rigidbody before = old.Rigidbody;
            Rigidbody after = made.Rigidbody;
            if (before != null && after != null && before.isKinematic)
            {
                after.isKinematic = true;
                if (SpawnablesDistributorBase.BodiesToUnfreeze.Contains(before))
                    SpawnablesDistributorBase.BodiesToUnfreeze.Add(after);
            }

            Delete(old);
            Show(made);
            return true;
        }

        public List<LockerChamber> ChambersFor(ItemType type, string kind, Vector3? near, float within)
        {
            IEnumerable<Locker> lockers = Locker.List.Where(x => x != null && !x.IsDestroyed);
            if (!string.IsNullOrWhiteSpace(kind))
            {
                string wanted = kind.Trim();
                lockers = lockers.Where(x => x.GetType().Name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0
                    || x.GameObject.name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            if (near.HasValue && within > 0f)
            {
                Vector3 origin = near.Value;
                lockers = lockers.Where(x => (x.Position - origin).sqrMagnitude <= within * within);
            }

            return lockers.SelectMany(x => x.Chambers)
                .Where(x => x != null && x.Base != null && x.Base.Spawnpoint != null)
                .OrderBy(x => x.AcceptableItems == null || x.AcceptableItems.Length == 0 || x.AcceptableItems.Contains(type) ? 0 : 1)
                .ThenBy(x => near.HasValue ? (x.Locker.Position - near.Value).sqrMagnitude : 0f)
                .ThenBy(x => x.Base.Content.Any(y => y != null) ? 1 : 0)
                .ThenBy(x => Random.value)
                .ToList();
        }

        public Pickup PlaceInChamber(string name, LockerChamber chamber)
        {
            if (chamber == null || chamber.Base == null || chamber.Base.Spawnpoint == null)
                return null;

            Transform point = chamber.Base.Spawnpoint;
            Definition definition = Find(name);
            Pickup pickup = null;
            if (definition != null)
            {
                if (CanCreate(definition.Id))
                    pickup = CreatePickup(definition, point.position, point.rotation, true);
            }
            else if (ZItems.TryType(name, out ItemType type) && !ZItems.IsAmmo(type))
            {
                pickup = Pickup.Create(type, point.position, point.rotation, Vector3.one, false);
                (pickup?.Base as IPickupDistributorTrigger)?.OnDistributed();
            }

            if (pickup == null)
                return null;

            pickup.Transform.SetParent(point);
            if (pickup.Rigidbody != null)
                pickup.Rigidbody.isKinematic = true;
            if (!chamber.IsOpen)
            {
                pickup.IsLocked = true;

                if (chamber.Base.WasEverOpened)
                    chamber.Base.ToBeSpawned.Clear();
                chamber.Base.WasEverOpened = false;
            }

            chamber.Base.Content.Add(pickup.Base);
            Show(pickup);
            return pickup;
        }

        private void OnSpawned(PlayerSpawnedEventArgs ev)
        {
            try
            {
                Player player = ev.Player;
                if (player == null || ZPlayers.IsNpc(player) || !_definitions.Values.Any(x => x.Def.Spawns.Any(IsForRole)))
                    return;

                uint id = player.NetworkId;
                int number = ++_spawnNumber;
                _spawnNumbers[id] = number;
                ZNextgen.Later(0.3f, () =>
                {
                    if (_spawnNumbers.TryGetValue(id, out int latest) && latest == number)
                        GiveSpawnItems(player);
                });
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private static bool IsForRole(ZSpawnDef spawn) => spawn != null && ZNames.Same(spawn.Where, "role");

        private void GiveSpawnItems(Player player)
        {
            try
            {
                if (player.IsDestroyed || !player.IsAlive)
                    return;

                string custom = ZRoles.NameOf(player);
                string role = player.Role.ToString();
                foreach (Definition definition in _definitions.Values.ToList())
                {
                    foreach (ZSpawnDef spawn in definition.Def.Spawns.Where(IsForRole))
                    {
                        if (!ZNames.Same(spawn.Target, custom) && !ZNames.Same(spawn.Target, role) || !Roll(spawn))
                            continue;

                        int have = player.Items.Count(x => x.Base != null && ZNames.Same(IdOf(x.Serial), definition.Id));
                        while (have < Mathf.Clamp(spawn.Count, 1, 8) && Give(player, definition.Id) != null)
                            have++;
                    }
                }
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }
    }
}
