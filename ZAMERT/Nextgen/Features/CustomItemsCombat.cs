using System;
using System.Collections.Generic;
using System.Linq;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Attachments;
using InventorySystem.Items.Firearms.Modules;
using InventorySystem.Items.Firearms.Modules.Misc;
using InventorySystem.Items.Scp1509;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerStatsSystem;
using UnityEngine;

namespace ZamertNext.Features
{
    public sealed partial class ZCustomItems
    {
        private sealed class ShotHit
        {
            public int Owner;
            public int Frame = -1;
            public Player Target;
            public Vector3 Position;
            public ZObject Object;
        }

        private sealed class LateShot
        {
            public Player Player;
            public FirearmItem Item;
            public ushort Serial;
            public string Name;
            public float Until;
        }

        private readonly ShotHit _lastHit = new ShotHit();
        private readonly List<LateShot> _lateShots = new List<LateShot>();

        private ushort _exploding;
        private int _explodingFrame = -1;

        private void SubscribeCombat()
        {
            PlayerEvents.ShootingWeapon += OnShooting;
            PlayerEvents.ShotWeapon += OnShot;
            PlayerEvents.ReloadingWeapon += OnReloading;
            PlayerEvents.UnloadingWeapon += OnUnloading;
            PlayerEvents.ThrowingProjectile += OnThrowing;
            PlayerEvents.ThrewProjectile += OnThrew;
            PlayerEvents.Hurting += OnHurting;
            ServerEvents.ProjectileExploding += OnExploding;
            ServerEvents.ProjectileExploded += OnExploded;
            HitscanHitregModuleBase.ServerAnyPlayerFired += OnFired;
            AttachmentsUtils.OnAttachmentsApplied += OnAttachmentsApplied;
        }

        private void UnsubscribeCombat()
        {
            PlayerEvents.ShootingWeapon -= OnShooting;
            PlayerEvents.ShotWeapon -= OnShot;
            PlayerEvents.ReloadingWeapon -= OnReloading;
            PlayerEvents.UnloadingWeapon -= OnUnloading;
            PlayerEvents.ThrowingProjectile -= OnThrowing;
            PlayerEvents.ThrewProjectile -= OnThrew;
            PlayerEvents.Hurting -= OnHurting;
            ServerEvents.ProjectileExploding -= OnExploding;
            ServerEvents.ProjectileExploded -= OnExploded;
            HitscanHitregModuleBase.ServerAnyPlayerFired -= OnFired;
            AttachmentsUtils.OnAttachmentsApplied -= OnAttachmentsApplied;
        }

