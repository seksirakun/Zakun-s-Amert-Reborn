using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using UnityEngine;
using ZamertNext.Features;
using Random = UnityEngine.Random;

namespace ZamertNext.Library
{
    public static class ZLoot
    {
        private const int MaxItems = 200;

        public static ZLootDef Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            foreach (ZProject project in ZNextgen.Projects.ToArray())
                if (project.Running)
                    foreach (ZLootDef loot in project.Bundle.Loot)
                        if (loot != null && ZNames.Same(loot.Id, id.Trim()))
                            return loot;
            return null;
        }

        public static List<string> Draw(string table)
        {
            List<string> names = new List<string>();
            ZLootDef loot = Find(table);
            if (loot == null)
                return names;

            List<ZLootEntryDef> entries = loot.Entries.Where(x => x != null && x.Weight > 0f).ToList();
            float total = entries.Sum(x => x.Weight);
            if (total <= 0f)
                return names;

            for (int roll = 0; roll < Mathf.Clamp(loot.Rolls, 0, 50); roll++)
            {
                float pick = Random.value * total;
                ZLootEntryDef chosen = entries[entries.Count - 1];
                foreach (ZLootEntryDef entry in entries)
                {
                    pick -= entry.Weight;
                    if (pick <= 0f)
                    {
                        chosen = entry;
                        break;
                    }
                }

                string name = chosen.Item?.Trim();
                if (string.IsNullOrEmpty(name) || ZNames.Same(name, "None"))
                    continue;

                int low = Mathf.Clamp(Math.Min(chosen.Min, chosen.Max), 0, 50);
                int high = Mathf.Clamp(Math.Max(chosen.Min, chosen.Max), 0, 50);
                for (int i = Random.Range(low, high + 1); i > 0 && names.Count < MaxItems; i--)
                    names.Add(name);
            }

            return names;
        }
    }

    [ZLibrary(ZCategories.Item)]
    public static class ItemActions
    {
        private static bool Known(ZContext context, string name)
        {
            if (ZItems.Exists(name))
                return true;

            context?.Report(ZText.Pick(ZText.F("There is no item called '{0}'.", name), ZText.FTr("'{0}' adında bir eşya yok.", name)));
            return false;
        }

        private static void Scatter(Pickup pickup)
        {
            Rigidbody body = pickup?.Rigidbody;
            if (body != null && !body.isKinematic)
                body.linearVelocity = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(2f, 3.5f), Random.Range(-1.5f, 1.5f));
        }

        private static Pickup Put(string name, Vector3 position, bool push)
        {
            Pickup pickup = ZCustomItems.SpawnNamed(name, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            if (push)
                Scatter(pickup);
            return pickup;
        }

        [ZAction("item.spawn", "Spawn an item", "Eşya oluştur",
            Sentence = "Spawn {item} at {position}", SentenceTr = "{position} konumunda {item} oluştur",
            Help = "Puts items on the ground. The result is the first one made; it is empty when nothing could be made, for example when the round limit of a custom item is used up.",
            HelpTr = "Yere eşya koyar. Sonuç yapılan ilk eşyadır; hiçbir şey yapılamadıysa, örneğin özel eşyanın raunt sınırı dolduysa, boş olur.",
            Keywords = "create drop place item pickup oluştur yere koy")]
        public static Pickup Spawn(
            ZContext context,
            [ZParam("Item", "Eşya", Picker = "anyitem", Help = "An item type or a custom item.", HelpTr = "Bir eşya tipi ya da özel eşya.")] string item,
            [ZParam("Position", "Konum", Default = "player")] Vector3 position,
            [ZParam("How many", "Kaç tane", Min = 1, Max = 100)] int count = 1,
            [ZParam("Push it", "Fırlat", Help = "Throws the items up a little so they scatter.", HelpTr = "Eşyaları biraz havaya fırlatır, etrafa dağılırlar.")] bool push = false)
        {
            if (!Known(context, item))
                return null;

            Pickup first = null;
            for (int i = 0; i < Mathf.Clamp(count, 0, 100); i++)
            {
                Pickup pickup = Put(item, position, push);
                if (pickup == null)
                    break;
                first = first ?? pickup;
            }

            return first;
        }

        [ZAction("item.giveloot", "Give loot", "Ganimet ver",
            Sentence = "Give {players} loot from {table}", SentenceTr = "{players}: {table} tablosundan ganimet ver",
            Help = "Draws from a loot table and gives everything that came out. What does not fit in the inventory is dropped at the player's feet, if you want that. The result is how many items were given or dropped.",
            HelpTr = "Ganimet tablosundan çeker ve çıkan her şeyi verir. Envantere sığmayanlar istersen oyuncunun ayağının dibine bırakılır. Sonuç verilen ya da bırakılan eşya sayısıdır.",
            Keywords = "loot reward chest give ganimet ödül ver")]
        public static double GiveLoot(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Loot table", "Ganimet tablosu", Picker = "loot")] string table,
            [ZParam("Drop what does not fit", "Sığmayanı yere bırak")] bool dropRest = true)
        {
            if (ZLoot.Find(table) == null)
            {
                context?.Report(ZText.Pick(ZText.F("There is no loot table called '{0}'.", table), ZText.FTr("'{0}' adında bir ganimet tablosu yok.", table)));
                return 0d;
            }

            int given = 0;
            foreach (Player player in players.ToList())
            {
                if (player == null || player.IsDestroyed || !player.IsAlive)
                    continue;

                foreach (string name in ZLoot.Draw(table))
                {
                    if (!ZItems.Exists(name))
                        continue;

                    bool ammo = ZItems.TryType(name, out ItemType type) && ZItems.IsAmmo(type);
                    if (ZItems.Give(player, name) != null || ammo)
                        given++;
                    else if (dropRest && Put(name, player.Position, true) != null)
                        given++;
                }
            }

            return given;
        }

        [ZAction("item.droploot", "Drop loot", "Ganimeti yere bırak",
            Sentence = "Drop loot from {table} at {position}", SentenceTr = "{table} tablosundan ganimeti {position} konumuna bırak",
            Help = "Draws from a loot table and puts everything that came out on the ground. The result is how many items were dropped.",
            HelpTr = "Ganimet tablosundan çeker ve çıkan her şeyi yere koyar. Sonuç bırakılan eşya sayısıdır.",
            Keywords = "loot reward chest drop ganimet ödül bırak")]
        public static double DropLoot(
            ZContext context,
            [ZParam("Loot table", "Ganimet tablosu", Picker = "loot")] string table,
            [ZParam("Position", "Konum", Default = "player")] Vector3 position,
            [ZParam("Push it", "Fırlat", Help = "Throws the items up a little so they scatter.", HelpTr = "Eşyaları biraz havaya fırlatır, etrafa dağılırlar.")] bool push = true)
        {
            if (ZLoot.Find(table) == null)
            {
                context?.Report(ZText.Pick(ZText.F("There is no loot table called '{0}'.", table), ZText.FTr("'{0}' adında bir ganimet tablosu yok.", table)));
                return 0d;
            }

            int dropped = 0;
            foreach (string name in ZLoot.Draw(table))
                if (ZItems.Exists(name) && Put(name, position, push) != null)
                    dropped++;
            return dropped;
        }

        [ZAction("item.removepickup", "Remove an item from the ground", "Yerdeki eşyayı sil",
            Sentence = "Remove the item {pickup} from the ground", SentenceTr = "{pickup} yerdeki eşyasını sil",
            Help = "Takes the item away for good. Nothing happens when it is already gone.", HelpTr = "Eşyayı tamamen siler. Zaten yoksa bir şey olmaz.",
            Keywords = "delete destroy pickup sil yok et")]
        public static void RemovePickup([ZParam("Item on the ground", "Yerdeki eşya")] Pickup pickup) => ZCustomItems.Current?.Delete(pickup);

        [ZAction("item.removepickups", "Remove items from the ground", "Yerdeki eşyaları sil",
            Sentence = "Remove every {item} within {distance} metres of {position}", SentenceTr = "{position} konumunun {distance} metre çevresindeki her {item} eşyasını sil",
            Help = "Removes all items of one kind that lie on the ground. A distance of 0 means the whole map. The result is how many were removed.",
            HelpTr = "Yerdeki aynı türden bütün eşyaları siler. Mesafe 0 ise bütün harita demektir. Sonuç silinen eşya sayısıdır.",
            Keywords = "delete destroy clear pickups sil temizle")]
        public static double RemovePickups(
            [ZParam("Item", "Eşya", Picker = "anyitem", Help = "An item type or a custom item.", HelpTr = "Bir eşya tipi ya da özel eşya.")] string item,
            [ZParam("Distance", "Mesafe", Min = 0, Help = "In metres. 0 means everywhere.", HelpTr = "Metre cinsinden. 0 her yer demektir.")] float distance = 0f,
            [ZParam("Around", "Merkez", Default = "player")] Vector3 position = default)
        {
            int removed = 0;
            foreach (Pickup pickup in Pickup.List.ToList())
            {
                if (!ZCustomItems.Here(pickup) || !ZItems.Matches(pickup, item))
                    continue;
                if (distance > 0f && (pickup.Position - position).sqrMagnitude > distance * distance)
                    continue;

                ZCustomItems.Current?.Delete(pickup);
                removed++;
            }

            return removed;
        }

        [ZAction("item.lockpickup", "Lock or unlock an item on the ground", "Yerdeki eşyayı kilitle ya da aç",
            Sentence = "Make the item {pickup} locked: {locked}", SentenceTr = "{pickup} yerdeki eşyası kilitli olsun: {locked}",
            Help = "A locked item cannot be picked up by anyone until it is unlocked.", HelpTr = "Kilitli eşyayı kilit açılana kadar kimse alamaz.",
            Keywords = "lock unlock pickup kilit")]
        public static void LockPickup(
            [ZParam("Item on the ground", "Yerdeki eşya")] Pickup pickup,
            [ZParam("Locked", "Kilitli", Help = "Yes locks it, no unlocks it.", HelpTr = "Evet kilitler, hayır açar.")] bool locked = true)
        {
            if (ZCustomItems.Here(pickup))
                pickup.IsLocked = locked;
        }

        [ZAction("item.resizepickup", "Change the size of an item on the ground", "Yerdeki eşyanın boyutunu değiştir",
            Sentence = "Make the item {pickup} {size} times its normal size", SentenceTr = "{pickup} yerdeki eşyasının boyutunu normalin {size} katı yap",
            Help = "1 is the normal size. The item is shown again to the players so they see the new size.", HelpTr = "1 normal boyuttur. Oyuncuların yeni boyutu görmesi için eşya yeniden gösterilir.",
            Keywords = "scale big small resize boyut büyüt küçült")]
        public static void ResizePickup(
            [ZParam("Item on the ground", "Yerdeki eşya")] Pickup pickup,
            [ZParam("Size", "Boyut", Min = 0.05, Max = 20)] float size = 2f)
        {
            if (!ZCustomItems.Here(pickup) || ZCustomItems.Current == null)
                return;

            float fitted = Mathf.Clamp(float.IsNaN(size) ? 1f : size, 0.05f, 20f);
            ZCustomItems.Current.Resize(pickup, Vector3.one * fitted);
        }

        [ZAction("item.putinlocker", "Put an item in a locker", "Eşyayı dolaba koy",
            Sentence = "Put {item} in the locker nearest to {position}", SentenceTr = "{item} eşyasını {position} konumuna en yakın dolaba koy",
            Help = "Puts the item in the nearest locker, in a chamber made for it when there is one. The kind narrows the search to lockers whose name contains it, for example Pedestal or Rifle. The result tells if the item was put in.",
            HelpTr = "Eşyayı en yakın dolaba koyar; varsa eşyaya uygun göze. Tür, aramayı adı bunu içeren dolaplarla sınırlar; örneğin Pedestal ya da Rifle. Sonuç eşyanın konup konmadığını söyler.",
            Keywords = "locker cabinet store dolap koy")]
        public static bool PutInLocker(
            ZContext context,
            [ZParam("Item", "Eşya", Picker = "anyitem")] string item,
            [ZParam("Near", "Yakın", Default = "player")] Vector3 position,
            [ZParam("Kind of locker", "Dolap türü", Optional = true, Help = "Part of the name of the locker. Empty means any.", HelpTr = "Dolabın adının bir parçası. Boşsa herhangi biri.")] string kind = null,
            [ZParam("Farthest", "En uzak", Min = 0, Help = "In metres. 0 means anywhere on the map.", HelpTr = "Metre cinsinden. 0 haritanın her yeri demektir.")] float within = 0f)
        {
            ZCustomItems items = ZCustomItems.Current;
            if (items == null || !Known(context, item))
                return false;

            ItemType type = items.Find(item)?.Base ?? (ZItems.TryType(item, out ItemType plain) ? plain : ItemType.None);
            if (type == ItemType.None || ZItems.IsAmmo(type))
                return false;

            foreach (LockerChamber chamber in items.ChambersFor(type, kind, position, within))
                if (items.PlaceInChamber(item, chamber) != null)
                    return true;
            return false;
        }

        [ZAction("item.transform", "Turn the held item into another", "Eldeki eşyayı başka eşyaya çevir",
            Sentence = "Turn the item {players} hold into {item}", SentenceTr = "{players}: elindeki eşyayı {item} eşyasına çevir",
            Help = "The item in the hand is replaced and the new one is taken in hand. Players holding nothing are left alone. The result is the new item of the first player.",
            HelpTr = "Eldeki eşya değiştirilir ve yenisi ele alınır. Eli boş olan oyunculara bir şey olmaz. Sonuç ilk oyuncunun yeni eşyasıdır.",
            Keywords = "replace change swap convert değiştir çevir")]
        public static Item TransformHeld(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("New item", "Yeni eşya", Picker = "anyitem")] string item)
        {
            if (!Known(context, item) || ZItems.TryType(item, out ItemType type) && ZItems.IsAmmo(type))
                return null;

            ZCustomItems items = ZCustomItems.Current;
            Item first = null;
            foreach (Player player in players.ToList())
            {
                Item old = player == null || player.IsDestroyed || !player.IsAlive ? null : player.CurrentItem;
                if (old == null || old.Base == null || items != null && !items.CanCreate(item))
                    continue;

                ushort serial = old.Serial;
                player.RemoveItem(old);
                items?.Forget(serial);
                Item made = ZItems.Give(player, item);
                if (made == null)
                    continue;

                player.CurrentItem = made;
                first = first ?? made;
            }

            return first;
        }

        [ZFunction("Draws from a loot table and gives the names of what came out, as a list. Nothing comes out for an empty draw or a table that does not exist.",
            "Ganimet tablosundan çeker ve çıkanların adlarını liste olarak verir. Boş çekimde ya da olmayan tabloda hiçbir şey çıkmaz.", Name = "loot")]
        public static List<string> Loot(string table) => ZLoot.Draw(table);

        [ZFunction("The name of an item: the custom name when it has one, otherwise the readable name of its type. Works on items, items on the ground and texts.",
            "Eşyanın adı: varsa özel adı, yoksa tipinin okunaklı adı. Eşyalarda, yerdeki eşyalarda ve yazılarda çalışır.", Name = "itemName")]
        public static string ItemName(object item) => ZCustomItems.DisplayName(item);

        [ZFunction("The items on the ground within the distance, nearest first.", "Verilen mesafedeki yerdeki eşyalar, en yakın olan önce.", Name = "pickupsNear")]
        public static List<Pickup> PickupsNear(Vector3 position, double metres = 5d)
        {
            float limit = (float)Math.Max(0d, Math.Min(metres, 10000d));
            return Pickup.List.Where(x => ZCustomItems.Here(x) && (x.Position - position).sqrMagnitude <= limit * limit)
                .OrderBy(x => (x.Position - position).sqrMagnitude)
                .Take(500)
                .ToList();
        }

        [ZFunction("Yes when the item, the item on the ground or the text is this custom item or this item type: isItem(item, \"MedGun\").",
            "Eşya, yerdeki eşya ya da yazı bu özel eşya ya da bu eşya tipiyse evet: isItem(eşya, \"MedGun\").", Name = "isItem")]
        public static bool IsItem(object item, string id)
        {
            switch (item)
            {
                case Item _:
                case Pickup _:
                    return ZItems.Matches(item, id);
                case Enum type:
                    return ZNames.Same(type.ToString(), id?.Trim());
                case string text:
                    return ZNames.Same(text.Trim(), id?.Trim());
                default:
                    return false;
            }
        }

        [ZMember("Id of the custom item, empty for a normal item.", "Özel eşyanın kimliği, normal eşyada boş.", Name = "CustomId")]
        public static string ItemCustomId(Item item) => item == null || item.Base == null ? string.Empty : ZCustomItems.Current?.IdOf(item.Serial) ?? string.Empty;

        [ZMember("Id of the custom item, empty for a normal item.", "Özel eşyanın kimliği, normal eşyada boş.", Name = "CustomId")]
        public static string PickupCustomId(Pickup pickup) => ZCustomItems.Here(pickup) ? ZCustomItems.Current?.IdOf(pickup.Serial) ?? string.Empty : string.Empty;

        [ZMember("How many uses the custom item has left. 0 for items without a limit. Setting it refills the uses.",
            "Özel eşyanın kaç kullanımı kaldı. Sınırı olmayan eşyalarda 0. Değiştirirsen kullanımlar yenilenir.", Name = "UsesLeft", Setter = nameof(SetItemUses))]
        public static double ItemUsesLeft(Item item) => item == null || item.Base == null ? 0d : UsesOf(item.Serial);

        [ZMember("How many uses the custom item has left. 0 for items without a limit. Setting it refills the uses.",
            "Özel eşyanın kaç kullanımı kaldı. Sınırı olmayan eşyalarda 0. Değiştirirsen kullanımlar yenilenir.", Name = "UsesLeft", Setter = nameof(SetPickupUses))]
        public static double PickupUsesLeft(Pickup pickup) => ZCustomItems.Here(pickup) ? UsesOf(pickup.Serial) : 0d;

        public static void SetItemUses(Item item, double value)
        {
            if (item != null && item.Base != null)
                SetUses(item.Serial, value);
        }

        public static void SetPickupUses(Pickup pickup, double value)
        {
            if (ZCustomItems.Here(pickup))
                SetUses(pickup.Serial, value);
        }

        private static double UsesOf(ushort serial)
        {
            ZCustomItems.State state = null;
            return ZCustomItems.Current != null && ZCustomItems.Current.TryGetState(serial, out state) && state.Definition.Def.Uses > 0 ? state.UsesLeft : 0d;
        }

        private static void SetUses(ushort serial, double value)
        {
            if (ZCustomItems.Current != null && ZCustomItems.Current.TryGetState(serial, out ZCustomItems.State state) && state.Definition.Def.Uses > 0)
                state.UsesLeft = (int)Math.Max(1d, Math.Min(value, 100000d));
        }
    }
}
