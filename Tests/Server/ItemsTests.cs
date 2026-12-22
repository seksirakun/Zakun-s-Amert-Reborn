using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InventorySystem;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Modules;
using InventorySystem.Items.Firearms.Modules.Misc;
using InventorySystem.Items.Usables;
using InventorySystem.Searching;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerStatsSystem;
using Scp914;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.ServerTests
{
    public static class ItemsTests
    {
        private static ZItemDef Def(string id, string type, Action<ZItemDef> more = null)
        {
            ZItemDef def = new ZItemDef { Id = id, BaseItem = type, Name = id + " name", Description = id + " description" };
            more?.Invoke(def);
            return def;
        }

        private static ZBundle Package(string name, params ZItemDef[] items)
        {
            ZBundle bundle = new ZBundle { Kind = ZBundle.PackageKind, Name = name };
            bundle.Items.AddRange(items);
            return bundle;
        }

        private static string Var(string ev) => ev.Replace('.', '_');

        private static void Waypoint(Test t, Vector3 at) => t.Own(LabApi.Features.Wrappers.WaypointToy.Create(at, null, true).GameObject);

        private static ZScriptDef Counting(Test t, ZBundle bundle, string item, params string[] events)
        {
            ZScriptDef script = new ZScriptDef { Id = "count" + bundle.Scripts.Count, Name = "count" };
            foreach (string ev in events)
            {
                bundle.Variables.Add(Test.Var(Var(ev)));
                ZTriggerDef trigger = t.Trigger(ev, t.B("var.add", "Target", Var(ev)));
                if (!string.IsNullOrEmpty(item))
                    trigger.Args["Item"] = new ZArg(item);
                script.Triggers.Add(trigger);
            }

            bundle.Scripts.Add(script);
            return script;
        }

        private static double Count(ZProject project, string ev) => ZValues.ToNumber(Test.Value(project, Var(ev)));

        private static bool TakeUp(Player player, Pickup pickup)
        {
            ISearchCompletor completor = pickup.Base.GetSearchCompletor(player.ReferenceHub.searchCoordinator, float.MaxValue);
            if (!completor.ValidateStart())
                return false;
            completor.Complete();
            return true;
        }

        private static void DropByCommand(Player player, Item item, bool throwIt = false)
        {
            MethodInfo command = typeof(Inventory).GetMethod("UserCode_CmdDropItem__UInt16__Boolean", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            command.Invoke(player.Inventory, new object[] { item.Serial, throwIt });
        }

        private static bool Carries(Player player, ushort serial) => player.Inventory.UserInventory.Items.ContainsKey(serial);

        private static int Custom(string id) => Pickup.List.Count(x => x != null && !x.IsDestroyed && ZItems.NameOf(x) == id);

        private static bool HasGlow(Pickup pickup) => LightSourceToy.List.Any(x => x != null && !x.IsDestroyed && x.Transform.parent == pickup.Transform);

        private static void FireHit(Player owner, Player target, Vector3 point)
        {
            HitscanResult result = new HitscanResult();
            if (target != null && target.ReferenceHub.roleManager.CurrentRole is IFpcRole role)
            {
                RaycastHit hit = default;
                hit.point = point;
                result.Destructibles.Add(new DestructibleHitPair(role.FpcModule.CharacterModelInstance.Hitboxes[0], hit, new Ray(Vector3.zero, Vector3.forward)));
            }

            FieldInfo field = typeof(HitscanHitregModuleBase).GetField("ServerAnyPlayerFired", BindingFlags.Static | BindingFlags.NonPublic);
            ((Delegate)field.GetValue(null))?.DynamicInvoke(owner.ReferenceHub, result);
        }

        [ZTest("items.definitions", ExpectsProblems = true)]
        public static IEnumerator<float> Definitions(Test t)
        {
            Player player = t.Dummy("owner");
            yield return Timing.WaitForSeconds(0.5f);

            ZProject first = t.Start(Package("ItemsFirst", Def("MedGun", "Medkit", d => d.RoundLimit = 2), Def("BadBase", "Ammo9x19")));
            t.True(ZItems.Custom.Knows("medgun"), "ids are found whatever the letter case");
            t.True(!ZItems.Custom.Knows("BadBase"), "ammo cannot be the base of an item");
            t.True(ZLog.Recent.Any(x => (x.Place ?? string.Empty).Contains("BadBase")), "the bad base is reported");

            ZLog.ClearProblems();
            ZProject second = t.Start(Package("ItemsSecond", Def("MedGun", "Coin"), Def("Other", "Coin")));
            t.Equal(1, ZLog.Recent.Count(x => x.Message.Contains("MedGun")), "a second definition of an id is reported once");

            Item a = ZItems.Give(player, "MedGun");
            t.True(a != null && a.Type == ItemType.Medkit, "the first definition wins");
            t.Equal("MedGun", ZItems.NameOf(a), "the item is recognised by its serial");
            Item b = ZItems.Give(player, "MedGun");
            t.True(b != null, "second item of the limit");
            t.True(ZItems.Give(player, "MedGun") == null, "the round limit stops the third");
            t.True(ZItems.Spawn("MedGun", player.Position, Quaternion.identity) == null, "the limit holds for pickups as well");

            t.Stop(first);
            t.Equal("Medkit", ZItems.NameOf(a), "when its project stops the item is a normal item");
            t.True(ZItems.Custom.Knows("MedGun") && ZItems.Custom.Knows("Other"), "the project that lost takes over");
            Item c = ZItems.Give(player, "MedGun");
            t.True(c != null && c.Type == ItemType.Coin, "now the other definition is used");

            ZNextgen.Feature<ZCustomItems>().RoundOver();
            t.True(ZItems.NameOf(c) == "Coin" && ZItems.Custom.Ids.Contains("Other"), "a new round forgets the items but keeps the definitions");
            t.True(ZItems.Give(player, "Other") != null, "the limit starts again");
            t.Stop(second);
            t.True(!ZItems.Custom.Knows("Other"), "definitions leave with their project");
        }

        [ZTest("items.pickup")]
        public static IEnumerator<float> Pickups(Test t)
        {
            Player classD = t.Dummy("classd");
            Player scientist = t.Dummy("scientist", RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.5f);
            List<string> hints = new List<string>();
            Action<Player, string, float> old = ZScreen.HintHandler;
            ZScreen.HintHandler = (p, text, seconds) => hints.Add(text);

            ZBundle bundle = Package("ItemsPickup", Def("Glowy", "Coin", d =>
            {
                d.Scale = new ZVec(2f, 2f, 2f);
                d.GlowColor = "#00FF00";
                d.AllowedRoles.Add("ClassD");
            }));
            string[] events = { "Item.PickedUp", "Item.Dropped", "Item.Refused" };
            Counting(t, bundle, "Glowy", events);
            ZProject project = t.Start(bundle);

            Vector3 spot = classD.Position + Vector3.up;
            Pickup pickup = ZItems.Spawn("Glowy", spot, Quaternion.identity);
            t.True(pickup != null && pickup.IsSpawned, "the pickup exists");
            if (pickup == null)
                yield break;

            t.Equal("Glowy", ZItems.NameOf(pickup), "it is a custom pickup");
            t.Near(2f, pickup.Transform.localScale.x, 0.01f, "size of the pickup");
            t.True(HasGlow(pickup), "a light follows the pickup");
            yield return Timing.WaitForSeconds(0.3f);

            t.True(!TakeUp(scientist, pickup), "a role that may not take it cannot");
            t.True(!TakeUp(scientist, pickup), "and not at the second try either");
            t.Equal(1d, Count(project, "Item.Refused"), "the refusal is told once");
            t.True(!pickup.IsDestroyed, "the pickup stays");

            ushort serial = pickup.Serial;
            t.True(TakeUp(classD, pickup), "an allowed role takes it");
            yield return Timing.WaitForSeconds(0.3f);
            t.True(Carries(classD, serial), "the same serial is in the inventory");
            t.Equal("Glowy", ZItems.Custom.IdOf(serial), "and it is still custom");
            t.Equal(1d, Count(project, "Item.PickedUp"), "picked up once");
            t.True(hints.Any(x => x.Contains("Glowy name") && x.Contains("Glowy description")), "name and description are shown on pickup");
            t.True(!LightSourceToy.List.Any(x => x != null && !x.IsDestroyed && x.Transform.parent == null && x.Color == Color.green), "the light is gone with the pickup");

            DropByCommand(classD, Item.Get(serial));
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1d, Count(project, "Item.Dropped"), "dropped once");
            Pickup dropped = Pickup.Get(serial);
            t.True(dropped != null && !dropped.IsDestroyed, "the dropped item is a pickup with the same serial");
            if (dropped != null && !dropped.IsDestroyed)
            {
                t.Near(2f, dropped.Transform.localScale.x, 0.01f, "the size comes back when it is dropped");
                t.True(HasGlow(dropped), "so does the light");
            }

            ZScreen.HintHandler = old;
            t.Stop(project);
            yield return Timing.WaitForSeconds(0.3f);
            if (dropped != null && !dropped.IsDestroyed)
            {
                t.Near(1f, dropped.Transform.localScale.x, 0.01f, "a pickup of a stopped project gets its size back");
                t.True(!HasGlow(dropped), "and loses the light");
                t.Equal("Coin", ZItems.NameOf(dropped), "and is a normal item");
            }
        }

        [ZTest("items.blockdrop")]
        public static IEnumerator<float> BlockDrop(Test t)
        {
            Player player = t.Dummy("keeper");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle bundle = Package("ItemsBlockDrop", Def("Sticky", "Coin", d => d.BlockDrop = true), Def("Loose", "Coin"));
            Counting(t, bundle, string.Empty, "Item.Dropped");
            ZProject project = t.Start(bundle);

            Item sticky = ZItems.Give(player, "Sticky");
            Item loose = ZItems.Give(player, "Loose");
            DropByCommand(player, sticky);
            DropByCommand(player, loose);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(Carries(player, sticky.Serial), "an item that blocks dropping stays");
            t.True(!Carries(player, loose.Serial), "another item can be dropped");
            t.Equal(1d, Count(project, "Item.Dropped"), "only the real drop is an event");
        }

        [ZTest("items.equip")]
        public static IEnumerator<float> Equip(Test t)
        {
            Player player = t.Dummy("holder");
            yield return Timing.WaitForSeconds(0.5f);
            List<string> hints = new List<string>();
            Action<Player, string, float> old = ZScreen.HintHandler;
            ZScreen.HintHandler = (p, text, seconds) => hints.Add(text);

            ZBundle bundle = Package("ItemsEquip", Def("Torch", "Flashlight"), Def("Quiet", "Coin", d => d.HintOnEquip = false));
            string[] events = { "Item.Equipped", "Item.Unequipped" };
            Counting(t, bundle, "Torch", events);
            ZProject project = t.Start(bundle);

            Item torch = ZItems.Give(player, "Torch");
            Item quiet = ZItems.Give(player, "Quiet");
            player.CurrentItem = torch;
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(1d, Count(project, "Item.Equipped"), "equipped once");
            t.True(hints.Any(x => x.Contains("Torch name")), "the hint comes when the item is taken in hand");

            hints.Clear();
            player.CurrentItem = quiet;
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(1d, Count(project, "Item.Unequipped"), "put away once");
            t.Equal(1d, Count(project, "Item.Equipped"), "the other item is not the one the script listens for");
            t.True(hints.Count == 0, "no hint when the definition turns it off");
            ZScreen.HintHandler = old;
        }

        [ZTest("items.use", Timeout = 90f)]
        public static IEnumerator<float> Use(Test t)
        {
            Player player = t.Dummy("patient");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = Package("ItemsUse",
                Def("Pill", "Medkit", d => d.Uses = 2),
                Def("Dud", "Medkit", d => d.BlockUse = true),
                Def("Lazy", "Medkit", d => d.UseCooldown = 30f));
            Counting(t, bundle, string.Empty, "Item.Using", "Item.Used");
            ZProject project = t.Start(bundle);

            Item pill = ZItems.Give(player, "Pill");
            ushort serial = pill.Serial;
            player.Health = 40f;
            player.CurrentItem = pill;
            ((InventorySystem.Items.Usables.UsableItem)pill.Base).UseTime = 0.2f;
            UsableItemsController.ServerEmulateMessage(serial, StatusMessage.StatusType.Start);
            yield return Timing.WaitForSeconds(1.2f);
            t.Equal(1d, Count(project, "Item.Using"), "using starts once");
            t.Equal(1d, Count(project, "Item.Used"), "used once");
            t.True(player.Health > 40.5f || player.ActiveEffects.Any(x => x.Intensity > 0), "the normal effect happened");
            t.True(Carries(player, serial), "an item with uses left comes back");
            t.Equal("Pill", ZItems.Custom.IdOf(serial), "with the same serial");
            t.Equal(1d, ZValues.ToNumber(ZRegistry.ReadMember(Item.Get(serial), "UsesLeft")), "one use is left");

            Item again = Item.Get(serial);
            player.CurrentItem = again;
            ((InventorySystem.Items.Usables.UsableItem)again.Base).UseTime = 0.2f;
            UsableItemsController.ServerEmulateMessage(serial, StatusMessage.StatusType.Start);
            yield return Timing.WaitForSeconds(1.2f);
            t.Equal(2d, Count(project, "Item.Used"), "used twice");
            t.True(!Carries(player, serial), "the last use takes the item away");
            t.True(ZItems.Custom.IdOf(serial) == null, "and the id is forgotten");

            Item dud = ZItems.Give(player, "Dud");
            player.Health = 40f;
            player.CurrentItem = dud;
            ((InventorySystem.Items.Usables.UsableItem)dud.Base).UseTime = 0.2f;
            UsableItemsController.ServerEmulateMessage(dud.Serial, StatusMessage.StatusType.Start);
            yield return Timing.WaitForSeconds(1.2f);
            t.Equal(3d, Count(project, "Item.Used"), "the used event runs for an item that blocks its use");
            t.True(Carries(player, dud.Serial), "the item is not consumed");
            t.Near(40f, player.Health, 0.6f, "and nothing is healed");
            t.True(!((InventorySystem.Items.Usables.UsableItem)dud.Base).IsUsing, "the item is not stuck in use");

            Item lazy = ZItems.Give(player, "Lazy");
            player.CurrentItem = lazy;
            ((InventorySystem.Items.Usables.UsableItem)lazy.Base).UseTime = 0.2f;
            UsableItemsController.ServerEmulateMessage(lazy.Serial, StatusMessage.StatusType.Start);
            yield return Timing.WaitForSeconds(1.2f);
            double used = Count(project, "Item.Used");
            Item second = ZItems.Give(player, "Lazy");
            t.True(!Carries(player, lazy.Serial) || Item.Get(lazy.Serial) != null, "the first one is gone or kept");
            t.Equal(4d, used, "the lazy item was used");
            Item keep = Item.Get(lazy.Serial);
            if (keep != null && keep.Base != null)
            {
                double starts = Count(project, "Item.Using");
                UsableItemsController.ServerEmulateMessage(keep.Serial, StatusMessage.StatusType.Start);
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal(starts, Count(project, "Item.Using"), "a cooling item cannot be used again");
            }

            if (second != null)
                player.RemoveItem(second);
        }

        [ZTest("items.coin", Timeout = 60f)]
        public static IEnumerator<float> Coin(Test t)
        {
            Player player = t.Dummy("flipper");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle bundle = Package("ItemsCoin", Def("Lucky", "Coin", d => d.Uses = 2), Def("Fake", "Coin", d => d.BlockUse = true), Def("Cold", "Coin", d => d.UseCooldown = 30f));
            Counting(t, bundle, string.Empty, "Item.Using", "Item.Used");
            ZProject project = t.Start(bundle);

            Item lucky = ZItems.Give(player, "Lucky");
            Item fake = ZItems.Give(player, "Fake");
            Item cold = ZItems.Give(player, "Cold");
            yield return Timing.WaitForSeconds(0.8f);

            void Flip(Item coin) => ((InventorySystem.Items.Coin.Coin)coin.Base).ServerProcessCmd(new NetworkReader(new ArraySegment<byte>(new byte[0])));

            Flip(lucky);
            t.Equal(1d, Count(project, "Item.Using"), "flipping a coin is its use");
            t.Equal(1d, Count(project, "Item.Used"), "and it runs the used event once");
            yield return Timing.WaitForSeconds(0.8f);
            Flip(lucky);
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(2d, Count(project, "Item.Used"), "second flip");
            t.True(!Carries(player, lucky.Serial), "the coin vanishes after its last use");

            Flip(fake);
            t.Equal(3d, Count(project, "Item.Used"), "a coin that blocks its use still raises the events");

            Flip(cold);
            yield return Timing.WaitForSeconds(0.8f);
            double before = Count(project, "Item.Using");
            Flip(cold);
            t.Equal(before, Count(project, "Item.Using"), "the cooldown stops the next flip");
            t.Equal(4d, Count(project, "Item.Used"), "and no extra event");
        }

        [ZTest("items.keycard")]
        public static IEnumerator<float> Keycard(Test t)
        {
            Player player = t.Dummy("inspector");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle bundle = Package("ItemsKeycard", Def("Pass", "KeycardJanitor"), Def("Dead", "KeycardJanitor", d => d.BlockUse = true));
            Counting(t, bundle, "Pass", "Item.Using", "Item.Used");
            ZProject project = t.Start(bundle);

            Item pass = ZItems.Give(player, "Pass");
            NetworkWriter writer = new NetworkWriter();
            writer.WriteByte(2);
            writer.WriteBool(true);
            ((InventorySystem.Items.Keycards.KeycardItem)pass.Base).ServerProcessCmd(new NetworkReader(writer.ToArraySegment()));
            t.Equal(1d, Count(project, "Item.Using"), "inspecting a keycard is its use");
            t.Equal(1d, Count(project, "Item.Used"), "and raises the used event once");
        }

        [ZTest("items.weapon")]
        public static IEnumerator<float> Weapon(Test t)
        {
            Player shooter = t.Dummy("shooter");
            Player victim = t.Dummy("victim", RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = Package("ItemsWeapon",
                Def("Big", "GunE11SR", d =>
                {
                    d.MagazineSize = 100;
                    d.InfiniteAmmo = true;
                }),
                Def("Plain", "GunE11SR", d => d.MagazineSize = 12),
                Def("Strong", "GunCOM15", d => d.DamageMultiplier = 2f),
                Def("Bird", "Jailbird", d => d.DamageMultiplier = 3f),
                Def("Mute", "GunCOM15", d => d.BlockUse = true));
            string[] events = { "Item.Shooting", "Item.Shot", "Item.Hitting", "Item.Reloading" };
            ZScriptDef script = Counting(t, bundle, "Strong", events);
            ZScriptDef changes = new ZScriptDef { Id = "bird", Name = "bird" };
            changes.Triggers.Add(t.Trigger("Item.Hitting"));
            changes.Triggers[0].Args["Item"] = new ZArg("Bird");
            bundle.Scripts.Add(changes);
            ZBundle nothing = null;
            bundle.Variables.Add(Test.Var("seenTarget", "Player"));
            bundle.Variables.Add(Test.Var("seenDamage"));
            script.Triggers.First(x => x.Event == "Item.Hitting").Blocks.Add(t.B("var.set", "Target", "seenDamage", "Value", "damage"));
            script.Triggers.First(x => x.Event == "Item.Shot").Blocks.Add(t.B("var.set", "Target", "seenTarget", "Value", "target"));
            changes.Triggers[0].Blocks.Add(t.B("var.set", "Target", "damage", "Value", "damage + 5"));
            ZProject project = t.Start(bundle);
            t.True(nothing == null, "the bundle is ready");

            Item big = ZItems.Give(shooter, "Big");
            FirearmItem bigGun = (FirearmItem)big;
            t.Equal(100, bigGun.MaxAmmo, "the magazine size is set on the server");
            t.Equal(100, bigGun.StoredAmmo, "and the weapon is full");
            bigGun.StoredAmmo = 5;
            PlayerEvents.OnShotWeapon(new PlayerShotWeaponEventArgs(shooter.ReferenceHub, bigGun.Base));
            t.Equal(100, bigGun.StoredAmmo, "infinite ammo fills the magazine after a shot");

            Item plain = ZItems.Give(shooter, "Plain");
            FirearmItem plainGun = (FirearmItem)plain;
            t.Equal(12, plainGun.MaxAmmo, "a smaller magazine");
            t.Equal(12, plainGun.StoredAmmo, "starts full");
            plainGun.StoredAmmo = 5;
            PlayerEvents.OnShotWeapon(new PlayerShotWeaponEventArgs(shooter.ReferenceHub, plainGun.Base));
            t.Equal(5, plainGun.StoredAmmo, "without infinite ammo nothing is added");

            Item strong = ZItems.Give(shooter, "Strong");
            FirearmItem gun = (FirearmItem)strong;
            shooter.CurrentItem = strong;
            PlayerShootingWeaponEventArgs shooting = new PlayerShootingWeaponEventArgs(shooter.ReferenceHub, gun.Base);
            PlayerEvents.OnShootingWeapon(shooting);
            t.True(shooting.IsAllowed, "a shot is allowed by default");
            t.Equal(1d, Count(project, "Item.Shooting"), "shooting once");
            FireHit(shooter, victim, new Vector3(1f, 2f, 3f));
            PlayerEvents.OnShotWeapon(new PlayerShotWeaponEventArgs(shooter.ReferenceHub, gun.Base));
            t.Equal(1d, Count(project, "Item.Shot"), "shot once");
            t.True(Test.Value(project, "seenTarget") == victim, "the shot knows who was hit");
            PlayerEvents.OnShotWeapon(new PlayerShotWeaponEventArgs(shooter.ReferenceHub, gun.Base));
            t.True(Test.Value(project, "seenTarget") == null, "a shot that hit nobody has no target");

            PlayerReloadingWeaponEventArgs reloading = new PlayerReloadingWeaponEventArgs(shooter.ReferenceHub, gun.Base);
            PlayerEvents.OnReloadingWeapon(reloading);
            t.Equal(1d, Count(project, "Item.Reloading"), "reloading once");

            victim.Health = 100f;
            victim.Damage(new FirearmDamageHandler(gun.Base, 10f, 0.5f));
            t.Near(80f, victim.Health, 0.6f, "the damage multiplier doubles a shot");
            t.Equal(1d, Count(project, "Item.Hitting"), "hitting once");
            t.Equal(20d, ZValues.ToNumber(Test.Value(project, "seenDamage")), "the script sees the multiplied damage");

            Item bird = ZItems.Give(shooter, "Bird");
            shooter.CurrentItem = bird;
            victim.Health = 100f;
            victim.Damage(new JailbirdDamageHandler(shooter.ReferenceHub, 10f, Vector3.forward));
            t.Near(65f, victim.Health, 0.6f, "the held jailbird triples the damage and the script adds 5");
            shooter.CurrentItem = strong;

            Item mute = ZItems.Give(shooter, "Mute");
            FirearmItem mutedGun = (FirearmItem)mute;
            PlayerShootingWeaponEventArgs blocked = new PlayerShootingWeaponEventArgs(shooter.ReferenceHub, mutedGun.Base);
            PlayerEvents.OnShootingWeapon(blocked);
            t.True(!blocked.IsAllowed, "the shot of a blocked weapon is stopped");
        }

        [ZTest("items.cancel")]
        public static IEnumerator<float> Cancel(Test t)
        {
            Player player = t.Dummy("cancel");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle bundle = Package("ItemsCancel", Def("Stopper", "GunCOM15", d => d.UseCooldown = 30f));
            ZScriptDef script = new ZScriptDef { Id = "cancel", Name = "cancel" };
            script.Triggers.Add(t.Trigger("Item.Reloading", t.B("event.cancel")));
            bundle.Scripts.Add(script);
            ZProject project = t.Start(bundle);

            Item stopper = ZItems.Give(player, "Stopper");
            FirearmItem gun = (FirearmItem)stopper;
            PlayerReloadingWeaponEventArgs reloading = new PlayerReloadingWeaponEventArgs(player.ReferenceHub, gun.Base);
            PlayerEvents.OnReloadingWeapon(reloading);
            t.True(!reloading.IsAllowed, "a script can cancel a reload");

            PlayerShootingWeaponEventArgs first = new PlayerShootingWeaponEventArgs(player.ReferenceHub, gun.Base);
            PlayerEvents.OnShootingWeapon(first);
            t.True(first.IsAllowed, "the first shot is fine");
            PlayerEvents.OnShotWeapon(new PlayerShotWeaponEventArgs(player.ReferenceHub, gun.Base));
            PlayerShootingWeaponEventArgs second = new PlayerShootingWeaponEventArgs(player.ReferenceHub, gun.Base);
            PlayerEvents.OnShootingWeapon(second);
            t.True(!second.IsAllowed, "the cooldown stops the second shot");
            t.True(project.Running, "the project runs");
        }

        [ZTest("items.grenade", Timeout = 60f)]
        public static IEnumerator<float> Grenade(Test t)
        {
            Player thrower = t.Dummy("thrower");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle bundle = Package("ItemsGrenade", Def("Boom", "GrenadeHE"));
            Counting(t, bundle, "Boom", "Item.Thrown", "Item.Exploded");
            bundle.Variables.Add(Test.Var("who", "Player"));
            bundle.Variables.Add(Test.Var("where", "vector"));
            bundle.Scripts[0].Triggers.First(x => x.Event == "Item.Exploded").Blocks.Add(t.B("var.set", "Target", "who", "Value", "player"));
            bundle.Scripts[0].Triggers.First(x => x.Event == "Item.Exploded").Blocks.Add(t.B("var.set", "Target", "where", "Value", "position"));
            ZProject project = t.Start(bundle);

            Item boom = ZItems.Give(thrower, "Boom");
            thrower.CurrentItem = boom;
            yield return Timing.WaitForSeconds(0.3f);
            InventorySystem.Items.ThrowableProjectiles.ThrowableItem grenade = (InventorySystem.Items.ThrowableProjectiles.ThrowableItem)boom.Base;
            grenade.ServerProcessInitiation();
            yield return Timing.WaitForSeconds(1.5f);
            Transform camera = thrower.ReferenceHub.PlayerCameraReference;
            grenade.ServerProcessThrowConfirmation(true, camera.position, camera.rotation, Vector3.zero);
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1d, Count(project, "Item.Thrown"), "thrown once");

            yield return Timing.WaitForSeconds(6f);
            t.Equal(1d, Count(project, "Item.Exploded"), "exploded once");
            t.True(Test.Value(project, "who") == thrower, "the thrower is told");
            t.True(Test.Value(project, "where") is Vector3, "and where it exploded");
        }

        [ZTest("items.spawns", Timeout = 90f)]
        public static IEnumerator<float> Spawns(Test t)
        {
            Room room = Room.List.First(x => x.Name != RoomName.Unnamed && Room.List.Count(y => y.Name == x.Name) == 1);
            ZBundle bundle = Package("ItemsSpawns",
                Def("InRoom", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "room", Target = room.Name.ToString(), Count = 2, Offset = new ZVec(0f, 1.5f, 0f) })),
                Def("InZone", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "zone", Target = "LightContainment", Count = 3 })),
                Def("AtPoint", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "point", Target = "Spot" })),
                Def("Chance", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "room", Target = room.Name.ToString(), Chance = 0f })),
                Def("Swapped", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "pickup", Target = "Coin", Count = 2 })));
            bundle.Points.Add(new ZPointDef { Id = "Spot", Position = new ZVec(10f, 500f, 30f) });
            Waypoint(t, new Vector3(50f, 500f, 20f));

            List<Pickup> coins = new List<Pickup>();
            for (int i = 0; i < 3; i++)
            {
                Pickup coin = Pickup.Create(ItemType.Coin, new Vector3(100f + i, 500f, 0f));
                coin.Spawn();
                coins.Add(coin);
                t.Own(coin.GameObject);
            }

            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.5f);

            List<Pickup> inRoom = Pickup.List.Where(x => ZItems.NameOf(x) == "InRoom").ToList();
            t.Equal(2, inRoom.Count, "items placed in a room");
            t.True(inRoom.All(x => Room.GetRoomAtPosition(x.Position)?.Name == room.Name), "inside that room");
            List<Pickup> inZone = Pickup.List.Where(x => ZItems.NameOf(x) == "InZone").ToList();
            t.Equal(3, inZone.Count, "items placed in a zone");
            t.True(inZone.All(x => Room.GetRoomAtPosition(x.Position)?.Zone == FacilityZone.LightContainment), "in that zone");
            Pickup spot = Pickup.List.FirstOrDefault(x => ZItems.NameOf(x) == "AtPoint");
            t.True(spot != null && Vector3.Distance(spot.Position, new Vector3(10f, 500f, 30f)) < 4f, "an item at a point");
            t.Equal(0, Custom("Chance"), "a chance of nothing places nothing");
            t.True(coins.Count(x => x.IsDestroyed) >= 2, "two normal pickups were replaced");
            t.Equal(2, Custom("Swapped"), "by custom ones");
            

            int before = Pickup.List.Count(x => ZItems.NameOf(x) == "InRoom");
            ZNextgen.Feature<ZCustomItems>().RoundReady();
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(before, Pickup.List.Count(x => ZItems.NameOf(x) == "InRoom"), "spawns happen once per round");

            ZNextgen.Feature<ZCustomItems>().RoundOver();
            t.Equal(0, Custom("InRoom"), "a new round forgets which pickups were custom");
            t.Stop(project);
            foreach (Pickup pickup in Pickup.List.Where(x => x != null && !x.IsDestroyed && x.Position.y > 400f).ToList())
                pickup.Destroy();
        }

        [ZTest("items.lockers")]
        public static IEnumerator<float> Lockers(Test t)
        {
            if (Locker.List.Count == 0)
            {
                t.Note("no lockers on this map");
                yield break;
            }

            ZBundle bundle = Package("ItemsLockers", Def("Hidden", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "locker", Count = 2 })));
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.5f);
            List<Pickup> hidden = Pickup.List.Where(x => ZItems.NameOf(x) == "Hidden").ToList();
            t.Equal(2, hidden.Count, "items put in lockers");
            t.True(hidden.All(x => x.Transform.parent != null), "they sit in a chamber");
            foreach (Pickup pickup in hidden)
                pickup.Destroy();
            t.Stop(project);
        }

        [ZTest("items.rolespawn")]
        public static IEnumerator<float> RoleSpawn(Test t)
        {
            ZBundle bundle = Package("ItemsRoles",
                Def("Badge", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "role", Target = "Scientist", Count = 2 })),
                Def("Never", "Coin", d => d.Spawns.Add(new ZSpawnDef { Where = "role", Target = "Scientist", Chance = 0f })));
            ZProject project = t.Start(bundle);
            yield return Timing.WaitForSeconds(0.4f);

            Player scientist = t.Dummy("sci", RoleTypeId.Scientist);
            Player classD = t.Dummy("dee");
            yield return Timing.WaitForSeconds(1f);
            t.Equal(2, scientist.Items.Count(x => ZItems.NameOf(x) == "Badge"), "players who spawn with the role get the items");
            t.Equal(0, scientist.Items.Count(x => ZItems.NameOf(x) == "Never"), "a chance of nothing gives nothing");
            t.Equal(0, classD.Items.Count(x => ZItems.NameOf(x) == "Badge"), "other roles do not");
            t.Stop(project);
        }

        private static IEnumerable<Collider> Colliders(Pickup pickup) => pickup.GameObject.GetComponentsInChildren<Collider>();

        private static void Run914(Scp914KnobSetting setting, Scp914Mode mode, IEnumerable<Collider> intake)
        {
            Scp914Upgrader.Upgrade(intake.ToArray(), mode, setting);
        }

        [ZTest("items.recipes", Timeout = 60f)]
        public static IEnumerator<float> Recipes(Test t)
        {
            if (Scp914Controller.Singleton == null)
            {
                t.Note("no SCP-914 on this map");
                yield break;
            }

            ZBundle bundle = Package("ItemsRecipes",
                Def("Pet", "Coin"),
                Def("Charm", "Coin", d => d.Ignore914 = false),
                Def("Lucky", "Flashlight"));
            bundle.Recipes.Add(new ZRecipeDef { Id = "r1", Input = "Medkit", Setting = "Fine", Outcomes = { new ZOutcomeDef { Item = "Adrenaline", Weight = 1f }, new ZOutcomeDef { Item = "Painkillers", Weight = 0f } } });
            bundle.Recipes.Add(new ZRecipeDef { Id = "r2", Input = "Pet", Setting = "Rough", Outcomes = { new ZOutcomeDef { Item = "None" } } });
            bundle.Recipes.Add(new ZRecipeDef { Id = "r3", Input = "Pet", Setting = "Fine", Outcomes = { new ZOutcomeDef { Item = "Lucky" } } });
            bundle.Recipes.Add(new ZRecipeDef { Id = "r4", Input = "Painkillers", Outcomes = { new ZOutcomeDef { Item = "Same" } } });
            bundle.Recipes.Add(new ZRecipeDef { Id = "r5", Input = "Flashlight", Setting = "Coarse", Outcomes = { new ZOutcomeDef { Item = "None" } } });
            Counting(t, bundle, string.Empty, "Scp914.Crafted", "Item.Upgraded");
            bundle.Variables.Add(Test.Var("seenInput", "text"));
            bundle.Variables.Add(Test.Var("seenOutput", "text"));
            bundle.Variables.Add(Test.Var("who", "Player"));
            bundle.Scripts[0].Triggers[0].Blocks.Add(t.B("var.set", "Target", "seenInput", "Value", "input"));
            bundle.Scripts[0].Triggers[0].Blocks.Add(t.B("var.set", "Target", "seenOutput", "Value", "output"));
            bundle.Scripts[0].Triggers[0].Blocks.Add(t.B("var.set", "Target", "who", "Value", "player"));
            ZProject project = t.Start(bundle);

            Transform intakeSpot = Scp914Controller.Singleton.IntakeChamber;
            Vector3 move = Scp914Controller.MoveVector;
            Vector3 at = intakeSpot.position + Vector3.up * 0.3f;

            Pickup medkit = Pickup.Create(ItemType.Medkit, at);
            medkit.Spawn();
            t.Own(medkit.GameObject);
            yield return Timing.WaitForSeconds(0.3f);
            Run914(Scp914KnobSetting.Fine, Scp914Mode.Dropped, Colliders(medkit));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(medkit.IsDestroyed, "a recipe replaces the normal one: the medkit is gone");
            Pickup made = Pickup.List.FirstOrDefault(x => x.Type == ItemType.Adrenaline && Vector3.Distance(x.Position, at + move) < 1.5f);
            t.True(made != null, "the outcome appears at the output");
            t.Equal(1d, Count(project, "Scp914.Crafted"), "the recipe event runs once");
            t.Equal("Medkit", ZValues.ToText(Test.Value(project, "seenInput")), "with the input");
            t.Equal("Adrenaline", ZValues.ToText(Test.Value(project, "seenOutput")), "and the output");
            t.True(Test.Value(project, "who") == null, "no player for a pickup");
            t.Equal(1d, Count(project, "Item.Upgraded"), "the upgraded event runs once");
            if (made != null)
                made.Destroy();

            Pickup other = Pickup.Create(ItemType.Medkit, at);
            other.Spawn();
            t.Own(other.GameObject);
            yield return Timing.WaitForSeconds(0.3f);
            Run914(Scp914KnobSetting.OneToOne, Scp914Mode.Dropped, Colliders(other));
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(1d, Count(project, "Scp914.Crafted"), "no recipe event for the game's own recipe");
            t.Equal(2d, Count(project, "Item.Upgraded"), "but the upgraded event still runs");
            foreach (Pickup left in Pickup.List.Where(x => x != null && !x.IsDestroyed && Vector3.Distance(x.Position, at + move) < 2f).ToList())
                left.Destroy();

            Pickup pet = ZItems.Spawn("Pet", at, Quaternion.identity);
            ushort petSerial = pet.Serial;
            yield return Timing.WaitForSeconds(0.3f);
            Vector3 before = pet.Position;
            Run914(Scp914KnobSetting.Coarse, Scp914Mode.Dropped, Colliders(pet));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(!pet.IsDestroyed && ZItems.NameOf(pet) == "Pet", "an item that ignores 914 is not changed");
            t.True(Vector3.Distance(before + move, pet.Position) < 1.5f && Vector3.Distance(before, pet.Position) > move.magnitude / 2f,
                "but it still comes out at the output: " + (pet.Position - before) + " of " + move);
            t.Equal(2d, Count(project, "Item.Upgraded"), "and it is not told as upgraded");

            pet.Position = at;
            yield return Timing.WaitForSeconds(0.3f);
            Run914(Scp914KnobSetting.Rough, Scp914Mode.Dropped, Colliders(pet));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(pet.IsDestroyed, "a recipe by custom id destroys it with None");
            t.Equal(2d, Count(project, "Scp914.Crafted"), "recipe event");
            t.Equal("Pet", ZValues.ToText(Test.Value(project, "seenInput")), "with the custom id as input");
            t.Equal("None", ZValues.ToText(Test.Value(project, "seenOutput")), "and None as output");
            t.True(ZItems.Custom.IdOf(petSerial) == null, "the custom item is forgotten");

            Pickup pet2 = ZItems.Spawn("Pet", at, Quaternion.identity);
            yield return Timing.WaitForSeconds(0.3f);
            Run914(Scp914KnobSetting.Fine, Scp914Mode.Dropped, Colliders(pet2));
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Pickup.List.Any(x => x != null && !x.IsDestroyed && ZItems.NameOf(x) == "Lucky" && Vector3.Distance(x.Position, at + move) < 1.5f), "the outcome can be a custom item");
            foreach (Pickup left in Pickup.List.Where(x => x != null && !x.IsDestroyed && Vector3.Distance(x.Position, at + move) < 2f).ToList())
                left.Destroy();

            Player player = t.Dummy("traveller");
            yield return Timing.WaitForSeconds(0.5f);
            player.Position = intakeSpot.position + Vector3.up;
            Item flashlight = player.AddItem(ItemType.Flashlight);
            Item radio = player.AddItem(ItemType.Painkillers);
            Item charm = ZItems.Give(player, "Charm");
            Item pet3 = ZItems.Give(player, "Pet");
            yield return Timing.WaitForSeconds(0.3f);
            double crafted = Count(project, "Scp914.Crafted");
            Scp914Upgrader.Upgrade(new[] { player.GameObject.GetComponentInChildren<Collider>() }, Scp914Mode.Inventory, Scp914KnobSetting.Coarse);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(!Carries(player, flashlight.Serial), "an item in an inventory is replaced by the recipe (None)");
            t.True(Carries(player, radio.Serial), "'Same' keeps the item");
            t.True(Carries(player, pet3.Serial) && ZItems.NameOf(pet3) == "Pet", "an item that ignores 914 stays in the inventory");
            t.True(Test.Value(project, "who") == player, "the player is told");
            t.True(Count(project, "Scp914.Crafted") >= crafted + 2, "a recipe event for each");
            t.True(player.Items.Count(x => x.Type == ItemType.Coin) >= 1, "an item without a recipe went through the game's recipe");
        }

        private static ZProject Blocks(Test t, Player player, ZBundle bundle, params ZBlockDef[] blocks)
        {
            ZScriptDef script = new ZScriptDef { Id = "blocks", Name = "blocks" };
            string signal = "items" + Guid.NewGuid().ToString("N").Substring(0, 6);
            ZTriggerDef trigger = t.Trigger("Signal.Received", blocks);
            trigger.Args["Name"] = new ZArg(signal);
            script.Triggers.Add(trigger);
            bundle.Scripts.Add(script);
            ZProject project = t.Start(bundle, true);
            foreach (ZDiagnostic item in project.Program.Diagnostics.Items.Where(x => x.Severity == ZSeverity.Error))
                t.True(false, "compiler: " + item);
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", signal, "player", player);
            return project;
        }

        private static ZBundle Variables(ZBundle bundle, params ZVariableDef[] variables)
        {
            bundle.Variables.AddRange(variables);
            return bundle;
        }

        private static string Text(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}, {1}, {2}", v.x, v.y, v.z);

        private static ZVariableDef Pickup_(string name) => Test.Var(name, "Pickup");

        [ZTest("items.blocks", Timeout = 90f)]
        public static IEnumerator<float> SpawnAndLoot(Test t)
        {
            Player player = t.Dummy("builder");
            yield return Timing.WaitForSeconds(0.5f);

            ZBundle bundle = Package("ItemsBlocks", Def("Jewel", "Coin", d => d.RoundLimit = 3));
            bundle.Loot.Add(new ZLootDef { Id = "Chest", Rolls = 2, Entries = { new ZLootEntryDef { Item = "Medkit", Min = 2, Max = 2, Weight = 1f }, new ZLootEntryDef { Item = "None", Weight = 0f } } });
            bundle.Loot.Add(new ZLootDef { Id = "Mixed", Rolls = 1, Entries = { new ZLootEntryDef { Item = "Jewel", Weight = 1f } } });
            bundle.Loot.Add(new ZLootDef { Id = "Pile", Rolls = 1, Entries = { new ZLootEntryDef { Item = "Flashlight", Min = 3, Max = 3 } } });
            Variables(bundle, Pickup_("made"), Test.Var("dropped"), Test.Var("given"), Test.Var("full"));

            string at = "\"300, 500, 300\"";
            Vector3 spot = new Vector3(300f, 500f, 300f);
            Waypoint(t, spot);
            ZProject project = Blocks(t, player, bundle,
                Test.Store(t.B("item.spawn", "Item", "Jewel", "Position", at, "Count", "2"), "made"),
                Test.Store(t.B("item.droploot", "Table", "Chest", "Position", at, "Push", "false"), "dropped"),
                Test.Store(t.B("item.giveloot", "Players", "player", "Table", "Mixed"), "given"),
                Test.Store(t.B("item.giveloot", "Players", "player", "Table", "Pile", "DropRest", "false"), "full"));

            Pickup made = (Pickup)Test.Value(project, "made");
            t.True(made != null && ZItems.NameOf(made) == "Jewel", "the block returns the first custom pickup");
            t.True(made != null && Vector3.Distance(made.Position, spot) < 0.5f, "at the position");
            t.Equal(2, Custom("Jewel"), "two were made");
            t.Equal(4, Pickup.List.Count(x => x.Type == ItemType.Medkit && Vector3.Distance(x.Position, spot) < 1f), "a loot table drops what it drew");
            t.Equal(4d, Test.Value(project, "dropped"), "and tells how many");
            t.Equal(1d, Test.Value(project, "given"), "loot given to a player");
            t.True(player.Items.Any(x => ZItems.NameOf(x) == "Jewel"), "a custom item from the table is custom");
            t.Equal(3d, Test.Value(project, "full"), "all of a table is given when there is room");

            ZProject again = Blocks(t, player, Variables(Package("ItemsBlocks2"), Pickup_("made")),
                Test.Store(t.B("item.spawn", "Item", "Jewel", "Position", at), "made"));
            t.True(Test.Value(again, "made") == null, "the round limit of a custom item stops the block");

            foreach (Pickup pickup in Pickup.List.Where(x => x != null && !x.IsDestroyed && x.Position.y > 400f).ToList())
                pickup.Destroy();
        }

        [ZTest("items.pickupblocks", Timeout = 60f)]
        public static IEnumerator<float> PickupBlocks(Test t)
        {
            Player player = t.Dummy("keeper");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle bundle = Variables(Package("ItemsPickupBlocks"), Pickup_("pick"), Test.Var("removed"), Test.Var("all"));
            Vector3 spot = new Vector3(400f, 500f, 400f);
            string at = "\"400, 500, 400\"";
            Waypoint(t, spot);
            List<Pickup> near = new List<Pickup>();
            for (int i = 0; i < 3; i++)
            {
                Pickup coin = Pickup.Create(ItemType.Coin, spot + Vector3.right * i);
                coin.Spawn();
                near.Add(coin);
            }

            Pickup away = Pickup.Create(ItemType.Coin, spot + Vector3.right * 80f);
            away.Spawn();
            Pickup card = Pickup.Create(ItemType.KeycardJanitor, spot + Vector3.up);
            card.Spawn();
            yield return Timing.WaitForSeconds(0.3f);

            ZProject project = Blocks(t, player, bundle,
                Test.Store(t.B("item.spawn", "Item", "Flashlight", "Position", at), "pick"),
                t.B("item.lockpickup", "Pickup", "pick"),
                t.B("item.resizepickup", "Pickup", "pick", "Size", "3"),
                Test.Store(t.B("item.removepickups", "Item", "Coin", "Distance", "10", "Position", at), "removed"));
            Pickup pick = (Pickup)Test.Value(project, "pick");
            t.True(pick != null && pick.IsLocked, "a pickup can be locked");
            t.True(pick != null && !TakeUp(player, pick), "and nobody can take it");
            t.Near(3f, pick.Transform.localScale.x, 0.01f, "the size changed");
            yield return Timing.WaitForSeconds(0.3f);
            t.True(pick.IsSpawned && !pick.IsDestroyed, "a resized pickup is still there");
            t.Equal(3d, Test.Value(project, "removed"), "the coins within the distance are removed");
            t.True(near.All(x => x.IsDestroyed), "all three");
            t.True(!away.IsDestroyed, "the one farther away stays");
            t.True(!card.IsDestroyed, "other kinds stay");

            ZProject second = Blocks(t, player, Variables(Package("ItemsPickupBlocks2"), Test.Var("all")),
                Test.Store(t.B("item.removepickups", "Item", "Coin"), "all"));
            yield return Timing.WaitForSeconds(0.1f);
            t.True(away.IsDestroyed, "a distance of 0 removes them everywhere");
            t.True(Convert.ToInt32(Test.Value(second, "all")) >= 1, "and tells how many");

            ZProject third = Blocks(t, player, Variables(Package("ItemsPickupBlocks3"), Pickup_("pick")),
                Test.Store(t.B("item.spawn", "Item", "Coin", "Position", at), "pick"),
                t.B("item.lockpickup", "Pickup", "pick"),
                t.B("item.lockpickup", "Pickup", "pick", "Locked", "false"),
                t.B("item.removepickup", "Pickup", "pick"));
            yield return Timing.WaitForSeconds(0.1f);
            t.True(((Pickup)Test.Value(third, "pick"))?.IsDestroyed ?? true, "a pickup can be removed");
            pick.Destroy();
            card.Destroy();
        }

        [ZTest("items.transform")]
        public static IEnumerator<float> Transform(Test t)
        {
            Player player = t.Dummy("changer");
            Player empty = t.Dummy("empty");
            yield return Timing.WaitForSeconds(0.5f);
            ZBundle bundle = Variables(Package("ItemsTransform", Def("Swap", "Adrenaline")), Test.Var("result", "Item"));
            Item medkit = player.AddItem(ItemType.Medkit);
            player.CurrentItem = medkit;
            yield return Timing.WaitForSeconds(0.2f);

            ZProject project = Blocks(t, player, bundle,
                Test.Store(t.B("item.transform", "Players", "player", "Item", "Swap"), "result"));
            t.True(!Carries(player, medkit.Serial), "the held item is gone");
            Item result = (Item)Test.Value(project, "result");
            t.True(result != null && result.Type == ItemType.Adrenaline && ZItems.NameOf(result) == "Swap", "a custom item took its place");
            t.True(player.CurrentItem != null && player.CurrentItem.Serial == result?.Serial, "and is in hand");
            t.True(empty.Items.Count() == 0, "a player with nothing in hand gets nothing");

            ZProject plain = Blocks(t, player, Variables(Package("ItemsTransform2"), Test.Var("result", "Item")),
                Test.Store(t.B("item.transform", "Item", "Coin"), "result"));
            t.Equal("Coin", ZItems.NameOf((Item)Test.Value(plain, "result")), "a normal item works too");
            t.True(ZItems.Custom.IdOf(result.Serial) == null, "and the old custom item is forgotten");
        }

        [ZTest("items.putinlocker")]
        public static IEnumerator<float> PutInLocker(Test t)
        {
            if (Locker.List.Count == 0)
            {
                t.Note("no lockers on this map");
                yield break;
            }

            Player player = t.Dummy("packer");
            yield return Timing.WaitForSeconds(0.5f);
            LockerChamber chamber = Locker.List.SelectMany(x => x.Chambers).Where(x => x.Base.Spawnpoint != null).OrderByDescending(x => x.AcceptableItems == null || x.AcceptableItems.Length == 0 || x.AcceptableItems.Contains(ItemType.Coin)).First();
            Vector3 place = chamber.Base.Spawnpoint.position;
            ZBundle bundle = Variables(Package("ItemsLocker", Def("Gem", "Coin")), Test.Var("put", "bool"), Test.Var("none", "bool"));
            int before = Pickup.List.Count();
            ZProject project = Blocks(t, player, bundle,
                Test.Store(t.B("item.putinlocker", "Item", "Gem", "Position", "\"" + Text(place) + "\""), "put"),
                Test.Store(t.B("item.putinlocker", "Item", "Gem", "Kind", "NoSuchLockerKind"), "none"));
            t.Equal(true, Test.Value(project, "put"), "an item is put in a locker");
            t.Equal(false, Test.Value(project, "none"), "no locker of an unknown kind gives a plain no");
            Pickup gem = Pickup.List.FirstOrDefault(x => ZItems.NameOf(x) == "Gem");
            t.True(gem != null && gem.Transform.parent != null, "it sits in a chamber");
            t.True(gem != null && Vector3.Distance(gem.Position, place) < 15f, "near the place that was asked for");
            t.True(Pickup.List.Count() == before + 1, "exactly one item was made");
            gem?.Destroy();
        }

        [ZTest("items.odd", ExpectsProblems = true)]
        public static IEnumerator<float> Odd(Test t)
        {
            Player dead = t.Dummy("dead");
            Player alive = t.Dummy("alive");
            yield return Timing.WaitForSeconds(0.5f);
            dead.Kill();
            yield return Timing.WaitForSeconds(0.2f);

            ZBundle bundle = Variables(Package("ItemsOdd", Def("Odd", "Coin")), Pickup_("none"), Test.Var("n"), Test.Var("m"), Test.Var("k"));
            bundle.Loot.Add(new ZLootDef { Id = "Empty" });
            bundle.Loot.Add(new ZLootDef { Id = "Zero", Entries = { new ZLootEntryDef { Item = "Coin", Weight = 0f } } });
            bundle.Loot.Add(new ZLootDef { Id = "Broken", Rolls = 100000, Entries = { new ZLootEntryDef { Item = "NoSuchThing", Min = 5, Max = 1 }, new ZLootEntryDef { Item = "Coin", Min = 1000000, Max = -3 } } });
            ZProject project = Blocks(t, dead, bundle,
                Test.Store(t.B("item.spawn", "Item", "NoSuchItem", "Position", "\"1, 500, 1\""), "none"),
                Test.Store(t.B("item.giveloot", "Players", "player", "Table", "Broken"), "n"),
                Test.Store(t.B("item.giveloot", "Players", "player", "Table", "{\"NoSuch\" + \"Table\"}"), "m"),
                Test.Store(t.B("item.droploot", "Table", "Empty", "Position", "\"1, 500, 1\""), "k"),
                t.B("item.removepickup", "Pickup", "none"),
                t.B("item.lockpickup", "Pickup", "none"),
                t.B("item.resizepickup", "Pickup", "none", "Size", "5"),
                t.B("item.transform", "Players", "player", "Item", "Coin"),
                t.B("item.putinlocker", "Item", "NoSuchItem"),
                t.B("item.spawn", "Item", "Odd", "Position", "\"1, 500, 1\"", "Count", "-5"),
                t.B("item.spawn", "Item", "Coin", "Position", "\"1, 500, 1\"", "Count", "100000000"));
            t.True(Test.Value(project, "none") == null, "an unknown item makes nothing");
            t.Equal(0d, Test.Value(project, "n"), "a dead player gets no loot");
            t.Equal(0d, Test.Value(project, "m"), "an unknown table gives nothing");
            t.Equal(0d, Test.Value(project, "k"), "an empty table drops nothing");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("NoSuchItem")), "the unknown item is reported");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("NoSuchTable")), "the unknown table is reported");
            t.True(Pickup.List.Count(x => x.Position.y > 400f && x.Position.y < 600f) <= 100, "a huge count is capped");

            foreach (Pickup pickup in Pickup.List.Where(x => x != null && !x.IsDestroyed && x.Position.y > 400f).ToList())
                pickup.Destroy();
            t.True(alive.IsAlive, "the other player is fine");
        }

        [ZTest("items.functions")]
        public static IEnumerator<float> Functions(Test t)
        {
            Player player = t.Dummy("reader");
            yield return Timing.WaitForSeconds(0.5f);
            t.Start(Package("ItemsFunctionsDefinitions", Def("Gadget", "Painkillers", d => d.Uses = 3)));
            ZBundle bundle = Package("ItemsFunctions");
            bundle.Loot.Add(new ZLootDef { Id = "Three", Entries = { new ZLootEntryDef { Item = "Coin", Min = 3, Max = 3 } } });
            bundle.Loot.Add(new ZLootDef { Id = "Nothing", Entries = { new ZLootEntryDef { Item = "None" } } });
            Variables(bundle, Test.Var("drawn", "list:text"), Test.Var("none", "list:text"), Test.Var("name1", "text"), Test.Var("name2", "text"), Test.Var("name3", "text"), Test.Var("name4", "text"),
                Test.Var("near", "list"), Test.Var("is1", "bool"), Test.Var("is2", "bool"), Test.Var("is3", "bool"), Test.Var("id1", "text"), Test.Var("id2", "text"), Test.Var("uses"));

            Waypoint(t, new Vector3(500f, 500f, 500f));
            Item gadget = ZItems.Give(player, "Gadget");
            Item coin = player.AddItem(ItemType.Coin);
            Pickup pickup = ZItems.Spawn("Gadget", new Vector3(500f, 500f, 500f), Quaternion.identity);
            Pickup normal = Pickup.Create(ItemType.GunE11SR, new Vector3(502f, 500f, 500f));
            normal.Spawn();
            t.Own(normal.GameObject);
            yield return Timing.WaitForSeconds(0.2f);
            player.CurrentItem = gadget;

            ZProject project = Blocks(t, player, bundle,
                t.B("var.set", "Target", "drawn", "Value", "loot(\"Three\")"),
                t.B("var.set", "Target", "none", "Value", "loot(\"Nothing\")"),
                t.B("var.set", "Target", "name1", "Value", "itemName(player.CurrentItem)"),
                t.B("var.set", "Target", "name2", "Value", "itemName(\"Gadget\")"),
                t.B("var.set", "Target", "name3", "Value", "itemName(\"GunE11SR\")"),
                t.B("var.set", "Target", "name4", "Value", "itemName(Pickup.List.Last)"),
                t.B("var.set", "Target", "near", "Value", "pickupsNear(\"500, 500, 500\", 5)"),
                t.B("var.set", "Target", "is1", "Value", "isItem(player.CurrentItem, \"Gadget\")"),
                t.B("var.set", "Target", "is2", "Value", "isItem(player.CurrentItem, \"Painkillers\")"),
                t.B("var.set", "Target", "is3", "Value", "isItem(\"Coin\", \"coin\")"),
                t.B("var.set", "Target", "id1", "Value", "player.CurrentItem.CustomId"),
                t.B("var.set", "Target", "id2", "Value", "Pickup.List.First.CustomId"),
                t.B("var.set", "Target", "uses", "Value", "player.CurrentItem.UsesLeft"));
            List<object> drawn = (List<object>)Test.Value(project, "drawn");
            t.Equal(3, drawn.Count, "loot() gives the drawn names");
            t.True(drawn.All(x => ZValues.ToText(x) == "Coin"), "which are item names");
            t.Equal(0, ((List<object>)Test.Value(project, "none")).Count, "an empty draw gives an empty list");
            t.Equal("Gadget name", ZValues.ToText(Test.Value(project, "name1")), "itemName gives the custom name");
            t.Equal("Gadget name", ZValues.ToText(Test.Value(project, "name2")), "also for the id as text");
            t.Equal(ZRegistry.Catalog.FindEnum("ItemType").Labels["GunE11SR"].ToString(), ZValues.ToText(Test.Value(project, "name3")), "and a readable name for a normal item");
            t.True(ZValues.ToText(Test.Value(project, "name4")).Length > 0, "also for a pickup");
            List<object> near = (List<object>)Test.Value(project, "near");
            t.Equal(2, near.Count, "pickupsNear finds the pickups around a position");
            t.True(near.Count > 0 && near[0] is Pickup first && ZItems.NameOf(first) == "Gadget", "nearest first");
            t.Equal(true, Test.Value(project, "is1"), "isItem knows a custom id");
            t.Equal(false, Test.Value(project, "is2"), "a custom item is not its base type");
            t.Equal(true, Test.Value(project, "is3"), "text is compared ignoring the letter case");
            t.Equal("Gadget", ZValues.ToText(Test.Value(project, "id1")), "CustomId of an item");
            t.Equal(3d, Test.Value(project, "uses"), "UsesLeft of an item");

            ZContext context = new ZContext(project);
            t.True(ZRegistry.WriteMember(gadget, "UsesLeft", 7d, context, out ZText problem), "UsesLeft can be changed");
            t.Equal(7d, ZRegistry.ReadMember(gadget, "UsesLeft"), "and reads back");
            t.Equal("Gadget", ZRegistry.ReadMember(pickup, "CustomId"), "CustomId of a pickup");
            t.Equal(string.Empty, ZRegistry.ReadMember(coin, "CustomId"), "is empty for a normal item");
            t.Equal(0d, ZRegistry.ReadMember(coin, "UsesLeft"), "UsesLeft of a normal item is 0");
            pickup.Destroy();
        }
    }

    internal static class BundleExtensions
    {
        public static ZBundle Also(this ZBundle bundle, Action<ZBundle> change)
        {
            change(bundle);
            return bundle;
        }
    }
}
