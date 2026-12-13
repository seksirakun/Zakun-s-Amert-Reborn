using System.Collections.Generic;
using System.Linq;
using Interactables.Interobjects.DoorUtils;
using InventorySystem;
using InventorySystem.Items.Usables.Scp330;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Inventory)]
    public static class InventoryActions
    {
        private const string AmmoTypes = "Ammo9x19=9x19 mm (pistols)=9x19 mm (tabancalar)|Ammo556x45=5.56x45 mm (rifles)=5.56x45 mm (tüfekler)|Ammo762x39=7.62x39 mm (rifles)=7.62x39 mm (tüfekler)|Ammo12gauge=12 gauge (shotguns)=12 gauge (pompalılar)|Ammo44cal=.44 (revolvers)=.44 (revolverler)";
        private const string Candies = "random=Random=Rastgele|Rainbow=Rainbow=Gökkuşağı|Yellow=Yellow=Sarı|Purple=Purple=Mor|Red=Red=Kırmızı|Green=Green=Yeşil|Blue=Blue=Mavi|Pink=Pink=Pembe|Orange=Orange=Turuncu|White=White=Beyaz|Gray=Gray=Gri|Black=Black=Siyah|Brown=Brown=Kahverengi|Evil=Evil=Kötü";

        private static bool IsAmmoName(string name, out ItemType type)
        {
            type = ItemType.None;
            return !string.IsNullOrWhiteSpace(name) && !(ZItems.Custom?.Knows(name.Trim()) ?? false) && ZItems.TryType(name.Trim(), out type) && ZItems.IsAmmo(type);
        }

        private static bool Known(ZContext context, string item)
        {
            if (string.IsNullOrWhiteSpace(item))
                return false;
            if (ZItems.Exists(item.Trim()))
                return true;
            context.Report(ZText.Pick(ZText.F("There is no item called '{0}'.", item), ZText.FTr("'{0}' adında bir eşya yok.", item)));
            return false;
        }

        [ZAction("inventory.give", "Give an item", "Eşya ver",
            Sentence = "Give {players} {count} of {item}", SentenceTr = "{players}: {count} adet {item} ver",
            Help = "Ammo is added to the ammo of the player, one box per count. 'Inventory full' says what happens when there is no room. Gives back how many items were handed out.",
            HelpTr = "Cephane oyuncunun cephanesine eklenir, her adet için bir kutu. 'Envanter doluysa' yer yoksa ne olacağını belirler. Kaç eşya verildiğini geri verir.",
            Keywords = "add item weapon gun card ver eşya silah kart")]
        public static int Give(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Item", "Eşya", Picker = "anyitem")] string item,
            [ZParam("Count", "Adet", Min = 1, Max = 100)] int count = 1,
            [ZParam("Inventory full", "Envanter doluysa", Choices = "drop=Drop it at their feet=Ayaklarının dibine bırak|skip=Do not give it=Verme")] string whenFull = "drop")
        {
            if (!Known(context, item))
                return 0;

            bool drop = !ZNames.Same(whenFull, "skip");
            bool ammo = IsAmmoName(item, out _);
            int given = 0;
            foreach (Player player in ZPlayerTools.Living(players))
            {
                for (int i = 0; i < Mathf.Clamp(count, 0, 100); i++)
                {
                    if (!ammo && player.IsInventoryFull)
                    {
                        if (drop && ZItems.Spawn(item.Trim(), player.Position + Vector3.up * 0.3f, Quaternion.identity) != null)
                            given++;
                        continue;
                    }

                    if (ZItems.Give(player, item.Trim()) != null || ammo)
                        given++;
                }
            }

            return given;
        }

        [ZAction("inventory.take", "Take items away", "Eşyaları al",
            Sentence = "Take {count} of {item} from {players}", SentenceTr = "{players}: {count} adet {item} al",
            Help = "The items disappear. For ammo the count is the number of bullets. Gives back how many were taken.",
            HelpTr = "Eşyalar yok olur. Cephanede adet, mermi sayısıdır. Kaç tane alındığını geri verir.",
            Keywords = "remove delete item sil çıkar eşya")]
        public static int Take(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Item", "Eşya", Picker = "anyitem")] string item,
            [ZParam("Count", "Adet", Min = 1)] int count = 1)
        {
            if (count <= 0 || !Known(context, item))
                return 0;

            int taken = 0;
            bool ammo = IsAmmoName(item, out ItemType type);
            foreach (Player player in ZPlayerTools.Copy(players))
            {
                if (ammo)
                {
                    int removed = Mathf.Min(count, player.GetAmmo(type));
                    player.Inventory.ServerSetAmmo(type, player.GetAmmo(type) - removed);
                    taken += removed;
                    continue;
                }

                int left = count;
                foreach (Item found in player.Items.Where(x => ZItems.Matches(x, item)).ToList())
                {
                    if (left <= 0)
                        break;
                    player.RemoveItem(found);
                    left--;
                    taken++;
                }
            }

            return taken;
        }

        [ZAction("inventory.takeall", "Take everything away", "Her şeyi al",
            Sentence = "Take everything from {players}", SentenceTr = "{players}: her şeyi al",
            Help = "Takes all items and, if you want, all ammo too.", HelpTr = "Bütün eşyaları ve istersen bütün cephaneyi de alır.",
            Keywords = "clear empty strip remove temizle boşalt")]
        public static void TakeAll(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Take the ammo too", "Cephaneyi de al")] bool ammo = true)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.ClearInventory(ammo, true);
        }

        [ZAction("inventory.dropheld", "Drop the item in the hand", "Eldeki eşyayı bırak",
            Sentence = "Make {players} drop the item in their hand", SentenceTr = "{players}: elindeki eşyayı bıraktır",
            Keywords = "throw hand held at elde")]
        public static void DropHeld([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                if (player.CurrentItem != null)
                    player.DropItem(player.CurrentItem);
        }

        [ZAction("inventory.dropall", "Drop everything", "Her şeyi bıraktır",
            Sentence = "Make {players} drop everything", SentenceTr = "{players}: her şeyi bıraktır",
            Help = "Items and ammo fall to the floor where the player stands.", HelpTr = "Eşyalar ve cephane oyuncunun durduğu yere düşer.",
            Keywords = "throw items bırak")]
        public static void DropAll([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                player.DropEverything();
        }

        [ZAction("inventory.hold", "Take an item into the hand", "Bir eşyayı ele al",
            Sentence = "Make {players} hold {item}", SentenceTr = "{players}: {item} eşyasını ele alsın",
            Help = "Only works if the player has the item. Leave the item empty to put everything away and have empty hands.",
            HelpTr = "Oyuncuda eşya varsa çalışır. Eşyayı boş bırakırsan her şey kaldırılır ve eller boş olur.",
            Keywords = "equip select switch kuşan seç")]
        public static void Hold(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Item", "Eşya", Picker = "anyitem", Optional = true)] string item = "")
        {
            if (!string.IsNullOrWhiteSpace(item) && !Known(context, item))
                return;

            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (string.IsNullOrWhiteSpace(item))
                {
                    player.CurrentItem = null;
                    continue;
                }

                Item found = player.Items.FirstOrDefault(x => ZItems.Matches(x, item));
                if (found != null)
                    player.CurrentItem = found;
            }
        }

        [ZAction("inventory.setammo", "Set ammo", "Cephaneyi ayarla",
            Sentence = "Set the {type} of {players} to {amount}", SentenceTr = "{players}: {type} cephanesini {amount} yap",
            Help = "The number of bullets the player carries, not counting what is inside a weapon.",
            HelpTr = "Oyuncunun taşıdığı mermi sayısı; silahın içindekiler sayılmaz.",
            Keywords = "bullets magazine mermi şarjör")]
        public static void SetAmmo(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Ammo", "Cephane", Choices = AmmoTypes)] string type = "Ammo9x19",
            [ZParam("Bullets", "Mermi", Min = 0, Max = 65535)] int amount = 60)
        {
            if (!IsAmmoName(type, out ItemType ammo))
                return;
            foreach (Player player in ZPlayerTools.Living(players))
                player.Inventory.ServerSetAmmo(ammo, Mathf.Clamp(amount, 0, 65535));
        }

        [ZAction("inventory.addammo", "Add ammo", "Cephane ekle",
            Sentence = "Give {players} {amount} bullets of {type}", SentenceTr = "{players}: {amount} mermi {type} ver",
            Help = "Adds to what the player already has. A negative number takes bullets away.",
            HelpTr = "Oyuncunun zaten sahip olduğuna ekler. Eksi bir sayı mermi alır.",
            Keywords = "bullets magazine mermi şarjör")]
        public static void AddAmmo(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Ammo", "Cephane", Choices = AmmoTypes)] string type = "Ammo9x19",
            [ZParam("Bullets", "Mermi", Min = -65535, Max = 65535)] int amount = 30)
        {
            if (!IsAmmoName(type, out ItemType ammo))
                return;
            foreach (Player player in ZPlayerTools.Living(players))
                player.Inventory.ServerSetAmmo(ammo, Mathf.Clamp(player.GetAmmo(ammo) + Mathf.Clamp(amount, -65535, 65535), 0, 65535));
        }

        [ZAction("inventory.candy", "Give a candy", "Şeker ver",
            Sentence = "Give {players} a {candy} candy", SentenceTr = "{players}: {candy} bir şeker ver",
            Help = "The candy goes into the candy bag of SCP-330. The player gets a bag when there is room for it.",
            HelpTr = "Şeker SCP-330 şeker çantasına girer. Yer varsa oyuncuya çanta da verilir.",
            Keywords = "scp330 sweet bag şeker")]
        public static void Candy(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Candy", "Şeker", Choices = Candies)] string candy = "random")
        {
            bool random = !ZValues.TryEnum(candy ?? string.Empty, typeof(CandyKindID), out object kind) || (CandyKindID)kind == CandyKindID.None;
            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (random)
                    player.GiveRandomCandy();
                else
                    player.GiveCandy((CandyKindID)kind, InventorySystem.Items.ItemAddReason.AdminCommand);
            }
        }

        [ZAction("inventory.save", "Remember the inventory", "Envanteri hatırla",
            Sentence = "Remember the inventory of {players}", SentenceTr = "{players}: envanterini hatırla",
            Help = "For minigames: save it now and give it back later with 'Give the inventory back'. Weapons keep their loaded ammo and attachments, and the candy bag its candies. It is forgotten when the project stops, the round restarts or the player leaves.",
            HelpTr = "Mini oyunlar için: şimdi kaydet, sonra 'Envanteri geri ver' ile geri ver. Silahlar içindeki mermiyi ve eklentilerini, şeker çantası da şekerlerini korur. Proje durunca, raunt yeniden başlayınca ya da oyuncu çıkınca unutulur.",
            Keywords = "store backup minigame yedekle")]
        public static void Save(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Take everything away afterwards", "Sonra her şeyi al")] bool clear = false)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                ZPlayerTracker.SaveInventory(context.Project, player, clear);
        }

        [ZAction("inventory.restore", "Give the inventory back", "Envanteri geri ver",
            Sentence = "Give the remembered inventory back to {players}", SentenceTr = "{players}: hatırlanan envanteri geri ver",
            Help = "Gives back what 'Remember the inventory' saved. Nothing happens for players who have nothing saved. What does not fit falls to the floor.",
            HelpTr = "'Envanteri hatırla' ile kaydedileni geri verir. Kaydı olmayan oyuncularda bir şey olmaz. Sığmayanlar yere düşer.",
            Keywords = "load return minigame geri yükle")]
        public static void Restore(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Take what they have now first", "Önce şimdikileri al")] bool clear = true)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                ZPlayerTracker.RestoreInventory(context.Project, player, clear);
        }

        [ZAction("inventory.keycard", "Give a custom keycard", "Özel kartlı kart ver",
            Sentence = "Give {players} a keycard called {name}", SentenceTr = "{players}: {name} adında bir kart ver",
            Help = "Levels go from 0 (none) to 3. Colours can be written like #FF8800. An empty holder shows the name of the player. Nothing happens when the inventory is full.",
            HelpTr = "Seviyeler 0 (yok) ile 3 arasındadır. Renkler #FF8800 gibi yazılabilir. Sahip boşsa oyuncunun adı yazılır. Envanter doluysa bir şey olmaz.",
            Keywords = "access permission level door kart yetki seviye kapı")]
        public static void Keycard(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Name", "Ad")] string name = "Keycard",
            [ZParam("Containment level", "Containment seviyesi", Min = 0, Max = 3)] int containment = 1,
            [ZParam("Armory level", "Cephanelik seviyesi", Min = 0, Max = 3)] int armory = 0,
            [ZParam("Admin level", "Yönetim seviyesi", Min = 0, Max = 3)] int admin = 0,
            [ZParam("Card colour", "Kart rengi", Default = "#66666E")] Color cardColor = default,
            [ZParam("Level colour", "Seviye rengi", Default = "#FFFFFF")] Color levelColor = default,
            [ZParam("Text colour", "Yazı rengi", Default = "#FFFFFF")] Color textColor = default,
            [ZParam("Holder", "Sahip", Optional = true)] string holder = "",
            [ZParam("Label", "Etiket", Optional = true)] string label = "")
        {
            KeycardLevels levels = new KeycardLevels(containment, armory, admin);
            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (player.IsInventoryFull)
                    continue;
                KeycardItem.CreateCustomKeycardSite02(player, string.IsNullOrWhiteSpace(name) ? "Keycard" : name, string.IsNullOrWhiteSpace(holder) ? player.DisplayName : holder,
                    label ?? string.Empty, levels, cardColor, levelColor, textColor, 0);
            }
        }
    }
}
