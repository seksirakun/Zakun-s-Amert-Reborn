using System;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using Footprinting;
using InventorySystem.Items.Usables.Scp330;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.FirstPersonControl.NetworkMessages;
using PlayerRoles.PlayableScps.Scp049.Zombies;
using PlayerRoles.PlayableScps.Scp1507;
using PlayerStatsSystem;
using RelativePositioning;
using Respawning.NamingRules;
using UnityEngine;

namespace ZamertNext.Library
{
    internal static class ZPlayerTools
    {
        public static List<Player> Copy(List<Player> players)
        {
            List<Player> copy = new List<Player>();
            if (players == null)
                return copy;
            foreach (Player player in players)
                if (player != null && !player.IsDestroyed && !copy.Contains(player))
                    copy.Add(player);
            return copy;
        }

        public static List<Player> Living(List<Player> players)
        {
            List<Player> copy = Copy(players);
            copy.RemoveAll(x => !x.IsAlive);
            return copy;
        }

        public static List<Player> Bodies() => Player.ReadyList.Where(x => x != null && !x.IsDestroyed && !x.IsHost && x.RoleBase is IFpcRole).ToList();

        public static bool CanBlame(Player attacker) => attacker != null && !attacker.IsDestroyed && attacker.IsAlive;

        public static bool Hurt(Player player, float amount, string reason, Player attacker)
        {
            if (player == null || player.IsDestroyed || !player.IsAlive)
                return false;
            amount = Mathf.Clamp(amount, 0f, 1000000f);
            if (amount <= 0f)
                return false;
            if (CanBlame(attacker))
                return player.Damage(new ExplosionDamageHandler(new Footprint(attacker.ReferenceHub), new Footprint(player.ReferenceHub), Vector3.zero, amount, 100, ExplosionType.Custom));
            return player.Damage(amount, string.IsNullOrWhiteSpace(reason) ? "Unknown" : reason);
        }

        public static bool IsUsable(Vector3 position)
        {
            return !float.IsNaN(position.x) && !float.IsNaN(position.y) && !float.IsNaN(position.z)
                && Mathf.Abs(position.x) < 100000f && Mathf.Abs(position.y) < 100000f && Mathf.Abs(position.z) < 100000f;
        }

        public static bool TryEffectType(string name, out Type type)
        {
            type = null;
            if (string.IsNullOrWhiteSpace(name))
                return false;
            string plain = name.Trim().Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty);
            return ZRegistry.EffectTypes.TryGetValue(plain, out type);
        }

        public static StatusEffectBase FindEffect(Player player, string name)
        {
            if (player == null || player.IsDestroyed || !TryEffectType(name, out Type type))
                return null;
            foreach (StatusEffectBase effect in player.ReferenceHub.playerEffectsController.AllEffects)
                if (effect != null && effect.GetType() == type)
                    return effect;
            return null;
        }

        public static T EffectOf<T>(Player player) where T : StatusEffectBase
        {
            return player == null || player.IsDestroyed ? null : player.ReferenceHub.playerEffectsController.GetEffect<T>();
        }

        public static bool Look(Player player, float distance, out RaycastHit hit)
        {
            hit = default;
            Transform eye = player == null || player.IsDestroyed ? null : player.Camera;
            if (eye == null)
                return false;

            Transform self = player.GameObject != null ? player.GameObject.transform : null;
            int count = Physics.RaycastNonAlloc(eye.position, eye.forward, LookHits, distance, LookMask, QueryTriggerInteraction.Collide);
            float nearest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = LookHits[i];
                if (candidate.collider == null || self != null && candidate.collider.transform.IsChildOf(self) || candidate.distance >= nearest
                    || candidate.collider.isTrigger && candidate.collider.GetComponentInParent<HitboxIdentity>() == null)
                    continue;
                nearest = candidate.distance;
                hit = candidate;
                found = true;
            }

