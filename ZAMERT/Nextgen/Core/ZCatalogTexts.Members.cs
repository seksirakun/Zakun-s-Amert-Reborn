namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void ListOf(string type, string en, string tr)
        {
            Member(type + ".List", ZText.F("The list of every {0} that exists right now.", en), ZText.FTr("{0} listesi: şu an var olanların hepsi.", tr));
        }

        static partial void FillMembers()
        {
            FillPlayerMembers();
            FillItemMembers();
            FillWeaponMembers();
            FillPickupMembers();
            FillDoorMembers();
            FillLockerMembers();
            FillWorldMembers();
            FillToyMembers();
            FillWaveMembers();
            FillGameMembers();
            FillEffectMembers();
            FillEventValues();
            FillEventValues2();
        }

        private static void FillPlayerMembers()
        {
            ListOf("Player", "player, dummy and NPC", "oyuncu, kukla ve NPC");
            Member("Player.ReadyList", "Players who are fully connected and ready to play. Dummies and NPCs are not included.", "Tamamen bağlanmış ve oynamaya hazır oyuncular. Kuklalar ve NPC'ler dahil değildir.");
            Member("Player.NpcList", "All characters that are not real players: dummies and NPCs.", "Gerçek oyuncu olmayan tüm karakterler: kuklalar ve NPC'ler.");
            Member("Player.UnauthenticatedList", "People who are connecting but have not finished logging in.", "Bağlanmakta olan ama girişini henüz tamamlamamış kişiler.");
            Member("Player.DummyList", "Dummy players made by the server, for tests.", "Sunucunun test için oluşturduğu kukla oyuncular.");
            Member("Player.RegularNpcList", "NPCs that behave like real players but are not connected people.", "Gerçek oyuncu gibi davranan ama bağlı kişi olmayan NPC'ler.");
            Member("Player.Host", "The server itself as a player. It is used as the sender of server messages.", "Oyuncu olarak sunucunun kendisi. Sunucu mesajlarında gönderen olarak kullanılır.");
            Member("Player.Count", "How many real players are on the server.", "Sunucudaki gerçek oyuncu sayısı.");
            Member("Player.NonVerifiedCount", "How many people are connecting and not yet verified.", "Bağlanmakta olan ve henüz doğrulanmamış kişi sayısı.");
            Member("Player.ConnectionsCount", "How many connections the server has, counting people who are still joining.", "Henüz katılmakta olanlar dahil sunucudaki bağlantı sayısı.");
            Member("Player.GameObject", "The game object of the player, to move or read like any map object.", "Oyuncunun oyun objesi; diğer harita objeleri gibi okunabilir.");
            Member("Player.IsHost", "Yes when this is the server itself and not a person.", "Bu bir kişi değil de sunucunun kendisiyse evet.");
            Member("Player.IsNpc", "Yes for dummies and NPCs.", "Kukla ve NPC'ler için evet.");
            Member("Player.IsPlayer", "Yes for a real connected person.", "Gerçekten bağlı bir kişi için evet.");
            Member("Player.IsDummy", "Yes for dummies made by the server for tests.", "Sunucunun test için yaptığı kuklalar için evet.");
            Member("Player.UserId", "The account name of the player, such as 765...@steam. It never changes, so use it to recognise a person.", "Oyuncunun hesap adı, örneğin 765...@steam. Hiç değişmez; bir kişiyi tanımak için bunu kullan.");
            Member("Player.NetworkId", "A number the game gives to the player's body while they are on the server.", "Oyuncu sunucudayken oyunun onun vücuduna verdiği sayı.");
            Member("Player.PlayerId", "The number shown in the player list. It is unique while they stay and is used by admin commands.", "Oyuncu listesinde görünen sayı. Oyuncu kaldığı sürece benzersizdir ve yönetici komutlarında kullanılır.");
            Member("Player.IsReady", "Yes when the player is fully connected and may play.", "Oyuncu tamamen bağlanmış ve oynayabiliyorsa evet.");
            Member("Player.Role", "The role of the player. Setting it changes the role at once and gives the starting items.", "Oyuncunun rolü. Değiştirirsen rol hemen değişir ve başlangıç eşyaları verilir.");
            Member("Player.LifeId", "A number that changes every time the player gets a new role. Use it to know if it is still the same life.", "Oyuncu her yeni rol aldığında değişen sayı. Hâlâ aynı hayatta olup olmadığını anlamak için kullan.");
            Member("Player.Nickname", "The real name of the player from their account. It cannot be changed.", "Oyuncunun hesabındaki gerçek adı. Değiştirilemez.");
            Member("Player.DisplayName", "The name other players see. Empty means the real name; changing it does not change the account name.", "Diğer oyuncuların gördüğü ad. Boşsa gerçek ad görünür; hesap adını değiştirmez.");
            Member("Player.LogName", "The name with the account name, as written in server logs.", "Sunucu kayıtlarında yazıldığı gibi, hesap adıyla birlikte ad.");
            Member("Player.CustomInfo", "A line of text shown above the head of the player. It is limited in length and cannot use some formatting.", "Oyuncunun kafasının üstünde görünen bir satır yazı. Uzunluğu sınırlıdır ve bazı biçimlendirmeler kullanılamaz.");
            Member("Player.InfoArea", "Which parts of the info above the head are shown: name, badge, custom text, role, unit, power status. Choose several.", "Kafanın üstündeki bilgilerden hangilerinin görüneceği: ad, rozet, özel yazı, rol, birim, güç durumu. Birkaçını seçebilirsin.");
            Member("Player.Health", "Current health. It cannot go above the maximum health; setting it to 0 or less kills the player.", "Şu anki can. En yüksek canı geçemez; 0 ya da altına indirirsen oyuncu ölür.");
            Member("Player.MaxHealth", "Highest health the player can have. Changing it does not heal them.", "Oyuncunun sahip olabileceği en yüksek can. Değiştirmek onu iyileştirmez.");
            Member("Player.ArtificialHealth", "The extra shield that is lost before health. It slowly drains by itself.", "Candan önce kaybedilen ek kalkan. Zamanla kendiliğinden azalır.");
            Member("Player.MaxArtificialHealth", "Highest extra shield the player can have.", "Oyuncunun sahip olabileceği en yüksek ek kalkan.");
            Member("Player.HumeShield", "The hume shield of SCPs and some roles. It takes damage first and refills by itself.", "SCP'lerin ve bazı rollerin hume kalkanı. Önce o hasar alır ve kendiliğinden dolar.");
            Member("Player.MaxHumeShield", "Highest hume shield the player can have.", "Oyuncunun sahip olabileceği en yüksek hume kalkanı.");
            Member("Player.HumeShieldRegenRate", "How much hume shield comes back per second.", "Saniyede ne kadar hume kalkanı geri gelir.");
            Member("Player.HumeShieldRegenCooldown", "Seconds without damage before the hume shield starts to refill.", "Hume kalkanı dolmaya başlamadan önce hasarsız geçmesi gereken saniye.");
            Member("Player.Gravity", "The pull of gravity for this player as a direction and strength. Normal is 0, -19.6, 0; a smaller number makes them float.", "Bu oyuncu için yerçekimi, yön ve güç olarak. Normali 0, -19.6, 0'dır; daha küçük sayı onu süzülür gibi yapar.");
            Member("Player.RemoteAdminAccess", "Yes when the player may open the remote admin panel.", "Oyuncu uzaktan yönetim panelini açabiliyorsa evet.");
            Member("Player.DoNotTrack", "Yes when the player asked not to be tracked. Respect it when you save anything about them.", "Oyuncu izlenmek istemediğini belirttiyse evet. Onunla ilgili bir şey kaydederken buna uy.");
            Member("Player.IsOverwatchEnabled", "Yes when the player watches in Overwatch mode, which shows everything without being seen.", "Oyuncu, her şeyi görülmeden izleyen Overwatch kipindeyse evet.");
            Member("Player.CurrentlySpectating", "Who this spectator is watching right now. Empty when nobody.", "Bu seyircinin şu an izlediği kişi. Kimse yoksa boştur.");
            Member("Player.CurrentSpectators", "The dead players who are watching this player.", "Bu oyuncuyu izleyen ölü oyuncular.");
            Member("Player.IsSpectatable", "Yes when dead players can choose to watch this player. Turn it off to hide a player from spectators.", "Ölü oyuncular bu oyuncuyu izlemeyi seçebiliyorsa evet. Bir oyuncuyu seyircilerden saklamak için kapat.");
            Member("Player.CurrentItem", "The item in the player's hands. Setting it takes that item out of their inventory; empty means empty hands.", "Oyuncunun elindeki eşya. Değiştirirsen o eşyayı envanterinden çıkarır; boşsa eli boştur.");
            Member("Player.ActiveEffects", "The effects the player has right now.", "Oyuncunun şu an üzerinde olan etkiler.");
            Member("Player.Room", "The room the player stands in, found from the place they are at. Empty outside rooms.", "Oyuncunun bulunduğu yerden bulunan, içinde durduğu oda. Odaların dışında boştur.");
            Member("Player.CachedRoom", "The last room the game knows the player is in. It is quicker than Room and may be a moment late.", "Oyunun oyuncunun içinde olduğunu bildiği son oda. Oda'dan hızlıdır ve bir an geç kalabilir.");
            Member("Player.Zone", "The facility zone the player is in.", "Oyuncunun bulunduğu tesis bölgesi.");
            Member("Player.Items", "Every item in the inventory of the player.", "Oyuncunun envanterindeki her eşya.");
            Member("Player.GroupColor", "The colour name of the badge above the player, such as red or cyan.", "Oyuncunun üstündeki rozetin renk adı; örneğin red ya da cyan.");
            Member("Player.GroupName", "The text of the badge shown next to the name. Empty means no badge.", "Adın yanında görünen rozet yazısı. Boşsa rozet yoktur.");
            Member("Player.PermissionsGroupName", "The staff group the player belongs to in the server's permission file. Empty for normal players.", "Oyuncunun sunucunun yetki dosyasındaki yetkili grubu. Normal oyuncularda boştur.");
            Member("Player.UnitId", "The number of the squad name of a human role, such as Nine-Tailed Fox unit. -1 when the role has none.", "İnsan rollerinin takım adının numarası; örneğin Nine-Tailed Fox birimi. Rolün yoksa -1'dir.");
            Member("Player.HasReservedSlot", "Yes when the player has a reserved slot on this server.", "Oyuncunun bu sunucuda ayrılmış bir yeri varsa evet.");
            Member("Player.Velocity", "The speed and direction in which the player moves, in metres per second.", "Oyuncunun hareket ettiği hız ve yön, saniyede metre olarak.");
            Member("Player.VoiceChannel", "Where the player's voice is heard right now: nearby, radio, SCP chat, spectators, intercom.", "Oyuncunun sesinin şu an nerede duyulduğu: yakın çevre, telsiz, SCP sohbeti, seyirciler, interkom.");
            Member("Player.IsWithoutItems", "Yes when the inventory is empty. Ammo does not count.", "Envanter boşsa evet. Mermi sayılmaz.");
            Member("Player.IsInventoryFull", "Yes when the player cannot pick up another item.", "Oyuncu başka bir eşya alamıyorsa evet.");
            Member("Player.IsOutOfAmmo", "Yes when the player has no ammo of any kind in reserve.", "Oyuncunun hiçbir türden yedek mermisi yoksa evet.");
            Member("Player.IsDisarmed", "Yes while the player is handcuffed. Setting it handcuffs or frees them.", "Oyuncu kelepçeliyken evet. Değiştirirsen onu kelepçeler ya da serbest bırakır.");
            Member("Player.IsMuted", "Yes when the player is muted in voice chat.", "Oyuncu sesli sohbette susturulmuşsa evet.");
            Member("Player.IsIntercomMuted", "Yes when the player may not speak on the intercom.", "Oyuncu interkomda konuşamıyorsa evet.");
            Member("Player.IsUsingRadio", "Yes while the player is talking through a radio.", "Oyuncu telsizle konuşurken evet.");
            Member("Player.IsSpeaking", "Yes while the player is talking right now.", "Oyuncu şu an konuşuyorsa evet.");
            Member("Player.IsGlobalModerator", "Yes when the player is a global moderator of the game.", "Oyuncu oyunun genel moderatörlerinden biriyse evet.");
            Member("Player.IsNorthwoodStaff", "Yes when the player works for the makers of the game.", "Oyuncu oyunun yapımcılarından biriyse evet.");
            Member("Player.IsBypassEnabled", "Yes when the player opens every door and locker without a card, like an admin in bypass mode.", "Oyuncu yönetici bypass kipindeki gibi her kapıyı ve dolabı kartsız açabiliyorsa evet.");
            Member("Player.IsGodModeEnabled", "Yes when the player cannot take damage. Turn it on for protected players, but remember to turn it off.", "Oyuncu hasar alamıyorsa evet. Korunan oyuncular için aç, ama kapatmayı unutma.");
            Member("Player.IsNoclipEnabled", "Yes when the player may fly through walls. It only allows it; they still press the noclip key.", "Oyuncu duvarların içinden uçabiliyorsa evet. Yalnızca izin verir; noclip tuşuna yine kendisi basar.");
            Member("Player.DisarmedBy", "The player who handcuffed this one. Empty when they are free.", "Bu oyuncuyu kelepçeleyen kişi. Serbestse boştur.");
            Member("Player.Team", "The team of the player's role: SCPs, Foundation forces, Chaos, scientists, Class-D, dead.", "Oyuncunun rolünün takımı: SCP'ler, Vakıf güçleri, Kaos, bilim insanları, D sınıfı, ölü.");
            Member("Player.Faction", "The faction of the player's role. Faction decides who counts as an enemy and gets influence.", "Oyuncunun rolünün grubu. Grup, kimin düşman sayılacağını ve nüfuz kazanacağını belirler.");
            Member("Player.IsAlive", "Yes when the player has a living role. Spectators and Overwatch are not alive.", "Oyuncunun canlı bir rolü varsa evet. Seyirciler ve Overwatch canlı sayılmaz.");
            Member("Player.IsSCP", "Yes when the player is any SCP.", "Oyuncu herhangi bir SCP ise evet.");
            Member("Player.IsHuman", "Yes when the player is a living human: not an SCP and not dead.", "Oyuncu canlı bir insansa evet: SCP değil ve ölü değil.");
            Member("Player.IsNTF", "Yes when the player is a Nine-Tailed Fox member. Facility guards are not counted.", "Oyuncu Nine-Tailed Fox üyesiyse evet. Tesis muhafızları sayılmaz.");
            Member("Player.IsChaos", "Yes when the player is a Chaos Insurgency member.", "Oyuncu Kaos İsyanı üyesiyse evet.");
            Member("Player.IsTutorial", "Yes when the player has the Tutorial role.", "Oyuncunun Tutorial rolü varsa evet.");
            Member("Player.Camera", "The point where the eyes of the player are, with the direction they look.", "Oyuncunun gözlerinin bulunduğu nokta ve baktığı yön.");
            Member("Player.Position", "Where the player stands. Setting it teleports them; take care not to put them inside a wall.", "Oyuncunun durduğu yer. Değiştirirsen onu ışınlar; duvarın içine koymamaya dikkat et.");
            Member("Player.Rotation", "The direction the player faces, as angles in degrees. Setting it turns them around.", "Oyuncunun baktığı yön, derece cinsinden açılarla. Değiştirirsen onu döndürür.");
            Member("Player.LookRotation", "Where the player looks: x is up and down, y is left and right, in degrees.", "Oyuncunun nereye baktığı: x yukarı aşağı, y sağa sola, derece cinsinden.");
            Member("Player.Scale", "The size of the player's body, 1, 1, 1 is normal. Others see the change; very small or large values can get the player stuck.", "Oyuncunun vücut boyutu; 1, 1, 1 normaldir. Diğerleri değişimi görür; çok küçük ya da büyük değerler oyuncuyu sıkıştırabilir.");
            Member("Player.StaminaRemaining", "Stamina left for sprinting, from 0 (empty) to 1 (full).", "Koşmak için kalan dayanıklılık, 0 (boş) ile 1 (dolu) arasında.");
            Member("Player.Emotion", "The face shown by the player's character, such as happy or scared.", "Oyuncunun karakterinin gösterdiği yüz; örneğin mutlu ya da korkmuş.");
        }

        private static void FillItemMembers()
        {
            ListOf("Item", "item in a player's inventory", "envanterlerdeki eşya");
            Member("Item.GameObject", "The game object of the item, to read where it is.", "Eşyanın oyun objesi; nerede olduğunu okumak için.");
            Member("Item.IsPrefab", "Yes for the template of an item and not a real one. You will rarely see it.", "Gerçek bir eşya değil de eşyanın şablonuysa evet. Nadiren karşına çıkar.");
            Member("Item.Type", "What kind of item it is, for example a medkit or a keycard.", "Eşyanın türü; örneğin ilk yardım çantası ya da kart.");
            Member("Item.Category", "The group of the item, such as keycard, medical or firearm. Changing it moves the item to another inventory rule.", "Eşyanın grubu; örneğin kart, tıbbi ya da ateşli silah. Değiştirmek eşyayı başka bir envanter kuralına taşır.");
            Member("Item.TierFlags", "How rare the item is, for example when the game picks loot.", "Eşyanın ne kadar nadir olduğu; örneğin oyun ganimet seçerken.");
            Member("Item.AddReason", "Why the item entered the inventory: picked up, starting item, SCP-914 and so on.", "Eşyanın envantere neden girdiği: yerden alma, başlangıç eşyası, SCP-914 gibi.");
            Member("Item.IsEquipped", "Yes when the player holds this item in their hands.", "Oyuncu bu eşyayı elinde tutuyorsa evet.");
            Member("Item.CanEquip", "Yes when the player may take it into their hands right now.", "Oyuncu onu şu an eline alabiliyorsa evet.");
            Member("Item.CanHolster", "Yes when the player may put it away right now.", "Oyuncu onu şu an kaldırabiliyorsa evet.");
            Member("Item.CanDrop", "Yes when the player may drop it right now.", "Oyuncu onu şu an yere bırakabiliyorsa evet.");
            Member("Item.CurrentOwner", "The player who carries this item. Empty when it is not in an inventory.", "Bu eşyayı taşıyan oyuncu. Envanterde değilse boştur.");
            Member("Item.Serial", "The number that tells this exact item from every other, even of the same type. It stays when the item is dropped and picked up again.", "Bu eşyayı aynı türdeki diğerlerinden ayıran sayı. Eşya bırakılıp tekrar alınsa da değişmez.");
            Member("Item.Weight", "Weight in kilograms. Heavy loads slow the player down.", "Kilogram cinsinden ağırlık. Ağır yük oyuncuyu yavaşlatır.");

            string[][] kinds =
            {
                new[] { "AdrenalineItem", "adrenaline shot", "adrenalin iğnesi" }, new[] { "AntiScp207Item", "Anti-Cola", "Anti-Kola" }, new[] { "BodyArmorItem", "body armor", "zırh" },
                new[] { "CoinItem", "coin", "madeni para" }, new[] { "ConsumableItem", "consumable item", "tüketilebilir eşya" }, new[] { "FlashlightItem", "flashlight", "el feneri" },
                new[] { "JailbirdItem", "Jailbird", "Jailbird" }, new[] { "KeycardItem", "keycard", "kart" }, new[] { "LanternItem", "lantern", "fener" }, new[] { "LightItem", "item that gives light", "ışık veren eşya" },
                new[] { "MarshmallowItem", "marshmallow", "marshmallow" }, new[] { "MedkitItem", "medkit", "ilk yardım çantası" }, new[] { "MicroHIDItem", "Micro H.I.D.", "Micro H.I.D." },
                new[] { "PainkillersItem", "painkiller pack", "ağrı kesici" }, new[] { "RadioItem", "radio", "telsiz" }, new[] { "Scp021JItem", "SCP-021-J", "SCP-021-J" },
                new[] { "Scp1344Item", "SCP-1344", "SCP-1344" }, new[] { "Scp1509Item", "SCP-1509", "SCP-1509" }, new[] { "Scp1576Item", "SCP-1576", "SCP-1576" }, new[] { "Scp1853Item", "SCP-1853", "SCP-1853" },
                new[] { "Scp207Item", "SCP-207", "SCP-207" }, new[] { "Scp244Item", "SCP-244", "SCP-244" }, new[] { "Scp268Item", "SCP-268", "SCP-268" }, new[] { "Scp330Item", "bag of candies", "şeker torbası" },
                new[] { "Scp500Item", "SCP-500 pill", "SCP-500 hapı" }, new[] { "SnowballItem", "snowball", "kartopu" }, new[] { "ThrowableItem", "throwable item", "atılabilir eşya" },
                new[] { "UsableItem", "usable item", "kullanılabilir eşya" }, new[] { "AmmoItem", "ammo item", "mermi eşyası" }, new[] { "FirearmItem", "firearm", "ateşli silah" },
                new[] { "ParticleDisruptorItem", "particle disruptor", "parçacık disruptor" },
            };
            foreach (string[] kind in kinds)
                ListOf(kind[0], ZText.F("{0} in a player's inventory", kind[1]), ZText.FTr("envanterlerdeki {0}", kind[2]));

            Member("BodyArmorItem.IsMovementModifierActive", "Yes when the armor slows the player down.", "Zırh oyuncuyu yavaşlatıyorsa evet.");
            Member("BodyArmorItem.ActualMovementSpeedMultiplier", "How fast the wearer moves compared to normal. 1 is normal, 0.9 is ten percent slower.", "Giyenin normale göre ne kadar hızlı hareket ettiği. 1 normaldir, 0.9 yüzde on yavaştır.");
            Member("BodyArmorItem.IsStaminaModifierActive", "Yes when the armor makes the wearer tire faster.", "Zırh giyeni daha çabuk yoruyorsa evet.");
            Member("BodyArmorItem.ActualStaminaUsageMultiplier", "How fast stamina is used up compared to normal. 1 is normal, 1.2 is twenty percent faster.", "Dayanıklılığın normale göre ne kadar hızlı tükendiği. 1 normaldir, 1.2 yüzde yirmi daha hızlıdır.");
            Member("CoinItem.LastFlipResult", "Whether the last flip was tails.", "Son atışın tura olup olmadığı.");
            Member("CoinItem.LastFlipTime", "When the coin was flipped last, in seconds since the round started.", "Madeni paranın en son atıldığı an, raunt başından itibaren saniye olarak.");
            Member("KeycardItem.Permissions", "What the card opens: checkpoints, armories, containment levels and so on.", "Kartın neleri açtığı: kontrol noktaları, cephanelikler, muhafaza seviyeleri gibi.");
            Member("LightItem.IsEmitting", "Yes while the light is on. Setting it turns it on or off.", "Işık açıkken evet. Değiştirirsen açar ya da kapatır.");
            Member("RadioItem.IsUsable", "Yes when the radio has battery and works.", "Telsizin pili varsa ve çalışıyorsa evet.");
            Member("RadioItem.IsTransmitting", "Yes while someone is talking into this radio.", "Biri bu telsize konuşuyorsa evet.");
            Member("RadioItem.BatteryPercent", "Battery left, from 0 to 100.", "Kalan pil, 0 ile 100 arasında.");
            Member("RadioItem.RangeLevel", "How far the radio reaches, from disabled to ultra.", "Telsizin ne kadar uzağa ulaştığı; kapalıdan ultraya kadar.");
            Member("ThrowableItem.WeakThrowStartVelocity", "Speed of a soft throw, in metres per second.", "Yumuşak atışın hızı, saniyede metre.");
            Member("ThrowableItem.WeakThrowUpwardsFactor", "How much a soft throw goes upwards. Bigger throws higher.", "Yumuşak atışın ne kadar yukarı gittiği. Büyüdükçe daha yükseğe atar.");
            Member("ThrowableItem.WeakThrowStartTorque", "How the item spins when thrown softly.", "Eşyanın yumuşak atıldığında nasıl döndüğü.");
            Member("ThrowableItem.WeakThrowRelativePosition", "Where the item leaves the hands in a soft throw, from the player's eyes.", "Yumuşak atışta eşyanın elden çıktığı yer, oyuncunun gözlerine göre.");
            Member("ThrowableItem.FullThrowStartVelocity", "Speed of a hard throw, in metres per second.", "Sert atışın hızı, saniyede metre.");
            Member("ThrowableItem.FullThrowUpwardsFactor", "How much a hard throw goes upwards. Bigger throws higher.", "Sert atışın ne kadar yukarı gittiği. Büyüdükçe daha yükseğe atar.");
            Member("ThrowableItem.FullThrowStartTorque", "How the item spins when thrown hard.", "Eşyanın sert atıldığında nasıl döndüğü.");
            Member("ThrowableItem.FullThrowRelativePosition", "Where the item leaves the hands in a hard throw, from the player's eyes.", "Sert atışta eşyanın elden çıktığı yer, oyuncunun gözlerine göre.");
            Member("UsableItem.IsUsing", "Yes while the player is using the item. Setting it starts or stops the use.", "Oyuncu eşyayı kullanırken evet. Değiştirirsen kullanımı başlatır ya da durdurur.");
            Member("UsableItem.UseDuration", "Seconds the item takes to be used.", "Eşyanın kullanılmasının sürdüğü saniye.");
            Member("UsableItem.MaxCancellableDuration", "Seconds after the start in which the player may still stop using it.", "Başladıktan sonra oyuncunun kullanımı hâlâ bırakabileceği saniye.");
            Member("UsableItem.GlobalCooldownDuration", "Seconds before any usable item may be used after this one.", "Bundan sonra herhangi bir kullanılabilir eşyanın kullanılabilmesi için beklenen saniye.");
            Member("UsableItem.PersonalCooldownDuration", "Seconds before this same kind of item may be used again.", "Aynı türden eşyanın yeniden kullanılabilmesi için beklenen saniye.");
            Member("UsableItem.CanClientStartUsing", "Yes when the player may start using the item now.", "Oyuncu eşyayı şimdi kullanmaya başlayabiliyorsa evet.");
            Member("MicroHIDItem.BaseEnergyManager", "The part of the Micro H.I.D. that holds its energy.", "Micro H.I.D.'nin enerjisini tutan parça.");
            Member("MicroHIDItem.BaseInputSyncModule", "The part that reads the buttons of the player.", "Oyuncunun düğmelerini okuyan parça.");
            Member("MicroHIDItem.BaseBrokenSyncModule", "The part that handles the broken state.", "Bozuk durumunu yöneten parça.");
            Member("MicroHIDItem.Energy", "Energy left, from 0 to 1. At 0 the device stops working.", "Kalan enerji, 0 ile 1 arasında. 0'da cihaz çalışmayı bırakır.");
            Member("MicroHIDItem.IsBroken", "Yes when the device is broken and cannot fire.", "Cihaz bozuksa ve ateş edemiyorsa evet.");
            Member("MicroHIDItem.Phase", "What the device is doing: waiting, winding up, firing, winding down.", "Cihazın ne yaptığı: bekleme, ısınma, ateş, soğuma.");
            Member("MicroHIDItem.FiringMode", "Whether it fires the normal beam or the charged one.", "Normal ışını mı yoksa yüklü ışını mı ateşlediği.");
            Member("MicroHIDItem.WindUpProgress", "How far the winding up is, from 0 to 1.", "Isınmanın ne kadar ilerlediği, 0 ile 1 arasında.");
            Member("MicroHIDItem.PhaseElapsed", "Seconds spent in the current phase.", "Şu anki aşamada geçen saniye.");
            Member("MicroHIDItem.IsPrimaryHeld", "Yes while the player holds the main fire button.", "Oyuncu ana ateş düğmesini basılı tutuyorsa evet.");
            Member("MicroHIDItem.IsSecondaryHeld", "Yes while the player holds the second fire button.", "Oyuncu ikinci ateş düğmesini basılı tutuyorsa evet.");
            Member("JailbirdItem.WearState", "How worn the Jailbird is. At the end it breaks.", "Jailbird'in ne kadar yıprandığı. En sonunda kırılır.");
            Member("JailbirdItem.TotalChargesPerformed", "How many charges it made. Charges wear it out.", "Kaç hamle yaptığı. Hamleler onu yıpratır.");
            Member("JailbirdItem.IsCharging", "Yes while the player is in a charge.", "Oyuncu hamle yaparken evet.");
            Member("Scp1344Item.IsWorn", "Yes while the player wears the goggles.", "Oyuncu gözlüğü takıyorsa evet.");
            Member("Scp1344Item.Status", "What the goggles are doing: putting on, active, taking off and so on.", "Gözlüğün ne yaptığı: takılma, etkin, çıkarılma gibi.");
            Member("Scp1344Item.Scp1344Effect", "The effect that shows other players through walls.", "Diğer oyuncuları duvarların ardından gösteren etki.");
            Member("Scp1344Item.BlindnessEffect", "The effect that blinds the wearer.", "Giyeni kör eden etki.");
            Member("Scp1344Item.SeveredEyesEffect", "The effect of the lost eyes after taking the goggles off.", "Gözlük çıkarılınca oluşan göz kaybı etkisi.");
            Member("Scp1509Item.ShieldRegenRate", "Shield gained per second while holding the blade.", "Kılıç tutulurken saniyede kazanılan kalkan.");
            Member("Scp1509Item.ShieldDecayRate", "Shield lost per second when it is no longer held.", "Artık tutulmuyorken saniyede kaybedilen kalkan.");
            Member("Scp1509Item.ShieldOnDamagePause", "Seconds the shield stops refilling after damage.", "Hasardan sonra kalkanın dolmayı bıraktığı saniye.");
            Member("Scp1509Item.UnequipDecayDelay", "Seconds after putting the blade away before its shield decays.", "Kılıç kaldırıldıktan sonra kalkanın azalmaya başlamasına kadar geçen saniye.");
            Member("Scp1509Item.NextResurrectTime", "The time when the next revival is possible, in seconds of the round.", "Bir sonraki dirilişin mümkün olduğu an, raunt saniyesi olarak.");
            Member("Scp1509Item.ReviveCooldown", "Seconds between two revivals.", "İki diriliş arasındaki saniye.");
            Member("Scp1509Item.EquippedHS", "Hume shield the wearer gets while holding the blade.", "Giyenin kılıcı tutarken kazandığı hume kalkanı.");
            Member("Scp1509Item.RevivedPlayerBlurTime", "Seconds a revived player's screen is blurred.", "Diriltilen oyuncunun ekranının bulanık kaldığı saniye.");
            Member("Scp1509Item.RevivedPlayerAOEBonusAHP", "Extra shield given to players near a revival.", "Bir dirilişin yakınındaki oyunculara verilen ek kalkan.");
            Member("Scp1509Item.RevivedPlayerAOEBonusAHPDistance", "Distance in metres around a revival that gets the extra shield.", "Bir dirilişin çevresinde ek kalkan alan mesafe, metre olarak.");
            Member("Scp1509Item.CanResurrect", "Yes when the blade may revive someone now.", "Kılıç şu an birini diriltebiliyorsa evet.");
            Member("Scp1509Item.RevivedPlayers", "The players this blade brought back.", "Bu kılıcın geri getirdiği oyuncular.");
            Member("Scp1576Item.TransmitterList", "Players who are talking to the dead through SCP-1576 now.", "Şu an SCP-1576 ile ölülerle konuşan oyuncular.");
            Member("Scp1576Item.ReceiverList", "Players who hear through SCP-1576 now.", "Şu an SCP-1576 ile dinleyen oyuncular.");
            Member("Scp268Item.IsWorn", "Yes while the player wears the cap and is invisible.", "Oyuncu şapkayı takıyor ve görünmezse evet.");
            Member("Scp330Item.Candies", "The candies the bag holds.", "Torbadaki şekerler.");
            Member("Scp330Item.SelectedCandyIndex", "Which candy of the bag is selected, counting from 0.", "Torbadaki hangi şekerin seçili olduğu, 0'dan başlayarak.");
        }
    }
}
