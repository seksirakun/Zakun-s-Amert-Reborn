using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CustomPlayerEffects;
using Interactables.Interobjects.DoorUtils;
using InventorySystem;
using InventorySystem.Items.ThrowableProjectiles;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;

namespace ZamertNext.Library
{
    internal static class ZBlasts
    {
        public static void Explode(Vector3 position)
        {
            if (!(Template(ItemType.GrenadeHE) is ExplosionGrenade grenade))
                return;

            float radius = grenade.MaxRadius;
            AnimationCurve damage = Read<AnimationCurve>(grenade, "_playerDamageOverDistance", null);
            AnimationCurve effects = Read<AnimationCurve>(grenade, "_effectDurationOverDistance", null);
            foreach (Player player in ZPlayerTools.Bodies())
            {
                float distance = Vector3.Distance(player.Position, position);
                if (distance > radius || Physics.Linecast(player.Position, position, ThrownProjectile.HitBlockerMask))
                    continue;

                float amount = Mathf.Max(0f, damage?.Evaluate(distance) ?? 200f * (1f - distance / radius));
                if (player.IsSCP)
                    amount = AgainstScp(grenade, player, amount);
                if (amount <= 0f || !player.Damage(new UniversalDamageHandler(amount, DeathTranslations.Explosion)) || !player.IsAlive)
                    continue;

                float strength = effects?.Evaluate(distance) ?? 0f;
                float shortest = Read(grenade, "_minimalDuration", 0.8f);
                Affect<Burned>(player, strength * Read(grenade, "_burnedDuration", 0f), shortest);
                Affect<Deafened>(player, strength * Read(grenade, "_deafenedDuration", 0f), shortest);
                Affect<Concussed>(player, strength * Read(grenade, "_concussedDuration", 0f), shortest);
            }

            AnimationCurve doors = Read<AnimationCurve>(grenade, "_doorDamageOverDistance", null);
            foreach (Door door in Door.List.ToList())
                if (doors != null && !door.IsDestroyed && door.Base is IDamageableDoor breakable && Vector3.Distance(door.Position, position) <= radius)
                    breakable.ServerDamage(doors.Evaluate(Vector3.Distance(door.Position, position)), DoorDamageType.Grenade);
        }

        public static void Blind(FlashbangGrenade flash, Vector3 position)
        {
            AnimationCurve facing = Read<AnimationCurve>(flash, "_blindingOverDistance", null);
            AnimationCurve turnedAway = Read<AnimationCurve>(flash, "_turnedAwayBlindingDistance", null);
            AnimationCurve deaf = Read<AnimationCurve>(flash, "_deafenDurationOverDistance", null);
            AnimationCurve turnedAwayDeaf = Read<AnimationCurve>(flash, "_turnedAwayDeafenDurationOverDistance", null);
            if (facing == null || turnedAway == null || deaf == null || turnedAwayDeaf == null)
                return;

            float reach = facing.GetDuration();
            float shortest = Read(flash, "_minimalEffectDuration", 0.1f);
            foreach (Player player in ZPlayerTools.Bodies())
            {
                if (HitboxIdentity.IsDamageable(RoleTypeId.None, player.Role) || (position - player.Position).sqrMagnitude > reach * reach
                    || Physics.Linecast(position, player.Camera.position, flash.BlindingMask))
                    continue;

                Vector3 towards = position - player.Camera.position;
                float distance = towards.magnitude;
                if (player.ReferenceHub.GetCurrentZone() == FacilityZone.Surface)
                    distance /= Read(flash, "_surfaceZoneDistanceIntensifier", 1f);

                bool looks = Vector3.Dot(player.Camera.forward, towards.normalized) >= 0.5f;
                float blind = looks ? facing.Evaluate(distance) : turnedAway.Evaluate(distance);
                float blur = looks ? blind : turnedAwayDeaf.Evaluate(distance);
                float ring = looks ? deaf.Evaluate(distance) : blur * flash.BlindTime;
                Affect<Deafened>(player, ring, shortest);
                Affect<Flashed>(player, blind > shortest ? blind * flash.BlindTime : 0f, 0f);
                if (distance <= 10f)
                    Affect<Blurred>(player, blur * flash.BlindTime + Read(flash, "_additionalBlurDuration", 0f) * blur, 0f);
            }
        }

        private static float AgainstScp(ExplosionGrenade grenade, Player player, float amount)
        {
            amount *= grenade.ScpDamageMultiplier;
            float share = Read(grenade, "_humeShieldMultipler", 1f);
            if (share <= 0f || !player.ReferenceHub.playerStats.TryGetModule(out HumeShieldStat shield))
                return amount;
            return amount * share < shield.CurValue ? amount * share : amount + shield.CurValue / share;
        }

        private static void Affect<T>(Player player, float seconds, float shortest) where T : StatusEffectBase
        {
            if (seconds > 0f && seconds >= shortest)
                player.ReferenceHub.playerEffectsController.EnableEffect<T>(seconds, true);
        }

        private static ThrownProjectile Template(ItemType type)
        {
            return InventoryItemLoader.TryGetItem(type, out InventorySystem.Items.ThrowableProjectiles.ThrowableItem item) ? item.Projectile : null;
        }

        private static T Read<T>(object grenade, string field, T fallback)
        {
            FieldInfo found = grenade.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            return found?.GetValue(grenade) is T value ? value : fallback;
        }
    }

    public sealed class ZOwnerlessGrenades : ZFeature
    {
        private static readonly HashSet<TimeGrenade> Thrown = new HashSet<TimeGrenade>();
        private static int _explodingFrame = -1;

        public override void Enable()
        {
            ServerEvents.ProjectileExploding += OnExploding;
            ServerEvents.ProjectileExploded += OnExploded;
        }

        public override void Disable()
        {
            ServerEvents.ProjectileExploding -= OnExploding;
            ServerEvents.ProjectileExploded -= OnExploded;
            Listen(false);
            Thrown.Clear();
        }

        public override void RoundOver() => Thrown.Clear();

        public static void Add(TimeGrenade grenade)
        {
            Thrown.RemoveWhere(x => x == null);
            Thrown.Add(grenade);

            Listen(false);
            Listen(true);
        }

        private static bool _listening;

        private static void Listen(bool on)
        {
            if (on == _listening)
                return;

            _listening = on;
            if (on)
                ServerEvents.ExplosionSpawning += OnExplosion;
            else
                ServerEvents.ExplosionSpawning -= OnExplosion;
        }

        private static void OnExploding(ProjectileExplodingEventArgs args)
        {
            TimeGrenade grenade = args.TimedGrenade?.Base;
            _explodingFrame = grenade != null && Thrown.Contains(grenade) ? Time.frameCount : -1;
        }

        private static void OnExplosion(ExplosionSpawningEventArgs args)
        {
            if (_explodingFrame != Time.frameCount || args.Player != null || !args.IsAllowed)
                return;

            _explodingFrame = -1;
            args.IsAllowed = false;
            ZBlasts.Explode(args.Position);
        }

        private static void OnExploded(ProjectileExplodedEventArgs args)
        {
            TimeGrenade grenade = args.TimedGrenade?.Base;
            if (grenade != null && Thrown.Remove(grenade) && grenade is FlashbangGrenade flash)
                ZBlasts.Blind(flash, args.Position);
        }
    }
}
