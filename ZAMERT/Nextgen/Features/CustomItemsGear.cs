using System;
using System.Collections.Generic;
using System.Reflection;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Attachments;
using InventorySystem.Items.Firearms.Modules;
using InventorySystem.Items.Pickups;
using InventorySystem.Items.Usables;
using LabApi.Features.Wrappers;
using Mirror;
using UnityEngine;
using FirearmPickup = InventorySystem.Items.Firearms.FirearmPickup;

namespace ZamertNext.Features
{
    public sealed partial class ZCustomItems
    {
        private static readonly FieldInfo MagazineCapacity = typeof(MagazineModule).GetField("_defaultCapacity", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo CylinderCapacity = typeof(CylinderAmmoModule).GetField("_defaultCapacity", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo MagazineRounds = typeof(MagazineModule).GetField("SyncData", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo ActivationTime = typeof(Consumable).GetField("_activationTime", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly Dictionary<ushort, LightSourceToy> _glows = new Dictionary<ushort, LightSourceToy>();

        private void Announce(Player player, Definition definition, bool onPickup)
        {
            ZItemDef def = definition.Def;
            if (player == null || player.IsDestroyed || !(onPickup ? def.HintOnPickup : def.HintOnEquip))
                return;

            bool named = !string.IsNullOrWhiteSpace(def.Name);
            bool described = !string.IsNullOrWhiteSpace(def.Description);
            if (!named && !described)
                return;

            string text = named ? "<b>" + def.Name + "</b>" + (described ? "\n" + def.Description : string.Empty) : def.Description;
            ZScreen.Hint(player, text, def.HintSeconds > 0f ? def.HintSeconds : 4f);
        }

        private void AttachGlow(Pickup pickup)
        {
            if (pickup == null || pickup.IsDestroyed || !pickup.IsSpawned || !_states.TryGetValue(pickup.Serial, out State state) || string.IsNullOrWhiteSpace(state.Definition.Def.GlowColor))
                return;

            if (_glows.TryGetValue(pickup.Serial, out LightSourceToy existing) && existing != null && !existing.IsDestroyed && existing.Transform.parent == pickup.Transform)
                return;

            DestroyGlow(pickup.Serial);
            LightSourceToy light = LightSourceToy.Create(new Vector3(0f, 0.1f, 0f), Quaternion.identity, Vector3.one, pickup.Transform, false);
            light.Transform.SetLocalPositionAndRotation(new Vector3(0f, 0.1f, 0f), Quaternion.identity);
            light.Spawn();
            light.Color = ZValues.ToColor(state.Definition.Def.GlowColor);
            light.Intensity = 3f;
            light.Range = 3f;
            light.ShadowType = LightShadows.None;
            _glows[pickup.Serial] = light;
        }

        private void DestroyGlow(ushort serial)
        {
            if (_glows.TryGetValue(serial, out LightSourceToy light))
            {
                _glows.Remove(serial);
                DestroyToy(light);
            }
        }

        private static void DestroyToy(LightSourceToy light)
        {
            if (light != null && !light.IsDestroyed)
                NetworkServer.Destroy(light.GameObject);
        }

        public void Resize(Pickup pickup, Vector3 scale)
        {
            if (!Here(pickup) || scale.x <= 0f || scale.y <= 0f || scale.z <= 0f || (pickup.Transform.localScale - scale).sqrMagnitude < 0.00001f)
                return;

            DestroyGlow(pickup.Serial);
            pickup.Transform.localScale = scale;
            if (pickup.IsSpawned)
            {
                NetworkServer.UnSpawn(pickup.GameObject);
                NetworkServer.Spawn(pickup.GameObject);
            }

            AttachGlow(pickup);
        }

        private void Prepare(ItemBase item)
        {
            if (item == null || !_states.TryGetValue(item.ItemSerial, out State state))
                return;

            if (state.Definition.Def.BlockUse && item is Consumable consumable)
                ActivationTime?.SetValue(consumable, consumable.UseTime + 60f);

            if (item is Firearm firearm)
                PrepareFirearm(firearm, state);
        }

        private static void Restore(ItemBase item)
        {
            if (!InventoryItemLoader.AvailableItems.TryGetValue(item.ItemTypeId, out ItemBase template))
                return;

            if (item is Consumable consumable && template is Consumable original && ActivationTime != null)
                ActivationTime.SetValue(consumable, ActivationTime.GetValue(original));

            if (item is Firearm firearm && template is Firearm plain)
            {
                if (firearm.TryGetModule(out MagazineModule magazine) && plain.TryGetModule(out MagazineModule normal))
                    MagazineCapacity?.SetValue(magazine, MagazineCapacity.GetValue(normal));
                if (firearm.TryGetModule(out CylinderAmmoModule cylinder) && plain.TryGetModule(out CylinderAmmoModule round))
                    CylinderCapacity?.SetValue(cylinder, CylinderCapacity.GetValue(round));
            }
        }

        private void PrepareFirearm(Firearm firearm, State state)
        {
            ZItemDef def = state.Definition.Def;
            if (def.MagazineSize > 0)
                SetCapacity(firearm, def.MagazineSize);

            if (!state.Loaded)
            {
                state.Loaded = true;
                if (def.MagazineSize > 0 || def.InfiniteAmmo)
                    Fill(firearm);
            }
            else
            {
                GiveBackRounds(firearm, state.GroundRounds);
                if (def.InfiniteAmmo)
                    Fill(firearm);
                else
                    Unload(firearm);
            }

            state.GroundRounds = -1;
        }

        private static void SetCapacity(Firearm firearm, int size)
        {
            int modifier = (int)firearm.AttachmentsValue(AttachmentParam.MagazineCapacityModifier);
            if (firearm.TryGetModule(out MagazineModule magazine))
                MagazineCapacity?.SetValue(magazine, size - modifier);
            else if (firearm.TryGetModule(out CylinderAmmoModule cylinder))
                CylinderCapacity?.SetValue(cylinder, size - modifier);
        }

        private static void Fill(Firearm firearm)
        {
            if (firearm.TryGetModule(out MagazineModule magazine))
            {
                if (!magazine.MagazineInserted)
                    magazine.ServerInsertEmptyMagazine();
                magazine.ServerModifyAmmo(magazine.AmmoMax - magazine.AmmoStored);
            }
            else if (firearm.TryGetModule(out CylinderAmmoModule cylinder))
            {
                cylinder.ServerModifyAmmo(cylinder.AmmoMax - cylinder.AmmoStored);
            }
        }

        private static void KeepLoaded(Firearm firearm)
        {
            Fill(firearm);

            if (firearm.TryGetModule(out AutomaticActionModule action) && !action.OpenBolt && action.AmmoStored == 0)
            {
                action.AmmoStored = action.ChamberSize;
                action.BoltLocked = false;
                action.ServerResync();
            }
        }

        private static void Unload(Firearm firearm)
        {
            if (!firearm.TryGetModule(out MagazineModule magazine))
                return;

            int extra = magazine.AmmoStored - magazine.AmmoMax;
            if (extra <= 0)
                return;

            magazine.ServerModifyAmmo(-extra);
            firearm.Owner.inventory.ServerAddAmmo(magazine.AmmoType, extra);
        }

        private static void GiveBackRounds(Firearm firearm, int rounds)
        {
            if (rounds <= 0 || !firearm.TryGetModule(out MagazineModule magazine) || !magazine.MagazineInserted)
                return;

            int lost = Math.Min(rounds, magazine.AmmoMax) - magazine.AmmoStored;
            if (lost <= 0)
                return;

            Inventory inventory = firearm.Owner.inventory;
            inventory.ServerAddAmmo(magazine.AmmoType, -Math.Min(lost, (int)inventory.GetCurAmmo(magazine.AmmoType)));
            magazine.ServerModifyAmmo(lost);
        }

        private void LoadPickup(ItemPickupBase pickup, State state)
        {
            if (!(pickup is FirearmPickup firearm))
                return;

            state.Loaded = true;
            int size = state.Definition.Def.MagazineSize;
            if (firearm.Template.TryGetModule(out MagazineModule magazine))
            {
                if (!(MagazineRounds?.GetValue(null) is Dictionary<ushort, int> data))
                    return;

                state.GroundRounds = size > 0 ? size : magazine.AmmoMax;
                data[firearm.Info.Serial] = state.GroundRounds + 1;
            }
            else if (firearm.Template.TryGetModule(out CylinderAmmoModule cylinder))
            {
                int rounds = size > 0 ? size : cylinder.AmmoMax;
                CylinderAmmoModule.Chamber[] chambers = CylinderAmmoModule.GetChambersArrayForSerial(firearm.Info.Serial, rounds);
                for (int i = 0; i < rounds; i++)
                    chambers[i].ServerSyncState = CylinderAmmoModule.ChamberState.Live;
            }
        }

        private void RememberRounds(ushort serial)
        {
            if (_states.TryGetValue(serial, out State state) && state.Definition.Def.MagazineSize > 0
                && MagazineRounds?.GetValue(null) is Dictionary<ushort, int> data && data.TryGetValue(serial, out int value))
                state.GroundRounds = Math.Max(0, value - 1);
        }

        private void OnAttachmentsApplied(Firearm firearm)
        {
            try
            {
                if (firearm != null && firearm.Owner != null && _states.TryGetValue(firearm.ItemSerial, out State state) && state.Definition.Def.MagazineSize > 0)
                    SetCapacity(firearm, state.Definition.Def.MagazineSize);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void ChargeHeld()
        {
            foreach (Held held in _held.Values)
                if (held.Item is MicroHIDItem hid && hid.Base != null && _states.TryGetValue(held.Serial, out State state) && state.Definition.Def.InfiniteAmmo && hid.Energy < 1f)
                    hid.Energy = 1f;
        }
    }
}
