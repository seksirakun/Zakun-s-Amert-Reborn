namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillDoorMembers()
        {
            string[][] kinds =
            {
                new[] { "Door", "door", "kapı" }, new[] { "BreakableDoor", "door that can break", "kırılabilir kapı" }, new[] { "BulkheadDoor", "bulkhead door", "ağır kapı" },
                new[] { "CheckpointDoor", "checkpoint gate", "kontrol noktası kapısı" }, new[] { "DummyDoor", "decoration door", "süs kapısı" }, new[] { "ElevatorDoor", "elevator door", "asansör kapısı" },
                new[] { "Gate", "gate", "büyük kapı" }, new[] { "NonInteractableDoor", "door nobody can use", "kimsenin kullanamadığı kapı" }, new[] { "Timed173Gate", "gate of SCP-173's chamber", "SCP-173'ün odasındaki kapı" },
                new[] { "Elevator", "elevator", "asansör" }, new[] { "Generator", "generator", "jeneratör" }, new[] { "Tesla", "tesla gate", "tesla kapısı" }, new[] { "Room", "room", "oda" },
                new[] { "LightsController", "room light controller", "oda ışık denetleyicisi" }, new[] { "Camera", "camera", "kamera" }, new[] { "Window", "breakable window", "kırılabilir cam" },
                new[] { "Workstation", "weapon workstation", "silah tezgâhı" }, new[] { "Structure", "structure of the map", "haritadaki yapı" }, new[] { "Ragdoll", "corpse", "ceset" },
                new[] { "PocketItem", "item lost in the pocket dimension", "cep boyutunda kalmış eşya" }, new[] { "PocketTeleport", "teleporter of the pocket dimension", "cep boyutunun ışınlayıcısı" },
                new[] { "SpawnableCullingParent", "group that hides far objects", "uzak objeleri gizleyen grup" },
            };
            foreach (string[] kind in kinds)
                ListOf(kind[0], kind[1], kind[2]);

            Member("Door.DoorName", "The name the game gave to this door, such as the Light Containment checkpoint. Many doors have none.", "Oyunun bu kapıya verdiği ad; örneğin Hafif Muhafaza kontrol noktası. Çoğu kapının adı yoktur.");
            Member("Door.NameTag", "The short code of the door in the map, for example for finding one special door.", "Kapının haritadaki kısa kodu; örneğin özel bir kapıyı bulmak için.");
            Member("Door.Zone", "The facility zone the door is in.", "Kapının bulunduğu tesis bölgesi.");
            Member("Door.IsOpened", "Yes when the door is open. Setting it opens or closes the door, even if it is locked.", "Kapı açıksa evet. Değiştirirsen kapıyı, kilitli olsa bile, açar ya da kapatır.");
            Member("Door.CanInteract", "Yes when a player can use the door now: it does not move, is not locked and is not broken.", "Bir oyuncu kapıyı şimdi kullanabiliyorsa evet: kapı hareket etmiyor, kilitli değil ve kırık değil.");
            Member("Door.ExactState", "How far the door is open, from 0 (closed) to 1 (fully open).", "Kapının ne kadar açık olduğu, 0 (kapalı) ile 1 (tam açık) arasında.");
            Member("Door.IsLocked", "Yes when the door is locked by an admin. Setting it locks or unlocks it; locks of SCP-079 or the warhead are not changed.", "Kapı bir yönetici tarafından kilitliyse evet. Değiştirirsen kilitler ya da açar; SCP-079'un ya da warhead'in kilitleri değişmez.");
            Member("Door.LockReason", "Everything that locks the door right now: SCP-079, warhead, decontamination, admin and more.", "Kapıyı şu an kilitleyen her şey: SCP-079, warhead, dekontaminasyon, yönetici ve diğerleri.");
            Member("Door.Permissions", "What a keycard must open to use this door. Changing it changes which cards work.", "Bu kapıyı kullanmak için kartın nelere izin vermesi gerektiği. Değiştirirsen hangi kartların işe yaradığı değişir.");
            Member("Door.Bypass2176", "Yes when the door ignores the lockdown of the SCP-2176 Ghostlight.", "Kapı SCP-2176 Ghostlight'ın kilitlemesini yok sayıyorsa evet.");
            Member("Door.GameObject", "The game object of the door.", "Kapının oyun objesi.");
            Member("Door.Position", "Where the door is.", "Kapının bulunduğu yer.");
            Member("Door.Rotation", "How the door is turned, as angles in degrees.", "Kapının nasıl döndüğü, derece cinsinden açılarla.");
            Member("BreakableDoor.Is106Passable", "Yes when SCP-106 can walk through this door.", "SCP-106 bu kapıdan geçebiliyorsa evet.");
            Member("BreakableDoor.MaxHealth", "How much damage the door takes before it breaks.", "Kapının kırılmadan önce ne kadar hasar aldığı.");
            Member("BreakableDoor.Health", "Health the door has left. At 0 it breaks.", "Kapının kalan canı. 0'da kırılır.");
            Member("BreakableDoor.IsBroken", "Yes when the door is broken. Setting it breaks or repairs it.", "Kapı kırıksa evet. Değiştirirsen kırar ya da onarır.");
            Member("BreakableDoor.IgnoreDamageSources", "The kinds of damage the door does not feel: weapons, grenades, SCP-096 and so on. Choose several.", "Kapının hissetmediği hasar türleri: silahlar, el bombaları, SCP-096 gibi. Birkaçını seçebilirsin.");
            Member("BulkheadDoor.Crusher", "The crusher that kills whoever stands in the doorway.", "Kapı aralığında duranı öldüren ezici.");
            Member("CheckpointDoor.SubDoors", "The two doors the checkpoint is made of.", "Kontrol noktasını oluşturan iki kapı.");
            Member("CheckpointDoor.IsSubOpened", "Yes when the doors of the checkpoint are open.", "Kontrol noktasının kapıları açıksa evet.");
            Member("CheckpointDoor.IsBroken", "Yes when the checkpoint is broken.", "Kontrol noktası kırıksa evet.");
            Member("CheckpointDoor.MaxHealth", "How much damage the checkpoint takes before it breaks.", "Kontrol noktasının kırılmadan önce ne kadar hasar aldığı.");
            Member("CheckpointDoor.Health", "Health the checkpoint has left.", "Kontrol noktasının kalan canı.");
            Member("CheckpointDoor.SequenceState", "Which step the checkpoint is in: idle, granted, open or closing warning.", "Kontrol noktasının hangi adımda olduğu: boşta, izin verildi, açık ya da kapanma uyarısı.");
            Member("CheckpointDoor.OpenTime", "Seconds the checkpoint stays open.", "Kontrol noktasının açık kaldığı saniye.");
            Member("CheckpointDoor.WarningTime", "Seconds of warning before the checkpoint closes.", "Kontrol noktası kapanmadan önceki uyarı saniyesi.");
            Member("CheckpointDoor.HealthPercent", "Health left in percent, from 0 to 1.", "Yüzde olarak kalan can, 0 ile 1 arasında.");
            Member("DoorCrusher.MaxThreshold", "The highest point of the crusher.", "Ezicinin en yüksek noktası.");
            Member("DoorCrusher.MinThreshold", "The lowest point of the crusher.", "Ezicinin en alçak noktası.");
            Member("DoorCrusher.DeathCollider", "The area in which the crusher kills.", "Ezicinin öldürdüğü alan.");
            Member("DoorCrusher.ScpDamage", "Damage to SCPs in the crusher. Humans always die.", "Ezicideki SCP'lere verilen hasar. İnsanlar her zaman ölür.");
            Member("DoorCrusher.IgnoreScps", "Yes when SCPs are not hurt by the crusher.", "SCP'ler ezicden zarar görmüyorsa evet.");
            Member("ElevatorDoor.Elevator", "The elevator this door belongs to.", "Bu kapının ait olduğu asansör.");
            Member("ElevatorDoor.Group", "Which elevator this door belongs to, by its name.", "Bu kapının hangi asansöre ait olduğu, adıyla.");
            Member("Gate.Is106Passable", "Yes when SCP-106 can walk through this gate.", "SCP-106 bu kapıdan geçebiliyorsa evet.");
            Member("NonInteractableDoor.Is106Passable", "Yes when SCP-106 can walk through this door.", "SCP-106 bu kapıdan geçebiliyorsa evet.");
            Member("Timed173Gate.SmartOpen", "Yes when the gate opens only when it is safe.", "Kapı yalnızca güvenliyken açılıyorsa evet.");
            Member("Timed173Gate.Delay", "Seconds before the gate opens at the start of the round.", "Kapının raunt başında açılmadan önceki bekleme saniyesi.");

            Member("Elevator.Doors", "The doors of the elevator on all floors.", "Asansörün tüm katlardaki kapıları.");
            Member("Elevator.CurrentDestination", "The door of the floor the elevator is at or is going to.", "Asansörün bulunduğu ya da gittiği katın kapısı.");
            Member("Elevator.CurrentDestinationLevel", "The floor number of the current destination, from 0.", "Şu anki varış noktasının kat numarası, 0'dan başlar.");
            Member("Elevator.NextDestination", "The door of the floor it goes to next.", "Sıradaki gideceği katın kapısı.");
            Member("Elevator.NextDestinationLevel", "The floor number of the next destination.", "Sıradaki varış noktasının kat numarası.");
            Member("Elevator.IsReady", "Yes when the elevator stands still and can be called.", "Asansör duruyor ve çağrılabiliyorsa evet.");
            Member("Elevator.GoingUp", "Yes when the elevator moves up or will go up next.", "Asansör yukarı çıkıyor ya da bir sonraki sefer yukarı çıkacaksa evet.");
            Member("Elevator.Group", "Which elevator it is, by name: gate, entrance, Light Containment and so on.", "Hangi asansör olduğu, adıyla: kapı, giriş, Hafif Muhafaza gibi.");
            Member("Elevator.CurrentSequence", "What the elevator is doing: starting, closing doors, moving, arriving, opening doors, ready.", "Asansörün ne yaptığı: başlama, kapı kapama, hareket, varış, kapı açma, hazır.");
            Member("Elevator.AnyDoorLockedReason", "Why at least one door of the elevator is locked.", "Asansörün en az bir kapısının neden kilitli olduğu.");
            Member("Elevator.AllDoorsLockedReason", "Why every door of the elevator is locked.", "Asansörün tüm kapılarının neden kilitli olduğu.");
            Member("Elevator.DynamicAdminLock", "Yes when an admin locked the elevator. Nobody can call it until you set it back.", "Bir yönetici asansörü kilitlediyse evet. Geri alana kadar kimse onu çağıramaz.");

            Member("Generator.TotalActivationTime", "Seconds a generator needs to charge fully.", "Bir jeneratörün tamamen şarj olması için gereken saniye.");
            Member("Generator.TotalDeactivationTime", "Seconds a stopped generator needs to drain from full to empty.", "Durdurulmuş bir jeneratörün tamamen boşalması için gereken saniye.");
            Member("Generator.RequiredPermissions", "What a keycard must open to unlock the generator.", "Jeneratörün kilidini açmak için kartın nelere izin vermesi gerektiği.");
            Member("Generator.DropdownSpeed", "How fast a stopped generator drains compared to how fast it charges. Bigger drains faster.", "Durdurulmuş bir jeneratörün, şarj olma hızına göre ne kadar hızlı boşaldığı. Büyüdükçe daha hızlı boşalır.");
            Member("Generator.ActivationReady", "Yes when the lever may be used now.", "Kol şimdi kullanılabiliyorsa evet.");
            Member("Generator.IsOpen", "Yes when the cover is open. Setting it opens or closes it.", "Kapak açıksa evet. Değiştirirsen açar ya da kapatır.");
            Member("Generator.IsUnlocked", "Yes when the lock is open. Setting it locks or unlocks the cover.", "Kilit açıksa evet. Değiştirirsen kapağı kilitler ya da açar.");
            Member("Generator.ActivationTime", "Seconds that must pass between two uses of the lever.", "Kolun iki kullanımı arasında geçmesi gereken saniye.");
            Member("Generator.Engaged", "Yes when the generator is switched on for good. When all are, SCP-079 is recontained.", "Jeneratör kalıcı olarak açıldıysa evet. Hepsi açılınca SCP-079 yeniden hapsedilir.");
            Member("Generator.Activating", "Yes while the generator charges.", "Jeneratör şarj olurken evet.");
            Member("Generator.RemainingTime", "Seconds left until the generator is charged.", "Jeneratörün şarj olmasına kalan saniye.");
            Member("Tesla.Position", "Where the tesla gate stands.", "Tesla kapısının bulunduğu yer.");
            Member("Tesla.Rotation", "How the tesla gate is turned, as angles in degrees.", "Tesla kapısının nasıl döndüğü, derece cinsinden açılarla.");
            Member("Tesla.InactiveTime", "Seconds the gate stays switched off. Setting a number above 0 turns it off for that long.", "Kapının kapalı kaldığı saniye. 0'dan büyük bir sayı koyarsan o süre boyunca kapanır.");
            Member("Tesla.Room", "The room the gate is in.", "Kapının bulunduğu oda.");
        }

        private static void FillLockerMembers()
        {
            ListOf("Locker", "locker of any kind", "Her türden dolap");
            ListOf("StandardLocker", "standard locker", "Standart dolap");
            ListOf("LargeLocker", "large locker", "Büyük dolap");
            ListOf("RifleRackLocker", "rifle rack", "Tüfek dolabı");
            ListOf("WallCabinet", "wall cabinet, such as a medical cabinet", "Duvar dolabı (ör. ilk yardım dolabı)");
            ListOf("PedestalLocker", "SCP item pedestal", "SCP eşyası kaidesi");
            ListOf("MicroPedestal", "Micro H.I.D. pedestal", "Micro H.I.D. kaidesi");
            ListOf("ExperimentalWeaponLocker", "experimental weapon locker", "Deneysel silah dolabı");
            Member("Locker.Chambers", "All the compartments of the locker.", "Dolabın tüm gözleri.");
            Member("Locker.MinChambersToFill", "The fewest compartments that get loot at the start of the round.", "Raunt başında ganimet konan en az göz sayısı.");
            Member("Locker.MaxChambersToFill", "The most compartments that get loot at the start of the round.", "Raunt başında ganimet konan en çok göz sayısı.");
            Member("Locker.IsEmpty", "Yes when no compartment holds an item.", "Hiçbir gözde eşya yoksa evet.");
            Member("LockerChamber.Locker", "The locker this compartment is part of.", "Bu gözün ait olduğu dolap.");
            Member("LockerChamber.Id", "The number of the compartment inside its locker.", "Gözün dolabın içindeki numarası.");
            Member("LockerChamber.IsOpen", "Yes when the compartment is open. Setting it opens or closes it.", "Göz açıksa evet. Değiştirirsen açar ya da kapatır.");
            Member("LockerChamber.CanInteract", "Yes when a player may open it now.", "Bir oyuncu onu şimdi açabiliyorsa evet.");
            Member("LockerChamber.IsEmpty", "Yes when the compartment holds nothing.", "Gözde hiçbir şey yoksa evet.");
            Member("LockerChamber.RequiredPermissions", "What a keycard must open to use the compartment. None means anyone.", "Gözü kullanmak için kartın nelere izin vermesi gerektiği. Hiçbiri, herkes demektir.");
            Member("LockerChamber.TargetCooldown", "Seconds before the compartment can be used again.", "Gözün yeniden kullanılabilmesi için beklenen saniye.");
            Member("LockerChamber.SpawnOnFirstOpening", "Yes when its loot appears only when it is first opened.", "Ganimeti yalnızca ilk açıldığında beliriyorsa evet.");
            Member("LockerChamber.AcceptableItems", "The item types that may be put into the compartment.", "Gözün içine konabilecek eşya türleri.");

            string[] withChamber = { "ExperimentalWeaponLocker", "PedestalLocker" };
            foreach (string locker in withChamber)
            {
                Member(locker + ".Chamber", "The compartment of this locker.", "Bu dolabın gözü.");
                Member(locker + ".IsOpen", "Yes when the locker is open. Setting it opens or closes it.", "Dolap açıksa evet. Değiştirirsen açar ya da kapatır.");
                Member(locker + ".CanInteract", "Yes when a player may open it now.", "Bir oyuncu onu şimdi açabiliyorsa evet.");
                Member(locker + ".RequiredPermissions", "What a keycard must open to use the locker.", "Dolabı kullanmak için kartın nelere izin vermesi gerektiği.");
                Member(locker + ".AcceptableItems", "The item types that may be put into the locker.", "Dolabın içine konabilecek eşya türleri.");
            }

            Member("ExperimentalWeaponLocker.TargetCooldown", "Seconds before the locker can be used again.", "Dolabın yeniden kullanılabilmesi için beklenen saniye.");
            Member("PedestalLocker.TargetCooldown", "Seconds before the pedestal can be used again.", "Kaidenin yeniden kullanılabilmesi için beklenen saniye.");
            foreach (string cabinet in new[] { "RifleRackLocker", "WallCabinet" })
            {
                Member(cabinet + ".IsOpen", "Yes when the cabinet is open. Setting it opens or closes it.", "Dolap açıksa evet. Değiştirirsen açar ya da kapatır.");
                Member(cabinet + ".CanInteract", "Yes when a player may open it now.", "Bir oyuncu onu şimdi açabiliyorsa evet.");
                Member(cabinet + ".RequiredPermissions", "What a keycard must open to use the cabinet.", "Dolabı kullanmak için kartın nelere izin vermesi gerektiği.");
                Member(cabinet + ".TargetCooldown", "Seconds before the cabinet can be used again.", "Dolabın yeniden kullanılabilmesi için beklenen saniye.");
                Member(cabinet + ".MainChamber", "The main compartment.", "Ana göz.");
            }

            Member("RifleRackLocker.Bullet1", "The first ammo compartment.", "Birinci mermi gözü.");
            Member("RifleRackLocker.Bullet2", "The second ammo compartment.", "İkinci mermi gözü.");
            Member("RifleRackLocker.Bullet3", "The third ammo compartment.", "Üçüncü mermi gözü.");
            Member("RifleRackLocker.Bullet4", "The fourth ammo compartment.", "Dördüncü mermi gözü.");
            Member("RifleRackLocker.HeGrenade1", "The first grenade compartment.", "Birinci el bombası gözü.");
            Member("RifleRackLocker.HeGrenade2", "The second grenade compartment.", "İkinci el bombası gözü.");
            Member("WallCabinet.LowerShelf", "The lower shelf.", "Alt raf.");
            Member("WallCabinet.UpperShelf", "The upper shelf.", "Üst raf.");
            Member("StandardLocker.MainLeft", "The big compartment on the left.", "Soldaki büyük göz.");
            Member("StandardLocker.MainMiddle", "The big compartment in the middle.", "Ortadaki büyük göz.");
            Member("StandardLocker.MainRight", "The big compartment on the right.", "Sağdaki büyük göz.");
            Member("StandardLocker.BottomLeft", "The small compartment at the bottom left.", "Sol alttaki küçük göz.");
            Member("StandardLocker.BottomMiddle", "The small compartment at the bottom middle.", "Alt ortadaki küçük göz.");
            Member("StandardLocker.BottomRight", "The small compartment at the bottom right.", "Sağ alttaki küçük göz.");
            Member("LargeLocker.TopLeft", "The compartment at the top left.", "Sol üstteki göz.");
            Member("LargeLocker.TopMiddle", "The compartment at the top middle.", "Üst ortadaki göz.");
            Member("LargeLocker.TopRight", "The compartment at the top right.", "Sağ üstteki göz.");
            Member("LargeLocker.MiddleLeft", "The compartment in the middle on the left.", "Ortada soldaki göz.");
            Member("LargeLocker.Center", "The compartment in the centre.", "Merkezdeki göz.");
            Member("LargeLocker.MiddleRight", "The compartment in the middle on the right.", "Ortada sağdaki göz.");
            Member("LargeLocker.BottomLeft", "The compartment at the bottom left.", "Sol alttaki göz.");
            Member("LargeLocker.BottomMiddle", "The compartment at the bottom middle.", "Alt ortadaki göz.");
            Member("LargeLocker.BottomRight", "The compartment at the bottom right.", "Sağ alttaki göz.");
            Member("LargeLocker.Drawer", "The drawer.", "Çekmece.");
        }

        private static void FillWorldMembers()
        {
            Member("Room.Shape", "The shape of the room: dead end, straight, curve, T or X crossing.", "Odanın şekli: çıkmaz, düz, kıvrım, T ya da X kavşağı.");
            Member("Room.Name", "The name the game gave to the room, such as the armory or SCP-173's chamber. Plain corridors have none.", "Oyunun odaya verdiği ad; örneğin cephanelik ya da SCP-173'ün odası. Düz koridorların adı yoktur.");
            Member("Room.Zone", "The facility zone the room is in.", "Odanın bulunduğu tesis bölgesi.");
            Member("Room.ConnectedRooms", "The rooms that can be reached through a door or passage.", "Bir kapı ya da geçitten ulaşılabilen odalar.");
            Member("Room.AdjacentRooms", "The rooms next to this one.", "Bu odanın yanındaki odalar.");
            Member("Room.Doors", "The doors of the room.", "Odanın kapıları.");
            Member("Room.LightController", "The light of the room. Use it to switch the lights or change their colour.", "Odanın ışığı. Işıkları açıp kapatmak ya da rengini değiştirmek için kullan.");
            Member("Room.AllLightControllers", "All lights of the room, for rooms that have several.", "Birkaç ışığı olan odalar için odanın tüm ışıkları.");
            Member("Room.GameObject", "The game object of the room.", "Odanın oyun objesi.");
            Member("Room.Position", "The centre of the room.", "Odanın merkezi.");
            Member("Room.Rotation", "How the room is turned, as angles in degrees.", "Odanın nasıl döndüğü, derece cinsinden açılarla.");
            Member("Room.Players", "The players who are inside the room right now.", "Şu an odanın içinde olan oyuncular.");
            Member("Room.Cameras", "The cameras of the room.", "Odanın kameraları.");
            Member("LightsController.Room", "The room the light belongs to.", "Işığın ait olduğu oda.");
            Member("LightsController.LightsEnabled", "Yes when the lights are on. Setting it switches them on or off.", "Işıklar açıksa evet. Değiştirirsen açar ya da kapatır.");
            Member("LightsController.OverrideLightsColor", "The colour of the lights. Changing the colour does not switch the lights on or off.", "Işıkların rengi. Rengi değiştirmek ışıkları açıp kapatmaz.");
            Member("Camera.GameObject", "The game object of the camera.", "Kameranın oyun objesi.");
            Member("Camera.Position", "Where the camera is.", "Kameranın bulunduğu yer.");
            Member("Camera.Rotation", "Where the camera looks, as angles in degrees.", "Kameranın nereye baktığı, derece cinsinden açılarla.");
            Member("Camera.Room", "The room the camera is in.", "Kameranın bulunduğu oda.");
            Member("Camera.Zoom", "How far the camera is zoomed in.", "Kameranın ne kadar yakınlaştırıldığı.");
            Member("Camera.IsBeingUsed", "Yes while SCP-079 looks through this camera.", "SCP-079 bu kameradan bakıyorsa evet.");
            Member("Window.GameObject", "The game object of the window.", "Camın oyun objesi.");
            Member("Window.IsBroken", "Yes when the glass is broken.", "Cam kırıksa evet.");
            Member("Window.Health", "Health the glass has left. At 0 it breaks.", "Camın kalan canı. 0'da kırılır.");
            Member("Window.Position", "Where the window is.", "Camın bulunduğu yer.");
            Member("Window.Rotation", "How the window is turned, as angles in degrees.", "Camın nasıl döndüğü, derece cinsinden açılarla.");
            Member("Workstation.BaseController", "The part that runs the workstation.", "Tezgâhı çalıştıran parça.");
            Member("Workstation.Status", "Whether the workstation is off, powering up, powering down or on.", "Tezgâhın kapalı, açılıyor, kapanıyor ya da açık olduğu.");
            Member("Workstation.KnownUser", "The player who is using the workstation.", "Tezgâhı kullanan oyuncu.");
            Member("Structure.StructurePositionSync", "The part that keeps the structure in place for players.", "Yapıyı oyuncular için yerinde tutan parça.");
            Member("Structure.GameObject", "The game object of the structure.", "Yapının oyun objesi.");
            Member("Structure.Position", "Where the structure stands. Setting it moves it.", "Yapının bulunduğu yer. Değiştirirsen taşınır.");
            Member("Structure.RotationY", "The turn of the structure around the up axis, in degrees.", "Yapının dikey eksen etrafındaki dönüşü, derece cinsinden.");
            Member("Structure.Room", "The room the structure is in.", "Yapının bulunduğu oda.");
            Member("Ragdoll.Role", "The role the corpse had, which decides how it looks.", "Cesedin sahip olduğu rol; nasıl göründüğünü belirler.");
            Member("Ragdoll.Nickname", "The name shown for the corpse.", "Ceset için gösterilen ad.");
            Member("Ragdoll.Position", "Where the corpse lies. Setting it moves it.", "Cesedin yattığı yer. Değiştirirsen taşınır.");
            Member("Ragdoll.Rotation", "How the corpse is turned, as angles in degrees.", "Cesedin nasıl döndüğü, derece cinsinden açılarla.");
            Member("Ragdoll.Scale", "The size of the corpse. 1, 1, 1 is normal.", "Cesedin boyutu. 1, 1, 1 normaldir.");
            Member("Ragdoll.Serial", "The number that tells this corpse from every other.", "Bu cesedi diğerlerinden ayıran sayı.");
            Member("Ragdoll.IsConsumed", "Yes when a zombie already ate it, so it cannot be eaten or revived any more.", "Bir zombi onu zaten yediyse evet; artık yenemez ya da diriltilemez.");
            Member("PocketDimension.Instance", "The pocket dimension of SCP-106.", "SCP-106'nın cep boyutu.");
            Member("PocketDimension.PocketTeleports", "The exits and traps of the pocket dimension.", "Cep boyutunun çıkışları ve tuzakları.");
            Member("PocketDimension.PocketItems", "The items lost inside the pocket dimension.", "Cep boyutunda kalmış eşyalar.");
            Member("PocketDimension.RecycleChances", "The chances, from 0 to 1, that a lost item comes back to the facility.", "Kaybolan bir eşyanın tesise geri dönme şansları, 0 ile 1 arasında.");
            Member("PocketDimension.MinPocketItemTriggerDelay", "The shortest wait, in seconds, before a lost item is given back.", "Kaybolan bir eşyanın geri verilmeden önceki en kısa bekleme süresi, saniye olarak.");
            Member("PocketDimension.MaxPocketItemTriggerDelay", "The longest wait, in seconds, before a lost item is given back.", "Kaybolan bir eşyanın geri verilmeden önceki en uzun bekleme süresi, saniye olarak.");
            Member("PocketItem.Pickup", "The item that is lost.", "Kaybolan eşya.");
            Member("PocketItem.TriggerDelay", "Seconds until the item is given back or destroyed.", "Eşyanın geri verilmesine ya da yok edilmesine kalan saniye.");
            Member("PocketItem.WillBeDestroyed", "Yes when the item will be destroyed and not given back.", "Eşya geri verilmeyip yok edilecekse evet.");
            Member("PocketItem.DropPosition", "Where the item will appear when it is given back.", "Eşyanın geri verildiğinde belireceği yer.");
            Member("PocketItem.IsWarningSent", "Yes when the warning sound for this item has already played.", "Bu eşya için uyarı sesi çalındıysa evet.");
            Member("PocketTeleport.GameObject", "The game object of the teleporter.", "Işınlayıcının oyun objesi.");
            Member("PocketTeleport.Collider", "The area that catches players.", "Oyuncuları yakalayan alan.");
            Member("PocketTeleport.IsExit", "Yes when it is a way out; no means it is a trap that kills.", "Bir çıkışsa evet; hayır ise öldüren bir tuzaktır.");
            Member("PocketTeleport.Position", "Where the teleporter is.", "Işınlayıcının bulunduğu yer.");
            Member("PocketTeleport.Rotation", "How the teleporter is turned, as angles in degrees.", "Işınlayıcının nasıl döndüğü, derece cinsinden açılarla.");
            Member("PocketTeleport.Scale", "The size of the teleporter.", "Işınlayıcının boyutu.");
            Member("PocketTeleport.Radius", "How far from its centre the teleporter catches players, in metres.", "Işınlayıcının merkezinden ne kadar uzaktaki oyuncuları yakaladığı, metre olarak.");
            Member("SpawnableCullingParent.GameObject", "The game object of the group.", "Grubun oyun objesi.");
            Member("SpawnableCullingParent.Position", "Where the group is.", "Grubun bulunduğu yer.");
            Member("SpawnableCullingParent.Size", "How big the area is in which its objects are shown.", "Objelerinin gösterildiği alanın boyutu.");
        }
    }
}
