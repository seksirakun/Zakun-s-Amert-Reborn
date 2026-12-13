namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillWeaponMembers()
        {
            Member("FirearmItem.Weight", "Weight of the weapon with its attachments, in kilograms.", "Silahın eklentileriyle birlikte ağırlığı, kilogram cinsinden.");
            Member("FirearmItem.Length", "Length of the weapon with its attachments. Long weapons are harder to move around with.", "Silahın eklentileriyle birlikte uzunluğu. Uzun silahlarla hareket etmek daha zordur.");
            Member("FirearmItem.BaseWeight", "Weight of the weapon without attachments, in kilograms.", "Silahın eklentisiz ağırlığı, kilogram cinsinden.");
            Member("FirearmItem.BaseLength", "Length of the weapon without attachments.", "Silahın eklentisiz uzunluğu.");
            Member("FirearmItem.IsReloading", "Yes while the weapon is being reloaded.", "Silah doldurulurken evet.");
            Member("FirearmItem.IsUnloading", "Yes while the bullets are being taken out.", "Mermiler çıkarılırken evet.");
            Member("FirearmItem.IsReloadingOrUnloading", "Yes while the weapon is being reloaded or unloaded.", "Silah doldurulurken ya da boşaltılırken evet.");
            Member("FirearmItem.CanReload", "Yes when the player may reload now: ammo is in reserve and the magazine is not full.", "Oyuncu şimdi doldurabiliyorsa evet: yedek mermi var ve şarjör dolu değil.");
            Member("FirearmItem.CanUnload", "Yes when there are bullets that can be taken out.", "Çıkarılabilecek mermi varsa evet.");
            Member("FirearmItem.AmmoType", "The kind of ammo this weapon fires.", "Bu silahın ateşlediği mermi türü.");
            Member("FirearmItem.Cocked", "Yes when the weapon is ready to fire its next shot.", "Silah sıradaki atışa hazırsa evet.");
            Member("FirearmItem.BoltLocked", "Yes when the bolt is held back, for example after the last bullet.", "Sürgü geride tutuluyorsa evet; örneğin son mermiden sonra.");
            Member("FirearmItem.OpenBolt", "Yes when the bolt is open.", "Sürgü açıksa evet.");
            Member("FirearmItem.Firerate", "How many shots the weapon makes per second.", "Silahın saniyede kaç atış yaptığı.");
            Member("FirearmItem.AttachmentsCode", "One number that stands for the whole set of attachments. Use it to copy the attachments of one weapon to another.", "Tüm eklentileri temsil eden tek sayı. Bir silahın eklentilerini başka bir silaha kopyalamak için kullan.");
            Member("FirearmItem.MagazineInserted", "Yes when a magazine is in the weapon.", "Silahta şarjör takılıysa evet.");
            Member("FirearmItem.StoredAmmo", "Bullets in the magazine. Setting it above the magazine size can be ignored.", "Şarjördeki mermi. Şarjör boyutunun üstüne çıkarmak yok sayılabilir.");
            Member("FirearmItem.MaxAmmo", "How many bullets the magazine holds.", "Şarjörün kaç mermi aldığı.");
            Member("FirearmItem.ChamberedAmmo", "Bullets already in the chamber, ready to fire.", "Namluda hazır bekleyen mermi.");
            Member("FirearmItem.ChamberMax", "How many bullets the chamber can hold.", "Namlunun kaç mermi alabildiği.");
            Member("FirearmItem.FlashlightEnabled", "Yes when the flashlight attachment is on.", "Fener eklentisi açıksa evet.");
            Member("FirearmItem.Attachments", "All attachments that can be fitted to the weapon.", "Silaha takılabilen tüm eklentiler.");
            Member("FirearmItem.Modules", "The inner parts that make the weapon work.", "Silahı çalıştıran iç parçalar.");
            Member("FirearmItem.AvailableAttachmentsNames", "The names of the attachments that exist for this weapon.", "Bu silah için var olan eklentilerin adları.");
            Member("FirearmItem.ActiveAttachments", "The attachments fitted right now.", "Şu an takılı olan eklentiler.");
            Member("ParticleDisruptorItem.FiringState", "What the disruptor is doing: idle, single shot or rapid fire.", "Disruptor'ın ne yaptığı: boşta, tek atış ya da seri atış.");
            Member("ParticleDisruptorItem.SingleShotMode", "Yes when it fires single shots and not rapid fire.", "Seri atış yerine tek atış yapıyorsa evet.");
            Member("ParticleDisruptorItem.ChamberedAmmo", "Charges ready to fire.", "Atışa hazır şarj.");
            Member("ParticleDisruptorItem.ChamberMax", "How many charges can be ready.", "Kaç şarjın hazır bekleyebildiği.");
            Member("ParticleDisruptorItem.Cocked", "Yes when ready to fire.", "Atışa hazırsa evet.");
            Member("ParticleDisruptorItem.OpenBolt", "Yes when the bolt is open.", "Sürgü açıksa evet.");
            Member("RevolverFirearm.OpenBolt", "Yes when the cylinder is open.", "Tambur açıksa evet.");
            Member("RevolverFirearm.Cocked", "Yes when the hammer is back and the next shot is ready.", "Horoz geride ve sıradaki atış hazırsa evet.");
            Member("RevolverFirearm.StoredAmmo", "Bullets in the cylinder.", "Tamburdaki mermi.");
            Member("RevolverFirearm.ChamberedAmmo", "Bullets in the chambers that are ready to fire.", "Atışa hazır haznelerdeki mermi.");
            Member("ShotgunFirearm.OpenBolt", "Yes when the action is open.", "Mekanizma açıksa evet.");
            Member("ShotgunFirearm.Cocked", "Yes when the next shot is ready.", "Sıradaki atış hazırsa evet.");
            Member("ShotgunFirearm.CockedChambers", "How many barrels are ready to fire.", "Kaç namlunun atışa hazır olduğu.");
            Member("ShotgunFirearm.ChamberMax", "How many shells the chambers hold.", "Haznelerin kaç kartuş aldığı.");
            Member("ShotgunFirearm.ChamberedAmmo", "Shells in the chambers.", "Haznelerdeki kartuş.");
            Member("Scp127Firearm.OpenBolt", "Yes when the bolt is open.", "Sürgü açıksa evet.");
            Member("Scp127Firearm.Friends", "The players SCP-127 likes, for example those who carried it.", "SCP-127'nin sevdiği oyuncular; örneğin onu taşıyanlar.");
            Member("Scp127Firearm.Tier", "How strong SCP-127 is: tier 1, 2 or 3.", "SCP-127'nin ne kadar güçlü olduğu: 1, 2 ya da 3. seviye.");
            Member("Scp127Firearm.Experience", "Experience it has collected for the next tier.", "Bir sonraki seviye için topladığı deneyim.");
            Member("Scp127Firearm.ChamberedAmmo", "Bullets in the chamber.", "Namludaki mermi.");
            Member("Scp127Firearm.ChamberMax", "How many bullets the chamber can hold.", "Namlunun kaç mermi alabildiği.");
            Member("Scp127Firearm.MagazineInserted", "Yes when a magazine is in the weapon.", "Silahta şarjör takılıysa evet.");
            Member("Scp127Firearm.StoredAmmo", "Bullets in the magazine.", "Şarjördeki mermi.");
        }

        private static void FillPickupMembers()
        {
            string[][] kinds =
            {
                new[] { "Pickup", "item lying on the ground", "yerdeki eşya" }, new[] { "AmmoPickup", "box of ammo on the ground", "yerdeki mermi kutusu" },
                new[] { "BodyArmorPickup", "armor on the ground", "yerdeki zırh" }, new[] { "FirearmPickup", "weapon on the ground", "yerdeki silah" }, new[] { "JailbirdPickup", "Jailbird on the ground", "yerdeki Jailbird" },
                new[] { "KeycardPickup", "keycard on the ground", "yerdeki kart" }, new[] { "MicroHIDPickup", "Micro H.I.D. on the ground", "yerdeki Micro H.I.D." }, new[] { "RadioPickup", "radio on the ground", "yerdeki telsiz" },
                new[] { "Scp1509Pickup", "SCP-1509 on the ground", "yerdeki SCP-1509" }, new[] { "Scp1576Pickup", "SCP-1576 on the ground", "yerdeki SCP-1576" }, new[] { "Scp244Pickup", "SCP-244 on the ground", "yerdeki SCP-244" },
                new[] { "Scp330Pickup", "bag of candies on the ground", "yerdeki şeker torbası" }, new[] { "Projectile", "thrown item in the air", "havadaki atılmış eşya" },
                new[] { "TimedGrenadePickup", "grenade lying on the ground", "yerdeki el bombası" }, new[] { "TimedGrenadeProjectile", "grenade in the air", "havadaki el bombası" },
                new[] { "ExplosiveGrenadeProjectile", "explosive grenade in the air", "havadaki patlayıcı el bombası" }, new[] { "FlashbangProjectile", "flashbang in the air", "havadaki flaş bombası" },
                new[] { "Scp018Projectile", "SCP-018 ball in the air", "havadaki SCP-018 topu" }, new[] { "Scp2176Projectile", "SCP-2176 in the air", "havadaki SCP-2176" },
                new[] { "SingleTrajectoryProjectile", "straight flying thrown item", "düz giden atılmış eşya" }, new[] { "FlybyDetectorProjectile", "thrown item that detects fly-bys", "yakınından geçeni algılayan atılmış eşya" },
                new[] { "Scp2536Projectile", "SCP-2536 gift in the air", "havadaki SCP-2536 hediyesi" }, new[] { "SnowballProjectile", "snowball in the air", "havadaki kartopu" },
            };
            foreach (string[] kind in kinds)
                ListOf(kind[0], kind[1], kind[2]);

            Member("Pickup.NetworkIdentity", "The network part of the item that lets players see it.", "Eşyanın oyuncuların görmesini sağlayan ağ parçası.");
            Member("Pickup.Rigidbody", "The physics part of the item that lets it fall and roll.", "Eşyanın düşüp yuvarlanmasını sağlayan fizik parçası.");
            Member("Pickup.GameObject", "The game object of the item on the ground.", "Yerdeki eşyanın oyun objesi.");
            Member("Pickup.IsPrefab", "Yes for the template of a pickup and not a real one.", "Gerçek bir eşya değil de eşyanın şablonuysa evet.");
            Member("Pickup.IsSpawned", "Yes when the item already exists for players. A newly created one is invisible until it is spawned.", "Eşya oyuncular için zaten varsa evet. Yeni oluşturulan eşya, doğurulana kadar görünmez.");
            Member("Pickup.Type", "What kind of item it is.", "Eşyanın türü.");
            Member("Pickup.LastOwner", "The player who held it last. Empty when it has always lain there.", "Onu en son tutan oyuncu. Hep orada duruyorsa boştur.");
            Member("Pickup.Serial", "The number that tells this exact item from every other, even of the same type.", "Bu eşyayı aynı türdeki diğerlerinden ayıran sayı.");
            Member("Pickup.Weight", "Weight in kilograms.", "Kilogram cinsinden ağırlık.");
            Member("Pickup.IsLocked", "Yes when nobody can pick it up. Use it for items that are only for show.", "Kimse onu alamıyorsa evet. Yalnızca gösteri için olan eşyalarda kullan.");
            Member("Pickup.IsInUse", "Yes while somebody is picking it up. Others cannot take it during that time.", "Biri onu alırken evet. O sırada diğerleri alamaz.");
            Member("Pickup.Position", "Where the item lies. Setting it moves the item at once.", "Eşyanın bulunduğu yer. Değiştirirsen eşya hemen taşınır.");
            Member("Pickup.Rotation", "How the item is turned, as angles in degrees.", "Eşyanın nasıl döndüğü, derece cinsinden açılarla.");
            Member("Pickup.Category", "The group of the item, such as keycard or firearm.", "Eşyanın grubu; örneğin kart ya da ateşli silah.");
            Member("Pickup.Tier", "How rare the item is.", "Eşyanın ne kadar nadir olduğu.");
            Member("Pickup.Room", "The room the item lies in.", "Eşyanın bulunduğu oda.");
            Member("AmmoPickup.Ammo", "How many bullets the box holds.", "Kutuda kaç mermi olduğu.");
            Member("FirearmPickup.AttachmentCode", "One number that stands for the attachments of the weapon on the ground.", "Yerdeki silahın eklentilerini temsil eden tek sayı.");
            Member("JailbirdPickup.TotalDamageDealt", "Damage the Jailbird has done in total. It wears out after a lot of damage.", "Jailbird'in toplamda verdiği hasar. Çok hasardan sonra yıpranır.");
            Member("JailbirdPickup.TotalChargesPerformed", "How many charges it has made.", "Kaç hamle yaptığı.");
            Member("JailbirdPickup.WearState", "How worn the Jailbird is.", "Jailbird'in ne kadar yıprandığı.");
            Member("MicroHIDPickup.Phase", "What the device is doing: waiting, winding up, firing, winding down.", "Cihazın ne yaptığı: bekleme, ısınma, ateş, soğuma.");
            Member("MicroHIDPickup.FiringMode", "Whether it fires the normal beam or the charged one.", "Normal ışını mı yoksa yüklü ışını mı ateşlediği.");
            Member("MicroHIDPickup.Energy", "Energy left, from 0 to 1.", "Kalan enerji, 0 ile 1 arasında.");
            Member("MicroHIDPickup.WindUpProgress", "How far the winding up is, from 0 to 1.", "Isınmanın ne kadar ilerlediği, 0 ile 1 arasında.");
            Member("MicroHIDPickup.PhaseElapsed", "Seconds spent in the current phase.", "Şu anki aşamada geçen saniye.");
            Member("RadioPickup.IsEnabled", "Yes when the radio on the ground is switched on.", "Yerdeki telsiz açıksa evet.");
            Member("RadioPickup.RangeLevel", "How far the radio reaches.", "Telsizin ne kadar uzağa ulaştığı.");
            Member("RadioPickup.Battery", "Battery left, from 0 to 1.", "Kalan pil, 0 ile 1 arasında.");
            Member("Scp1509Pickup.NextReviveTime", "The time when the blade may revive again, in seconds of the round.", "Kılıcın yeniden diriltebileceği an, raunt saniyesi olarak.");
            Member("Scp1509Pickup.NextReviveTimeDelta", "Seconds until the blade may revive again.", "Kılıcın yeniden diriltebilmesine kalan saniye.");
            Member("Scp1576Pickup.HornPosition", "How far the gramophone horn is turned out.", "Gramofon borusunun ne kadar dışarı döndüğü.");
            Member("Scp244Pickup.State", "What the vase is doing: idle, active (fog), destroyed or picked up.", "Vazonun ne yaptığı: boşta, etkin (sis), yok edilmiş ya da alınmış.");
            Member("Scp244Pickup.SizePercent", "How big the fog cloud is, from 0 to 1.", "Sis bulutunun ne kadar büyük olduğu, 0 ile 1 arasında.");
            Member("Scp330Pickup.Candies", "The candies the bag holds.", "Torbadaki şekerler.");
            Member("Scp330Pickup.ExposedCandy", "The candy that sticks out of the bag.", "Torbadan dışarı çıkan şeker.");
            Member("TimedGrenadeProjectile.RemainingTime", "Seconds until the grenade explodes. Setting it makes it explode sooner or later.", "El bombasının patlamasına kalan saniye. Değiştirirsen daha erken ya da geç patlar.");
            Member("ExplosiveGrenadeProjectile.MaxRadius", "How far the blast reaches, in metres.", "Patlamanın ne kadar uzağa ulaştığı, metre olarak.");
            Member("ExplosiveGrenadeProjectile.ScpDamageMultiplier", "How much the damage to SCPs is multiplied. 1 is normal.", "SCP'lere verilen hasarın kaç katına çıktığı. 1 normaldir.");
            Member("FlashbangProjectile.BaseBlindTime", "Seconds a player looking straight at the flash is blinded.", "Işığa doğrudan bakan bir oyuncunun kör kaldığı saniye.");
            Member("Scp018Projectile.CurrentDamage", "The damage the ball does if it hits someone now. It grows the longer it bounces.", "Topun şu an birine çarparsa vereceği hasar. Zıpladıkça artar.");
            Member("Scp018Projectile.Velocity", "The speed and direction of the ball.", "Topun hızı ve yönü.");
            Member("Scp2176Projectile.LockdownDuration", "Seconds the doors stay locked after it breaks.", "Kırıldıktan sonra kapıların kilitli kaldığı saniye.");

            Member("Hazard.AffectedPlayers", "The players who stand in the harmful area right now.", "Şu an zararlı alanın içinde duran oyuncular.");
            Member("Hazard.MaxDistance", "How far from the centre the area reaches, in metres.", "Alanın merkezden ne kadar uzağa ulaştığı, metre olarak.");
            Member("Hazard.MaxHeightDistance", "How far up and down from the centre the area reaches, in metres.", "Alanın merkezden yukarı ve aşağı ne kadar ulaştığı, metre olarak.");
            Member("Hazard.SourceOffset", "How far the centre of the area is moved from the place of the object.", "Alanın merkezinin obje konumundan ne kadar kaydırıldığı.");
            Member("Hazard.IsActive", "Yes while the area hurts players. Turn it off to make it harmless.", "Alan oyunculara zarar verirken evet. Zararsız yapmak için kapat.");
            Member("Hazard.SourcePosition", "The centre of the harmful area.", "Zararlı alanın merkezi.");
            Member("Hazard.Room", "The room the area is in.", "Alanın bulunduğu oda.");
            ListOf("Hazard", "harmful area", "zararlı alan");
            ListOf("DecayableHazard", "harmful area that fades away", "yok olan zararlı alan");
            ListOf("AmnesticCloudHazard", "amnestic cloud", "unutturucu bulut");
            ListOf("TantrumHazard", "tantrum puddle of SCP-173", "SCP-173'ün öfke izi");
            ListOf("SinkholeHazard", "sinkhole", "çukur");
            Member("DecayableHazard.DecaySpeed", "How fast the area fades away. Bigger is faster.", "Alanın ne kadar hızlı yok olduğu. Büyüdükçe daha hızlıdır.");
            Member("DecayableHazard.LiveDuration", "Seconds the area lives in total.", "Alanın toplamda yaşadığı saniye.");
            Member("DecayableHazard.Elapsed", "Seconds the area already lived.", "Alanın şimdiye kadar yaşadığı saniye.");
            Member("AmnesticCloudHazard.SyncedPosition", "Where the cloud is.", "Bulutun bulunduğu yer.");
            Member("AmnesticCloudHazard.VisualSize", "How big the cloud looks.", "Bulutun ne kadar büyük göründüğü.");
            Member("AmnesticCloudHazard.PauseDuration", "Seconds before the cloud starts to work.", "Bulutun çalışmaya başlamasına kadar geçen saniye.");
            Member("AmnesticCloudHazard.AmnesiaDuration", "Seconds the amnesia effect lasts on those who breathe it.", "Teneffüs edenlerde unutma etkisinin sürdüğü saniye.");
            Member("AmnesticCloudHazard.Owner", "The SCP-939 that released the cloud.", "Bulutu bırakan SCP-939.");
            Member("AmnesticCloudHazard.State", "Whether the cloud is spawning, there or gone.", "Bulutun oluşuyor, var ya da yok olduğu.");
            Member("TantrumHazard.SyncedPosition", "Where the puddle is.", "İzin bulunduğu yer.");
            Member("TantrumHazard.PlaySizzle", "Yes when the puddle makes its sizzling sound.", "İz cızırtı sesini çıkarıyorsa evet.");
        }
    }
}
