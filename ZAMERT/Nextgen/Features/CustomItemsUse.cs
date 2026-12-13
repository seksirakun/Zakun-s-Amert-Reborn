using System;
using Interactables.Interobjects.DoorUtils;
using InventorySystem;
using InventorySystem.Items.Jailbird;
using InventorySystem.Items.Scp1509;
using InventorySystem.Items.ToggleableLights;
using InventorySystem.Items.Usables;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using UnityEngine;
using Utils.Networking;

namespace ZamertNext.Features
{
    public sealed partial class ZCustomItems
    {
        private void SubscribeUse()
        {
            PlayerEvents.UsingItem += OnUsingItem;
            PlayerEvents.ItemUsageEffectsApplying += OnItemUsageEffectsApplying;
            PlayerEvents.UsedItem += OnUsedItem;
            PlayerEvents.FlippingCoin += OnFlippingCoin;
            PlayerEvents.FlippedCoin += OnFlippedCoin;
            PlayerEvents.InspectingKeycard += OnInspectingKeycard;
            PlayerEvents.InspectedKeycard += OnInspectedKeycard;
            PlayerEvents.TogglingFlashlight += OnTogglingFlashlight;
            PlayerEvents.ToggledFlashlight += OnToggledFlashlight;
            PlayerEvents.TogglingRadio += OnTogglingRadio;
            PlayerEvents.ToggledRadio += OnToggledRadio;
            PlayerEvents.ProcessingJailbirdMessage += OnProcessingJailbird;
            PlayerEvents.ProcessedJailbirdMessage += OnProcessedJailbird;
            PlayerEvents.ProcessingScp1509Message += OnProcessingScp1509;
            PlayerEvents.ProcessedScp1509Message += OnProcessedScp1509;
            PlayerEvents.InteractingDoor += OnInteractingDoor;
            PlayerEvents.InteractingLocker += OnInteractingLocker;
            PlayerEvents.UnlockingGenerator += OnUnlockingGenerator;
        }

        private void UnsubscribeUse()
        {
            PlayerEvents.UsingItem -= OnUsingItem;
            PlayerEvents.ItemUsageEffectsApplying -= OnItemUsageEffectsApplying;
            PlayerEvents.UsedItem -= OnUsedItem;
            PlayerEvents.FlippingCoin -= OnFlippingCoin;
            PlayerEvents.FlippedCoin -= OnFlippedCoin;
            PlayerEvents.InspectingKeycard -= OnInspectingKeycard;
            PlayerEvents.InspectedKeycard -= OnInspectedKeycard;
            PlayerEvents.TogglingFlashlight -= OnTogglingFlashlight;
            PlayerEvents.ToggledFlashlight -= OnToggledFlashlight;
            PlayerEvents.TogglingRadio -= OnTogglingRadio;
            PlayerEvents.ToggledRadio -= OnToggledRadio;
            PlayerEvents.ProcessingJailbirdMessage -= OnProcessingJailbird;
            PlayerEvents.ProcessedJailbirdMessage -= OnProcessedJailbird;
            PlayerEvents.ProcessingScp1509Message -= OnProcessingScp1509;
            PlayerEvents.ProcessedScp1509Message -= OnProcessedScp1509;
            PlayerEvents.InteractingDoor -= OnInteractingDoor;
            PlayerEvents.InteractingLocker -= OnInteractingLocker;
            PlayerEvents.UnlockingGenerator -= OnUnlockingGenerator;
        }

        private bool Begin(ZItemEvent started, Player player, Item item, out bool blocked)
        {
            blocked = false;
            _states.TryGetValue(item.Serial, out State state);
            if (state != null && state.ReadyAt > Time.time)
                return false;

            ZEventInstance result = started?.Raise(NameOf(item.Serial, item.Type), "player", player, "item", item);
            if (result != null && !result.IsAllowed)
                return false;

            blocked = state != null && state.Definition.Def.BlockUse;
            return true;
        }

        private bool Stops(Player player, Item item)
        {
            if (!Begin(ZItemUsingEvent.Instance, player, item, out bool blocked))
                return true;
            if (!blocked)
                return false;

            Finish(player, item, ZItemUsedEvent.Instance);
            return true;
        }

        private void Finish(Player player, Item item, ZItemEvent ended)
        {
            ended?.Raise(NameOf(item.Serial, item.Type), "player", player, "item", item);
            Spend(player, item.Serial, item);
        }

        private void Spend(Player player, ushort serial, Item item)
        {
            if (!_states.TryGetValue(serial, out State state))
                return;

            Cool(state, item);
            if (state.Definition.Def.Uses <= 0)
                return;

            state.UsesLeft--;
            ItemType type = state.Definition.Base;
            ZNextgen.Later(0f, () => SettleUses(player, serial, item?.Base == null ? type : item.Type));
        }

        private static void Cool(State state, Item item)
        {
            float seconds = state.Definition.Def.UseCooldown;
            if (seconds <= 0f)
                return;

            state.ReadyAt = Time.time + seconds;

            if (item?.Base is InventorySystem.Items.Usables.UsableItem)
                UsableItemsController.GlobalItemCooldowns[item.Serial] = Time.timeSinceLevelLoad + seconds;
        }

