namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillPlayerItemEvents()
        {
            FillInventoryEvents();
            FillItemUseEvents();
            FillWeaponEvents();
        }

        private static void FillInventoryEvents()
        {
            const string inventory = ZCategories.Inventory;
            Pair("Player.PickingUpItem", "Player.PickedUpItem", inventory,
                "Player is about to pick up an item", "Oyuncu yerdeki eşyayı alırken",
                "Player picked up an item", "Oyuncu yerdeki eşyayı aldı",
                "Happens when a player finishes picking up an item from the floor, before it goes into their inventory. Ammo, armor and candy bags have events of their own. Cancel it and the item stays on the floor.",
                "Bir oyuncu yerdeki bir eşyayı almayı bitirdiğinde, eşya envanterine girmeden hemen önce olur. Mermi, zırh ve şeker torbasının kendi olayları vardır. İptal edersen eşya yerde kalır.",
                "Happens right after an item was added to a player's inventory from the floor.",
                "Yerdeki bir eşya oyuncunun envanterine eklendikten hemen sonra olur.",
                "pickup pick take grab item al yerden eşya");
            Pair("Player.PickingUpAmmo", "Player.PickedUpAmmo", inventory,
                "Player is about to pick up ammo", "Oyuncu mermi alırken",
                "Player picked up ammo", "Oyuncu mermi aldı",
                "Happens when a player picks up a box of ammo. You can change how many bullets they get.",
                "Bir oyuncu bir mermi kutusu aldığında olur. Kaç mermi alacağını değiştirebilirsin.",
                "Happens right after a player picked up ammo.",
                "Bir oyuncu mermi aldıktan hemen sonra olur.",
                "pickup ammo bullets take mermi al kutu");
            Pair("Player.PickingUpArmor", "Player.PickedUpArmor", inventory,
                "Player is about to pick up armor", "Oyuncu zırh alırken",
                "Player picked up armor", "Oyuncu zırh aldı",
                "Happens when a player picks up a body armor from the floor.",
                "Bir oyuncu yerden bir zırh aldığında olur.",
                "Happens right after a player picked up a body armor.",
                "Bir oyuncu bir zırh aldıktan hemen sonra olur.",
                "pickup armor vest take zırh yelek al");
            Pair("Player.PickingUpScp330", "Player.PickedUpScp330", inventory,
                "Player is about to pick up a bag of candies", "Oyuncu şeker torbası alırken",
                "Player picked up a candy bag", "Oyuncu şeker torbası aldı",
                "Happens when a player picks up the SCP-330 bag of candies from the floor.",
                "Bir oyuncu yerden SCP-330 şeker torbasını aldığında olur.",
                "Happens right after a player picked up the SCP-330 bag of candies.",
                "Bir oyuncu SCP-330 şeker torbasını aldıktan hemen sonra olur.",
                "scp330 330 candy candies bag pickup şeker torba al");
            Pair("Player.SearchingPickup", "Player.SearchedPickup", inventory,
                "Player is about to start picking up an item", "Oyuncu eşyayı almaya başlarken",
                "Player finished picking up an item", "Oyuncu eşyayı almayı bitirdi",
                "Happens when a player starts picking up anything from the floor, which takes a moment. Cancel it and they cannot even start.",
                "Bir oyuncu yerden herhangi bir şey almaya başladığında olur; alma biraz sürer. İptal edersen başlayamaz.",
                "Happens when the pick up time ran out, for items, ammo, armor and candy bags alike, just before it is handed over.",
                "Eşya, mermi, zırh ya da şeker torbası olsun, alma süresi dolduğunda, verilmeden hemen önce olur.",
                "search pickup item take ara al eşya");
            Cancellable("Player.SearchingAmmo", inventory,
                "Player is about to start picking up ammo", "Oyuncu mermi almaya başlarken",
                "Happens when a player starts picking up a box of ammo from the floor.",
                "Bir oyuncu yerdeki bir mermi kutusunu almaya başladığında olur.",
                "search pickup ammo ara mermi al");
            Event("Player.SearchedAmmo", "Player finished picking up ammo (never happens)", "Oyuncu mermi almayı bitirdi (hiç olmaz)",
                "The game never reports this. Use 'Player finished picking up an item', which also happens for ammo.",
                "Oyun bunu hiç bildirmez. Mermi için de olan 'Oyuncu eşyayı almayı bitirdi' olayını kullan.",
                inventory, "search pickup ammo ara mermi al", advanced: true);
            Cancellable("Player.SearchingArmor", inventory,
                "Player is about to start picking up armor", "Oyuncu zırh almaya başlarken",
                "Happens when a player starts picking up a body armor from the floor.",
                "Bir oyuncu yerdeki bir zırhı almaya başladığında olur.",
                "search pickup armor ara zırh al");
            Event("Player.SearchedArmor", "Player finished picking up armor (never happens)", "Oyuncu zırh almayı bitirdi (hiç olmaz)",
                "The game never reports this. Use 'Player finished picking up an item', which also happens for armor.",
                "Oyun bunu hiç bildirmez. Zırh için de olan 'Oyuncu eşyayı almayı bitirdi' olayını kullan.",
                inventory, "search pickup armor ara zırh al", advanced: true);
            Pair("Player.DroppingItem", "Player.DroppedItem", inventory,
                "Player is about to drop an item", "Oyuncu eşyayı yere bırakırken",
                "Player dropped an item", "Oyuncu eşyayı yere bıraktı",
                "Happens when a player drops or throws an item out of their inventory. Cancelling it keeps the item with them; you can switch between drop and throw.",
                "Bir oyuncu envanterinden bir eşyayı bıraktığında ya da fırlattığında olur. İptal edersen eşya onda kalır; bırakma ile fırlatma arasında seçim yapabilirsin.",
                "Happens right after an item appeared on the floor from a player's inventory.",
                "Bir eşya oyuncunun envanterinden çıkıp yere düştükten hemen sonra olur.",
                "drop throw item bırak at yere eşya");
            Pair("Player.DroppingAmmo", "Player.DroppedAmmo", inventory,
                "Player is about to drop ammo", "Oyuncu mermi bırakırken",
                "Player dropped ammo", "Oyuncu mermi bıraktı",
                "Happens when a player drops ammo out of their ammo reserve, before the box appears on the floor. Cancel it and they keep the ammo.",
                "Bir oyuncu yedek mermisinden bırakırken, kutu yerde belirmeden önce olur. İptal edersen mermi onda kalır.",
                "Happens right after a player dropped ammo as a box on the floor.",
                "Bir oyuncu mermiyi yere kutu olarak bıraktıktan hemen sonra olur.",
                "drop ammo bullets bırak mermi");
            Pair("Player.ChangingItem", "Player.ChangedItem", inventory,
                "Player is about to switch the item in hand", "Oyuncu elindeki eşyayı değiştirirken",
                "Player switched the item in hand", "Oyuncu elindeki eşyayı değiştirdi",
                "Happens when a player takes out another item or puts the current one away. An empty old item means empty hands before; an empty new one means empty hands after.",
                "Bir oyuncu başka bir eşya çıkardığında ya da eldekini kaldırdığında olur. Eski eşya boşsa eli boştu; yeni eşya boşsa eli boş kalıyor.",
                "Happens right after a player took out another item or emptied their hands.",
                "Bir oyuncu başka bir eşya çıkardıktan ya da elini boşalttıktan hemen sonra olur.",
                "hold equip switch hotbar change item elde değiştir eşya tut");
            Pair("Player.ThrowingItem", "Player.ThrewItem", inventory,
                "Player is about to throw an item", "Oyuncu eşyayı fırlatırken",
                "Player threw an item", "Oyuncu eşyayı fırlattı",
                "Happens when a dropped item leaves the player's hands with force. Cancelling it keeps the item.",
                "Bırakılan bir eşya oyuncunun elinden kuvvetle çıktığında olur. İptal edersen eşya onda kalır.",
                "Happens right after an item was thrown into the world.",
                "Bir eşya dünyaya fırlatıldıktan hemen sonra olur.",
                "throw item fırlat at eşya");
            Pair("Player.ThrowingProjectile", "Player.ThrewProjectile", ZCategories.Combat,
                "Player is about to throw a grenade", "Oyuncu el bombası atarken",
                "Player threw a grenade", "Oyuncu el bombası attı",
                "Happens when a player throws a grenade, a ball or a snowball. Cancel it and they keep it in their hand.",
                "Bir oyuncu bir el bombası, top ya da kartopu attığında olur. İptal edersen elinde kalır.",
                "Happens right after a grenade, ball or snowball was thrown. The projectile is the thing flying.",
                "Bir el bombası, top ya da kartopu atıldıktan hemen sonra olur. Mermi, uçan nesnenin kendisidir.",
                "grenade throw projectile flash ball snowball bomb el bombası at kartopu bomba");
        }

        private static void FillItemUseEvents()
        {
            const string item = ZCategories.Item;
            Pair("Player.UsingItem", "Player.UsedItem", item,
                "Player is about to use an item", "Oyuncu eşyayı kullanırken",
                "Player used an item", "Oyuncu eşyayı kullandı",
                "Happens when a player starts using a medkit, painkillers, a SCP item or anything with a use time. Cancelling it keeps them from starting.",
                "Bir oyuncu ilk yardım çantası, ağrı kesici, bir SCP eşyası gibi kullanma süresi olan bir şeyi kullanmaya başladığında olur. İptal edersen başlayamaz.",
                "Happens when the use time ran out and the item took effect.",
                "Kullanma süresi dolup eşya etkisini gösterdiğinde olur.",
                "use consume medkit scp500 painkillers adrenaline heal kullan ilk yardım iyileş");
            Pair("Player.CancellingUsingItem", "Player.CancelledUsingItem", item,
                "Player is about to stop using an item", "Oyuncu eşyayı kullanmaktan vazgeçerken",
                "Player stopped using an item", "Oyuncu eşyayı kullanmaktan vazgeçti",
                "Happens when a player interrupts the use of an item before it finished. Cancelling it forces them to finish.",
                "Bir oyuncu bir eşyanın kullanımını bitmeden yarıda kestiğinde olur. İptal edersen kullanımı bitirmek zorunda kalır.",
                "Happens right after a player interrupted the use of an item.",
                "Bir oyuncu bir eşyanın kullanımını yarıda kestikten hemen sonra olur.",
                "cancel stop interrupt use iptal vazgeç kullan");
            Cancellable("Player.ItemUsageEffectsApplying", item,
                "Item effects are about to be applied", "Eşyanın etkileri uygulanırken",
                "Happens when the use time of an item ran out, just before its healing and effects are given. Cancel it and nothing is given and they keep the item.",
                "Bir eşyanın kullanma süresi dolduğunda, iyileştirme ve etkileri verilmeden hemen önce olur. İptal edersen hiçbir şey verilmez ve eşya onda kalır.",
                "use effects medkit consume apply kullan etki iyileştir", advanced: true);
            Pair("Player.InteractingScp330", "Player.InteractedScp330", item,
                "Player is about to take a candy", "Oyuncu şeker alırken",
                "Player took a candy", "Oyuncu şeker aldı",
                "Happens when a player reaches into the candy bowl of SCP-330. Taking more than two candies cuts their hands off; you can change the count, the sound, the punishment and the colour of the candy.",
                "Bir oyuncu SCP-330'un şeker kasesine elini uzattığında olur. İkiden fazla şeker almak ellerini keser; sayıyı, sesi, cezayı ve şekerin rengini değiştirebilirsin.",
                "Happens right after a player took a candy from the bowl of SCP-330.",
                "Bir oyuncu SCP-330'un kasesinden şeker aldıktan hemen sonra olur.",
                "scp330 330 candy bowl take şeker kase al");
            Pair("Player.InspectingItem", "Player.InspectedItem", item,
                "Player is about to inspect an item", "Oyuncu eşyayı incelerken",
                "Player inspected an item", "Oyuncu eşyayı inceledi",
                "Happens when a player presses the inspect key to look at the item in hand.",
                "Bir oyuncu elindeki eşyaya bakmak için inceleme tuşuna bastığında olur.",
                "Happens right after a player started inspecting the item in hand.",
                "Bir oyuncu elindeki eşyayı incelemeye başladıktan hemen sonra olur.",
                "inspect look item incele bak eşya");
            Pair("Player.InspectingKeycard", "Player.InspectedKeycard", item,
                "Player is about to inspect a keycard", "Oyuncu kartı incelerken",
                "Player inspected a keycard", "Oyuncu kartı inceledi",
                "Happens when a player presses the inspect key while holding a keycard.",
                "Bir oyuncu elinde kart varken inceleme tuşuna bastığında olur.",
                "Happens right after a player started inspecting a keycard.",
                "Bir oyuncu bir kartı incelemeye başladıktan hemen sonra olur.",
                "inspect keycard card incele kart");
            Pair("Player.FlippingCoin", "Player.FlippedCoin", item,
                "Player is about to flip a coin", "Oyuncu yazı tura atarken",
                "Player flipped a coin", "Oyuncu yazı tura attı",
                "Happens when a player flips a coin. You can decide the result with 'isTails'.",
                "Bir oyuncu madeni para attığında olur. Sonucu 'isTails' ile belirleyebilirsin: yazı ya da tura.",
                "Happens right after a coin was flipped. 'isTails' says whether it came up tails.",
                "Madeni para atıldıktan hemen sonra olur. 'isTails', yazı gelip gelmediğini söyler.",
                "coin flip heads tails luck yazı tura para at şans");
            Pair("Player.TogglingFlashlight", "Player.ToggledFlashlight", item,
                "Player is about to switch a flashlight", "Oyuncu el fenerini açıp kapatırken",
                "Player switched a flashlight", "Oyuncu el fenerini açıp kapattı",
                "Happens when a player turns a flashlight or lantern on or off.",
                "Bir oyuncu el fenerini ya da feneri açıp kapattığında olur.",
                "Happens right after a flashlight or lantern was turned on or off.",
                "Bir el feneri ya da fener açıldıktan veya kapandıktan hemen sonra olur.",
                "flashlight lantern light torch el feneri fener ışık");
            Pair("Player.TogglingRadio", "Player.ToggledRadio", item,
                "Player is about to switch a radio", "Oyuncu telsizi açıp kapatırken",
                "Player switched a radio", "Oyuncu telsizi açıp kapattı",
                "Happens when a player turns a radio on or off.",
                "Bir oyuncu telsizi açıp kapattığında olur.",
                "Happens right after a radio was turned on or off.",
                "Bir telsiz açıldıktan ya da kapandıktan hemen sonra olur.",
                "radio walkie talkie telsiz");
            Pair("Player.ChangingRadioRange", "Player.ChangedRadioRange", item,
                "Player is about to change the radio range", "Oyuncu telsiz menzilini değiştirirken",
                "Player changed the radio range", "Oyuncu telsiz menzilini değiştirdi",
                "Happens when a player turns the range dial of a radio. You can pick another range.",
                "Bir oyuncu telsizin menzil düğmesini çevirdiğinde olur. Başka bir menzil seçebilirsin.",
                "Happens right after the range of a radio changed.",
                "Bir telsizin menzili değiştikten hemen sonra olur.",
                "radio range battery telsiz menzil pil");
            Pair("Player.UsingRadio", "Player.UsedRadio", item,
                "Radio battery is about to drain", "Telsiz pili azalırken",
                "Radio battery drained", "Telsiz pili azaldı",
                "Happens many times per second while a radio is switched on, as its battery drains (faster while talking). Cancel it and no battery is used; you can also change 'drain'.",
                "Bir telsiz açıkken, pili azalırken saniyede birçok kez olur (konuşurken daha hızlı azalır). İptal edersen pil harcanmaz; 'drain' değerini de değiştirebilirsin.",
                "Happens many times per second right after the battery of a radio lost some charge.",
                "Bir telsizin pili biraz azaldıktan hemen sonra, saniyede birçok kez olur.",
                "radio battery drain telsiz pil azal", advanced: true, frequent: true);
            Pair("Player.ProcessingJailbirdMessage", "Player.ProcessedJailbirdMessage", item,
                "Jailbird is about to react to an action", "Jailbird bir eyleme tepki verirken",
                "Jailbird reacted to an action", "Jailbird bir eyleme tepki verdi",
                "Happens when the Jailbird gets a command, such as swinging, charging or being inspected. 'allowAttack' can forbid the attack; turning 'allowInspect' off blocks everything it does.",
                "Jailbird savurma, hamle yapma ya da inceleme gibi bir komut aldığında olur. 'allowAttack' ile saldırıyı yasaklayabilirsin; 'allowInspect' kapatılırsa yaptığı her şey engellenir.",
                "Happens right after the Jailbird handled such a command.",
                "Jailbird böyle bir komutu işledikten hemen sonra olur.",
                "jailbird baton swing charge inspect jailbird sopa salla", advanced: true);
            Pair("Player.ProcessingScp1509Message", "Player.ProcessedScp1509Message", item,
                "SCP-1509 is about to react to an action", "SCP-1509 bir eyleme tepki verirken",
                "SCP-1509 reacted to an action", "SCP-1509 bir eyleme tepki verdi",
                "Happens when SCP-1509 gets a command, such as swinging or being inspected. You can forbid the attack or the inspection.",
                "SCP-1509 sallama ya da inceleme gibi bir komut aldığında olur. Saldırıyı ya da incelemeyi yasaklayabilirsin.",
                "Happens right after SCP-1509 handled such a command.",
                "SCP-1509 böyle bir komutu işledikten hemen sonra olur.",
                "scp1509 1509 blade swing inspect kılıç salla", advanced: true);
        }

        private static void FillWeaponEvents()
        {
            const string combat = ZCategories.Combat;
            Pair("Player.ShootingWeapon", "Player.ShotWeapon", combat,
                "Player is about to fire a weapon", "Oyuncu silahı ateşlerken",
                "Player fired a weapon", "Oyuncu silahı ateşledi",
                "Happens every time a player pulls the trigger of a loaded weapon. Cancelling it makes the shot not happen.",
                "Bir oyuncu dolu bir silahın tetiğini her çektiğinde olur. İptal edersen atış gerçekleşmez.",
                "Happens right after a shot was fired. It fires for every bullet, so it can be many times per second.",
                "Bir atış yapıldıktan hemen sonra olur. Her mermi için çalışır, bu yüzden saniyede birçok kez olabilir.",
                "shoot fire gun weapon bullet ateş et silah mermi", frequent: true);
            Pair("Player.DryFiringWeapon", "Player.DryFiredWeapon", combat,
                "Player is about to pull the trigger of an empty weapon", "Oyuncu boş silahın tetiğini çekerken",
                "Player pulled the trigger of an empty weapon", "Oyuncu boş silahın tetiğini çekti",
                "Happens when a player tries to shoot with no bullet in the weapon.",
                "Bir oyuncu silahta mermi yokken ateş etmeye çalıştığında olur.",
                "Happens right after the trigger of an empty weapon was pulled.",
                "Boş bir silahın tetiği çekildikten hemen sonra olur.",
                "empty dry fire click gun weapon boş tetik silah");
            Pair("Player.ReloadingWeapon", "Player.ReloadedWeapon", combat,
                "Player is about to reload a weapon", "Oyuncu silahı doldururken",
                "Player reloaded a weapon", "Oyuncu silahı doldurdu",
                "Happens when a player presses reload, even if the weapon cannot be reloaded right now. Cancel it and the magazine stays as it is.",
                "Bir oyuncu doldurma tuşuna bastığında, silah şu an doldurulamasa bile olur. İptal edersen şarjör olduğu gibi kalır.",
                "Happens when a reload ends, also when it was broken off by putting the weapon away.",
                "Bir doldurma bittiğinde olur; silah kaldırıldığı için yarıda kalsa bile.",
                "reload magazine ammo gun weapon doldur şarjör silah");
            Pair("Player.UnloadingWeapon", "Player.UnloadedWeapon", combat,
                "Player is about to unload a weapon", "Oyuncu silahı boşaltırken",
                "Player unloaded a weapon", "Oyuncu silahı boşalttı",
                "Happens when a player holds the reload key to take the bullets out of a weapon. Cancel it and they stay in.",
                "Bir oyuncu mermileri çıkarmak için doldurma tuşunu basılı tuttuğunda olur. İptal edersen mermiler silahta kalır.",
                "Happens when the unloading ends, also when it was broken off by putting the weapon away.",
                "Boşaltma bittiğinde olur; silah kaldırıldığı için yarıda kalsa bile.",
                "unload magazine ammo gun weapon boşalt şarjör silah");
            Event("Player.AimedWeapon", "Player aimed a weapon", "Oyuncu silahla nişan aldı",
                "Happens when a player starts or stops aiming down the sights. 'aiming' tells which.",
                "Bir oyuncu nişan almaya başladığında ya da bıraktığında olur. 'aiming' değeri hangisi olduğunu söyler.",
                combat, "aim sight ads zoom nişan dürbün", frequent: true);
            Pair("Player.ChangingAttachments", "Player.ChangedAttachments", combat,
                "Player is about to change weapon attachments", "Oyuncu silah eklentilerini değiştirirken",
                "Player changed weapon attachments", "Oyuncu silah eklentilerini değiştirdi",
                "Happens when a player changes the sight, barrel, stock or magazine of a weapon at a weapon workstation. You can change the new combination.",
                "Bir oyuncu silah tezgâhında bir silahın nişangâhını, namlusunu, dipçiğini ya da şarjörünü değiştirdiğinde olur. Yeni kombinasyonu değiştirebilirsin.",
                "Happens right after the attachments of a weapon changed.",
                "Bir silahın eklentileri değiştikten hemen sonra olur.",
                "attachments sight barrel stock mod weapon eklenti nişangah namlu dipçik silah");
            Pair("Player.SendingAttachmentsPrefs", "Player.SentAttachmentsPrefs", combat,
                "Player's favourite attachments are about to be saved", "Oyuncunun favori eklentileri kaydedilirken",
                "Player's favourite attachments were saved", "Oyuncunun favori eklentileri kaydedildi",
                "Happens when a player's game tells the server which attachments they like for a weapon type.",
                "Bir oyuncunun oyunu, bir silah türü için sevdiği eklentileri sunucuya bildirdiğinde olur.",
                "Happens right after the favourite attachments of a player were saved.",
                "Bir oyuncunun favori eklentileri kaydedildikten hemen sonra olur.",
                "attachments preference favourite weapon eklenti tercih silah", advanced: true);
            Pair("Player.SpinningRevolver", "Player.SpinnedRevolver", combat,
                "Player is about to spin the revolver", "Oyuncu revolverin tamburunu çevirirken",
                "Player spun the revolver", "Oyuncu revolverin tamburunu çevirdi",
                "Happens when a player spins the cylinder of the revolver for fun.",
                "Bir oyuncu eğlence olsun diye revolverin tamburunu çevirdiğinde olur.",
                "Happens right after the cylinder of the revolver was spun.",
                "Revolverin tamburu çevrildikten hemen sonra olur.",
                "revolver spin cylinder gun tambur çevir tabanca");
            Pair("Player.TogglingWeaponFlashlight", "Player.ToggledWeaponFlashlight", combat,
                "Player is about to switch a weapon flashlight", "Oyuncu silah fenerini açıp kapatırken",
                "Player switched a weapon flashlight", "Oyuncu silah fenerini açıp kapattı",
                "Happens when a player turns the flashlight attachment of a weapon on or off.",
                "Bir oyuncu silahın fener eklentisini açıp kapattığında olur.",
                "Happens right after the flashlight attachment of a weapon was turned on or off.",
                "Silahın fener eklentisi açıldıktan ya da kapandıktan hemen sonra olur.",
                "weapon flashlight light attachment silah fener ışık eklenti");
            Event("Player.ToggledDisruptorFiringMode", "Player changed the disruptor firing mode", "Oyuncu disruptor atış kipini değiştirdi",
                "Happens when a player switches the particle disruptor between single shot and rapid fire.",
                "Bir oyuncu parçacık disruptor'ı tek atış ile seri atış arasında değiştirdiğinde olur.",
                combat, "disruptor particle firing mode single rapid parçacık atış kip");
            Pair("Player.SendingHitmarker", "Player.SentHitmarker", combat,
                "Hit marker is about to be shown", "Vuruş işareti gösterilirken",
                "Hit marker was shown", "Vuruş işareti gösterildi",
                "Happens when the cross on a shooter's screen is about to flash after a hit. You can change its size or sound. Cancel it and no marker shows.",
                "Bir atıştan sonra nişangâhtaki çarpı işareti yanıp sönmeden hemen önce olur. Boyutunu ya da sesini değiştirebilirsin. İptal edersen işaret görünmez.",
                "Happens right after the hit marker was shown to the shooter.",
                "Vuruş işareti atıcıya gösterildikten hemen sonra olur.",
                "hitmarker hit marker cross feedback vuruş işareti çarpı", frequent: true);
            Event("Player.CheckedHitmarker", "Server decided if a hit marker is allowed", "Sunucu vuruş işaretine izin verip vermeyeceğine karar verdi",
                "Happens after a hit, when the game checks whether the shooter may see a hit marker; invisible players, for example, give none. 'result' says whether it will be shown.",
                "Bir vuruştan sonra oyun, atıcının vuruş işareti görüp göremeyeceğini denetlediğinde olur; örneğin görünmez oyuncular için işaret verilmez. 'result', gösterilip gösterilmeyeceğini söyler.",
                combat, "hitmarker hit marker check vuruş işareti denetle", advanced: true, frequent: true);
            Pair("Player.PlacingBlood", "Player.PlacedBlood", combat,
                "Blood splash is about to appear", "Kan lekesi oluşurken",
                "Blood splash appeared", "Kan lekesi oluştu",
                "Happens when a shot player bleeds onto a wall or floor. You can move the splash. Cancel it and there is no blood.",
                "Vurulan bir oyuncunun kanı duvara ya da zemine sıçrarken olur. Lekenin yerini değiştirebilirsin. İptal edersen kan oluşmaz.",
                "Happens right after a blood splash appeared.",
                "Bir kan lekesi oluştuktan hemen sonra olur.",
                "blood decal splash kan leke", advanced: true, frequent: true);
            Pair("Player.PlacingBulletHole", "Player.PlacedBulletHole", combat,
                "Bullet hole is about to appear", "Kurşun izi oluşurken",
                "Bullet hole appeared", "Kurşun izi oluştu",
                "Happens when a bullet leaves a hole mark on a wall. You can move it. Cancel it and no mark is left.",
                "Bir kurşun duvarda iz bıraktığında olur. İzin yerini değiştirebilirsin. İptal edersen iz kalmaz.",
                "Happens right after a bullet hole mark appeared.",
                "Bir kurşun izi oluştuktan hemen sonra olur.",
                "bullet hole decal mark kurşun iz", advanced: true, frequent: true);
        }
    }
}