        private void OnShooting(PlayerShootingWeaponEventArgs ev)
        {
            try
            {
                if (!ev.IsAllowed || ev.FirearmItem == null)
                    return;

                if (!Begin(ZItemShootingEvent.Instance, ev.Player, ev.FirearmItem, out bool blocked))
                {
                    ev.IsAllowed = false;
                }
                else if (blocked)
                {
                    ev.IsAllowed = false;
                    AfterShot(ev.Player, ev.FirearmItem, Aim(ev.Player));
                }
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private static ShotHit Aim(Player player)
        {
            ShotHit hit = new ShotHit();
            Transform camera = player.ReferenceHub.PlayerCameraReference;
            RaycastHit[] found = Physics.RaycastAll(camera.position, camera.forward, 1000f, HitscanHitregModuleBase.HitregMask);
            foreach (RaycastHit next in found.OrderBy(x => x.distance))
            {
                if (next.collider.TryGetComponent(out HitboxIdentity hitbox))
                {
                    if (hitbox.TargetHub == player.ReferenceHub)
                        continue;
                    hit.Target = Player.Get(hitbox.TargetHub);
                    hit.Position = next.point;
                }
                else
                {
                    Mark(hit, next);
                }

                break;
            }

            return hit;
        }

        private void OnFired(ReferenceHub owner, HitscanResult result)
        {
            try
            {
                if (owner == null || result == null)
                    return;

                if (_lastHit.Frame != Time.frameCount || _lastHit.Owner != (int)owner.netId)
                {
                    _lastHit.Owner = (int)owner.netId;
                    _lastHit.Frame = Time.frameCount;
                    _lastHit.Target = null;
                    _lastHit.Object = null;
                    _lastHit.Position = Vector3.zero;
                }

                if (_lastHit.Target == null)
                    Read(result, _lastHit);

                if (owner.inventory.CurInstance is ParticleDisruptor && _lateShots.FirstOrDefault(x => !x.Player.IsDestroyed && x.Player.ReferenceHub == owner) is LateShot shot)
                    Land(shot, _lastHit);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private static void Read(HitscanResult result, ShotHit hit)
        {
            foreach (DestructibleHitPair pair in result.Destructibles)
            {
                if (pair.Destructible is HitboxIdentity hitbox)
                {
                    hit.Target = Player.Get(hitbox.TargetHub);
                    hit.Object = null;
                    hit.Position = pair.Hit.point;
                }
                else
                {
                    Mark(hit, pair.Hit);
                }

                return;
            }

            foreach (HitRayPair pair in result.Obstacles)
            {
                Mark(hit, pair.Hit);
                return;
            }
        }

        private static void Mark(ShotHit hit, RaycastHit found)
        {
            if (hit.Object != null)
                return;

            hit.Position = found.point;
            hit.Object = found.collider == null ? null : ZObject.Of(found.collider.gameObject);
        }

        private void OnShot(PlayerShotWeaponEventArgs ev)
        {
            try
            {
                FirearmItem item = ev.FirearmItem;
                if (item == null || ev.Player == null)
                    return;

                if (item.Type == ItemType.ParticleDisruptor)
                {
                    Reload(item);
                    _lateShots.Add(new LateShot { Player = ev.Player, Item = item, Serial = item.Serial, Name = NameOf(item.Serial, item.Type), Until = Time.time + 3f });
                    return;
                }

                bool fresh = _lastHit.Frame == Time.frameCount && _lastHit.Owner == (int)ev.Player.ReferenceHub.netId;
                _lastHit.Frame = -1;
                AfterShot(ev.Player, item, fresh ? _lastHit : null);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void AfterShot(Player player, FirearmItem item, ShotHit hit)
        {
            Reload(item);
            Tell(NameOf(item.Serial, item.Type), player, item, hit);
            Finish(player, item, null);
        }

        private void Reload(FirearmItem item)
        {
            if (item.Base != null && _states.TryGetValue(item.Serial, out State state) && state.Definition.Def.InfiniteAmmo)
                KeepLoaded(item.Base);
        }

        private static void Tell(string name, Player player, Item item, ShotHit hit)
        {
            ZItemShotEvent.Instance?.Raise(name, "player", player, "item", item, "target", hit?.Target, "position", hit?.Position ?? Vector3.zero, "hit", hit?.Object);
        }

        private void Land(LateShot shot, ShotHit hit)
        {
            _lateShots.Remove(shot);
            if (shot.Player.IsDestroyed)
                return;

            Tell(shot.Name, shot.Player, shot.Item, hit);
            Spend(shot.Player, shot.Serial, shot.Item);
        }

        private void LandLateShots()
        {
            foreach (LateShot shot in _lateShots.Where(x => x.Until < Time.time).ToList())
                Land(shot, null);
        }

        private void OnReloading(PlayerReloadingWeaponEventArgs ev)
        {
            try
            {
                if (!ev.IsAllowed || ev.FirearmItem == null)
                    return;

                ZEventInstance result = ZItemReloadingEvent.Instance?.Raise(NameOf(ev.FirearmItem.Serial, ev.FirearmItem.Type), "player", ev.Player, "item", ev.FirearmItem);
                if (result != null && !result.IsAllowed)
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnUnloading(PlayerUnloadingWeaponEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.FirearmItem != null && _states.TryGetValue(ev.FirearmItem.Serial, out State state) && state.Definition.Def.InfiniteAmmo)
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnThrowing(PlayerThrowingProjectileEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.ThrowableItem != null && Stops(ev.Player, ev.ThrowableItem))
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnThrew(PlayerThrewProjectileEventArgs ev)
        {
            try
            {
                Projectile projectile = ev.Projectile;
                if (projectile == null || projectile.IsDestroyed)
                    return;

                ZItemThrownEvent.Instance?.Raise(NameOf(projectile.Serial, projectile.Type), "player", ev.Player, "item", projectile);
                if (!_states.TryGetValue(projectile.Serial, out State state))
                    return;

                Cool(state, null);
                if (state.Definition.Def.Uses > 0 && --state.UsesLeft > 0)
                {
                    Player player = ev.Player;
                    ushort serial = projectile.Serial;
                    ZNextgen.Later(0.1f, () => HandBack(player, serial, 30));
                }
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void HandBack(Player player, ushort thrown, int tries)
        {
            try
            {
                if (!_states.TryGetValue(thrown, out State old) || player == null || player.IsDestroyed || !player.IsAlive)
                    return;

                if (player.Inventory.UserInventory.Items.ContainsKey(thrown))
                {
                    if (tries > 0)
                        ZNextgen.Later(0.1f, () => HandBack(player, thrown, tries - 1));
                    return;
                }

                if (player.IsInventoryFull)
                    return;

                ushort serial = ItemSerialGenerator.GenerateNext();
                _states[serial] = new State { Definition = old.Definition, UsesLeft = old.UsesLeft, ReadyAt = old.ReadyAt };
                Item item = AddItem(player, old.Definition.Base, serial);
                if (item == null)
                    Forget(serial);
                else if (player.CurrentItem == null)
                    player.CurrentItem = item;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnExploding(ProjectileExplodingEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.TimedGrenade != null)
                {
                    _exploding = ev.TimedGrenade.Serial;
                    _explodingFrame = Time.frameCount;
                }
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnExploded(ProjectileExplodedEventArgs ev)
        {
            try
            {
                _explodingFrame = -1;
                if (ev.TimedGrenade != null && !ev.TimedGrenade.IsDestroyed)
                    ZItemExplodedEvent.Instance?.Raise(NameOf(ev.TimedGrenade.Serial, ev.TimedGrenade.Type), "player", ev.Player, "item", ev.TimedGrenade, "position", ev.Position);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnHurting(PlayerHurtingEventArgs ev)
        {
            try
            {
                if (!ev.IsAllowed || ev.Attacker == null || !(ev.DamageHandler is StandardDamageHandler damage)
                    || !TryWeapon(ev.Attacker, ev.DamageHandler, out ushort serial, out ItemType type, out Item weapon))
                    return;

                _states.TryGetValue(serial, out State state);
                float multiplier = state?.Definition.Def.DamageMultiplier ?? 1f;
                if (multiplier >= 0f && !Mathf.Approximately(multiplier, 1f) && damage.Damage > 0f)
                    damage.Damage *= multiplier;

                ZItemHittingEvent hitting = ZItemHittingEvent.Instance;
                if (hitting != null && hitting.HasListeners)
                {
                    ZEventInstance result = hitting.Raise(NameOf(serial, type), "player", ev.Attacker, "item", weapon, "target", ev.Player, "damage", damage.Damage);
                    if (result != null && !result.IsAllowed)
                        ev.IsAllowed = false;
                    else if (result?.Get("damage") is double changed)
                        damage.Damage = Mathf.Max(0f, (float)changed);
                }

                if (state != null && state.Definition.Def.BlockUse)
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private bool TryWeapon(Player attacker, DamageHandlerBase handler, out ushort serial, out ItemType type, out Item weapon)
        {
            serial = 0;
            type = ItemType.None;
            weapon = null;
            switch (handler)
            {
                case FirearmDamageHandler firearm:
                    weapon = firearm.Firearm == null ? null : Item.Get(firearm.Firearm);
                    if (weapon == null)
                        return false;
                    serial = weapon.Serial;
                    type = weapon.Type;
                    return true;
                case ExplosionDamageHandler _ when _explodingFrame == Time.frameCount:
                    serial = _exploding;
                    type = ItemType.GrenadeHE;
                    return true;
                case ExplosionDamageHandler explosion when explosion.ExplosionType == ExplosionType.Disruptor:
                case DisruptorDamageHandler _:
                    type = ItemType.ParticleDisruptor;
                    break;
                case JailbirdDamageHandler _:
                    type = ItemType.Jailbird;
                    break;
                case MicroHidDamageHandler _:
                    type = ItemType.MicroHID;
                    break;
                case Scp1509DamageHandler _:
                    type = ItemType.SCP1509;
                    break;
                default:
                    return false;
            }

            Item held = attacker.CurrentItem;
            if (held == null || held.Base == null || held.Type != type)
                return false;

            weapon = held;
            serial = held.Serial;
            return true;
        }
    }
}