        private void SettleUses(Player player, ushort serial, ItemType type)
        {
            try
            {
                if (!_states.TryGetValue(serial, out State state) || player == null || player.IsDestroyed)
                    return;

                bool carried = player.Inventory.UserInventory.Items.ContainsKey(serial);
                if (state.UsesLeft <= 0)
                {
                    if (carried)
                        player.Inventory.ServerRemoveItem(serial, null);
                    Forget(serial);
                    return;
                }

                if (carried || !player.IsAlive)
                    return;

                Item again = player.IsInventoryFull ? null : AddItem(player, type, serial);
                if (again != null && player.CurrentItem == null)
                    player.CurrentItem = again;

                if (_held.TryGetValue(player.NetworkId, out Held held) && held.Serial == serial && player.CurrentItem?.Serial != serial)
                    PutAway(player, held, again);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnUsingItem(PlayerUsingItemEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.UsableItem != null && !Begin(ZItemUsingEvent.Instance, ev.Player, ev.UsableItem, out _))
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnItemUsageEffectsApplying(PlayerItemUsageEffectsApplyingEventArgs ev)
        {
            try
            {
                Item item = ev.UsableItem;
                if (!ev.IsAllowed || item == null || !_states.TryGetValue(item.Serial, out State state))
                    return;

                ZItemDef def = state.Definition.Def;
                if (def.BlockUse)
                {
                    ev.IsAllowed = false;
                    ev.ContinueProcess = false;
                    ev.UsableItem.Base.OnUsingCancelled();
                    new StatusMessage(StatusMessage.StatusType.Cancel, item.Serial).SendToAuthenticated();
                    Finish(ev.Player, item, ZItemUsedEvent.Instance);
                }
                else if (def.Uses > 0 && state.UsesLeft > 1 && item.Base is Consumable)
                {
                    _returning = item.Serial;
                    _returningFrame = Time.frameCount;
                }
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnUsedItem(PlayerUsedItemEventArgs ev)
        {
            try
            {
                if (ev.UsableItem != null)
                    Finish(ev.Player, ev.UsableItem, ZItemUsedEvent.Instance);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.CoinItem != null && Stops(ev.Player, ev.CoinItem))
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnFlippedCoin(PlayerFlippedCoinEventArgs ev)
        {
            try
            {
                if (ev.CoinItem != null)
                    Finish(ev.Player, ev.CoinItem, ZItemUsedEvent.Instance);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnInspectingKeycard(PlayerInspectingKeycardEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.KeycardItem != null && Stops(ev.Player, ev.KeycardItem))
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnInspectedKeycard(PlayerInspectedKeycardEventArgs ev)
        {
            try
            {
                if (ev.KeycardItem != null)
                    Finish(ev.Player, ev.KeycardItem, ZItemUsedEvent.Instance);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnTogglingFlashlight(PlayerTogglingFlashlightEventArgs ev)
        {
            try
            {
                if (!ev.IsAllowed || ev.LightItem == null || !Stops(ev.Player, ev.LightItem))
                    return;

                ev.IsAllowed = false;

                new FlashlightNetworkHandler.FlashlightMessage(ev.LightItem.Serial, ev.LightItem.IsEmitting).SendToAuthenticated();
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnToggledFlashlight(PlayerToggledFlashlightEventArgs ev)
        {
            try
            {
                if (ev.LightItem != null)
                    Finish(ev.Player, ev.LightItem, ZItemUsedEvent.Instance);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnTogglingRadio(PlayerTogglingRadioEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.RadioItem != null && Stops(ev.Player, ev.RadioItem))
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnToggledRadio(PlayerToggledRadioEventArgs ev)
        {
            try
            {
                if (ev.RadioItem != null)
                    Finish(ev.Player, ev.RadioItem, ZItemUsedEvent.Instance);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessingJailbird(PlayerProcessingJailbirdMessageEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.JailbirdItem != null && (ev.Message == JailbirdMessageType.AttackTriggered || ev.Message == JailbirdMessageType.ChargeLoadTriggered)
                    && Stops(ev.Player, ev.JailbirdItem))
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessedJailbird(PlayerProcessedJailbirdMessageEventArgs ev)
        {
            try
            {
                if (ev.JailbirdItem != null && (ev.Message == JailbirdMessageType.AttackPerformed || ev.Message == JailbirdMessageType.ChargeStarted))
                    Finish(ev.Player, ev.JailbirdItem, ZItemUsedEvent.Instance);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessingScp1509(PlayerProcessingScp1509MessageEventArgs ev)
        {
            try
            {
                if (ev.IsAllowed && ev.Scp1509Item != null && ev.Message == Scp1509MessageType.AttackTriggered && Stops(ev.Player, ev.Scp1509Item))
                    ev.IsAllowed = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessedScp1509(PlayerProcessedScp1509MessageEventArgs ev)
        {
            try
            {
                if (ev.Scp1509Item != null && ev.Message == Scp1509MessageType.AttackPerformed)
                    Finish(ev.Player, ev.Scp1509Item, ZItemUsedEvent.Instance);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private bool HoldsBlockedKeycard(Player player) => player != null && !player.IsBypassEnabled && player.CurrentItem is KeycardItem card
            && _states.TryGetValue(card.Serial, out State state) && state.Definition.Def.BlockUse;

        private void OnInteractingDoor(PlayerInteractingDoorEventArgs ev)
        {
            try
            {
                if (ev.CanOpen && ev.Door != null && ev.Door.Permissions != DoorPermissionFlags.None && HoldsBlockedKeycard(ev.Player))
                    ev.CanOpen = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnInteractingLocker(PlayerInteractingLockerEventArgs ev)
        {
            try
            {
                if (ev.CanOpen && ev.Chamber != null && ev.Chamber.RequiredPermissions != DoorPermissionFlags.None && HoldsBlockedKeycard(ev.Player))
                    ev.CanOpen = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnUnlockingGenerator(PlayerUnlockingGeneratorEventArgs ev)
        {
            try
            {
                if (ev.CanOpen && HoldsBlockedKeycard(ev.Player))
                    ev.CanOpen = false;
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }
    }
}
