namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private const string CancelEn = " Cancel the event and it does not happen.";
        private const string CancelTr = " Olayı iptal edersen gerçekleşmez.";

        private static void Pair(string before, string after, string category, string enBefore, string trBefore, string enAfter, string trAfter,
            string helpBeforeEn, string helpBeforeTr, string helpAfterEn, string helpAfterTr, string keywords = null, bool advanced = false, bool frequent = false)
        {
            Cancellable(before, category, enBefore, trBefore, helpBeforeEn, helpBeforeTr, keywords, advanced, frequent);
            Event(after, enAfter, trAfter, helpAfterEn, helpAfterTr, category, keywords, advanced, frequent);
        }

        private static void Cancellable(string id, string category, string en, string tr, string helpEn, string helpTr, string keywords = null, bool advanced = false, bool frequent = false)
        {
            bool explained = helpEn.Contains("Cancel");
            Event(id, en, tr, explained ? helpEn : helpEn + CancelEn, explained ? helpTr : helpTr + CancelTr, category, keywords, advanced, frequent);
        }

        static partial void FillEvents()
        {
            FillObjectiveEvents();
            FillPlayerEvents();
            FillPlayerItemEvents();
            FillScpEvents();
            FillScpEvents2();
            FillServerEvents();
            FillServerEvents2();
            FillWarheadEvents();
            FillScp914Events();
            FillUpdateEvents();
            FillUpdateEvents();
            FillUpdateEvents();
        }

        private static void FillObjectiveEvents()
        {
            const string round = ZCategories.Round;
            const string words = "objective influence respawn wave hedef görev nüfuz takviye";
            Pair("Objective.Completing", "Objective.Completed", round,
                "A faction objective is about to be completed", "Bir takım hedefi tamamlanırken",
                "A faction objective was completed", "Bir takım hedefi tamamlandı",
                "Happens just before any faction objective is counted. The faction gets influence and its next respawn wave comes sooner; you can change both values.",
                "Herhangi bir takım hedefi sayılmadan hemen önce olur. Takım nüfuz kazanır ve sıradaki takviye dalgası öne çekilir; ikisini de değiştirebilirsin.",
                "Happens right after any faction objective was counted and its reward was given.",
                "Herhangi bir takım hedefi sayıldıktan ve ödülü verildikten hemen sonra olur.", words);
            Pair("Objective.ActivatingGeneratorCompleting", "Objective.ActivatedGeneratorCompleted", round,
                "Generator objective is about to be completed", "Jeneratör hedefi tamamlanırken",
                "Generator objective was completed", "Jeneratör hedefi tamamlandı",
                "Happens just before the faction of the player who started a generator is rewarded for it. Without SCP-079 in the round the reward is nothing.",
                "Bir jeneratörü çalıştıran oyuncunun takımı ödüllendirilmeden hemen önce olur. Rauntta SCP-079 yoksa ödül sıfırdır.",
                "Happens right after the reward for turning on a generator was given.",
                "Bir jeneratör açıldığında verilen ödül verildikten hemen sonra olur.", words + " generator jeneratör");
            Pair("Objective.DamagingScpCompleting", "Objective.DamagedScpCompleted", round,
                "SCP damage objective is about to be completed", "SCP'ye hasar hedefi tamamlanırken",
                "SCP damage objective was completed", "SCP'ye hasar hedefi tamamlandı",
                "Happens each time humans take another tenth of an SCP's health, just before they are rewarded for it. The target is the SCP that was hurt.",
                "İnsanlar bir SCP'nin canının onda birini daha götürdüğünde, ödülü verilmeden hemen önce olur. Hedef, hasar alan SCP'dir.",
                "Happens right after the reward for taking another tenth of an SCP's health was given.",
                "Bir SCP'nin canının onda birini daha götürmenin ödülü verildikten hemen sonra olur.", words + " scp damage hasar");
            Pair("Objective.EscapingCompleting", "Objective.EscapedCompleted", round,
                "Escape objective is about to be completed", "Kaçış hedefi tamamlanırken",
                "Escape objective was completed", "Kaçış hedefi tamamlandı",
                "Happens just before the reward for a player escaping the facility is given to their new faction.",
                "Bir oyuncu tesisten kaçtığında yeni takımına verilen ödülden hemen önce olur.",
                "Happens right after the reward for an escape was given.",
                "Bir kaçışın ödülü verildikten hemen sonra olur.", words + " escape kaçış");
            Pair("Objective.KillingEnemyCompleting", "Objective.KilledEnemyCompleted", round,
                "Enemy kill objective is about to be completed", "Düşman öldürme hedefi tamamlanırken",
                "Enemy kill objective was completed", "Düşman öldürme hedefi tamamlandı",
                "Happens just before a human faction is rewarded for killing an enemy.",
                "İnsan takımlarından biri bir düşman öldürdüğü için ödüllendirilmeden hemen önce olur.",
                "Happens right after the reward for killing an enemy was given.",
                "Bir düşman öldürme ödülü verildikten hemen sonra olur.", words + " kill öldürme");
            Pair("Objective.PickingScpItemCompleting", "Objective.PickedScpItemCompleted", round,
                "SCP item objective is about to be completed", "SCP eşyası hedefi tamamlanırken",
                "SCP item objective was completed", "SCP eşyası hedefi tamamlandı",
                "Happens just before a human faction is rewarded for picking up an SCP item for the first time; the bag of candies does not count.",
                "Bir insan takımı, bir SCP eşyasını ilk kez aldığı için ödüllendirilmeden hemen önce olur; şeker torbası sayılmaz.",
                "Happens right after the reward for picking up an SCP item was given.",
                "Bir SCP eşyası alma ödülü verildikten hemen sonra olur.", words + " scp item pickup eşya");
        }

        private static void FillWarheadEvents()
        {
            const string warhead = ZCategories.Warhead;
            Pair("Warhead.Starting", "Warhead.Started", warhead,
                "Warhead countdown is about to start", "Warhead geri sayımı başlarken",
                "Warhead countdown started", "Warhead geri sayımı başladı",
                "Happens when someone presses the warhead button or the automatic countdown begins, before the countdown runs. The player is the server itself when it started on its own.",
                "Biri warhead düğmesine bastığında ya da otomatik geri sayım başladığında, sayım işlemeden önce olur. Kendiliğinden başladıysa oyuncu sunucunun kendisidir.",
                "Happens right after the warhead countdown began. The player is the server itself when it started on its own.",
                "Warhead geri sayımı başladıktan hemen sonra olur. Kendiliğinden başladıysa oyuncu sunucunun kendisidir.",
                "nuke alpha warhead countdown start nükleer geri sayım başlat");
            Pair("Warhead.Stopping", "Warhead.Stopped", warhead,
                "Warhead countdown is about to be stopped", "Warhead geri sayımı durdurulurken",
                "Warhead countdown was stopped", "Warhead geri sayımı durduruldu",
                "Happens when someone tries to stop a running warhead countdown, which is not possible in the last 10 seconds. Cancel it and the countdown goes on.",
                "Biri çalışan bir warhead sayımını durdurmaya çalıştığında olur; son 10 saniyede durdurulamaz. İptal edersen sayım sürer.",
                "Happens right after a running warhead countdown was stopped.",
                "Çalışan bir warhead sayımı durdurulduktan hemen sonra olur.",
                "nuke alpha warhead stop cancel nükleer durdur iptal");
            Pair("Warhead.Detonating", "Warhead.Detonated", warhead,
                "Warhead is about to explode", "Warhead patlamak üzereyken",
                "Warhead exploded", "Warhead patladı",
                "Happens when the countdown reaches zero, just before everyone still inside the facility is killed. Cancel it and the warhead waits at zero and asks again every moment.",
                "Geri sayım sıfıra ulaştığında, hâlâ tesisin içinde olan herkes ölmeden hemen önce olur. İptal edersen warhead sıfırda bekler ve her an tekrar sorar.",
                "Happens right after the warhead exploded and the facility was destroyed.",
                "Warhead patlayıp tesis yok edildikten hemen sonra olur.",
                "nuke alpha warhead explode detonate boom nükleer patlama patla");
        }

        private static void FillScp914Events()
        {
            const string scp914 = ZCategories.Scp914;
            const string words = "scp914 914 upgrade refine machine yükselt makine";
            Pair("Scp914.Activating", "Scp914.Activated", scp914,
                "SCP-914 is about to start", "SCP-914 çalıştırılırken",
                "SCP-914 started working", "SCP-914 çalışmaya başladı",
                "Happens when a player presses the start button of SCP-914. You can change the setting that is used. Cancel it and the machine does not start.",
                "Bir oyuncu SCP-914'ün başlat düğmesine bastığında olur. Kullanılacak ayarı değiştirebilirsin. İptal edersen makine çalışmaz.",
                "Happens right after the machine was started. The items change a few seconds later; use the upgrade events to see them.",
                "Makine çalıştırıldıktan hemen sonra olur. Eşyalar birkaç saniye sonra değişir; onları görmek için yükseltme olaylarını kullan.", words);
            Pair("Scp914.KnobChanging", "Scp914.KnobChanged", scp914,
                "SCP-914 setting is about to change", "SCP-914 ayarı değişirken",
                "SCP-914 setting changed", "SCP-914 ayarı değişti",
                "Happens when a player turns the knob of SCP-914. You can pick another setting.",
                "Bir oyuncu SCP-914'ün düğmesini çevirdiğinde olur. Başka bir ayar seçebilirsin.",
                "Happens right after the knob of SCP-914 was turned. You get the old and the new setting.",
                "SCP-914'ün düğmesi çevrildikten hemen sonra olur. Eski ve yeni ayara ulaşırsın.", words + " knob setting düğme ayar");
            Pair("Scp914.ProcessingInventoryItem", "Scp914.ProcessedInventoryItem", scp914,
                "An item in a player's inventory is about to be upgraded", "Bir oyuncunun envanterindeki eşya yükseltilirken",
                "An item in a player's inventory was upgraded", "Bir oyuncunun envanterindeki eşya yükseltildi",
                "Happens for every item in the inventory of a player standing in the intake booth when SCP-914 runs. You can change the setting for it.",
                "SCP-914 çalışırken giriş kabininde duran bir oyuncunun envanterindeki her eşya için olur. Onun için ayarı değiştirebilirsin.",
                "Happens right after an item in an inventory was upgraded. You get the new item and the type it was before.",
                "Envanterdeki bir eşya yükseltildikten hemen sonra olur. Yeni eşyaya ve önceki türüne ulaşırsın.",
                words + " inventory item envanter eşya");
            Pair("Scp914.ProcessingPickup", "Scp914.ProcessedPickup", scp914,
                "An item on the floor is about to be upgraded", "Yerdeki bir eşya yükseltilirken",
                "An item on the floor was upgraded", "Yerdeki bir eşya yükseltildi",
                "Happens for every item lying in the intake booth when SCP-914 runs. You can move the result or change the setting.",
                "SCP-914 çalışırken giriş kabininde duran her eşya için olur. Sonucun yerini ya da ayarı değiştirebilirsin.",
                "Happens right after an item on the floor was upgraded. You get the new item and the type it was before.",
                "Yerdeki bir eşya yükseltildikten hemen sonra olur. Yeni eşyaya ve önceki türüne ulaşırsın.",
                words + " floor pickup yer eşya");
            Pair("Scp914.ProcessingPlayer", "Scp914.ProcessedPlayer", scp914,
                "A player in the booth is about to be upgraded", "Kabindeki bir oyuncu yükseltilirken",
                "A player in the booth was upgraded", "Kabindeki bir oyuncu yükseltildi",
                "Happens for every player standing in the intake booth when SCP-914 runs. You can change where they come out.",
                "SCP-914 çalışırken giriş kabininde duran her oyuncu için olur. Çıkacakları yeri değiştirebilirsin.",
                "Happens right after a player in the booth went through SCP-914.",
                "Kabindeki bir oyuncu SCP-914'ten geçtikten hemen sonra olur.",
                words + " player oyuncu");
        }
    }
}
