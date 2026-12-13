namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillPlayerEvents()
        {
            FillJoinEvents();
            FillAdminEvents();
            FillBodyEvents();
            FillWorldEvents();
        }

        private static void FillJoinEvents()
        {
            const string player = ZCategories.Player;
            Event("Player.Joined", "Player joined the server", "Oyuncu sunucuya katıldı",
                "Happens once when a player has connected and is ready to play. They have no role yet, so do not give items here; wait for the role change.",
                "Bir oyuncu bağlanıp oynamaya hazır olduğunda bir kez olur. Henüz rolü yoktur, bu yüzden burada eşya verme; rol değişimini bekle.",
                player, "join connect enter katıl bağlan giriş gel");
            Event("Player.Left", "Player left the server", "Oyuncu sunucudan ayrıldı",
                "Happens when a player disconnects, for any reason. Their name and account id can still be read, but their items and position may already be gone.",
                "Bir oyuncu, hangi nedenle olursa olsun bağlantısını kestiğinde olur. Adı ve hesap kimliği hâlâ okunabilir ama eşyaları ve konumu çoktan silinmiş olabilir.",
                player, "leave quit disconnect exit ayrıl çık bağlantı");
            Pair("Player.PreAuthenticating", "Player.PreAuthenticated", ZCategories.Server,
                "Connection is being checked", "Bağlantı denetlenirken",
                "Connection was checked", "Bağlantı denetlendi",
                "Happens while the server decides whether a connecting person may enter, when they are not a player yet: there is only their account id and address. Cancel it and they are turned away.",
                "Sunucu bağlanan kişinin girip giremeyeceğine karar verirken, kişi henüz oyuncu değilken olur: yalnızca hesap kimliği ve adresi vardır. İptal edersen kişi geri çevrilir.",
                "Happens after the server checked a connecting person and let them through.",
                "Sunucu bağlanan kişiyi denetleyip içeri aldıktan sonra olur.",
                "preauth login whitelist reserved slot ban giriş kontrol beyaz liste", advanced: true);
            Pair("Player.Banning", "Player.Banned", ZCategories.Server,
                "Player is about to be banned", "Oyuncu yasaklanırken",
                "Player was banned", "Oyuncu yasaklandı",
                "Happens when an admin or a script bans a player. You can change the reason and the length in seconds.",
                "Bir yetkili ya da script bir oyuncuyu yasakladığında olur. Sebebi ve süreyi (saniye) değiştirebilirsin.",
                "Happens right after a player was banned. The duration is in seconds.",
                "Bir oyuncu yasaklandıktan hemen sonra olur. Süre saniye cinsindendir.",
                "ban yasak ceza punish");
            Pair("Player.Kicking", "Player.Kicked", ZCategories.Server,
                "Player is about to be kicked", "Oyuncu atılırken",
                "Player was kicked", "Oyuncu atıldı",
                "Happens when a player is about to be removed from the server. You can change the reason shown to them.",
                "Bir oyuncu sunucudan atılmadan hemen önce olur. Ona gösterilen sebebi değiştirebilirsin.",
                "Happens right after a player was kicked from the server.",
                "Bir oyuncu sunucudan atıldıktan hemen sonra olur.",
                "kick at ceza punish");
            Pair("Player.Muting", "Player.Muted", ZCategories.Server,
                "Player is about to be muted", "Oyuncu susturulurken",
                "Player was muted", "Oyuncu susturuldu",
                "Happens when a player is about to lose their voice chat. 'issuer' is the admin who did it; 'isIntercom' says whether only the intercom is muted.",
                "Bir oyuncunun sesli sohbeti kapatılmadan hemen önce olur. 'issuer', işlemi uygulayan yetkilidir; 'isIntercom' yalnızca interkomun susturulup susturulmadığını söyler.",
                "Happens right after a player was muted. It says whether only the intercom was muted.",
                "Bir oyuncu susturulduktan hemen sonra olur. Yalnızca interkomun susturulup susturulmadığını söyler.",
                "mute voice chat sustur ses");
            Pair("Player.Unmuting", "Player.Unmuted", ZCategories.Server,
                "Player is about to be unmuted", "Oyuncunun susturması kaldırılırken",
                "Player was unmuted", "Oyuncunun susturması kaldırıldı",
                "Happens when a muted player is about to get their voice chat back.",
                "Susturulmuş bir oyuncu sesli sohbetine kavuşmadan hemen önce olur.",
                "Happens right after a player was unmuted.",
                "Bir oyuncunun susturması kaldırıldıktan hemen sonra olur.",
                "unmute voice chat susturma kaldır ses");
            Pair("Player.ReportingCheater", "Player.ReportedCheater", ZCategories.Server,
                "Player is about to report a cheater", "Oyuncu hile bildirirken",
                "Player reported a cheater", "Oyuncu hile bildirdi",
                "Happens when a player sends a cheat report about someone to the game's central report system. The target is the accused.",
                "Bir oyuncu başkası hakkında merkezi rapor sistemine hile bildirimi gönderdiğinde olur. Hedef, suçlanan kişidir.",
                "Happens right after a cheat report was sent. The target is the accused.",
                "Hile bildirimi gönderildikten hemen sonra olur. Hedef, suçlanan kişidir.",
                "report cheater hack rapor hile bildir", advanced: true);
            Pair("Player.ReportingPlayer", "Player.ReportedPlayer", ZCategories.Server,
                "Player is about to report another player", "Oyuncu başka bir oyuncuyu bildirirken",
                "Player reported another player", "Oyuncu başka bir oyuncuyu bildirdi",
                "Happens when a player reports someone to the server staff. The target is the reported player.",
                "Bir oyuncu başkasını sunucu yetkililerine bildirdiğinde olur. Hedef, bildirilen oyuncudur.",
                "Happens right after a player was reported to the server staff.",
                "Bir oyuncu sunucu yetkililerine bildirildikten hemen sonra olur.",
                "report player rapor bildir şikayet");
            Pair("Player.TogglingNoclip", "Player.ToggledNoclip", player,
                "Player is about to toggle noclip", "Oyuncu noclip'i açıp kapatırken",
                "Player toggled noclip", "Oyuncu noclip'i açıp kapattı",
                "Happens when a player presses the noclip key, even without permission. Cancel it to leave things as they are; allow the event to let them fly.",
                "Bir oyuncu, yetkisi olmasa bile noclip tuşuna bastığında olur. İptal edersen her şey olduğu gibi kalır; olaya izin verirsen uçabilir.",
                "Happens right after noclip was switched on or off.",
                "Noclip açıldıktan ya da kapandıktan hemen sonra olur.",
                "noclip fly ghost admin uç duvar");
            Pair("Player.ChangingNickname", "Player.ChangedNickname", player,
                "Player is about to change their display name", "Oyuncu görünen adını değiştirirken",
                "Player changed their display name", "Oyuncu görünen adını değiştirdi",
                "Happens when a player's name shown to others changes. You can replace the new name.",
                "Bir oyuncunun başkalarına görünen adı değişirken olur. Yeni adı değiştirebilirsin.",
                "Happens right after a player's display name changed.",
                "Bir oyuncunun görünen adı değiştikten hemen sonra olur.",
                "nickname name rename isim ad takma ad");
            Pair("Player.GroupChanging", "Player.GroupChanged", ZCategories.Server,
                "Player's rank is about to change", "Oyuncunun rütbesi değişirken",
                "Player's rank changed", "Oyuncunun rütbesi değişti",
                "Happens when a player's staff rank or badge is about to be set or removed.",
                "Bir oyuncunun yetkili rütbesi ya da rozeti verilmeden ya da alınmadan hemen önce olur.",
                "Happens right after a player's staff rank or badge was set or removed.",
                "Bir oyuncunun yetkili rütbesi ya da rozeti verildikten ya da alındıktan hemen sonra olur.",
                "group rank badge role admin rütbe rozet grup", advanced: true);
            Pair("Player.ChangingBadgeVisibility", "Player.ChangedBadgeVisibility", ZCategories.Server,
                "Player is about to show or hide their badge", "Oyuncu rozetini gösterip gizlerken",
                "Player showed or hid their badge", "Oyuncu rozetini gösterdi ya da gizledi",
                "Happens when a staff member turns their rank badge on or off.",
                "Bir yetkili rütbe rozetini açıp kapatırken olur.",
                "Happens right after a staff member turned their rank badge on or off.",
                "Bir yetkili rütbe rozetini açıp kapattıktan hemen sonra olur.",
                "badge visibility hide rozet gizle göster", advanced: true);
            Event("Player.ReceivedAchievement", "Player got an achievement", "Oyuncu bir başarım kazandı",
                "Happens every time the game gives a player an achievement, even one they already have.",
                "Oyun bir oyuncuya bir başarım verdiği her seferde olur; oyuncu ona zaten sahip olsa bile.",
                player, "achievement success unlock başarım kazan ödül");
            Cancellable("Player.UsingIntercom", ZCategories.Audio,
                "Player is speaking on the intercom", "Oyuncu interkomda konuşurken",
                "Happens many times per second while a player speaks into the facility intercom. Cancel it and they are not heard over it.",
                "Bir oyuncu tesis interkomunda konuşurken saniyede birçok kez olur. İptal edersen interkomdan duyulmaz.",
                "intercom speaker announcement interkom hoparlör konuş", frequent: true);
            Event("Player.UsedIntercom", "Player finished speaking on the intercom", "Oyuncu interkom konuşmasını bitirdi",
                "Happens when an intercom speech ends and the intercom starts to recharge.",
                "Bir interkom konuşması bittiğinde ve interkom yeniden dolmaya başladığında olur.",
                ZCategories.Audio, "intercom speaker announcement interkom hoparlör konuş bit");
            Cancellable("Player.ReceivingVoiceMessage", ZCategories.Audio,
                "Player is about to hear another player", "Oyuncu başka bir oyuncuyu duyarken",
                "Happens for every voice packet a player is about to receive from another player. Cancelling it makes this listener not hear that sender.",
                "Bir oyuncu başka bir oyuncudan gelen her ses paketini almadan hemen önce olur. İptal edersen dinleyen kişi göndereni duymaz.",
                "voice hear listen mute proximity ses duy dinle", advanced: true, frequent: true);
            Cancellable("Player.SendingVoiceMessage", ZCategories.Audio,
                "Player is about to speak", "Oyuncu konuşurken",
                "Happens for every voice packet a player sends. Cancelling it silences that packet for everybody.",
                "Bir oyuncu her ses paketi gönderdiğinde olur. İptal edersen o paket kimse tarafından duyulmaz.",
                "voice speak microphone mic proximity ses konuş mikrofon", advanced: true, frequent: true);
            Event("Player.ValidatedVisibility", "Player is checked for being seen", "Oyuncunun görünüp görünmediği denetlendi",
                "Happens many times per second, for every pair of players, while the server decides who sees whom. Change 'isVisible' to hide or show a player to one other player.",
                "Sunucu kimin kimi göreceğine karar verirken, her oyuncu çifti için saniyede birçok kez olur. 'isVisible' değerini değiştirerek bir oyuncuyu başka bir oyuncudan gizleyebilir ya da gösterebilirsin.",
                player, "visible visibility invisible hide görünür görünmez gizle", advanced: true, frequent: true);
            Event("Player.Jumped", "Player jumped", "Oyuncu zıpladı",
                "Happens each time a player jumps. 'jumpStrength' is the upward speed of the jump.",
                "Bir oyuncu her zıpladığında olur. 'jumpStrength', zıplamanın yukarı doğru hızıdır.",
                player, "jump zıpla atla", frequent: true);
            Event("Player.MovementStateChanged", "Player changed how they move", "Oyuncu hareket biçimini değiştirdi",
                "Happens when a player starts or stops crouching, sneaking, walking or sprinting.",
                "Bir oyuncu çömelmeye, sessiz yürümeye, yürümeye ya da koşmaya başladığında veya bıraktığında olur.",
                player, "move run sprint walk crouch sneak koş yürü çömel", frequent: true);
            Event("Player.RoomChanged", "Player moved into another room", "Oyuncu başka bir odaya geçti",
                "Happens when a player walks from one room into another. Either room can be empty, for example in the pocket dimension or outside.",
                "Bir oyuncu bir odadan başka bir odaya geçtiğinde olur. Odalardan biri boş olabilir; örneğin cep boyutunda ya da dışarıdayken.",
                ZCategories.Room, "room enter leave move oda gir çık geç");
            Event("Player.ZoneChanged", "Player moved into another zone", "Oyuncu başka bir bölgeye geçti",
                "Happens when a player goes from one facility zone to another, for example from Light to Heavy Containment.",
                "Bir oyuncu tesisin bir bölgesinden diğerine geçtiğinde olur; örneğin Hafif Muhafaza'dan Ağır Muhafaza'ya.",
                ZCategories.Room, "zone area enter leave move bölge geç gir çık");
            Event("Player.ChangedSpectator", "Spectator changed who they watch", "Seyirci izlediği oyuncuyu değiştirdi",
                "Happens when a dead player starts watching someone else, or stops watching anyone.",
                "Ölü bir oyuncu başka birini izlemeye başladığında ya da kimseyi izlemeyi bıraktığında olur.",
                player, "spectate spectator watch izle seyirci");
        }

        private static void FillAdminEvents()
        {
            const string server = ZCategories.Server;
            Pair("Player.RequestingRaPlayerList", "Player.RequestedRaPlayerList", server,
                "Admin is about to open the player list", "Yetkili oyuncu listesini açarken",
                "Admin opened the player list", "Yetkili oyuncu listesini açtı",
                "Happens when an admin opens the player list of the remote admin panel. You can change how it is sorted and which hidden badges are listed.",
                "Bir yetkili uzaktan yönetim panelinde oyuncu listesini açtığında olur. Sıralamayı ve gizli rozetlerin gösterilmesini değiştirebilirsin.",
                "Happens right after an admin got the player list of the remote admin panel.",
                "Bir yetkili uzaktan yönetim panelinde oyuncu listesini aldıktan hemen sonra olur.",
                "remote admin ra list panel yönetim panel liste", advanced: true);
            Pair("Player.RaPlayerListAddingPlayer", "Player.RaPlayerListAddedPlayer", server,
                "Player row is about to be added to the admin list", "Oyuncu satırı yetkili listesine eklenirken",
                "Player row was added to the admin list", "Oyuncu satırı yetkili listesine eklendi",
                "Happens for every player while the remote admin player list is built. You can change the prefix and the text shown for that player.",
                "Uzaktan yönetim oyuncu listesi hazırlanırken her oyuncu için olur. O oyuncu için gösterilen ön eki ve yazıyı değiştirebilirsin.",
                "Happens for every player right after their row was added to the remote admin list.",
                "Uzaktan yönetim listesi hazırlanırken her oyuncu için satırı eklendikten hemen sonra olur.",
                "remote admin ra list row prefix yönetim satır liste", advanced: true);
            Event("Player.RequestedCustomRaInfo", "Admin asked for extra player info", "Yetkili oyuncu hakkında ek bilgi istedi",
                "Happens when an admin asks the remote admin panel for extra info lines about selected players.",
                "Bir yetkili uzaktan yönetim panelinden seçili oyuncular hakkında ek bilgi satırları istediğinde olur.",
                server, "remote admin ra info panel yönetim bilgi", advanced: true);
            Pair("Player.RequestingRaPlayerInfo", "Player.RequestedRaPlayerInfo", server,
                "Admin is about to look at one player's info", "Yetkili bir oyuncunun bilgisine bakarken",
                "Admin looked at one player's info", "Yetkili bir oyuncunun bilgisine baktı",
                "Happens when an admin opens the info of one player in the remote admin panel. You can allow or hide the sensitive part.",
                "Bir yetkili uzaktan yönetim panelinde tek bir oyuncunun bilgisini açtığında olur. Hassas kısmı gösterip gizleyebilirsin.",
                "Happens right after an admin got the info of one player in the remote admin panel.",
                "Bir yetkili uzaktan yönetim panelinde tek bir oyuncunun bilgisini aldıktan hemen sonra olur.",
                "remote admin ra info panel yönetim bilgi", advanced: true);
            Pair("Player.RequestingRaPlayersInfo", "Player.RequestedRaPlayersInfo", server,
                "Admin is about to look at several players' info", "Yetkili birkaç oyuncunun bilgisine bakarken",
                "Admin looked at several players' info", "Yetkili birkaç oyuncunun bilgisine baktı",
                "Happens when an admin opens the info of several selected players in the remote admin panel.",
                "Bir yetkili uzaktan yönetim panelinde seçili birkaç oyuncunun bilgisini açtığında olur.",
                "Happens right after an admin got the info of several players in the remote admin panel.",
                "Bir yetkili uzaktan yönetim panelinde birkaç oyuncunun bilgisini aldıktan hemen sonra olur.",
                "remote admin ra info panel yönetim bilgi", advanced: true);
        }

        private static void FillBodyEvents()
        {
            const string combat = ZCategories.Combat;
            const string role = ZCategories.Role;
            Pair("Player.Hurting", "Player.Hurt", combat,
                "Player is about to be hurt", "Oyuncu hasar alırken",
                "Player was hurt", "Oyuncu hasar aldı",
                "Happens just before a player loses health or shield from any damage: bullets, falling, fire, effects, SCP attacks. You can change the damage amount; the attacker is empty for falls and effects.",
                "Bir oyuncu mermi, düşme, ateş, etki ya da SCP saldırısı gibi herhangi bir hasardan can ya da kalkan kaybetmeden hemen önce olur. Hasar miktarını değiştirebilirsin; düşme ve etkilerde saldıran boştur.",
                "Happens right after a player took damage, even if it did not kill them. It can fire many times per second with bleeding or poison.",
                "Bir oyuncu hasar aldıktan hemen sonra olur, öldürmese bile. Kanama ya da zehirde saniyede birçok kez olabilir.",
                "damage hurt hit health hp shoot attack hasar can vur saldırı", frequent: true);
            Cancellable("Player.Dying", combat,
                "Player is about to die", "Oyuncu ölürken",
                "Happens when a player's health reached zero, just before they die. Cancel it and they stay alive below zero health, so set their health to a number; healing alone is not enough.",
                "Bir oyuncunun canı sıfıra indiğinde, ölmeden hemen önce olur. İptal edersen canı sıfırın altında olarak hayatta kalır; canını bir sayıya ayarla, yalnızca iyileştirmek yetmez.",
                "die death kill dead öl ölüm öldür");
            Event("Player.Death", "Player died", "Oyuncu öldü",
                "Happens right after a player died. The attacker is empty when nobody caused it. The old role, position and speed are what the player had before dying.",
                "Bir oyuncu öldükten hemen sonra olur. Kimse neden olmadıysa saldıran boştur. Eski rol, konum ve hız, oyuncunun ölmeden önceki değerleridir.",
                combat, "die death kill dead killed öl ölüm öldür ceset");
            Pair("Player.SpawningRagdoll", "Player.SpawnedRagdoll", combat,
                "Corpse is about to appear", "Ceset oluşurken",
                "Corpse appeared", "Ceset oluştu",
                "Happens when a dead player's body is about to be created. Cancelling it leaves no corpse.",
                "Ölen bir oyuncunun cesedi oluşturulmadan hemen önce olur. İptal edersen ceset kalmaz.",
                "Happens right after a dead player's body appeared on the floor.",
                "Ölen bir oyuncunun cesedi yerde belirdikten hemen sonra olur.",
                "ragdoll corpse body dead ceset ölü vücut");
            Pair("Player.ChangingRole", "Player.ChangedRole", role,
                "Player's role is about to change", "Oyuncunun rolü değişirken",
                "Player's role changed", "Oyuncunun rolü değişti",
                "Happens every time a player is given a new role: round start, respawn, death, escape, scripts. You can change the new role, the reason and the spawn flags.",
                "Bir oyuncuya yeni rol verildiğinde olur: raunt başlangıcı, takviye, ölüm, kaçış, scriptler. Yeni rolü, sebebi ve doğuş ayarlarını değiştirebilirsin.",
                "Happens right after a player got a new role. Spectators and dead players also have a role.",
                "Bir oyuncu yeni rol aldıktan hemen sonra olur. Seyirciler ve ölü oyuncuların da bir rolü vardır.",
                "role class change spawn rol sınıf değiş doğ");
            Pair("Player.Spawning", "Player.Spawned", role,
                "Player is about to appear in the world", "Oyuncu haritada doğarken",
                "Player appeared in the world", "Oyuncu haritada doğdu",
                "Happens when a player with a living role is about to be placed on the map. You can change the spawn position and turn, or skip the spawn point. Cancel it and they are not moved there.",
                "Canlı rolü olan bir oyuncu haritaya yerleştirilmeden hemen önce olur. Doğuş konumunu ve yönünü değiştirebilir ya da doğuş noktasını atlayabilirsin. İptal edersen oraya taşınmaz.",
                "Happens right after a player was placed on the map. Use it to teleport them to the place you want.",
                "Bir oyuncu haritaya yerleştirildikten hemen sonra olur. Onu istediğin yere ışınlamak için kullan.",
                "spawn respawn teleport position doğ konum ışınla");
            Pair("Player.Escaping", "Player.Escaped", role,
                "Player is about to escape", "Oyuncu kaçarken",
                "Player escaped", "Oyuncu kaçtı",
                "Happens when a player reaches the escape zone. You can change the new role or the kind of escape. Cancel it and they stay in the facility.",
                "Bir oyuncu kaçış bölgesine ulaştığında olur. Yeni rolü ya da kaçış türünü değiştirebilirsin. İptal edersen tesiste kalır.",
                "Happens right after a player escaped and got their new role.",
                "Bir oyuncu kaçıp yeni rolünü aldıktan hemen sonra olur.",
                "escape exit surface kaçış çıkış yüzey");
            Pair("Player.ReceivingLoadout", "Player.ReceivedLoadout", role,
                "Player is about to get their starting items", "Oyuncu başlangıç eşyalarını alırken",
                "Player got their starting items", "Oyuncu başlangıç eşyalarını aldı",
                "Happens when a new role hands out its starting items and ammo. Cancel it and they get nothing.",
                "Yeni bir rol başlangıç eşyalarını ve mermisini verirken olur. İptal edersen hiçbir şey verilmez.",
                "Happens right after a role handed out its starting items and ammo.",
                "Bir rol başlangıç eşyalarını ve mermisini verdikten hemen sonra olur.",
                "loadout starting items inventory spawn başlangıç eşya envanter");
            Pair("Player.Cuffing", "Player.Cuffed", ZCategories.Player,
                "Player is about to be handcuffed", "Oyuncu kelepçelenirken",
                "Player was handcuffed", "Oyuncu kelepçelendi",
                "Happens when a player tries to handcuff another. The player is the one cuffing; the target is the one being cuffed.",
                "Bir oyuncu başka birini kelepçelemeye çalıştığında olur. Oyuncu kelepçeleyendir; hedef kelepçelenen kişidir.",
                "Happens right after a player was handcuffed. The target is the cuffed one.",
                "Bir oyuncu kelepçelendikten hemen sonra olur. Hedef, kelepçelenen kişidir.",
                "cuff handcuff disarm detain kelepçe teslim");
            Pair("Player.Uncuffing", "Player.Uncuffed", ZCategories.Player,
                "Player is about to be freed from handcuffs", "Oyuncunun kelepçesi çıkarılırken",
                "Player was freed from handcuffs", "Oyuncunun kelepçesi çıkarıldı",
                "Happens when a player tries to free a handcuffed player. The target is the one being freed. SCPs can never free anyone.",
                "Bir oyuncu kelepçeli birini kurtarmaya çalıştığında olur. Hedef, kurtarılan kişidir. SCP'ler kimseyi kurtaramaz.",
                "Happens right after a handcuffed player was freed.",
                "Kelepçeli bir oyuncu kurtarıldıktan hemen sonra olur.",
                "uncuff free release disarm kelepçe çöz serbest");
            Pair("Player.Scp1509Resurrecting", "Player.Scp1509Resurrected", role,
                "SCP-1509 is about to bring a player back", "SCP-1509 bir oyuncuyu geri getirirken",
                "SCP-1509 brought a player back", "SCP-1509 bir oyuncuyu geri getirdi",
                "Happens when a player kills a human with SCP-1509 and a dead ally is about to come back. You can pick who returns and with which role.",
                "Bir oyuncu SCP-1509 ile bir insanı öldürdüğünde ve ölü bir müttefik geri gelmek üzereyken olur. Kimin hangi rolle döneceğini seçebilirsin.",
                "Happens right after SCP-1509 brought a dead ally back to life.",
                "SCP-1509 ölü bir müttefiki geri getirdikten hemen sonra olur.",
                "scp1509 1509 blade revive resurrect rebirth diril geri getir");
            Event("Player.DetectedByScp1344", "Player was seen through walls by SCP-1344", "Oyuncu SCP-1344 ile duvarın ardından görüldü",
                "Happens when a player wearing SCP-1344 starts to see another player through walls. The player is the one wearing it; the target is the one seen.",
                "SCP-1344 takan bir oyuncu başka bir oyuncuyu duvarların ardından görmeye başladığında olur. Oyuncu takan kişidir; hedef görülen kişidir.",
                ZCategories.Item, "scp1344 1344 goggles xray wall göz gözlük duvar");
            Pair("Player.UpdatingEffect", "Player.UpdatedEffect", ZCategories.Effects,
                "Player's effect is about to change", "Oyuncunun etkisi değişirken",
                "Player's effect changed", "Oyuncunun etkisi değişti",
                "Happens when an effect is turned on or off, or gets stronger or weaker. Intensity 0 means the effect ends; you can change the intensity and the time.",
                "Bir etki açıldığında, kapandığında, güçlendiğinde ya da zayıfladığında olur. Yoğunluk 0 ise etki biter; yoğunluğu ve süreyi değiştirebilirsin.",
                "Happens right after an effect was turned on, off or changed.",
                "Bir etki açıldıktan, kapandıktan ya da değiştikten hemen sonra olur.",
                "effect status buff debuff intensity duration etki yoğunluk süre", frequent: true);
        }

        private static void FillWorldEvents()
        {
            const string door = ZCategories.Door;
            const string map = ZCategories.Map;
            Pair("Player.InteractingDoor", "Player.InteractedDoor", door,
                "Player is about to use a door", "Oyuncu kapıyı kullanırken",
                "Player used a door", "Oyuncu kapıyı kullandı",
                "Happens when a player presses a door button, even if the door will not open. You can force the door to open or to stay shut.",
                "Bir oyuncu kapı düğmesine bastığında, kapı açılmayacak olsa bile olur. Kapıyı açılmaya ya da kapalı kalmaya zorlayabilirsin.",
                "Happens right after a player used a door. It says whether the door was able to open.",
                "Bir oyuncu kapıyı kullandıktan hemen sonra olur. Kapının açılıp açılamadığını söyler.",
                "door open close keycard access kapı aç kapat kart yetki");
            Pair("Player.InteractingElevator", "Player.InteractedElevator", door,
                "Player is about to call an elevator", "Oyuncu asansörü çağırırken",
                "Player called an elevator", "Oyuncu asansörü çağırdı",
                "Happens when a player presses an elevator button, inside or outside, even while it is busy or locked (then it starts out cancelled). Cancel it and the elevator stays; allow the event to send it anyway.",
                "Bir oyuncu asansörün içinden ya da dışından düğmesine bastığında, asansör meşgul ya da kilitli olsa bile olur (o zaman iptal edilmiş olarak başlar). İptal edersen asansör kalır; olaya izin verirsen yine de gider.",
                "Happens right after a player sent an elevator on its way.",
                "Bir oyuncu bir asansörü yola çıkardıktan hemen sonra olur.",
                "elevator lift call button asansör çağır düğme");
            Pair("Player.InteractingLocker", "Player.InteractedLocker", map,
                "Player is about to use a locker", "Oyuncu dolabı kullanırken",
                "Player used a locker", "Oyuncu dolabı kullandı",
                "Happens when a player presses a locker door to open or close it. Change 'canOpen' to allow it without the right keycard, or to deny it.",
                "Bir oyuncu bir dolap gözünü açmak ya da kapatmak için bastığında olur. Doğru kart olmadan izin vermek ya da engellemek için 'canOpen' değerini değiştir.",
                "Happens right after a player used a locker door. 'canOpen' says whether it was able to move.",
                "Bir oyuncu bir dolap gözünü kullandıktan hemen sonra olur. 'canOpen', gözün hareket edip edemediğini söyler.",
                "locker chamber cabinet rack open dolap göz raf aç");
            Pair("Player.ActivatingGenerator", "Player.ActivatedGenerator", map,
                "Player is about to start a generator", "Oyuncu jeneratörü çalıştırırken",
                "Player started a generator", "Oyuncu jeneratörü çalıştırdı",
                "Happens when a player flips the lever to start charging a generator. The charge takes a while and can be stopped.",
                "Bir oyuncu jeneratörü şarj etmek için kolu çevirdiğinde olur. Şarj biraz sürer ve durdurulabilir.",
                "Happens right after a player started charging a generator.",
                "Bir oyuncu jeneratörü şarj etmeye başladıktan hemen sonra olur.",
                "generator start activate charge jeneratör çalıştır şarj");
            Pair("Player.DeactivatingGenerator", "Player.DeactivatedGenerator", map,
                "Player is about to stop a generator", "Oyuncu jeneratörü durdururken",
                "Player stopped a generator", "Oyuncu jeneratörü durdurdu",
                "Happens when a player stops a generator that is still charging. Cancel it and the generator keeps charging.",
                "Bir oyuncu hâlâ şarj olan bir jeneratörü durdurduğunda olur. İptal edersen şarj sürer.",
                "Happens right after a player stopped the charging of a generator.",
                "Bir oyuncu bir jeneratörün şarjını durdurduktan hemen sonra olur.",
                "generator stop deactivate cancel jeneratör durdur iptal");
            Pair("Player.OpeningGenerator", "Player.OpenedGenerator", map,
                "Player is about to open a generator panel", "Oyuncu jeneratör kapağını açarken",
                "Player opened a generator panel", "Oyuncu jeneratör kapağını açtı",
                "Happens when a player opens the cover of an unlocked generator. Cancel it and the cover stays closed; 'playDeniedAnimation' can show a refusal.",
                "Bir oyuncu kilidi açık bir jeneratörün kapağını açarken olur. İptal edersen kapak kapalı kalır; reddedildiğini göstermek için 'playDeniedAnimation' değerini açabilirsin.",
                "Happens right after a player opened the cover of a generator.",
                "Bir oyuncu jeneratörün kapağını açtıktan hemen sonra olur.",
                "generator open panel cover jeneratör kapak aç");
            Pair("Player.ClosingGenerator", "Player.ClosedGenerator", map,
                "Player is about to close a generator panel", "Oyuncu jeneratör kapağını kapatırken",
                "Player closed a generator panel", "Oyuncu jeneratör kapağını kapattı",
                "Happens when a player closes the cover of a generator. Cancel it and the cover stays open.",
                "Bir oyuncu jeneratörün kapağını kapattığında olur. İptal edersen kapak açık kalır.",
                "Happens right after a player closed the cover of a generator.",
                "Bir oyuncu jeneratörün kapağını kapattıktan hemen sonra olur.",
                "generator close panel cover jeneratör kapak kapat");
            Pair("Player.UnlockingGenerator", "Player.UnlockedGenerator", map,
                "Player is about to unlock a generator", "Oyuncu jeneratörün kilidini açarken",
                "Player unlocked a generator", "Oyuncu jeneratörün kilidini açtı",
                "Happens when a player tries to unlock a generator, with or without the right keycard. Change 'canOpen' to allow or refuse it.",
                "Bir oyuncu, doğru kartı olsun olmasın bir jeneratörün kilidini açmaya çalıştığında olur. İzin vermek ya da reddetmek için 'canOpen' değerini değiştir.",
                "Happens right after a player unlocked a generator with a keycard.",
                "Bir oyuncu jeneratörün kilidini kartla açtıktan hemen sonra olur.",
                "generator unlock keycard lock jeneratör kilit kart");
            Event("Player.InteractedGenerator", "Player touched a generator", "Oyuncu jeneratöre dokundu",
                "Happens after a player pressed any part of a generator: the cover, the lever or the stop button. The part tells which one.",
                "Bir oyuncu jeneratörün kapak, kol ya da durdurma düğmesi gibi herhangi bir yerine bastıktan sonra olur. Parça hangisi olduğunu söyler.",
                map, "generator touch use interact jeneratör dokun kullan");
            Cancellable("Player.InteractingGenerator", map,
                "Player is about to touch a generator", "Oyuncu jeneratöre dokunurken",
                "Happens when a player presses any part of a generator: the cover, the lever or the stop button.",
                "Bir oyuncu jeneratörün kapak, kol ya da durdurma düğmesi gibi herhangi bir yerine bastığında olur.",
                "generator touch use interact jeneratör dokun kullan");
            Pair("Player.InteractingWarheadLever", "Player.InteractedWarheadLever", ZCategories.Warhead,
                "Player is about to pull the warhead lever", "Oyuncu warhead kolunu çekerken",
                "Player pulled the warhead lever", "Oyuncu warhead kolunu çekti",
                "Happens when a player moves the lever of the panel in the warhead silo. 'enabled' is the new position of the lever.",
                "Bir oyuncu warhead silosundaki panelin kolunu oynattığında olur. 'enabled' değeri kolun yeni konumudur.",
                "Happens right after a player moved the lever of the warhead panel.",
                "Bir oyuncu warhead panelinin kolunu oynattıktan hemen sonra olur.",
                "warhead lever nuke panel kol warhead nükleer panel");
            Pair("Player.UnlockingWarheadButton", "Player.UnlockedWarheadButton", ZCategories.Warhead,
                "Player is about to open the warhead button cover", "Oyuncu warhead düğmesinin kapağını açarken",
                "Player opened the warhead button cover", "Oyuncu warhead düğmesinin kapağını açtı",
                "Happens when a player tries to open the cover of the warhead button on the surface; without the right keycard it starts out cancelled. Cancel it to keep it shut, or allow the event to open it anyway.",
                "Bir oyuncu yüzeydeki warhead düğmesinin kapağını açmaya çalıştığında olur; doğru kartı yoksa olay iptal edilmiş olarak başlar. İptal edersen kapak kapalı kalır; olaya izin verirsen yine de açılır.",
                "Happens right after a player opened the protective cover of the warhead button.",
                "Bir oyuncu warhead düğmesinin koruyucu kapağını açtıktan hemen sonra olur.",
                "warhead button cover unlock nuke düğme kapak kilit nükleer");
            Cancellable("Player.TriggeringTesla", map,
                "Player is about to trigger a tesla gate", "Oyuncu tesla kapısını tetiklerken",
                "Happens when a player comes close enough to make a tesla gate fire. Cancel it and the gate stays quiet for them; it asks again and again while they stand there.",
                "Bir oyuncu bir tesla kapısını ateşletecek kadar yaklaştığında olur. İptal edersen kapı o oyuncu için ateşlemez; orada durduğu sürece tekrar tekrar sorar.",
                "tesla gate trigger shock tesla kapısı tetikle şok", frequent: true);
            Event("Player.TriggeredTesla", "Player triggered a tesla gate", "Oyuncu tesla kapısını tetikledi",
                "Happens right after a player made a tesla gate fire.",
                "Bir oyuncu bir tesla kapısını ateşlettikten hemen sonra olur.",
                map, "tesla gate trigger shock tesla kapısı tetikle şok");
            Cancellable("Player.IdlingTesla", map,
                "Player is near a tesla gate that is warming up", "Oyuncu ısınmakta olan bir tesla kapısının yanında",
                "Happens again and again while a player is near a tesla gate that is not firing yet. Cancel it and the gate stays asleep for them.",
                "Bir oyuncu henüz ateşlemeyen bir tesla kapısının yakınındayken tekrar tekrar olur. İptal edersen kapı o oyuncu için uykuda kalır.",
                "tesla gate idle warm tesla kapısı uyarı ısın", advanced: true, frequent: true);
            Event("Player.IdledTesla", "A tesla gate started warming up", "Tesla kapısı ısınmaya başladı",
                "Happens once when a tesla gate starts warming up because a player came near.",
                "Bir oyuncu yaklaştığı için bir tesla kapısı ısınmaya başladığında bir kez olur.",
                map, "tesla gate idle warm tesla kapısı uyarı ısın", advanced: true);
            Pair("Player.EnteringPocketDimension", "Player.EnteredPocketDimension", map,
                "Player is about to enter the pocket dimension", "Oyuncu cep boyutuna girerken",
                "Player entered the pocket dimension", "Oyuncu cep boyutuna girdi",
                "Happens when SCP-106, or the PocketCorroding effect, is about to send a player into the pocket dimension. Cancel it and they stay where they are.",
                "SCP-106 ya da PocketCorroding etkisi bir oyuncuyu cep boyutuna göndermek üzereyken olur. İptal edersen oyuncu olduğu yerde kalır.",
                "Happens right after a player was sent into the pocket dimension.",
                "Bir oyuncu cep boyutuna gönderildikten hemen sonra olur.",
                "pocket dimension scp106 106 old man cep boyut");
            Pair("Player.LeavingPocketDimension", "Player.LeftPocketDimension", map,
                "Player is about to leave the pocket dimension", "Oyuncu cep boyutundan çıkarken",
                "Player left the pocket dimension", "Oyuncu cep boyutundan çıktı",
                "Happens when a player reaches an exit of the pocket dimension. 'isSuccessful' tells whether they get out alive or die; you can change it.",
                "Bir oyuncu cep boyutunun bir çıkışına ulaştığında olur. 'isSuccessful' değeri canlı kurtulup kurtulmayacağını söyler; değiştirebilirsin.",
                "Happens right after a player left the pocket dimension, alive or dead.",
                "Bir oyuncu cep boyutundan canlı ya da ölü çıktıktan hemen sonra olur.",
                "pocket dimension exit escape scp106 106 cep boyut çıkış kaç");
            Pair("Player.EnteringHazard", "Player.EnteredHazard", map,
                "Player is about to step into a hazard", "Oyuncu bir tehlikenin içine girerken",
                "Player stepped into a hazard", "Oyuncu bir tehlikenin içine girdi",
                "Happens when a player walks into a hazard: SCP-173's tantrum, an amnestic cloud or a sinkhole. Cancel it and the hazard ignores them; it asks again while they stand in it.",
                "Bir oyuncu bir tehlikeye, yani SCP-173'ün öfke izine, unutturucu bir buluta ya da bir çukura girdiğinde olur. İptal edersen tehlike onu yok sayar; içinde durduğu sürece tekrar sorar.",
                "Happens right after a player walked into a harmful area.",
                "Bir oyuncu zararlı bir alana girdikten hemen sonra olur.",
                "hazard tantrum amnestic cloud sinkhole danger tehlike öfke bulut çukur");
            Pair("Player.LeavingHazard", "Player.LeftHazard", map,
                "Player is about to leave a hazard", "Oyuncu bir tehlikeden çıkarken",
                "Player left a hazard", "Oyuncu bir tehlikeden çıktı",
                "Happens when a player walks out of a hazard. Cancel it and the hazard still counts them as inside.",
                "Bir oyuncu bir tehlikeden çıktığında olur. İptal edersen tehlike onu hâlâ içeride sayar.",
                "Happens right after a player walked out of a harmful area.",
                "Bir oyuncu zararlı bir alandan çıktıktan hemen sonra olur.",
                "hazard tantrum amnestic cloud sinkhole danger tehlike öfke bulut çukur");
            Event("Player.StayingInHazard", "Players are standing in a hazard", "Oyuncular bir tehlikenin içinde duruyor",
                "Happens many times per second while at least one player stands in a harmful area. The list holds everyone inside it.",
                "Zararlı bir alanın içinde en az bir oyuncu dururken saniyede birçok kez olur. Liste, içindeki herkesi kapsar.",
                map, "hazard tantrum amnestic cloud sinkhole danger tehlike öfke bulut çukur", advanced: true, frequent: true);
            Pair("Player.InteractingShootingTarget", "Player.InteractedShootingTarget", map,
                "Admin is about to press a shooting target button", "Yetkili atış hedefinin düğmesine basarken",
                "Admin pressed a shooting target button", "Yetkili atış hedefinin düğmesine bastı",
                "Happens when an admin with the facility management permission presses a button of a shooting target. Other players cannot press them.",
                "Tesis yönetme yetkisi olan bir yetkili, bir atış hedefinin düğmesine bastığında olur. Diğer oyuncular bu düğmelere basamaz.",
                "Happens right after an admin pressed a button of a shooting target.",
                "Bir yetkili bir atış hedefinin düğmesine bastıktan hemen sonra olur.",
                "shooting target range button atış hedef poligon düğme");
            Event("Player.InteractedToy", "Player pressed an interactive object", "Oyuncu etkileşimli bir objeye bastı",
                "Happens when a player presses E on an interactable toy that reacts instantly (hold time 0). Toys with a hold time use the search events instead.",
                "Bir oyuncu anında tepki veren (bekleme süresi 0) etkileşimli bir objeye E'ye bastığında olur. Bekleme süreli objeler arama olaylarını kullanır.",
                ZCategories.Object, "interactable toy button press use etkileşim obje düğme bas");
            Pair("Player.SearchingToy", "Player.SearchedToy", ZCategories.Object,
                "Player is about to start holding E on an interactive object", "Oyuncu etkileşimli bir objede E'yi basılı tutmaya başlarken",
                "Player finished holding E on an interactive object", "Oyuncu etkileşimli objede E'yi sonuna kadar basılı tuttu",
                "Happens when a player starts holding E on an interactable toy that has a hold time. Cancelling it keeps the holding from starting.",
                "Bir oyuncu bekleme süresi olan etkileşimli bir objede E'yi basılı tutmaya başladığında olur. İptal edersen basılı tutma başlamaz.",
                "Happens when the hold time ran out and it succeeded.",
                "Bekleme süresi dolup işlem başarılı olduğunda olur.",
                "interactable toy hold search etkileşim obje basılı tut ara");
            Event("Player.SearchToyAborted", "Player let go of E on an interactive object too early", "Oyuncu etkileşimli objede E'yi erken bıraktı",
                "Happens when a player lets go of E before the hold time of an interactable toy ran out.",
                "Bir oyuncu etkileşimli objenin bekleme süresi dolmadan E'yi bıraktığında olur.",
                ZCategories.Object, "interactable toy hold search abort cancel etkileşim obje bırak iptal");
            Pair("Player.DamagingWindow", "Player.DamagedWindow", map,
                "Player is about to damage a window", "Oyuncu camı hasarlandırırken",
                "Player damaged a window", "Oyuncu camı hasarlandırdı",
                "Happens when a player shoots or hits a breakable window. Cancel it and the window takes no damage.",
                "Bir oyuncu kırılabilir bir cama ateş ettiğinde ya da vurduğunda olur. İptal edersen cam hasar almaz.",
                "Happens right after a window took damage from a player.",
                "Bir cam bir oyuncudan hasar aldıktan hemen sonra olur.",
                "window glass break shoot cam kır ateş", frequent: true);
            Pair("Player.DamagingShootingTarget", "Player.DamagedShootingTarget", map,
                "Player is about to hit a shooting target", "Oyuncu atış hedefini vururken",
                "Player hit a shooting target", "Oyuncu atış hedefini vurdu",
                "Happens when a player shoots a shooting range target. Cancel it and the hit does not count.",
                "Bir oyuncu atış poligonundaki bir hedefe ateş ettiğinde olur. İptal edersen vuruş sayılmaz.",
                "Happens right after a player hit a shooting range target.",
                "Bir oyuncu atış poligonundaki bir hedefi vurduktan hemen sonra olur.",
                "shooting target range hit atış hedef poligon vur", frequent: true);
        }
    }
}
