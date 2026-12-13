namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillToyMembers()
        {
            string[][] kinds =
            {
                new[] { "AdminToy", "toy object", "oyuncak obje" }, new[] { "CameraToy", "camera toy", "kamera objesi" }, new[] { "CapybaraToy", "capybara toy", "kapibara objesi" },
                new[] { "InteractableToy", "interactive toy", "etkileşimli obje" }, new[] { "LightSourceToy", "light toy", "ışık objesi" }, new[] { "PrimitiveObjectToy", "shape toy", "şekil objesi" },
                new[] { "ShootingTargetToy", "shooting target toy", "atış hedefi objesi" }, new[] { "SpeakerToy", "speaker toy", "hoparlör objesi" }, new[] { "TextToy", "text toy", "yazı objesi" },
                new[] { "WaypointToy", "waypoint toy", "yol noktası objesi" },
            };
            foreach (string[] kind in kinds)
                ListOf(kind[0], kind[1], kind[2]);

            Member("AdminToy.GameObject", "The game object of the toy.", "Objenin oyun objesi.");
            Member("AdminToy.Position", "Where the toy is. Setting it moves it.", "Objenin bulunduğu yer. Değiştirirsen taşınır.");
            Member("AdminToy.Rotation", "How the toy is turned, as angles in degrees.", "Objenin nasıl döndüğü, derece cinsinden açılarla.");
            Member("AdminToy.Scale", "The size of the toy. 1, 1, 1 is normal.", "Objenin boyutu. 1, 1, 1 normaldir.");
            Member("AdminToy.Parent", "The object the toy is attached to. It moves along with it.", "Objenin bağlı olduğu obje. Onunla birlikte hareket eder.");
            Member("AdminToy.MovementSmoothing", "How much players smooth out the movement of the toy. 0 shows jumps.", "Oyuncuların objenin hareketini ne kadar yumuşattığı. 0 sıçrayarak gösterir.");
            Member("AdminToy.IsStatic", "Yes for a toy that never moves. It costs the server less, but a later move may not show to players.", "Hiç hareket etmeyen obje için evet. Sunucuya daha az yük bindirir ama sonradan yapılan hareket oyunculara görünmeyebilir.");
            Member("AdminToy.SyncInterval", "Seconds between two updates sent to players. Smaller is smoother and costs more.", "Oyunculara gönderilen iki güncelleme arasındaki saniye. Küçük olan daha akıcıdır ve daha pahalıdır.");
            Member("CameraToy.Camera", "The camera that SCP-079 can use.", "SCP-079'un kullanabildiği kamera.");
            Member("CameraToy.Label", "The name shown for the camera to SCP-079.", "Kameranın SCP-079'a gösterilen adı.");
            Member("CameraToy.Room", "The room the camera counts as being in.", "Kameranın içinde sayıldığı oda.");
            Member("CameraToy.VerticalConstraints", "How far the camera may turn up and down, from the lowest to the highest angle.", "Kameranın yukarı aşağı ne kadar dönebildiği; en alçak ve en yüksek açı.");
            Member("CameraToy.HorizontalConstraint", "How far the camera may turn left and right, from the lowest to the highest angle.", "Kameranın sağa sola ne kadar dönebildiği; en düşük ve en yüksek açı.");
            Member("CameraToy.ZoomConstraints", "How far the camera may zoom out and in.", "Kameranın ne kadar uzaklaşıp yakınlaşabildiği.");
            Member("CapybaraToy.CollidersEnabled", "Yes when players cannot walk through the capybara.", "Oyuncular kapibaranın içinden geçemiyorsa evet.");
            Member("InteractableToy.Shape", "The shape of the area that reacts to players: box, sphere or capsule.", "Oyunculara tepki veren alanın şekli: kutu, küre ya da kapsül.");
            Member("InteractableToy.InteractionDuration", "Seconds a player must hold the key. 0 reacts at once.", "Oyuncunun tuşu basılı tutması gereken saniye. 0 anında tepki verir.");
            Member("InteractableToy.IsLocked", "Yes when nobody can use it.", "Kimse onu kullanamıyorsa evet.");
            Member("InteractableToy.CanSearch", "Yes when it reacts to holding the key, which needs a time above 0.", "Tuşu basılı tutmaya tepki veriyorsa evet; bunun için süre 0'dan büyük olmalı.");
            Member("LightSourceToy.Intensity", "How bright the light is. 1 is normal.", "Işığın ne kadar parlak olduğu. 1 normaldir.");
            Member("LightSourceToy.Range", "How far the light reaches, in metres.", "Işığın ne kadar uzağa ulaştığı, metre olarak.");
            Member("LightSourceToy.Color", "The colour of the light.", "Işığın rengi.");
            Member("LightSourceToy.ShadowType", "Whether the light casts no, hard or soft shadows. Shadows cost speed.", "Işığın gölge yapıp yapmadığı: yok, sert ya da yumuşak. Gölgeler hız harcar.");
            Member("LightSourceToy.ShadowStrength", "How dark the shadows are, from 0 to 1.", "Gölgelerin ne kadar koyu olduğu, 0 ile 1 arasında.");
            Member("LightSourceToy.Type", "The kind of light: spot, point, directional and so on.", "Işığın türü: spot, nokta, yönlü gibi.");
            Member("LightSourceToy.Shape", "The shape of the beam of a spot light: cone, pyramid or box.", "Spot ışığın huzme şekli: koni, piramit ya da kutu.");
            Member("LightSourceToy.SpotAngle", "How wide the spot light is, in degrees.", "Spot ışığın ne kadar geniş olduğu, derece olarak.");
            Member("LightSourceToy.InnerSpotAngle", "How wide the bright centre of the spot light is, in degrees.", "Spot ışığın parlak merkezinin ne kadar geniş olduğu, derece olarak.");
            Member("PrimitiveObjectToy.Type", "The shape: sphere, capsule, cylinder, cube, plane or quad.", "Şekil: küre, kapsül, silindir, küp, düzlem ya da kare.");
            Member("PrimitiveObjectToy.Color", "The colour of the shape.", "Şeklin rengi.");
            Member("PrimitiveObjectToy.Flags", "Whether players see the shape and whether they bump into it.", "Oyuncuların şekli görüp görmediği ve ona çarpıp çarpmadığı.");
            Member("ShootingTargetToy.IsGlobal", "Yes when every player sees the hits, not only the shooter.", "Vuruşları yalnızca atıcı değil herkes görüyorsa evet.");
            Member("SpeakerToy.ControllerId", "The number that ties the speaker to an audio player. Speakers with the same number play the same sound.", "Hoparlörü bir ses oynatıcıya bağlayan sayı. Aynı sayıdaki hoparlörler aynı sesi çalar.");
            Member("SpeakerToy.IsSpatial", "Yes when the sound gets quieter with distance. No plays it equally loud everywhere.", "Ses mesafeyle kısılıyorsa evet. Hayır ise her yerde aynı yükseklikte çalar.");
            Member("SpeakerToy.Volume", "How loud the speaker is, where 1 is normal.", "Hoparlörün ne kadar yüksek sesli olduğu; 1 normaldir.");
            Member("SpeakerToy.MinDistance", "Up to this distance, in metres, the sound is at full volume.", "Bu mesafeye, metre olarak, kadar ses tam yüksekliktedir.");
            Member("SpeakerToy.MaxDistance", "Beyond this distance, in metres, the sound cannot be heard.", "Bu mesafenin, metre olarak, ötesinde ses duyulmaz.");
            Member("SpeakerToy.CurrentPosition", "Where the playing sound is, in seconds from its start.", "Çalan sesin neresinde olduğu, başından itibaren saniye olarak.");
            Member("SpeakerToy.IsLooping", "Yes when the sound starts again after it ended.", "Ses bittikten sonra yeniden başlıyorsa evet.");
            Member("SpeakerToy.IsPlaying", "Yes while a sound is playing.", "Bir ses çalarken evet.");
            Member("SpeakerToy.IsPaused", "Yes while the sound is paused.", "Ses duraklatılmışsa evet.");
            Member("SpeakerToy.CurrentSampleCount", "Length of the playing sound, in samples.", "Çalan sesin uzunluğu, örnek sayısı olarak.");
            Member("SpeakerToy.CurrentDuration", "Length of the playing sound, in seconds.", "Çalan sesin uzunluğu, saniye olarak.");
            Member("SpeakerToy.CurrentRemainingSampleCount", "What is left of the playing sound, in samples.", "Çalan sesten geriye kalan, örnek sayısı olarak.");
            Member("SpeakerToy.CurrentRemainingDuration", "What is left of the playing sound, in seconds.", "Çalan sesten geriye kalan, saniye olarak.");
            Member("SpeakerToy.QueuedClipsCount", "How many sounds wait to be played.", "Çalmayı bekleyen ses sayısı.");
            Member("SpeakerToy.QueuedClipsSampleCount", "Length of the waiting sounds, in samples.", "Bekleyen seslerin uzunluğu, örnek sayısı olarak.");
            Member("SpeakerToy.QueuedClipsDuration", "Length of the waiting sounds, in seconds.", "Bekleyen seslerin uzunluğu, saniye olarak.");
            Member("TextToy.TextFormat", "The text shown. Put {0}, {1} and so on where the arguments go.", "Gösterilen yazı. Argümanların geleceği yerlere {0}, {1} gibi yaz.");
            Member("TextToy.DisplaySize", "How big the text area is.", "Yazı alanının ne kadar büyük olduğu.");
            Member("TextToy.Arguments", "The values that replace {0}, {1} and so on in the text.", "Yazıdaki {0}, {1} gibi yerlerin yerine geçen değerler.");
            Member("WaypointToy.Position", "Where the waypoint is.", "Yol noktasının bulunduğu yer.");
            Member("WaypointToy.Rotation", "How the waypoint is turned, as angles in degrees.", "Yol noktasının nasıl döndüğü, derece cinsinden açılarla.");
            Member("WaypointToy.Scale", "The size of the waypoint.", "Yol noktasının boyutu.");
            Member("WaypointToy.BoundsSize", "How big the area around the point is in which players move with it.", "Noktanın çevresinde oyuncuların onunla birlikte hareket ettiği alanın boyutu.");
            Member("WaypointToy.VisualizeBounds", "Yes when the area is drawn so you can see it while testing.", "Alan test ederken görülsün diye çiziliyorsa evet.");
            Member("WaypointToy.PriorityBias", "Which waypoint wins when areas overlap. The bigger number wins.", "Alanlar çakıştığında hangi yol noktasının kazandığı. Büyük sayı kazanır.");
        }

        private static void FillWaveMembers()
        {
            Member("RespawnWave.Faction", "The faction that arrives with this wave.", "Bu dalgayla gelen grup.");
            Member("RespawnWave.AdditionalSecondsPerSpawn", "Seconds added to the timer each time the wave arrives, so later waves come slower.", "Dalga her geldiğinde sayaca eklenen saniye; böylece sonraki dalgalar daha geç gelir.");
            Member("RespawnWave.MaxWaveSize", "The most players the wave brings.", "Dalganın getirdiği en çok oyuncu.");
            Member("RespawnWave.AnimationTime", "Seconds of the arrival scene before players appear.", "Oyuncular belirmeden önceki geliş sahnesinin saniyesi.");
            Member("RespawnWave.RespawnTokens", "How many more players this faction may bring back.", "Bu grubun daha kaç oyuncu getirebileceği.");
            Member("RespawnWave.Influence", "The influence of the faction. A higher number makes the wave stronger.", "Grubun nüfuzu. Yüksek sayı dalgayı güçlendirir.");
            Member("RespawnWave.TimeLeft", "Seconds until the wave arrives. Setting it brings it closer or pushes it away.", "Dalganın gelmesine kalan saniye. Değiştirirsen yaklaştırır ya da uzaklaştırır.");
            Member("RespawnWave.PausedTime", "Seconds the timer is stopped for.", "Sayacın durdurulduğu saniye.");
            Member("RespawnWave.IsForcefullyPaused", "Yes when the timer is stopped until you start it again.", "Sayaç sen yeniden başlatana kadar durdurulmuşsa evet.");
            Member("RespawnWave.TimePassed", "Seconds that already passed on the timer.", "Sayaçta şimdiye kadar geçen saniye.");
            Member("MtfWave.SergeantsPercentage", "Share of sergeants in the wave, from 0 to 1.", "Dalgadaki çavuşların payı, 0 ile 1 arasında.");
            Member("MtfWave.CaptainsPercentage", "Share of captains in the wave, from 0 to 1.", "Dalgadaki yüzbaşıların payı, 0 ile 1 arasında.");
            Member("MtfWave.MaxWaveSize", "The most players the wave brings.", "Dalganın getirdiği en çok oyuncu.");
            Member("ChaosWave.LogicerPercent", "Share of Logicer machine guns among the weapons of the wave, from 0 to 1.", "Dalganın silahları arasında Logicer makineli tüfeklerin payı, 0 ile 1 arasında.");
            Member("ChaosWave.ShotgunPercent", "Share of shotguns among the weapons of the wave, from 0 to 1.", "Dalganın silahları arasında pompalı tüfeklerin payı, 0 ile 1 arasında.");
            Member("ChaosWave.MaxWaveSize", "The most players the wave brings.", "Dalganın getirdiği en çok oyuncu.");
            Member("MiniRespawnWave.MaxWaveSize", "The most players the small wave brings.", "Küçük dalganın getirdiği en çok oyuncu.");
            Member("MiniRespawnWave.DefaultRole", "The role most players of the small wave get.", "Küçük dalgadaki oyuncuların çoğunun aldığı rol.");
            Member("MiniRespawnWave.SpecialRole", "The role of the leader of the small wave.", "Küçük dalganın lideri olan rol.");
            Member("RespawnWaves.PrimaryMtfWave", "The big wave of Nine-Tailed Fox.", "Nine-Tailed Fox'un büyük dalgası.");
            Member("RespawnWaves.PrimaryChaosWave", "The big wave of the Chaos Insurgency.", "Kaos İsyanı'nın büyük dalgası.");
            Member("RespawnWaves.MiniMtfWave", "The small wave of Nine-Tailed Fox.", "Nine-Tailed Fox'un küçük dalgası.");
            Member("RespawnWaves.MiniChaosWave", "The small wave of the Chaos Insurgency.", "Kaos İsyanı'nın küçük dalgası.");
        }

        private static void FillGameMembers()
        {
            Member("Round.IsRoundStarted", "Yes from the start of the round until the server restarts. It stays yes after the round ended.", "Raunt başladığından sunucu yeniden başlayana kadar evet. Raunt bittikten sonra da evet kalır.");
            Member("Round.IsRoundInProgress", "Yes while the round is started and not ended.", "Raunt başlamış ve bitmemişken evet.");
            Member("Round.IsRoundEnded", "Yes when the round has ended and the summary shows.", "Raunt bitmiş ve özet gösteriliyorsa evet.");
            Member("Round.CanRoundEnd", "Yes when the round may end now, which is not so while it is locked.", "Raunt şimdi bitebiliyorsa evet; kilitliyken bitemez.");
            Member("Round.KeepRoundOnOne", "Yes when the round goes on even if only one player is left. Useful for tests on a nearly empty server.", "Tek oyuncu kalsa bile raunt sürüyorsa evet. Neredeyse boş bir sunucuda test için kullanışlı.");
            Member("Round.IsLocked", "Yes when the round cannot end. Turn it on to play on after a side has won; remember to turn it off.", "Raunt bitemiyorsa evet. Bir taraf kazandıktan sonra oynamaya devam etmek için aç; kapatmayı unutma.");
            Member("Round.IsLobbyLocked", "Yes when the round cannot start. The lobby timer stops.", "Raunt başlayamıyorsa evet. Lobi sayacı durur.");
            Member("Round.ExtraTargets", "Extra enemies that count for the end of the round, even though nobody plays them. Use it to keep a round going.", "Kimse oynamasa da raundun bitişinde sayılan fazladan düşmanlar. Raundu sürdürmek için kullan.");
            Member("Round.ScpTargetsAmount", "How many enemies the SCP side still has to fight, plus the extra ones.", "SCP tarafının hâlâ savaşması gereken düşman sayısı, fazladakiler dahil.");
            Member("Round.TotalDeaths", "How many players died in this round.", "Bu raundda kaç oyuncu öldü.");
            Member("Round.KilledBySCPs", "How many players were killed by SCPs.", "SCP'lerin öldürdüğü oyuncu sayısı.");
            Member("Round.EscapedClassD", "How many Class-D escaped.", "Kaç D sınıfı kaçtı.");
            Member("Round.EscapedScientists", "How many scientists escaped.", "Kaç bilim insanı kaçtı.");
            Member("Round.SurvivingSCPs", "How many SCPs are still alive.", "Kaç SCP hâlâ hayatta.");
            Member("Round.ChangedIntoZombies", "How many players were turned into zombies.", "Kaç oyuncu zombiye dönüştü.");
            Member("Round.Duration", "Seconds since the round started.", "Raunt başlayalı geçen saniye.");

            Member("Server.Host", "The server itself as a player.", "Oyuncu olarak sunucunun kendisi.");
            Member("Server.Port", "The port number of this server.", "Bu sunucunun port numarası.");
            Member("Server.PlayerCount", "How many players are on the server.", "Sunucudaki oyuncu sayısı.");
            Member("Server.MaxPlayers", "How many players the server takes. Setting it changes the limit until the next restart.", "Sunucunun kaç oyuncu aldığı. Değiştirirsen sınır bir sonraki yeniden başlatmaya kadar değişir.");
            Member("Server.ReservedSlots", "How many places are kept for players with a reserved slot.", "Ayrılmış yeri olan oyuncular için kaç yerin ayrıldığı.");
            Member("Server.Tps", "How many steps per second the server makes right now. A healthy server is at 60 or more; below 30 players feel lag.", "Sunucunun şu an saniyede kaç adım attığı. Sağlıklı bir sunucu 60 ya da üzerindedir; 30'un altında oyuncular gecikme hisseder.");
            Member("Server.MaxTps", "The highest steps per second the server aims for. A smaller number saves power and makes everything slower.", "Sunucunun hedeflediği en yüksek saniyedeki adım. Küçük sayı güç tasarrufu sağlar ve her şeyi yavaşlatır.");
            Member("Server.SpawnProtectDuration", "Seconds a player cannot be hurt right after appearing.", "Bir oyuncunun belirdikten hemen sonra hasar alamadığı saniye.");
            Member("Server.IdleModeActive", "Yes when the server sleeps because nobody is on it.", "Sunucuda kimse olmadığı için uyuyorsa evet.");
            Member("Server.PauseIdleMode", "Yes when the server must not go to sleep.", "Sunucunun uykuya geçmemesi gerekiyorsa evet.");
            Member("Server.IdleModeAvailable", "Yes when the server may go to sleep when it is empty.", "Sunucu boşken uykuya geçebiliyorsa evet.");
            Member("Server.FriendlyFire", "Yes when players hurt their own team. Changing it works until the next restart.", "Oyuncular kendi takımlarına zarar veriyorsa evet. Değiştirmek bir sonraki yeniden başlatmaya kadar geçerlidir.");
            Member("Server.AchievementsEnabled", "Yes when players can earn achievements on this server.", "Oyuncular bu sunucuda başarım kazanabiliyorsa evet.");
            Member("Server.ServerListName", "The name of the server in the public server list.", "Sunucunun herkese açık sunucu listesindeki adı.");
            Member("Server.PlayerListName", "The text shown above the player list in the pause menu. It can use the tags of the game.", "Duraklatma menüsünde oyuncu listesinin üstünde gösterilen yazı. Oyunun etiketlerini kullanabilir.");
            Member("Server.PlayerListNameRefreshRate", "Seconds between two updates of that text.", "Bu yazının iki güncellemesi arasındaki saniye.");
            Member("Server.IsTransparentlyModded", "Yes when the server says in the list that it runs mods.", "Sunucu listede mod çalıştırdığını söylüyorsa evet.");
            Member("Server.ShutdownState", "Whether the server is running or in the middle of shutting down.", "Sunucunun çalışıp çalışmadığı ya da kapanmakta olup olmadığı.");

            Member("Map.Seed", "The number the facility layout was made from. The same number gives the same layout.", "Tesis yerleşiminin oluşturulduğu sayı. Aynı sayı aynı yerleşimi verir.");
            Member("Map.RoomLights", "The light controllers of all rooms.", "Tüm odaların ışık denetleyicileri.");
            Member("Map.Cameras", "All cameras of the facility.", "Tesisteki tüm kameralar.");
            Member("Map.Doors", "All doors of the facility.", "Tesisteki tüm kapılar.");
            Member("Map.Elevators", "All elevators of the facility.", "Tesisteki tüm asansörler.");
            Member("Map.Teslas", "All tesla gates of the facility.", "Tesisteki tüm tesla kapıları.");
            Member("Map.Generators", "All generators of the facility.", "Tesisteki tüm jeneratörler.");
            Member("Map.Pickups", "All items lying on the ground.", "Yerde duran tüm eşyalar.");
            Member("Map.Ragdolls", "All corpses.", "Tüm cesetler.");

            Member("Warhead.BaseController", "The main part of the warhead.", "Warhead'in ana parçası.");
            Member("Warhead.BaseNukesitePanel", "The panel in the warhead room.", "Warhead odasındaki panel.");
            Member("Warhead.BaseOutsidePanel", "The panel at the surface.", "Yüzeydeki panel.");
            Member("Warhead.BlastDoors", "The big blast doors of the surface.", "Yüzeydeki büyük koruma kapıları.");
            Member("Warhead.Exists", "Yes when the map has a warhead.", "Haritada bir warhead varsa evet.");
            Member("Warhead.LeverStatus", "Yes when the lever of the panel is up. The warhead cannot start while it is down.", "Panelin kolu yukarıdaysa evet. Kol aşağıdayken warhead başlatılamaz.");
            Member("Warhead.IsAuthorized", "Yes when the cover of the start button is open.", "Başlatma düğmesinin kapağı açıksa evet.");
            Member("Warhead.IsLocked", "Yes when the warhead cannot be started or stopped any more, for example in the last seconds.", "Warhead artık başlatılamıyor ya da durdurulamıyorsa evet; örneğin son saniyelerde.");
            Member("Warhead.IsDetonated", "Yes when the warhead already exploded.", "Warhead zaten patladıysa evet.");
            Member("Warhead.IsDetonationInProgress", "Yes while the countdown runs.", "Geri sayım sürerken evet.");
            Member("Warhead.DetonationTime", "Seconds until it explodes. Setting it changes the countdown at once.", "Patlamaya kalan saniye. Değiştirirsen geri sayım hemen değişir.");
            Member("Warhead.CooldownTime", "Seconds until it can be started again after it was stopped.", "Durdurulduktan sonra yeniden başlatılabilmesine kalan saniye.");
            Member("Warhead.ForceCountdownToggle", "Yes when the dead man's switch counts down even though SCPs are not alone.", "SCP'ler yalnız olmasa bile ölü adam anahtarı geri sayıyorsa evet.");
            Member("Warhead.DeadManSwitchRemaining", "Seconds until the dead man's switch starts the warhead.", "Ölü adam anahtarının warhead'i başlatmasına kalan saniye.");
            Member("Warhead.DeadManSwitchMaxTime", "Seconds the dead man's switch waits in total.", "Ölü adam anahtarının toplamda beklediği saniye.");
            Member("Warhead.ScenarioType", "Which kind of countdown it is: a normal start, a restart or the dead man's switch.", "Hangi tür geri sayım olduğu: normal başlatma, yeniden başlatma ya da ölü adam anahtarı.");

            Member("Decontamination.Status", "Normal, disabled or forced. Forced starts the decontamination at once; disabled stops it for good.", "Normal, kapalı ya da zorunlu. Zorunlu dekontaminasyonu hemen başlatır; kapalı onu tamamen durdurur.");
            Member("Decontamination.IsDecontaminating", "Yes while the gas fills the Light Containment Zone.", "Gaz Hafif Muhafaza Bölgesi'ni doldururken evet.");
            Member("Decontamination.ServerTime", "The clock of the decontamination, in seconds.", "Dekontaminasyon saati, saniye olarak.");
            Member("Decontamination.RoundStartTime", "The moment the round started on the same clock.", "Aynı saatte raundun başladığı an.");
            Member("Decontamination.Offset", "Seconds added to the clock. A positive number makes the decontamination come sooner.", "Saate eklenen saniye. Pozitif sayı dekontaminasyonu öne çeker.");
            Member("Decontamination.ElevatorsText", "The text shown on the elevators when they are locked for the decontamination.", "Asansörler dekontaminasyon için kilitlenince üzerlerinde gösterilen yazı.");
            Member("Announcer.IsSpeaking", "Yes while CASSIE says something.", "CASSIE bir şey söylerken evet.");
            Member("Announcer.CollectionNames", "The names of the sound collections CASSIE knows.", "CASSIE'nin bildiği ses koleksiyonlarının adları.");

            Member("Scp914.Instance", "The room of SCP-914.", "SCP-914'ün odası.");
            Member("Scp914.KnobSetting", "The setting of the knob: rough, coarse, 1:1, fine, very fine.", "Düğmenin ayarı: kaba, iri, 1:1, ince, çok ince.");
            Member("Scp914.IsUpgrading", "Yes while the machine works.", "Makine çalışırken evet.");
            Member("Scp914.Mode", "What the machine upgrades: what lies in the booth, the inventories or both.", "Makinenin neleri yükselttiği: kabindekileri, envanterleri ya da ikisini.");
            Member("Scp914.IntakeChamberTransform", "The place of the booth where items go in.", "Eşyaların girdiği kabinin yeri.");
            Member("Scp914.OutputChamberTransform", "The place of the booth where items come out.", "Eşyaların çıktığı kabinin yeri.");
            Member("Scp914.ChamberSize", "The size of a booth.", "Bir kabinin boyutu.");
            Member("Scp914.KnobChangeSequenceTime", "Seconds the knob turns.", "Düğmenin dönme süresi, saniye olarak.");
            Member("Scp914.UpgradeSequenceTime", "Seconds the whole upgrade takes.", "Tüm yükseltmenin süresi, saniye olarak.");
            Member("Scp914.SequenceCooldown", "Seconds before the machine can be used again.", "Makinenin yeniden kullanılabilmesi için beklenen saniye.");
            Member("Scp914.DoorCloseDelay", "Seconds before the doors of the booths close after the start.", "Başlatılınca kabin kapılarının kapanmasına kadar geçen saniye.");
            Member("Scp914.ItemUpgradeDelay", "Seconds after the start before the items are changed.", "Başlatılınca eşyaların değişmesine kadar geçen saniye.");
            Member("Scp914.DoorOpenDelay", "Seconds after the start before the doors open again.", "Başlatılınca kapıların yeniden açılmasına kadar geçen saniye.");
            Member("Scp914.Gate", "The big gate of the room.", "Odanın büyük kapısı.");
            Member("Scp914.Entrance", "The door through which players enter the room.", "Oyuncuların odaya girdiği kapı.");
            Member("Scp914.IntakeDoor", "The door of the booth where items go in.", "Eşyaların girdiği kabinin kapısı.");
            Member("Scp914.OutputDoor", "The door of the booth where items come out.", "Eşyaların çıktığı kabinin kapısı.");

            Member("Whitelist.FilePath", "Where the list is saved on the server.", "Listenin sunucuda kaydedildiği yer.");
            Member("Whitelist.WhitelistedPlayers", "The accounts that may join while the whitelist is on.", "Beyaz liste açıkken katılabilen hesaplar.");
            Member("Whitelist.Count", "How many accounts are on the list.", "Listede kaç hesap olduğu.");
            Member("Whitelist.WhitelistEnabled", "Yes when only the accounts of the list may join.", "Yalnızca listedeki hesaplar katılabiliyorsa evet.");
            Member("ReservedSlots.FilePath", "Where the list is saved on the server.", "Listenin sunucuda kaydedildiği yer.");
            Member("ReservedSlots.WhitelistedPlayers", "The accounts that have a reserved slot.", "Ayrılmış yeri olan hesaplar.");
            Member("ReservedSlots.Count", "How many accounts have a reserved slot.", "Kaç hesabın ayrılmış yeri olduğu.");
        }

        private static void FillEffectMembers()
        {
            Member("Effect.Intensity", "How strong the effect is: 0 is off and bigger is stronger. Most effects only know 1; some, such as speed, use the whole range up to the maximum.", "Etkinin ne kadar güçlü olduğu: 0 kapalı, büyüdükçe güçlü. Çoğu etki yalnızca 1'i bilir; hız gibi bazıları en yüksek değere kadar tüm aralığı kullanır.");
            Member("Effect.MaxIntensity", "The strongest level this effect has.", "Bu etkinin sahip olduğu en güçlü seviye.");
            Member("Effect.IsEnabled", "Yes while the effect is on. Setting it to no turns it off; setting it to yes turns it on with intensity 1.", "Etki açıkken evet. Hayır yaparsan kapanır; evet yaparsan yoğunluk 1 ile açılır.");
            Member("Effect.AllowEnabling", "Yes when the effect may be turned on now. Some effects refuse, for example when the role cannot get them.", "Etki şimdi açılabiliyorsa evet. Bazı etkiler, örneğin rol onları alamıyorsa, reddeder.");
            Member("Effect.Classification", "Whether the effect is good, bad, mixed or only technical.", "Etkinin iyi, kötü, karışık ya da yalnızca teknik olduğu.");
            Member("Effect.IsLocalPlayer", "Yes when the effect belongs to the player who looks at it. For scripts this is rarely useful.", "Etki, ona bakan oyuncuya aitse evet. Scriptler için nadiren işe yarar.");
            Member("Effect.IsSpectated", "Yes when a spectator is watching the owner of the effect.", "Bir seyirci etkinin sahibini izliyorsa evet.");
            Member("Effect.IsPOV", "Yes when the screen of the owner shows through this effect.", "Sahibinin ekranı bu etki üzerinden görünüyorsa evet.");
            Member("Effect.Duration", "Seconds the effect was given for. 0 means it lasts until it is removed.", "Etkinin verildiği saniye. 0 kaldırılana kadar sürdüğü anlamına gelir.");
            Member("Effect.TimeLeft", "Seconds left. Setting it makes the effect shorter or longer; an effect without time stays without time.", "Kalan saniye. Değiştirirsen etki kısalır ya da uzar; süresiz bir etki süresiz kalır.");
            Member("Effect.Hub", "The player who has the effect.", "Etkiye sahip olan oyuncu.");
        }
    }
}
