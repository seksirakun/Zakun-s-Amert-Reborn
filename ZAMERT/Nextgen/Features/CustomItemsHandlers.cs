using System;
using System.Collections.Generic;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Pickups;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext.Features
{
    public sealed partial class ZCustomItems
    {
        private sealed class Held
        {
            public ushort Serial;
            public string Name;
            public Item Item;
        }

        private readonly Dictionary<uint, Held> _held = new Dictionary<uint, Held>();
        private readonly Dictionary<long, float> _refusedAt = new Dictionary<long, float>();

        private ushort _returning;
        private int _returningFrame = -1;

        private ReferenceHub _droppingAll;
        private int _droppingAllFrame = -1;

        private void Subscribe()
        {
            PlayerEvents.SearchingPickup += OnSearchingPickup;
            PlayerEvents.PickingUpItem += OnPickingUpItem;
            PlayerEvents.PickedUpItem += OnPickedUpItem;
            PlayerEvents.PickedUpArmor += OnPickedUpArmor;
            PlayerEvents.PickedUpScp330 += OnPickedUpScp330;
            PlayerEvents.DroppingItem += OnDroppingItem;
            PlayerEvents.DroppedItem += OnDroppedItem;
            PlayerEvents.ChangedItem += OnChangedItem;
            PlayerEvents.Spawned += OnSpawned;
            PlayerEvents.Left += OnLeft;
            ItemPickupBase.OnPickupAdded += OnPickupAdded;
            ItemPickupBase.OnPickupDestroyed += OnPickupDestroyed;
            InventoryExtensions.OnItemAdded += OnItemAdded;
            InventoryExtensions.OnItemRemoved += OnItemRemoved;
            InventoryExtensions.OnInventoryDropped += OnInventoryDropped;
            SubscribeUse();
            SubscribeCombat();
        }

        private void Unsubscribe()
        {
            PlayerEvents.SearchingPickup -= OnSearchingPickup;
            PlayerEvents.PickingUpItem -= OnPickingUpItem;
            PlayerEvents.PickedUpItem -= OnPickedUpItem;
            PlayerEvents.PickedUpArmor -= OnPickedUpArmor;
            PlayerEvents.PickedUpScp330 -= OnPickedUpScp330;
            PlayerEvents.DroppingItem -= OnDroppingItem;
            PlayerEvents.DroppedItem -= OnDroppedItem;
            PlayerEvents.ChangedItem -= OnChangedItem;
            PlayerEvents.Spawned -= OnSpawned;
            PlayerEvents.Left -= OnLeft;
            ItemPickupBase.OnPickupAdded -= OnPickupAdded;
            ItemPickupBase.OnPickupDestroyed -= OnPickupDestroyed;
            InventoryExtensions.OnItemAdded -= OnItemAdded;
            InventoryExtensions.OnItemRemoved -= OnItemRemoved;
            InventoryExtensions.OnInventoryDropped -= OnInventoryDropped;
            UnsubscribeUse();
            UnsubscribeCombat();
        }

        private void ForgetMoments()
        {
            _held.Clear();
            _refusedAt.Clear();
            _spawnNumbers.Clear();
            _lateShots.Clear();
            _returningFrame = -1;
            _droppingAllFrame = -1;
            _explodingFrame = -1;
        }

        private static void Fail(Exception error) => ZLog.Problem(null, new ZPlace { Label = ZText.Pick("Custom items", "Özel eşyalar") }, error);

        private void OnSearchingPickup(PlayerSearchingPickupEventArgs ev)
        {
            try
            {
                if (!ev.IsAllowed || ev.Pickup == null || ev.Player == null || !_states.TryGetValue(ev.Pickup.Serial, out State state) || MayTake(ev.Player, state.Definition.Def))
                    return;

                ev.IsAllowed = false;

                long key = (long)ev.Player.NetworkId << 16 | ev.Pickup.Serial;
                if (_refusedAt.TryGetValue(key, out float last) && Time.time - last < 1f)
                    return;

                _refusedAt[key] = Time.time;
                ZItemRefusedEvent.Instance?.Raise(state.Definition.Id, "player", ev.Player, "item", ev.Pickup);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        internal static bool MayTake(Player player, ZItemDef def)
        {
            if (def.AllowedRoles == null || def.AllowedRoles.Count == 0)
                return true;

            string custom = ZRoles.NameOf(player);
            string role = player.Role.ToString();
            foreach (string allowed in def.AllowedRoles)
                if (ZNames.Same(allowed, custom) || ZNames.Same(allowed, role))
                    return true;
            return false;
        }

        private void OnPickingUpItem(PlayerPickingUpItemEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.Pickup != null)
                    RememberRounds(ev.Pickup.Serial);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnPickedUpItem(PlayerPickedUpItemEventArgs ev) => PickedUp(ev.Player, ev.Item);

        private void OnPickedUpArmor(PlayerPickedUpArmorEventArgs ev) => PickedUp(ev.Player, ev.BodyArmorItem);

        private void OnPickedUpScp330(PlayerPickedUpScp330EventArgs ev) => PickedUp(ev.Player, ev.CandyItem);

        private void PickedUp(Player player, Item item)
        {
            try
            {
                if (player == null || item == null || item.Base == null)
                    return;

                string name = NameOf(item.Serial, item.Type);
                if (_states.TryGetValue(item.Serial, out State state))
                    Announce(player, state.Definition, true);

                ZItemPickedUpEvent.Instance?.Raise(name, "player", player, "item", item);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnDroppingItem(PlayerDroppingItemEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.Item != null && _states.TryGetValue(ev.Item.Serial, out State state) && state.Definition.Def.BlockDrop)
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnDroppedItem(PlayerDroppedItemEventArgs ev)
        {
            try
            {
                Dropped(ev.Player, ev.Pickup);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void Dropped(Player player, Pickup pickup)
        {
            if (player != null && pickup != null && !pickup.IsDestroyed)
                ZItemDroppedEvent.Instance?.Raise(NameOf(pickup.Serial, pickup.Type), "player", player, "item", pickup);
        }

        private void OnInventoryDropped(ReferenceHub hub)
        {
            _droppingAll = hub;
            _droppingAllFrame = Time.frameCount;
        }

        private void OnChangedItem(PlayerChangedItemEventArgs ev)
        {
            try
            {
                Player player = ev.Player;
                if (player == null)
                    return;

                uint id = player.NetworkId;
                Item now = ev.NewItem?.Base == null ? null : ev.NewItem;
                Item before = ev.OldItem?.Base == null ? null : ev.OldItem;
                if (_held.TryGetValue(id, out Held held))
                {
                    if (now != null && held.Serial == now.Serial)
                    {
                        held.Item = now;
                        return;
                    }

                    PutAway(player, held, before ?? held.Item);
                }
                else if (before != null)
                {
                    ZItemUnequippedEvent.Instance?.Raise(NameOf(before.Serial, before.Type), "player", player, "item", before);
                }

                if (now != null && !_held.ContainsKey(id) && player.CurrentItem?.Serial == now.Serial)
                    TakeInHand(player, now);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void TakeInHand(Player player, Item item)
        {
            string name = NameOf(item.Serial, item.Type);
            _held[player.NetworkId] = new Held { Serial = item.Serial, Name = name, Item = item };
            if (_states.TryGetValue(item.Serial, out State state))
            {
                if (state.Definition.Def.InfiniteAmmo && item.Base is Firearm firearm)
                    Fill(firearm);
                Announce(player, state.Definition, false);
            }

            ZItemEquippedEvent.Instance?.Raise(name, "player", player, "item", item);
        }

        private void PutAway(Player player, Held held, Item item)
        {
            _held.Remove(player.NetworkId);
            ZItemUnequippedEvent.Instance?.Raise(held.Name, "player", player, "item", item);
        }

        private void OnLeft(PlayerLeftEventArgs ev)
        {
            if (ev.Player == null)
                return;

            uint id = ev.Player.NetworkId;
            _held.Remove(id);
            _spawnNumbers.Remove(id);
            _lateShots.RemoveAll(x => x.Player == ev.Player);
        }

        private void OnItemAdded(ReferenceHub hub, ItemBase item, ItemPickupBase pickup)
        {
            try
            {
                Prepare(item);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnItemRemoved(ReferenceHub hub, ItemBase item, ItemPickupBase pickup)
        {
            try
            {
                Player player = hub == null ? null : Player.Get(hub);
                if (player == null || item == null)
                    return;

                ushort serial = item.ItemSerial;
                bool returning = _returningFrame == Time.frameCount && _returning == serial;
                if (!returning && _held.TryGetValue(player.NetworkId, out Held held) && held.Serial == serial)
                    PutAway(player, held, Item.Get(item));

                if (pickup != null && _droppingAll == hub && _droppingAllFrame == Time.frameCount)
                    Dropped(player, Pickup.Get(pickup));
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnPickupAdded(ItemPickupBase pickupBase)
        {
            try
            {
                if (pickupBase == null || !_states.TryGetValue(pickupBase.Info.Serial, out State state))
                    return;

                RememberRounds(pickupBase.Info.Serial);
                Pickup pickup = Pickup.Get(pickupBase);
                Resize(pickup, state.Definition.Scale);
                AttachGlow(pickup);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnPickupDestroyed(ItemPickupBase pickupBase)
        {
            try
            {
                if (pickupBase == null || !_glows.TryGetValue(pickupBase.Info.Serial, out LightSourceToy glow))
                    return;

                if (glow != null && !glow.IsDestroyed && glow.Transform.parent != pickupBase.transform)
                    return;

                ushort serial = pickupBase.Info.Serial;
                ZNextgen.Later(0f, () =>
                {
                    if (_glows.TryGetValue(serial, out LightSourceToy current) && current == glow)
                        DestroyGlow(serial);
                });
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }
    }
}
