namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillUpdateEvents()
        {
            Event("Player.DoorDamaging", "Player is about to damage a door", "Oyuncu bir kapıya hasar vermek üzereyken",
                "Happens when a door that can break is about to take damage. The player is empty when nobody caused it. You can change the damage or its kind. Cancel the event and it does not happen.",
                "Kırılabilir bir kapı hasar almak üzereyken olur. Kimse sebep olmadıysa oyuncu boştur. Hasarı ya da türünü değiştirebilirsin. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Door, "door damage break kapı hasar kır");
            Event("Player.DoorDamaged", "Player damaged a door", "Oyuncu bir kapıya hasar verdi",
                "Happens after a door that can break took damage.",
                "Kırılabilir bir kapı hasar aldıktan sonra olur.",
                ZCategories.Door, "door damage break kapı hasar kır");
            Event("Player.HitregApplyingDamage", "A shot is about to hurt", "Bir atış hasar vermek üzereyken",
                "Happens when a gun has hit something and the damage is about to be applied. Cancel the event and it does not happen.",
                "Bir silah bir şeye isabet edip hasar uygulanmak üzereyken olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Combat, "shot hit damage weapon atış isabet hasar silah");
            Event("Player.Leaving", "Player is leaving the server", "Oyuncu sunucudan ayrılırken",
                "Happens just before a player is gone, while their items and position can still be read.",
                "Oyuncu gitmeden hemen önce olur; eşyaları ve konumu hâlâ okunabilir.",
                ZCategories.Player, "leave quit disconnect ayrıl çık bağlantı");
            Event("Scp0492.StareTimeUpdated", "Stare time of SCP-049-2 changed", "SCP-049-2: bakış süresi değişti",
                "Happens while a zombie is being looked at or stops being looked at.",
                "Bir zombiye bakılırken ya da bakış kesilirken olur.",
                ZCategories.Scp, "zombie stare look zombi bak");
            Event("Scp079.AuxChanging", "SCP-079's auxiliary power is about to change", "SCP-079: yedek güç değişmek üzereyken",
                "Happens before the auxiliary power of SCP-079 changes. It happens very often. Cancel the event and it does not happen.",
                "SCP-079 yedek gücü değişmeden önce olur. Çok sık olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Scp, "scp079 079 computer bilgisayar energy enerji");
            Event("Scp079.AuxChanged", "SCP-079's auxiliary power changed", "SCP-079: yedek güç değişti",
                "Happens after the auxiliary power of SCP-079 changed. It happens very often.",
                "SCP-079 yedek gücü değiştikten sonra olur. Çok sık olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar energy enerji");
            Event("Scp079.LostSignalChanging", "SCP-079's signal is about to be lost or regained", "SCP-079: sinyal kaybolmak ya da dönmek üzereyken",
                "Happens when an SCP-2176 lamp is about to cut SCP-079 off, or the signal is about to return. Cancel the event and it does not happen.",
                "Bir SCP-2176 lambası SCP-079 bağlantısını kesmek üzereyken ya da sinyal dönmek üzereyken olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Scp, "scp079 079 computer bilgisayar signal lamp sinyal lamba");
            Event("Scp079.LostSignalChanged", "SCP-079's signal was lost or regained", "SCP-079: sinyal kayboldu ya da döndü",
                "Happens after SCP-079 lost its signal or got it back.",
                "SCP-079 sinyalini kaybettikten ya da geri aldıktan sonra olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar signal lamp sinyal lamba");
            Event("Scp079.MapToggled", "SCP-079 opened or closed its map", "SCP-079: harita açıldı ya da kapandı",
                "Happens when SCP-079 opens or closes its map.",
                "SCP-079 haritasını açınca ya da kapatınca olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar map harita");
            Event("Scp079.SpeakerChanged", "SCP-079 moved to another speaker", "SCP-079: başka bir hoparlöre geçti",
                "Happens when SCP-079 switches the speaker it talks through.",
                "SCP-079 konuştuğu hoparlörü değiştirince olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar speaker hoparlör");
            Event("Scp079.ScanStarted", "SCP-079 started a scan", "SCP-079: tarama başladı",
                "Happens when SCP-079 starts a scan for chosen teams and zones.",
                "SCP-079 seçilen takım ve bölgeler için tarama başlatınca olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar scan tarama");
            Event("Scp079.ScanCountdownRestarted", "SCP-079's scan countdown started again", "SCP-079: tarama geri sayımı yeniden başladı",
                "Happens when the waiting time of the next scan starts over.",
                "Sonraki taramanın bekleme süresi baştan başlayınca olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar scan tarama");
            Event("Scp079.ScanFailed", "A scan by SCP-079 found nobody", "SCP-079: tarama kimseyi bulamadı",
                "Happens when a scan of SCP-079 finds nobody.",
                "SCP-079 taraması kimseyi bulamayınca olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar scan tarama");
            Event("Scp079.ScanSuccessful", "A scan by SCP-079 found somebody", "SCP-079: tarama birini buldu",
                "Happens when a scan of SCP-079 finds a player, who is given as the target.",
                "SCP-079 taraması bir oyuncu bulunca olur; bulunan oyuncu hedef olarak verilir.",
                ZCategories.Scp, "scp079 079 computer bilgisayar scan tarama");
            Event("Scp079.ScanTeamSelected", "SCP-079 chose a team to scan", "SCP-079: taranacak takımı seçti",
                "Happens when SCP-079 ticks or unticks a team in the scan menu.",
                "SCP-079 tarama menüsünde bir takımı işaretleyince ya da işareti kaldırınca olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar scan tarama");
            Event("Scp079.ScanZoneSelected", "SCP-079 chose a zone to scan", "SCP-079: taranacak bölgeyi seçti",
                "Happens when SCP-079 ticks or unticks a zone in the scan menu.",
                "SCP-079 tarama menüsünde bir bölgeyi işaretleyince ya da işareti kaldırınca olur.",
                ZCategories.Scp, "scp079 079 computer bilgisayar scan tarama");
            Event("Scp096.AttackingDoor", "SCP-096 is about to attack a door", "SCP-096 bir kapıya saldırmak üzereyken",
                "Happens before SCP-096 hits a door in its rage. Cancel the event and it does not happen.",
                "SCP-096 öfkesiyle bir kapıya vurmadan önce olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Scp, "scp096 096 shy guy attack saldır ");
            Event("Scp096.AttackedDoor", "SCP-096 attacked a door", "SCP-096 bir kapıya saldırdı",
                "Happens after SCP-096 hit a door.",
                "SCP-096 bir kapıya vurduktan sonra olur.",
                ZCategories.Scp, "scp096 096 shy guy attack saldır ");
            Event("Scp096.AttackingPlayer", "SCP-096 is about to attack a player", "SCP-096 bir oyuncuya saldırmak üzereyken",
                "Happens before SCP-096 hits a player in its rage. Cancel the event and it does not happen.",
                "SCP-096 öfkesiyle bir oyuncuya vurmadan önce olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Scp, "scp096 096 shy guy attack saldır ");
            Event("Scp096.AttackedPlayer", "SCP-096 attacked a player", "SCP-096 bir oyuncuya saldırdı",
                "Happens after SCP-096 hit a player.",
                "SCP-096 bir oyuncuya vurduktan sonra olur.",
                ZCategories.Scp, "scp096 096 shy guy attack saldır ");
            Event("Scp096.AttackingWindow", "SCP-096 is about to attack a window", "SCP-096 bir cama saldırmak üzereyken",
                "Happens before SCP-096 hits a window in its rage. Cancel the event and it does not happen.",
                "SCP-096 öfkesiyle bir cama vurmadan önce olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Scp, "scp096 096 shy guy attack saldır ");
            Event("Scp096.AttackedWindow", "SCP-096 attacked a window", "SCP-096 bir cama saldırdı",
                "Happens after SCP-096 hit a window. Cancel changes nothing here, the window was already hit.",
                "SCP-096 bir cama vurduktan sonra olur. İptal etmek burada bir şey değiştirmez, cama çoktan vurulmuştur.",
                ZCategories.Scp, "scp096 096 shy guy attack saldır ");
            Event("Scp106.Attacking", "SCP-106 is about to attack", "SCP-106 saldırmak üzereyken",
                "Happens before SCP-106 hits a player. Cancel the event and it does not happen.",
                "SCP-106 bir oyuncuya vurmadan önce olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Scp, "scp106 106 old man attack pocket saldır cep");
            Event("Scp106.Attacked", "SCP-106 attacked", "SCP-106 saldırdı",
                "Happens after SCP-106 hit a player.",
                "SCP-106 bir oyuncuya vurduktan sonra olur.",
                ZCategories.Scp, "scp106 106 old man attack pocket saldır cep");
            Event("Scp939.RequestAmnesticCloud", "SCP-939 asked for its amnesia cloud", "SCP-939 amnezi bulutunu istedi",
                "Happens when SCP-939 starts or stops holding the key for its amnesia cloud.",
                "SCP-939 amnezi bulutu tuşuna basmaya başlayınca ya da bırakınca olur.",
                ZCategories.Scp, "scp939 939 cloud amnesia bulut amnezi");
            Event("Server.CassieQueuingAnnouncement", "A CASSIE announcement is about to be queued", "Bir CASSIE anonsu sıraya girmek üzereyken",
                "Happens before any CASSIE announcement is put in the queue. Cancel the event and it does not happen.",
                "Her CASSIE anonsu sıraya girmeden önce olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.CassieQueuedAnnouncement", "A CASSIE announcement was queued", "Bir CASSIE anonsu sıraya girdi",
                "Happens after a CASSIE announcement was put in the queue.",
                "Bir CASSIE anonsu sıraya girdikten sonra olur.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.CassiePlayingAnnouncement", "A CASSIE announcement is about to play", "Bir CASSIE anonsu çalmak üzereyken",
                "Happens before a queued announcement starts to be heard. Cancel the event and it does not happen.",
                "Sıradaki anons duyulmaya başlamadan önce olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.CassiePlayedAnnouncement", "A CASSIE announcement started", "Bir CASSIE anonsu başladı",
                "Happens when an announcement has started to be heard.",
                "Bir anons duyulmaya başlayınca olur.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.CassieFinishedAnnouncement", "A CASSIE announcement finished", "Bir CASSIE anonsu bitti",
                "Happens when an announcement has been heard to the end.",
                "Bir anons sonuna kadar duyulunca olur.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.CassieCancellingAnnouncement", "A CASSIE announcement is about to be stopped", "Bir CASSIE anonsu durdurulmak üzereyken",
                "Happens before an announcement is taken out of the queue or cut off. Cancel the event and it does not happen.",
                "Bir anons sıradan çıkarılmadan ya da kesilmeden önce olur. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.CassieCancelledAnnouncement", "A CASSIE announcement was stopped", "Bir CASSIE anonsu durduruldu",
                "Happens after an announcement was taken out of the queue or cut off.",
                "Bir anons sıradan çıkarıldıktan ya da kesildikten sonra olur.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.CassieClearedQueue", "The CASSIE queue was cleared", "CASSIE sırası temizlendi",
                "Happens when all waiting announcements are removed at once.",
                "Bekleyen bütün anonslar birden silinince olur.",
                ZCategories.Audio, "cassie announcement announcer voice anons duyuru ses");
            Event("Server.ElevatorPlayerAdded", "A player got into an elevator", "Bir oyuncu asansöre bindi",
                "Happens when a player enters an elevator car.",
                "Bir oyuncu asansör kabinine girince olur.",
                ZCategories.Map, "elevator lift asansör");
            Event("Server.ElevatorPlayerRemoved", "A player got out of an elevator", "Bir oyuncu asansörden indi",
                "Happens when a player leaves an elevator car.",
                "Bir oyuncu asansör kabininden çıkınca olur.",
                ZCategories.Map, "elevator lift asansör");
            Event("Server.ElevatorPickupAdded", "An item got into an elevator", "Bir eşya asansöre girdi",
                "Happens when an item lying on the ground is now inside an elevator car.",
                "Yerdeki bir eşya asansör kabininin içine girince olur.",
                ZCategories.Map, "elevator lift asansör");
            Event("Server.ElevatorPickupRemoved", "An item left an elevator", "Bir eşya asansörden çıktı",
                "Happens when an item on the ground is no longer inside an elevator car.",
                "Yerdeki bir eşya artık asansör kabininde olmayınca olur.",
                ZCategories.Map, "elevator lift asansör");
            Event("Server.WaypointToyPlayerAdded", "A player stepped onto a waypoint area", "Bir oyuncu bir waypoint alanına girdi",
                "Happens when a player enters the area of a waypoint object.",
                "Bir oyuncu bir waypoint objesinin alanına girince olur.",
                ZCategories.Map, "waypoint moving platform hareketli platform");
            Event("Server.WaypointToyPlayerRemoved", "A player left a waypoint area", "Bir oyuncu bir waypoint alanından çıktı",
                "Happens when a player leaves the area of a waypoint object.",
                "Bir oyuncu bir waypoint objesinin alanından çıkınca olur.",
                ZCategories.Map, "waypoint moving platform hareketli platform");
            Event("Server.WaypointToyPickupAdded", "An item got into a waypoint area", "Bir eşya bir waypoint alanına girdi",
                "Happens when an item on the ground enters the area of a waypoint object.",
                "Yerdeki bir eşya bir waypoint objesinin alanına girince olur.",
                ZCategories.Map, "waypoint moving platform hareketli platform");
            Event("Server.WaypointToyPickupRemoved", "An item left a waypoint area", "Bir eşya bir waypoint alanından çıktı",
                "Happens when an item on the ground leaves the area of a waypoint object.",
                "Yerdeki bir eşya bir waypoint objesinin alanından çıkınca olur.",
                ZCategories.Map, "waypoint moving platform hareketli platform");
            Event("Server.ThrownKeycardInteractingDoor", "A thrown keycard is about to open a door", "Fırlatılan bir kart kapıyı açmak üzereyken",
                "Happens when a thrown keycard reaches a door. You can decide whether it may open it. Cancel the event and it does not happen.",
                "Fırlatılan bir kart kapıya ulaşınca olur. Açıp açamayacağına karar verebilirsin. Olayı iptal edersen gerçekleşmez.",
                ZCategories.Door, "keycard throw door kart fırlat kapı");
            Event("Server.ThrownKeycardInteractedDoor", "A thrown keycard used a door", "Fırlatılan bir kart kapıyı kullandı",
                "Happens after a thrown keycard used a door.",
                "Fırlatılan bir kart bir kapıyı kullandıktan sonra olur.",
                ZCategories.Door, "keycard throw door kart fırlat kapı");
            Member("Player.AuthenticatedList", "All players whose account the server has checked.", "Hesabı sunucu tarafından doğrulanmış bütün oyuncular.");
            Member("Player.LastRole", "The role the player had before this one.", "Oyuncunun bundan önceki rolü.");
            Member("Player.IsNoclipActive", "Yes while the player is flying through walls right now.", "Oyuncu şu anda duvarların içinden uçuyorsa evet.");
            Member("Player.IsGlobalIntercomEnabled", "Yes while everyone hears this player like on the intercom.", "Herkes bu oyuncuyu interkom gibi duyuyorsa evet.");
            Member("Item.Rarity", "How rare the game counts this item.", "Oyunun bu eşyayı ne kadar nadir saydığı.");
            Member("Pickup.Rarity", "How rare the game counts this item.", "Oyunun bu eşyayı ne kadar nadir saydığı.");
            Member("Structure.Rotation", "Which way the thing is turned.", "Nesnenin baktığı yön.");
            Member("Map.Lockers", "Every locker on the map.", "Haritadaki bütün dolaplar.");
            Member("Decontamination.ElapsedTime", "Seconds the decontamination clock has run. A smaller number puts the decontamination further away.", "Dekontaminasyon saatinin işlediği saniye. Küçültmek dekontaminasyonu uzaklaştırır.");
            Member("Player.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("Door.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("Elevator.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("Hazard.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("Ragdoll.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("Structure.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("AdminToy.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("SpawnableCullingParent.IsPrefab", "Yes for a template and not a real thing on the map. You will rarely see it.", "Haritada gerçek bir şey değil de şablonsa evet. Nadiren karşına çıkar.");
            Member("Door.IsNetworkSpawned", "Yes when players have been told about it and can see it.", "Oyunculara bildirilmiş ve görülebiliyorsa evet.");
            Member("Hazard.IsNetworkSpawned", "Yes when players have been told about it and can see it.", "Oyunculara bildirilmiş ve görülebiliyorsa evet.");
            Member("Ragdoll.IsNetworkSpawned", "Yes when players have been told about it and can see it.", "Oyunculara bildirilmiş ve görülebiliyorsa evet.");
            Member("Structure.IsNetworkSpawned", "Yes when players have been told about it and can see it.", "Oyunculara bildirilmiş ve görülebiliyorsa evet.");
            Member("AdminToy.IsNetworkSpawned", "Yes when players have been told about it and can see it.", "Oyunculara bildirilmiş ve görülebiliyorsa evet.");
            Member("SpawnableCullingParent.IsNetworkSpawned", "Yes when players have been told about it and can see it.", "Oyunculara bildirilmiş ve görülebiliyorsa evet.");
            Member("BreakableDoor.SpawnableType", "Which ready-made thing of the game this one was built from.", "Oyunun hangi hazır parçasından yapıldığı.");
            Member("Locker.SpawnableType", "Which ready-made thing of the game this one was built from.", "Oyunun hangi hazır parçasından yapıldığı.");
            Member("PedestalLocker.SpawnableType", "Which ready-made thing of the game this one was built from.", "Oyunun hangi hazır parçasından yapıldığı.");
            Member("CameraToy.SpawnableType", "Which ready-made thing of the game this one was built from.", "Oyunun hangi hazır parçasından yapıldığı.");
            Member("ShootingTargetToy.SpawnableType", "Which ready-made thing of the game this one was built from.", "Oyunun hangi hazır parçasından yapıldığı.");
            EnumLabel("RoleTypeId", "Scp953", "SCP-953", "SCP-953");
            EnumLabel("RoleTypeId", "DrivableChaosCar", "Chaos car", "Chaos aracı");
            EnumLabel("RoomName", "SzExterior", "Surface outside", "Dışarısı (yüzey)");
            EnumLabel("RoomName", "LczCheckpointC", "Light checkpoint C", "Hafif bölge kontrol noktası C");
            EnumLabel("RoomName", "HczCheckpointC", "Heavy checkpoint C", "Ağır bölge kontrol noktası C");
            EnumLabel("RoomName", "LczGreenhouse2", "Second greenhouse", "İkinci sera");
            EnumLabel("RoomName", "SzGateA", "Surface Gate A", "Yüzey A Kapısı");
            EnumLabel("RoomName", "SzGateB", "Surface Gate B", "Yüzey B Kapısı");
            EnumLabel("RoomName", "SzCassie", "Surface CASSIE room", "Yüzey CASSIE odası");
            EnumLabel("RoomName", "SzGarage", "Surface garage", "Yüzey garajı");
            EnumLabel("RoomName", "Hcz953", "SCP-953 chamber", "SCP-953 odası");
            EnumLabel("ElevatorGroup", "Scp953", "SCP-953 elevator", "SCP-953 asansörü");
            EnumLabel("ElevatorGroup", "Scp914", "SCP-914 elevator", "SCP-914 asansörü");
            EnumLabel("ElevatorGroup", "LczC01", "Light checkpoint C, first", "Hafif C kontrol noktası, birinci");
            EnumLabel("ElevatorGroup", "LczC02", "Light checkpoint C, second", "Hafif C kontrol noktası, ikinci");
            EnumLabel("RoleSpawnFlags", "ShowIntroScreen", "Show the role introduction", "Rol tanıtımını göster");
            EnumLabel("EmotionPresetType", "Custom", "Custom", "Özel");
            EnumLabel("RadioRangeLevel", "Short", "Short range", "Kısa menzil");
            EnumLabel("RadioRangeLevel", "Long", "Long range", "Uzun menzil");
            EnumLabel("ElevatorGroup", "SzMiniwaveSpawn01", "Small wave lift 1", "Küçük dalga asansörü 1");
            EnumLabel("ElevatorGroup", "SzMiniwaveSpawn02", "Small wave lift 2", "Küçük dalga asansörü 2");
            EnumLabel("ElevatorGroup", "SzMiniwaveSpawn03", "Small wave lift 3", "Küçük dalga asansörü 3");
            EnumLabel("ElevatorGroup", "SzMiniwaveSpawn04", "Small wave lift 4", "Küçük dalga asansörü 4");
            EnumLabel("ElevatorGroup", "SzMiniwaveSpawn05", "Small wave lift 5", "Küçük dalga asansörü 5");
        }
    }
}
