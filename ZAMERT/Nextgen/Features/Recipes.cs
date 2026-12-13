using System;
using System.Linq;
using InventorySystem;
using InventorySystem.Items;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Scp914;
using Scp914.Processors;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext.Features
{
    public sealed class ZRecipes : ZFeature
    {
        private string _input;
        private ushort _serial;
        private Player _player;

        public override int Order => 30;

        public override void Enable()
        {
            Scp914Events.ProcessingPickup += OnProcessingPickup;
            Scp914Events.ProcessingInventoryItem += OnProcessingInventoryItem;
            Scp914Events.ProcessedPickup += OnProcessedPickup;
            Scp914Events.ProcessedInventoryItem += OnProcessedInventoryItem;
            Scp914Events.ProcessedPlayer += OnProcessedPlayer;
        }

        public override void Disable()
        {
            Scp914Events.ProcessingPickup -= OnProcessingPickup;
            Scp914Events.ProcessingInventoryItem -= OnProcessingInventoryItem;
            Scp914Events.ProcessedPickup -= OnProcessedPickup;
            Scp914Events.ProcessedInventoryItem -= OnProcessedInventoryItem;
            Scp914Events.ProcessedPlayer -= OnProcessedPlayer;
        }

        public override void Start(ZProject project)
        {
            foreach (ZRecipeDef recipe in project.Bundle.Recipes)
            {
                if (recipe == null)
                    continue;

                ItemType type = ZCustomItems.Current?.Find(recipe.Input)?.Base ?? (ZItems.TryType(recipe.Input, out ItemType named) ? named : ItemType.None);
                if (InventoryItemLoader.AvailableItems.TryGetValue(type, out ItemBase item) && !item.TryGetComponent<Scp914ItemProcessor>(out _))
                    ZLog.Problem(project, new ZPlace { Label = ZText.Pick("Recipe ", "Tarif ") + recipe.Id },
                        ZText.Pick(ZText.F("SCP-914 never takes '{0}', so this recipe does nothing. Use another item.", recipe.Input),
                            ZText.FTr("SCP-914 '{0}' eşyasını hiç almaz, bu yüzden bu tarif bir işe yaramaz. Başka bir eşya kullan.", recipe.Input)));
            }
        }

        public static ZRecipeDef Find(string name, Scp914KnobSetting setting)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            ZRecipeDef general = null;
            foreach (ZProject project in ZNextgen.Projects.ToArray())
            {
                if (!project.Running)
                    continue;

                foreach (ZRecipeDef recipe in project.Bundle.Recipes)
                {
                    if (recipe == null || !ZNames.Same(recipe.Input, name) || recipe.Outcomes.All(x => x == null || x.Weight <= 0f))
                        continue;
                    if (string.IsNullOrEmpty(recipe.Setting))
                        general = general ?? recipe;
                    else if (ZNames.Same(recipe.Setting, setting.ToString()))
                        return recipe;
                }
            }

            return general;
        }

        public static ZOutcomeDef Choose(ZRecipeDef recipe)
        {
            float total = recipe.Outcomes.Where(x => x != null && x.Weight > 0f).Sum(x => x.Weight);
            if (total <= 0f)
                return null;

            float roll = Random.value * total;
            ZOutcomeDef last = null;
            foreach (ZOutcomeDef outcome in recipe.Outcomes)
            {
                if (outcome == null || outcome.Weight <= 0f)
                    continue;
                last = outcome;
                roll -= outcome.Weight;
                if (roll <= 0f)
                    return outcome;
            }

            return last;
        }

        private static string Normal(string text) => string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim();

        private static bool IsSame(string outcome) => ZNames.Same(Normal(outcome), "Same");

        private static bool IsNone(string outcome) => ZNames.Same(Normal(outcome), "None");

        private static void Upgraded(string input, object made, Player player, Scp914KnobSetting setting)
        {
            ZItemUpgradedEvent.Instance?.RaiseUpgraded(input, ZItems.NameOf(made), "player", player, "item", made, "setting", setting.ToString());
        }

        private static void Fail(Exception error) => ZLog.Problem(null, new ZPlace { Label = "SCP-914" }, error);

        private void OnProcessingPickup(Scp914ProcessingPickupEventArgs ev)
        {
            try
            {
                Pickup pickup = ev.Pickup;
                if (!ev.IsAllowed || !ZCustomItems.Here(pickup))
                    return;

                ZCustomItems items = ZCustomItems.Current;
                ZCustomItems.State state = null;
                bool custom = items != null && items.TryGetState(pickup.Serial, out state);
                string input = custom ? state.Definition.Id : pickup.Type.ToString();
                ZRecipeDef recipe = Find(input, ev.KnobSetting);
                ZOutcomeDef outcome = recipe == null ? null : Choose(recipe);
                if (outcome == null)
                {
                    if (custom && state.Definition.Def.Ignore914)
                    {
                        ev.IsAllowed = false;
                        pickup.Position = ev.NewPosition;
                        return;
                    }

                    _input = input;
                    _serial = pickup.Serial;
                    _player = null;
                    return;
                }

                ev.IsAllowed = false;
                string result = Normal(outcome.Item);
                Pickup made = null;
                if (IsNone(result))
                {
                    items?.Delete(pickup);
                }
                else if (IsSame(result) || !ZItems.Exists(result) || (made = ZCustomItems.SpawnNamed(result, ev.NewPosition, pickup.Rotation)) == null)
                {
                    pickup.Position = ev.NewPosition;
                    made = pickup;
                    result = "Same";
                }
                else
                {
                    items?.Delete(pickup);
                }

                ZCraftedEvent.Instance?.Raise(null, input, result, recipe.Id, ev.KnobSetting.ToString());
                Upgraded(input, made, null, ev.KnobSetting);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessedPickup(Scp914ProcessedPickupEventArgs ev)
        {
            try
            {
                Pickup made = ZCustomItems.Here(ev.Pickup) ? ev.Pickup : null;
                string input = _input ?? ZItems.NameOf(made);

                if (_input != null && (made == null || made.Serial != _serial))
                    ZCustomItems.Current?.Forget(_serial);
                _input = null;
                if (input.Length > 0)
                    Upgraded(input, made, null, ev.KnobSetting);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
        {
            try
            {
                Settle(ev.KnobSetting);
                Item item = ev.Item;
                Player player = ev.Player;
                if (!ev.IsAllowed || item == null || item.Base == null || player == null || player.IsDestroyed)
                    return;

                ZCustomItems items = ZCustomItems.Current;
                ZCustomItems.State state = null;
                bool custom = items != null && items.TryGetState(item.Serial, out state);
                string input = custom ? state.Definition.Id : item.Type.ToString();
                ZRecipeDef recipe = Find(input, ev.KnobSetting);
                ZOutcomeDef outcome = recipe == null ? null : Choose(recipe);
                if (outcome == null)
                {
                    if (custom && state.Definition.Def.Ignore914)
                    {
                        ev.IsAllowed = false;
                        return;
                    }

                    _input = input;
                    _serial = item.Serial;
                    _player = player;
                    return;
                }

                ev.IsAllowed = false;
                string result = Normal(outcome.Item);
                object made = item;
                if (IsNone(result))
                {
                    Remove(player, item);
                    made = null;
                }
                else if (IsSame(result) || !ZItems.Exists(result) || !(items == null || items.CanCreate(result)))
                {
                    result = "Same";
                }
                else
                {
                    Remove(player, item);
                    made = Replacement(player, result);
                }

                ZCraftedEvent.Instance?.Raise(player, input, result, recipe.Id, ev.KnobSetting.ToString());
                Upgraded(input, made, player, ev.KnobSetting);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessedInventoryItem(Scp914ProcessedInventoryItemEventArgs ev)
        {
            try
            {
                Item made = ev.Item?.Base == null ? null : ev.Item;
                string input = _input ?? ZItems.NameOf(made);
                if (_input != null && made != null && made.Serial != _serial)
                    ZCustomItems.Current?.Forget(_serial);
                _input = null;
                if (input.Length > 0)
                    Upgraded(input, made, ev.Player, ev.KnobSetting);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void OnProcessedPlayer(Scp914ProcessedPlayerEventArgs ev)
        {
            try
            {
                Settle(ev.KnobSetting);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private void Settle(Scp914KnobSetting setting)
        {
            if (_input == null || _player == null)
                return;

            string input = _input;
            Player player = _player;
            _input = null;
            _player = null;
            if (player.IsDestroyed || player.Inventory.UserInventory.Items.ContainsKey(_serial))
                return;

            Pickup left = Pickup.TryGet(_serial, out Pickup found) && ZCustomItems.Here(found) && found.IsSpawned ? found : null;
            if (left == null)
                ZCustomItems.Current?.Forget(_serial);
            Upgraded(input, left, player, setting);
        }

        private static void Remove(Player player, Item item)
        {
            ushort serial = item.Serial;
            player.RemoveItem(item);
            ZCustomItems.Current?.Forget(serial);
        }

        private static object Replacement(Player player, string name)
        {
            ZCustomItems.Definition definition = ZCustomItems.Current?.Find(name);
            if (definition == null || ZCustomItems.MayTake(player, definition.Def))
            {
                Item given = ZItems.Give(player, name);
                if (given != null)
                    return given;
                if (ZItems.TryType(name, out ItemType type) && ZItems.IsAmmo(type))
                    return null;
            }

            return ZCustomItems.SpawnNamed(name, player.Position, Quaternion.identity);
        }
    }
}
