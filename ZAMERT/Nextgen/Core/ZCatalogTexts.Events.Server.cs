namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillServerEvents()
        {
            const string round = ZCategories.Round;
            const string waves = ZCategories.Waves;
            const string server = ZCategories.Server;
            Event("Server.WaitingForPlayers", "Server is waiting for players", "Sunucu oyuncuları bekliyor",
                "Happens once when the server is ready for a new round and waits in the lobby. The map exists, but the round has not begun.",
                "Sunucu yeni bir raunt için hazır olup lobide beklerken bir kez olur. Harita vardır ama raunt başlamamıştır.",
                round, "lobby waiting ready bekle lobi hazır");
            Pair("Server.RoundStarting", "Server.RoundStarted", round,
                "Round is about to start", "Raunt başlamak üzereyken",
                "Round started", "Raunt başladı",
                "Happens when the lobby countdown ends or an admin forces the start. Cancel it and only a forced start is stopped; to keep everyone in the lobby, use the Lock the lobby block instead.",
                "Lobi geri sayımı bittiğinde ya da bir yetkili rauntu zorla başlattığında olur. İptal edersen yalnızca zorla başlatma durur; herkesi lobide tutmak için 'Lobiyi kilitle' bloğunu kullan.",
                "Happens the moment the round starts. Roles are handed out right after this, so wait a second or use the role change event before giving items.",
                "Raunt başladığı anda olur. Roller bundan hemen sonra dağıtılır; eşya vermeden önce bir saniye bekle ya da rol değişimi olayını kullan.",
                "round start begin game raunt başla oyun");
            Pair("Server.RoundEnding", "Server.RoundEnded", round,
                "Round is about to end", "Raunt bitmek üzereyken",
                "Round ended", "Raunt bitti",
                "Happens when one side has won and the round is about to close. You can change the winner. Cancel it and the round goes on; the game asks again a few seconds later.",
                "Bir taraf kazandığında ve raunt kapanmak üzereyken olur. Kazananı değiştirebilirsin. İptal edersen raunt sürer; oyun birkaç saniye sonra tekrar sorar.",
                "Happens right after the round ended and the summary shows. It says who won.",
                "Raunt bittikten ve özet göründükten hemen sonra olur. Kimin kazandığını söyler.",
                "round end win winner finish raunt bit kazan kazanan");
            Event("Server.RoundEndingConditionsCheck", "Server checks if the round can end", "Sunucu raundun bitip bitemeyeceğini denetliyor",
                "Happens every few seconds while the round runs, when the game checks whether only one side is left. Set 'canEnd' to false to keep the round going, or to true to end it.",
                "Raunt sürerken, oyun yalnızca bir tarafın kalıp kalmadığını denetlerken birkaç saniyede bir olur. Raundun sürmesi için 'canEnd' değerini hayır, bitmesi için evet yap.",
                round, "round end condition win check raunt bitiş koşul kontrol", advanced: true);
            Event("Server.RoundRestarted", "Round is restarting", "Raunt yeniden başlıyor",
                "Happens the moment the server starts restarting for the next round, just before everything of this round is cleared away. Only package scripts get it.",
                "Sunucu sonraki raunt için yeniden başlatmaya geçtiği anda, bu raundun her şeyi silinmeden hemen önce olur. Yalnızca paket scriptleri bunu alır.",
                round, "round restart new raunt yeniden başlat yeni");
            Pair("Server.AchievingMilestone", "Server.AchievedMilestone", waves,
                "A faction is about to reach an influence milestone", "Bir takım nüfuz kilometre taşına ulaşırken",
                "A faction reached an influence milestone", "Bir takım nüfuz kilometre taşına ulaştı",
                "Happens when a faction collects enough influence to reach a milestone, which gives it a bonus for the next respawn wave.",
                "Bir takım yeterli nüfuz toplayıp bir kilometre taşına ulaştığında olur; sıradaki takviye dalgası için bonus verir.",
                "Happens right after a faction reached an influence milestone.",
                "Bir takım nüfuz kilometre taşına ulaştıktan hemen sonra olur.",
                "milestone influence faction respawn tokens kilometre taşı nüfuz takım takviye");
            Pair("Server.ModifyingFactionInfluence", "Server.ModifiedFactionInfluence", waves,
                "A faction's influence is about to change", "Bir takımın nüfuzu değişirken",
                "A faction's influence changed", "Bir takımın nüfuzu değişti",
                "Happens when a faction gains or loses influence, which decides how strong its next respawn wave is. You can change the new value.",
                "Bir takım nüfuz kazandığında ya da kaybettiğinde olur; bu, sıradaki takviye dalgasının gücünü belirler. Yeni değeri değiştirebilirsin.",
                "Happens right after the influence of a faction changed.",
                "Bir takımın nüfuzu değiştikten hemen sonra olur.",
                "influence faction respawn nüfuz takım takviye");
            Cancellable("Server.WaveTeamSelecting", waves,
                "Next respawn wave is about to be chosen", "Sıradaki takviye dalgası seçilirken",
                "Happens when a timer ran out and the game picks which team arrives next, before the arrival is announced. Cancel it and the wave waits: the game asks again right away until you allow it.",
                "Bir sayaç dolduğunda ve oyun sıradaki takımı seçerken, gelişi duyurulmadan önce olur. İptal edersen dalga bekler: izin verene kadar oyun hemen tekrar sorar.",
                "wave respawn team select mtf chaos dalga takviye takım seç");
            Event("Server.WaveTeamSelected", "Next respawn wave was chosen", "Sıradaki takviye dalgası seçildi",
                "Happens right after the game picked which team arrives next.",
                "Oyun sıradaki takımı seçtikten hemen sonra olur.",
                waves, "wave respawn team select mtf chaos dalga takviye takım seç");
            Pair("Server.WaveRespawning", "Server.WaveRespawned", waves,
                "A respawn wave is about to arrive", "Bir takviye dalgası gelirken",
                "A respawn wave arrived", "Bir takviye dalgası geldi",
                "Happens when dead players are about to be turned into the new team. You get the wave and the players it takes. Cancel it and nobody arrives: the wave is used up.",
                "Ölü oyuncular yeni takıma dönüştürülmek üzereyken olur. Dalgaya ve aldığı oyunculara ulaşırsın. İptal edersen kimse gelmez: dalga harcanmış olur.",
                "Happens right after a respawn wave arrived. You get the wave and the players who became part of it.",
                "Bir takviye dalgası geldikten hemen sonra olur. Dalgaya ve ona katılan oyunculara ulaşırsın.",
                "wave respawn spawn mtf chaos reinforcement dalga takviye doğ");

            Pair("Server.BanIssuing", "Server.BanIssued", server,
                "A ban is about to be issued", "Bir yasak verilirken",
                "A ban was issued", "Bir yasak verildi",
                "Happens when a ban is about to be written to the ban list, by a name, user id or address. You can change the kind of ban.",
                "Bir yasak, bir isim, kullanıcı kimliği ya da adres için yasak listesine yazılmak üzereyken olur. Yasağın türünü değiştirebilirsin.",
                "Happens right after a ban was written to the ban list.",
                "Bir yasak yasak listesine yazıldıktan hemen sonra olur.",
                "ban issue list yasak ver liste", advanced: true);
            Pair("Server.BanRevoking", "Server.BanRevoked", server,
                "A ban is about to be removed", "Bir yasak kaldırılırken",
                "A ban was removed", "Bir yasak kaldırıldı",
                "Happens when a ban is about to be taken off the ban list.",
                "Bir yasak yasak listesinden çıkarılmak üzereyken olur.",
                "Happens right after a ban was taken off the ban list.",
                "Bir yasak yasak listesinden çıkarıldıktan hemen sonra olur.",
                "ban revoke remove unban yasak kaldır", advanced: true);
            Pair("Server.BanUpdating", "Server.BanUpdated", server,
                "A ban is about to be changed", "Bir yasak değiştirilirken",
                "A ban was changed", "Bir yasak değiştirildi",
                "Happens when an existing ban on the list is about to be edited.",
                "Listedeki mevcut bir yasak düzenlenmek üzereyken olur.",
                "Happens right after an existing ban was edited.",
                "Mevcut bir yasak düzenlendikten hemen sonra olur.",
                "ban update change yasak değiştir", advanced: true);
            Pair("Server.CommandExecuting", "Server.CommandExecuted", ZCategories.Command,
                "A command is about to run", "Bir komut çalıştırılırken",
                "A command ran", "Bir komut çalıştırıldı",
                "Happens when anyone types a command in the server console, the admin panel or their own player console, found or not. Cancelling it stops the command.",
                "Biri sunucu konsoluna, yönetim paneline ya da kendi oyuncu konsoluna bir komut yazdığında, komut bulunsa da bulunmasa da olur. İptal edersen komut çalışmaz.",
                "Happens right after a command ran. You can change the answer of server console and admin panel commands; player console commands were already answered.",
                "Bir komut çalıştıktan hemen sonra olur. Sunucu konsolu ve yönetim paneli komutlarının yanıtını değiştirebilirsin; oyuncu konsolu komutları çoktan yanıtlanmıştır.",
                "command console remote admin run komut konsol çalıştır");
            Pair("Server.SendingAdminChat", "Server.SentAdminChat", server,
                "An admin chat message is about to be sent", "Yetkili sohbetine mesaj gönderilirken",
                "An admin chat message was sent", "Yetkili sohbetine mesaj gönderildi",
                "Happens when a staff member writes in the admin chat. You can change the message.",
                "Bir yetkili yetkili sohbetine yazdığında olur. Mesajı değiştirebilirsin.",
                "Happens right after an admin chat message was sent.",
                "Yetkili sohbetine bir mesaj gönderildikten hemen sonra olur.",
                "admin chat message staff yetkili sohbet mesaj");
            Event("Server.Shutdown", "Server is shutting down", "Sunucu kapanıyor",
                "Happens when the server is closing. Only quick things have time to run.",
                "Sunucu kapanırken olur. Yalnızca hızlı işlere zaman kalır.",
                server, "shutdown stop close exit kapan kapat");
            Event("Server.PluginsEnabled", "All plugins were loaded", "Tüm eklentiler yüklendi",
                "Happens once at server start, when every plugin has been loaded.",
                "Sunucu açılırken, tüm eklentiler yüklendiğinde bir kez olur.",
                server, "plugins loaded start eklenti yüklendi başla", advanced: true);
        }

        private static void FillServerEvents2()
        {
            const string door = ZCategories.Door;
            const string map = ZCategories.Map;
            const string item = ZCategories.Item;
            const string combat = ZCategories.Combat;
            const string audio = ZCategories.Audio;
            const string warhead = ZCategories.Warhead;
            Pair("Server.MapGenerating", "Server.MapGenerated", map,
                "Map is about to be built", "Harita oluşturulurken",
                "Map was built", "Harita oluşturuldu",
                "Happens while the facility of a new round is laid out, before anyone plays; set 'seed' to get a layout you know. Cancel it and there is no facility at all, so never do that. Only package scripts get it.",
                "Yeni raundun tesisi oluşturulurken, henüz kimse oynamadan olur; bildiğin bir yerleşim için 'seed' değerini ayarla. İptal edersen hiç tesis oluşmaz, bunu asla yapma. Yalnızca paket scriptleri bunu alır.",
                "Happens right after the facility was built. Rooms and doors exist now.",
                "Tesis oluşturulduktan hemen sonra olur. Odalar ve kapılar artık vardır.",
                "map generate seed layout facility harita oluştur tohum yerleşim");
            Pair("Server.ItemSpawning", "Server.ItemSpawned", item,
                "A map item is about to be placed", "Haritadaki bir eşya yerleştirilirken",
                "A map item was placed", "Haritadaki bir eşya yerleştirildi",
                "Happens for every item the game puts around the rooms while it prepares a round, such as a keycard on a desk; items inside lockers are not counted. Cancel it and the item is not placed. Changing the type does nothing.",
                "Oyun raunt hazırlarken odalara eşya dağıtırken her eşya için olur; örneğin masadaki bir kart. Dolapların içindekiler sayılmaz. İptal edersen eşya konmaz. Türü değiştirmek bir işe yaramaz.",
                "Happens right after a map item was placed. You get the item lying on the floor.",
                "Haritadaki bir eşya yerleştirildikten hemen sonra olur. Yerdeki eşyaya ulaşırsın.",
                "item spawn loot map eşya doğ ganimet harita");
            Event("Server.PickupCreated", "An item appeared on the ground", "Yerde bir eşya belirdi",
                "Happens whenever an item lies on the ground for any reason: dropped, thrown, spawned or made by a script.",
                "Bir eşya herhangi bir nedenle yere düştüğünde olur: bırakılma, fırlatılma, doğma ya da bir script tarafından yapılma.",
                item, "pickup item create appear ground eşya yer belir oluştu");
            Event("Server.PickupDestroyed", "An item on the ground disappeared", "Yerdeki bir eşya yok oldu",
                "Happens when an item on the ground is removed for any reason: picked up, used up, destroyed by the game or a script.",
                "Yerdeki bir eşya herhangi bir nedenle kaldırıldığında olur: alınma, harcanma, oyun ya da script tarafından yok edilme.",
                item, "pickup item destroy remove disappear eşya yer yok kaybol");
            Event("Server.RoomLightChanged", "Room lights were switched", "Odanın ışıkları açıldı ya da kapandı",
                "Happens when the lights of a room turn on or off, for example by SCP-079, the overcharge that ends it or a script.",
                "Bir odanın ışıkları, örneğin SCP-079, onu yok eden aşırı yükleme ya da bir script yüzünden açıldığında ya da kapandığında olur.",
                ZCategories.Room, "light lamp room on off ışık lamba oda aç kapat");
            Event("Server.RoomColorChanged", "Room light colour changed", "Odanın ışık rengi değişti",
                "Happens when the colour of a room's lights is changed, for example for an alarm.",
                "Bir odanın ışık rengi, örneğin alarm için değiştirildiğinde olur.",
                ZCategories.Room, "light color colour room alarm ışık renk oda alarm");
            Pair("Server.BlastDoorChanging", "Server.BlastDoorChanged", warhead,
                "Blast door is about to move", "Koruma kapısı hareket ederken",
                "Blast door moved", "Koruma kapısı hareket etti",
                "Happens when the big blast doors of the surface open or close, for example just before the warhead goes off. 'newState' is yes when they open.",
                "Yüzeydeki büyük koruma kapıları, örneğin warhead patlamadan hemen önce, açıldığında ya da kapandığında olur. Açılıyorlarsa 'newState' değeri evettir.",
                "Happens right after the blast doors opened or closed.",
                "Koruma kapıları açıldıktan ya da kapandıktan hemen sonra olur.",
                "blast door surface warhead koruma kapı yüzey");
            Pair("Server.CheckpointDoorSequenceChanging", "Server.CheckpointDoorSequenceChanged", door,
                "Checkpoint gate is about to go to its next step", "Kontrol noktası kapısı bir sonraki adıma geçerken",
                "Checkpoint gate went to its next step", "Kontrol noktası kapısı bir sonraki adıma geçti",
                "Happens when a checkpoint gate between zones moves through its steps: waiting, access granted, open, about to close. You can change the next step.",
                "Bölgeler arasındaki bir kontrol noktası kapısı adımlarında ilerlerken olur: bekliyor, izin verildi, açık, kapanmak üzere. Sonraki adımı değiştirebilirsin.",
                "Happens right after a checkpoint gate went to its next step.",
                "Bir kontrol noktası kapısı bir sonraki adıma geçtikten hemen sonra olur.",
                "checkpoint gate door sequence kontrol noktası kapı");
            Pair("Server.DoorDamaging", "Server.DoorDamaged", door,
                "Door is about to take damage", "Kapı hasar alırken",
                "Door took damage", "Kapı hasar aldı",
                "Happens when a door that can break is hit by weapons, grenades or SCP-096. You can change the damage or its kind.",
                "Kırılabilir bir kapıya silah, el bombası ya da SCP-096 vurduğunda olur. Hasarı ya da türünü değiştirebilirsin.",
                "Happens right after a door took damage.",
                "Bir kapı hasar aldıktan hemen sonra olur.",
                "door damage break kapı hasar kır");
            Pair("Server.DoorRepairing", "Server.DoorRepaired", door,
                "Door is about to be repaired", "Kapı onarılırken",
                "Door was repaired", "Kapı onarıldı",
                "Happens when a broken door is about to be fixed. You can change the health it gets back.",
                "Kırık bir kapı onarılmak üzereyken olur. Geri kazanacağı canı değiştirebilirsin.",
                "Happens right after a broken door was repaired.",
                "Kırık bir kapı onarıldıktan hemen sonra olur.",
                "door repair fix kapı onar tamir");
            Event("Server.DoorLockChanged", "Door lock changed", "Kapının kilidi değişti",
                "Happens when the reasons that lock a door change: SCP-079, lockdown, warhead, an admin, a script. Both the old and the new reasons are given.",
                "Bir kapıyı kilitleyen sebepler değiştiğinde olur: SCP-079, kilitlenme, warhead, bir yetkili, bir script. Hem eski hem yeni sebepler verilir.",
                door, "door lock unlock kapı kilit kilit aç");
            Event("Server.ElevatorSequenceChanged", "Elevator moved to its next step", "Asansör bir sonraki adıma geçti",
                "Happens when an elevator goes through its steps: starting, door closing, moving, arriving, door opening, ready.",
                "Bir asansör adımlarında ilerlerken olur: başlama, kapı kapanma, hareket, varış, kapı açılma, hazır.",
                door, "elevator lift sequence move arrive asansör hareket varış");
            Pair("Server.GeneratorActivating", "Server.GeneratorActivated", map,
                "Generator is about to finish charging", "Jeneratörün şarjı bitmek üzereyken",
                "Generator finished charging", "Jeneratörün şarjı bitti",
                "Happens when the charge of a generator is complete and it is about to switch on for good. Cancel it and it waits, asking again every moment until you allow it.",
                "Bir jeneratörün şarjı tamamlandığında ve kalıcı olarak açılmak üzereyken olur. İptal edersen bekler; izin verene kadar her an tekrar sorar.",
                "Happens right after a generator was charged and switched on. When all are on, SCP-079 can be recontained with the button in its room.",
                "Bir jeneratör şarj olup açıldıktan hemen sonra olur. Hepsi açılınca SCP-079, odasındaki düğmeyle yeniden hapsedilebilir.",
                "generator finish complete charge jeneratör bit tamamla şarj");
            Pair("Server.ExplosionSpawning", "Server.ExplosionSpawned", combat,
                "Explosion is about to happen", "Patlama olurken",
                "Explosion happened", "Patlama oldu",
                "Happens when anything explodes: grenades, SCP-018, a pink candy, SCP-207, the Jailbird, the particle disruptor or a script. You can move it, change its kind or decide whether it breaks doors.",
                "Herhangi bir şey patladığında olur: el bombaları, SCP-018, pembe şeker, SCP-207, Jailbird, parçacık disruptor ya da bir script. Yerini ve türünü değiştirebilir, kapıları kırıp kırmayacağına karar verebilirsin.",
                "Happens right after an explosion happened.",
                "Bir patlama olduktan hemen sonra olur.",
                "explosion explode boom grenade patlama el bombası");
            Pair("Server.ProjectileExploding", "Server.ProjectileExploded", combat,
                "Grenade is about to explode", "El bombası patlamak üzereyken",
                "Grenade exploded", "El bombası patladı",
                "Happens when the fuse of a thrown grenade, SCP-018 or SCP-2176 runs out; the player is who threw it. You can move the blast. Cancel it and it never goes off.",
                "Atılan bir el bombasının, SCP-018'in ya da SCP-2176'nın süresi dolduğunda olur; oyuncu onu atan kişidir. Patlamanın yerini değiştirebilirsin. İptal edersen hiç patlamaz.",
                "Happens right after a timed grenade exploded.",
                "Süreli bir el bombası patladıktan hemen sonra olur.",
                "grenade explode flashbang frag bomb el bombası patla flaş");
            Cancellable("Server.CassieAnnouncing", audio,
                "Announcer is about to speak (never happens)", "Anons sistemi konuşmak üzereyken (hiç olmaz)",
                "This version of the game never reports CASSIE announcements, so your blocks never run. Cancelling it has nothing to stop.",
                "Oyunun bu sürümü CASSIE duyurularını hiç bildirmez, bu yüzden blokların hiç çalışmaz. İptal edersen de durduracak bir şey yoktur.",
                "cassie announcer announcement voice speak anons duyuru ses konuş", advanced: true);
            Event("Server.CassieAnnounced", "Announcer spoke (never happens)", "Anons sistemi konuştu (hiç olmaz)",
                "This version of the game never reports CASSIE announcements, so your blocks never run.",
                "Oyunun bu sürümü CASSIE duyurularını hiç bildirmez, bu yüzden blokların hiç çalışmaz.",
                audio, "cassie announcer announcement voice speak anons duyuru ses konuş", advanced: true);
            Pair("Server.CassieQueuingScpTermination", "Server.CassieQueuedScpTermination", audio,
                "Announcer is about to announce an SCP death", "Anons sistemi bir SCP'nin ölümünü duyurmak üzereyken",
                "Announcer announced an SCP death", "Anons sistemi bir SCP'nin ölümünü duyurdu",
                "Happens when an SCP dies and CASSIE is about to announce that it was terminated. You can change or silence the text.",
                "Bir SCP öldüğünde ve CASSIE bunun sonlandırıldığını duyurmak üzereyken olur. Metni değiştirebilir ya da susturabilirsin.",
                "Happens right after CASSIE announced the termination of an SCP.",
                "CASSIE bir SCP'nin sonlandırıldığını duyurduktan hemen sonra olur.",
                "cassie scp termination death announce anons scp ölüm duyuru");
            Pair("Server.DeadmanSequenceActivating", "Server.DeadmanSequenceActivated", warhead,
                "Dead man's switch is about to start", "Ölü adam anahtarı başlamak üzereyken",
                "Dead man's switch started", "Ölü adam anahtarı başladı",
                "Happens when neither side has had any reinforcements left for a few minutes and the game is about to start the warhead itself (dead man's switch). Cancel it and the waiting starts over.",
                "İki tarafın da birkaç dakikadır takviyesi kalmadığında ve oyun warhead'i kendisi başlatmak üzereyken olur (ölü adam anahtarı). İptal edersen bekleme süresi baştan başlar.",
                "Happens right after the dead man's switch started the warhead. It cannot be stopped.",
                "Ölü adam anahtarı warhead'i başlattıktan hemen sonra olur. Durdurulamaz.",
                "deadman dead man switch warhead nuke ölü adam anahtar");
            Cancellable("Server.LczDecontaminationStarting", warhead,
                "Light Containment decontamination is about to start", "Hafif Muhafaza dekontaminasyonu başlamak üzereyken",
                "Happens when the decontamination of the Light Containment Zone is about to begin; doors lock and gas fills the zone.",
                "Hafif Muhafaza Bölgesi'nin dekontaminasyonu başlamak üzereyken olur; kapılar kilitlenir ve bölge gazla dolar.",
                "decontamination lcz light gas dekontaminasyon hafif gaz");
            Event("Server.LczDecontaminationStarted", "Light Containment decontamination started", "Hafif Muhafaza dekontaminasyonu başladı",
                "Happens right after the decontamination of the Light Containment Zone started.",
                "Hafif Muhafaza Bölgesi'nin dekontaminasyonu başladıktan hemen sonra olur.",
                warhead, "decontamination lcz light gas dekontaminasyon hafif gaz");
            Event("Server.LczDecontaminationAnnounced", "Light Containment decontamination warning", "Hafif Muhafaza dekontaminasyon uyarısı",
                "Happens each time the announcer warns about the coming decontamination. 'phase' says which warning it is, counting from 0.",
                "Anons sistemi yaklaşan dekontaminasyon için her uyardığında olur. 'phase' değeri, 0'dan başlayarak kaçıncı uyarı olduğunu söyler.",
                warhead, "decontamination lcz light warning announce dekontaminasyon hafif uyarı duyuru");
        }
    }
}