            return found;
        }

        private static readonly int LookMask = ~LayerMask.GetMask("Ignore Raycast", "InvisibleCollider", "Phantom", "Skybox", "OnlyWorldCollision");

        private static readonly RaycastHit[] LookHits = new RaycastHit[128];
    }

    public sealed class ZPlayerTracker : ZFeature
    {
        private sealed class SavedItem
        {
            public string Name;
            public uint Attachments;
            public int Ammo;
            public int Chambered;
            public bool Cocked;
            public List<CandyKindID> Candies;
        }

        private sealed class Saved
        {
            public readonly List<SavedItem> Items = new List<SavedItem>();
            public readonly Dictionary<ItemType, ushort> Ammo = new Dictionary<ItemType, ushort>();
            public string Held;
        }

        private sealed class Push
        {
            public Player Player;
            public Vector3 Velocity;
            public Vector3 Expected;
            public float Until;
        }

        private sealed class Disguise
        {
            public ZProject Owner;
            public RoleTypeId Role;
            public float Until;
        }

        private static readonly Dictionary<uint, int> Kills = new Dictionary<uint, int>();
        private static readonly Dictionary<ZProject, Dictionary<uint, Saved>> Inventories = new Dictionary<ZProject, Dictionary<uint, Saved>>();
        private static readonly List<Push> Pushes = new List<Push>();
        private static readonly Dictionary<uint, Disguise> Disguises = new Dictionary<uint, Disguise>();
        private static float _cleanAt;

        public override void Enable()
        {
            PlayerEvents.Death += OnDeath;
            PlayerEvents.Left += OnLeft;
            PlayerEvents.ChangedRole += OnChangedRole;
            FpcServerPositionDistributor.RoleSyncEvent += OnRoleSync;
        }

        public override void Disable()
        {
            PlayerEvents.Death -= OnDeath;
            PlayerEvents.Left -= OnLeft;
            PlayerEvents.ChangedRole -= OnChangedRole;
            FpcServerPositionDistributor.RoleSyncEvent -= OnRoleSync;
            Forget();
        }

        public override void Stop(ZProject project)
        {
            Inventories.Remove(project);
            foreach (uint id in Disguises.Where(x => x.Value.Owner == project).Select(x => x.Key).ToList())
                Disguises.Remove(id);
        }

        public override void RoundOver() => Forget();

        private static void Forget()
        {
            Kills.Clear();
            Inventories.Clear();
            Pushes.Clear();
            Disguises.Clear();
        }

        private static void OnDeath(PlayerDeathEventArgs args)
        {
            if (args.Attacker == null || args.Attacker.IsDestroyed || args.Player == null || args.Attacker == args.Player)
                return;
            Kills.TryGetValue(args.Attacker.NetworkId, out int count);
            Kills[args.Attacker.NetworkId] = count + 1;
        }

        private static void OnLeft(PlayerLeftEventArgs args)
        {
            if (args.Player == null)
                return;
            uint id = args.Player.NetworkId;
            Kills.Remove(id);
            Disguises.Remove(id);
            foreach (Dictionary<uint, Saved> saved in Inventories.Values)
                saved.Remove(id);
            Pushes.RemoveAll(x => x.Player == args.Player);
        }

        private static void OnChangedRole(PlayerChangedRoleEventArgs args)
        {
            if (args.Player != null && !args.Player.IsDestroyed)
                Disguises.Remove(args.Player.NetworkId);
        }

        public static int KillsOf(Player player) => player != null && Kills.TryGetValue(player.NetworkId, out int count) ? count : 0;

        public static void SaveInventory(ZProject project, Player player, bool clear)
        {
            if (project == null || player == null || player.IsDestroyed)
                return;

            Saved saved = new Saved { Held = player.CurrentItem != null ? ZItems.NameOf(player.CurrentItem) : null };
            foreach (Item item in player.Items.ToList())
            {
                string name = ZItems.NameOf(item);
                if (!string.IsNullOrEmpty(name))
                    saved.Items.Add(Remember(item, name));
            }

            foreach (KeyValuePair<ItemType, ushort> ammo in player.Ammo.ToList())
                if (ammo.Value > 0)
                    saved.Ammo[ammo.Key] = ammo.Value;

            if (!Inventories.TryGetValue(project, out Dictionary<uint, Saved> byPlayer))
                Inventories[project] = byPlayer = new Dictionary<uint, Saved>();
            byPlayer[player.NetworkId] = saved;
            if (clear)
                player.ClearInventory();
        }

        public static bool RestoreInventory(ZProject project, Player player, bool clear)
        {
            if (project == null || player == null || player.IsDestroyed || !player.IsAlive
                || !Inventories.TryGetValue(project, out Dictionary<uint, Saved> byPlayer) || !byPlayer.TryGetValue(player.NetworkId, out Saved saved))
                return false;

            if (clear)
                player.ClearInventory();
            foreach (SavedItem item in saved.Items)
            {
                Item given = ZItems.Give(player, item.Name);
                if (given != null)
                    PutBack(given, item);
                else if (player.IsInventoryFull)
                    ZItems.Spawn(item.Name, player.Position + Vector3.up * 0.3f, Quaternion.identity);
            }

            foreach (KeyValuePair<ItemType, ushort> ammo in saved.Ammo)
                player.SetAmmo(ammo.Key, (ushort)Mathf.Min(ushort.MaxValue, clear ? ammo.Value : player.GetAmmo(ammo.Key) + ammo.Value));
            if (!string.IsNullOrEmpty(saved.Held))
            {
                Item held = player.Items.FirstOrDefault(x => ZItems.Matches(x, saved.Held));
                if (held != null)
                    player.CurrentItem = held;
            }

            return true;
        }

        private static SavedItem Remember(Item item, string name)
        {
            SavedItem saved = new SavedItem { Name = name };
            if (item is FirearmItem gun)
            {
                saved.Attachments = gun.AttachmentsCode;
                saved.Ammo = gun.StoredAmmo;
                saved.Chambered = gun.ChamberedAmmo;
                saved.Cocked = gun.Cocked;
            }

            if (item is Scp330Item bag)
                saved.Candies = bag.Candies.ToList();
            return saved;
        }

        private static void PutBack(Item item, SavedItem saved)
        {
            if (item is FirearmItem gun && gun.MaxAmmo > 0)
            {
                gun.AttachmentsCode = saved.Attachments;
                gun.StoredAmmo = saved.Ammo;
                if (saved.Chambered > 0)
                    gun.ChamberedAmmo = saved.Chambered;
                if (saved.Cocked)
                    gun.Cocked = true;
            }

            if (item is Scp330Item bag && saved.Candies != null)
                bag.SetCandies(saved.Candies);
        }

        public static void StartPush(Player player, Vector3 velocity)
        {
            if (player == null || player.IsDestroyed || !player.IsAlive || !ZPlayerTools.IsUsable(velocity))
                return;

            if (velocity.y > 0.01f)
            {
                player.Jump(velocity.y);
                velocity.y = 0f;
            }

            Pushes.RemoveAll(x => x.Player == player);
            if (velocity.sqrMagnitude > 0.01f)
                Pushes.Add(new Push { Player = player, Velocity = velocity, Expected = player.Position, Until = Time.time + 3f });
        }

        public override void Tick()
        {
            if (Pushes.Count > 0)
                MovePushed();
            if (Disguises.Count > 0 && Time.time > _cleanAt)
            {
                _cleanAt = Time.time + 1f;
                foreach (uint id in Disguises.Where(x => x.Value.Until > 0f && Time.time > x.Value.Until).Select(x => x.Key).ToList())
                    Disguises.Remove(id);
            }
        }

        private static void MovePushed()
        {
            float step = Time.deltaTime;
            for (int i = Pushes.Count - 1; i >= 0; i--)
            {
                Push push = Pushes[i];
                if (push.Player == null || push.Player.IsDestroyed || !push.Player.IsAlive || Time.time > push.Until || push.Velocity.sqrMagnitude < 0.25f)
                {
                    Pushes.RemoveAt(i);
                    continue;
                }

                Vector3 start = push.Player.Position;
                Vector3 move = push.Velocity * step;
                if ((start - push.Expected).sqrMagnitude > 9f || Blocked(start, move))
                {
                    Pushes.RemoveAt(i);
                    continue;
                }

                push.Player.Position = push.Expected = start + move;
                push.Velocity *= Mathf.Exp(-3f * step);
            }
        }

        private static bool Blocked(Vector3 start, Vector3 move)
        {
            Vector3 direction = move.normalized;
            float distance = move.magnitude + 0.15f;
            return Physics.CapsuleCast(start + Vector3.down * 0.45f, start + Vector3.up * 0.45f, 0.3f, direction, distance, ZPlayerPlaces.SolidMask, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(start, direction, distance + 0.25f, ZPlayerPlaces.SolidMask, QueryTriggerInteraction.Ignore);
        }

        public static void SetDisguise(ZProject project, Player player, RoleTypeId role, float seconds)
        {
            if (player == null || player.IsDestroyed)
                return;
            Disguises[player.NetworkId] = new Disguise { Owner = project, Role = role, Until = seconds > 0f ? Time.time + seconds : 0f };
        }

        public static void ClearDisguise(Player player)
        {
            if (player != null && !player.IsDestroyed)
                Disguises.Remove(player.NetworkId);
        }

        public static bool IsDisguised(Player player) => player != null && !player.IsDestroyed && Disguises.ContainsKey(player.NetworkId);

        private static RoleTypeId OnRoleSync(ReferenceHub target, ReferenceHub receiver, RoleTypeId supposed, NetworkWriter writer)
        {
            if (Disguises.Count == 0 || target == null || receiver == target || writer.Position > 0 || !Disguises.TryGetValue(target.netId, out Disguise disguise)
                || disguise.Until > 0f && Time.time > disguise.Until || disguise.Role == supposed || !(target.roleManager.CurrentRole is IFpcRole real)
                || !PlayerRoleLoader.TryGetRoleTemplate(disguise.Role, out PlayerRoleBase template))
                return supposed;

            WriteSpawnData(writer, template, target, real);
            return disguise.Role;
        }

        private static void WriteSpawnData(NetworkWriter writer, PlayerRoleBase template, ReferenceHub target, IFpcRole real)
        {
            if (template is HumanRole && NamingRulesManager.TryGetNamingRule(template.Team, out _))
            {
                writer.WriteByte(target.roleManager.CurrentRole is HumanRole human ? human.UnitNameId : (byte)0);
            }
            else if (template is ZombieRole)
            {
                writer.WriteUShort((ushort)Mathf.Clamp(target.playerStats.GetModule<HealthStat>().MaxValue, 1f, ushort.MaxValue));
                writer.WriteBool(false);
            }
            else if (template is Scp1507Role)
            {
                writer.WriteByte((byte)RoleChangeReason.RemoteAdmin);
            }

            writer.WriteRelativePosition(new RelativePosition(target.transform.position));
            real.FpcModule.MouseLook.GetSyncValues(0, out ushort horizontal, out _);
            writer.WriteUShort(horizontal);
        }
    }
}
