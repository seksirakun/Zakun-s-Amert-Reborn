namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private static void FillGameEnums()
        {
            Labels("ExplosionType",
                "Grenade|Grenade|El bombası",
                "SCP018|SCP-018 ball|SCP-018 topu",
                "PinkCandy|Pink candy|Pembe şeker",
                "Cola|Cola|Kola",
                "Disruptor|Particle disruptor|Parçacık disruptor",
                "Jailbird|Jailbird|Jailbird",
                "Custom|Custom explosion|Özel patlama");
            Labels("HitmarkerType",
                "None|No marker|İşaret yok",
                "Regular|Normal hit|Normal vuruş",
                "Blocked|Hit blocked|Engellenen vuruş");
            Labels("EffectClassification",
                "Technical|Technical|Teknik",
                "Negative|Bad|Kötü",
                "Mixed|Mixed|Karışık",
                "Positive|Good|İyi");
            Labels("CommandType",
                "Console|Console|Konsol",
                "RemoteAdmin|Admin panel|Yönetim paneli",
                "Client|Player chat|Oyuncu komutu");
        }

        private static void FillScpEnums()
        {
            Labels("Scp096RageState",
                "Docile|Calm|Sakin",
                "Distressed|Distressed|Üzgün",
                "Enraged|Enraged|Öfkeli",
                "Calming|Calming down|Sakinleşiyor");
            Labels("Scp079PingType",
                "Generator|Generator|Jeneratör",
                "Projectile|Thrown item|Atılmış eşya",
                "MicroHid|Micro H.I.D.|Micro H.I.D.",
                "Human|Human|İnsan",
                "Elevator|Elevator|Asansör",
                "Door|Door|Kapı",
                "Default|Place|Yer");
            Labels("Scp173SoundId",
                "Hit|Hit|Vuruş",
                "Teleport|Blink|Işınlanma",
                "Snap|Neck snap|Boyun kırma");
            Labels("Scp939LungeState",
                "None|Not leaping|Atılmıyor",
                "Triggered|Leap started|Atılma başladı",
                "LandHit|Landed on a target|Hedefin üstüne indi",
                "LandRegular|Landed|İndi",
                "LandHarsh|Landed hard|Sert indi");
            Labels("Scp079HudTranslation",
                "ExpGainAdminCommand|Experience from an admin|Yöneticiden deneyim",
                "ExpGainTerminationAssist|Experience for helping kill|Öldürmeye yardımdan deneyim",
                "ExpGainTerminationDirect|Experience for a kill|Öldürmeden deneyim",
                "ExpGainTerminationWitness|Experience for seeing a kill|Öldürmeyi görmekten deneyim",
                "ExpGainBlockingHuman|Experience for blocking a human|Bir insanı engellemekten deneyim",
                "ExpGainTeammateProtection|Experience for protecting a teammate|Takım arkadaşını korumaktan deneyim",
                "ExpGainHidStopped|Experience for stopping a Micro H.I.D.|Micro H.I.D.'yi durdurmaktan deneyim");
        }

        private static void FillToyEnums()
        {
            Labels("ColliderShape",
                "Box|Box|Kutu",
                "Sphere|Sphere|Küre",
                "Capsule|Capsule|Kapsül");
            Labels("PrimitiveToyType",
                "Sphere|Sphere|Küre",
                "Capsule|Capsule|Kapsül",
                "Cylinder|Cylinder|Silindir",
                "Cube|Cube|Küp",
                "Plane|Plane|Düzlem",
                "Quad|Square|Kare",
                "Cone|Cone|Koni",
                "Triangle|Flat triangle|Düz üçgen",
                "TriangleSolid|Triangle|Üçgen",
                "Triangle90|Flat right triangle|Düz dik üçgen",
                "Triangle90Solid|Right triangle|Dik üçgen");
            Labels("PrimitiveFlags",
                "None|Invisible and not solid|Görünmez ve katı değil",
                "Collidable|Solid|Katı",
                "Visible|Visible|Görünür");
            Labels("LightType",
                "Spot|Spot light|Spot ışık",
                "Directional|Directional light|Yönlü ışık",
                "Point|Point light|Nokta ışık",
                "Rectangle|Rectangle light|Dikdörtgen ışık",
                "Disc|Disc light|Disk ışık",
                "Pyramid|Pyramid light|Piramit ışık",
                "Box|Box light|Kutu ışık",
                "Tube|Tube light|Tüp ışık");
            Labels("LightShape",
                "Cone|Cone|Koni",
                "Pyramid|Pyramid|Piramit",
                "Box|Box|Kutu");
            Labels("LightShadows",
                "None|No shadows|Gölge yok",
                "Hard|Hard shadows|Sert gölge",
                "Soft|Soft shadows|Yumuşak gölge");
            Labels("CloudState",
                "Spawning|Appearing|Beliriyor",
                "Created|Present|Var",
                "Destroyed|Gone|Yok oldu");
        }

        private static void FillServerEnums()
        {
            Labels("BanType",
                "NULL|Unknown|Bilinmeyen",
                "UserId|Account|Hesap",
                "IP|Address|Adres");
            Labels("BroadcastFlags",
                "Normal|Normal|Normal",
                "Truncated|Shortened|Kısaltılmış",
                "AdminChat|Admin chat|Yönetici sohbeti");
            Labels("NextRoundAction",
                "DoNothing|Do nothing|Hiçbir şey yapma",
                "Restart|Restart the server|Sunucuyu yeniden başlat",
                "Shutdown|Shut down the server|Sunucuyu kapat");
            Labels("ServerShutdownState",
                "NotInitiated|Running|Çalışıyor",
                "BroadcastingShutdown|Announcing the shutdown|Kapanma duyuruluyor",
                "ShuttingDown|Shutting down|Kapanıyor",
                "Complete|Shut down|Kapandı");
        }
    }
}
