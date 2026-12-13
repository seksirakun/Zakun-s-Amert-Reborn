using LabApi.Features.Wrappers;
using LightContainmentZoneDecontamination;
using Mirror;
using UnityEngine;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Warhead)]
    public static class WarheadActions
    {
        [ZGlobal("warheadSeconds", "Seconds until the Alpha Warhead explodes. 0 when it is not counting down.", "Alpha Warhead'in patlamasına kalan saniye. Geri sayım yoksa 0.")]
        public static float WarheadSeconds() => Warhead.Exists && Warhead.IsDetonationInProgress ? Warhead.DetonationTime : 0f;

        [ZAction("warhead.start", "Start the warhead", "Warhead'i başlat",
            Sentence = "Start the Alpha Warhead", SentenceTr = "Alpha Warhead'i başlat",
            Help = "Starts the countdown. Seconds 0 uses the normal countdown of the game. Does nothing while the warhead is locked or already counting.",
            HelpTr = "Geri sayımı başlatır. Saniye 0 olursa oyunun normal geri sayımı kullanılır. Warhead kilitliyken ya da zaten sayarken bir şey yapmaz.",
            Keywords = "warhead nuke alpha start countdown nükleer başlat")]
        public static void Start([ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f)
        {
            if (!Warhead.Exists || Warhead.IsDetonationInProgress || Warhead.IsDetonated || Warhead.IsLocked)
                return;

            Warhead.Start();
            if (seconds > 0f && Warhead.IsDetonationInProgress)
                SetSecondsLeft(seconds);
        }

        [ZAction("warhead.stop", "Stop the warhead", "Warhead'i durdur",
            Sentence = "Stop the Alpha Warhead", SentenceTr = "Alpha Warhead'i durdur",
            Help = "The game does not let the warhead be stopped in its last ten seconds or while it is locked. Turn on 'Even when the game refuses' to stop it anyway.",
            HelpTr = "Oyun, warhead'in son on saniyesinde ya da kilitliyken durdurulmasına izin vermez. Yine de durdurmak için 'Oyun izin vermese de'yi aç.",
            Keywords = "warhead nuke alpha stop cancel durdur iptal")]
        public static void Stop([ZParam("Even when the game refuses", "Oyun izin vermese de")] bool evenAtTheEnd = false)
        {
            if (!Warhead.Exists || !Warhead.IsDetonationInProgress || Warhead.IsDetonated)
                return;

            if (!evenAtTheEnd)
            {
                Warhead.Stop();
                return;
            }

            bool locked = Warhead.IsLocked;
            Warhead.IsLocked = false;
            if (Warhead.DetonationTime <= AlphaWarheadController.InevitableTime)
                SetSecondsLeft(AlphaWarheadController.InevitableTime + 1f);
            Warhead.Stop();
            Warhead.IsLocked = locked;
        }

        [ZAction("warhead.detonate", "Explode the warhead now", "Warhead'i hemen patlat",
            Sentence = "Explode the Alpha Warhead now", SentenceTr = "Alpha Warhead'i hemen patlat",
            Help = "Skips the countdown. Everyone on the surface and in the facility is caught by the explosion as usual.",
            HelpTr = "Geri sayımı atlar. Yüzeydeki ve tesisteki herkes her zamanki gibi patlamadan etkilenir.",
            Keywords = "warhead nuke alpha explode detonate patlat")]
        public static void Detonate()
        {
            if (Warhead.Exists && !Warhead.IsDetonated)
                Warhead.Detonate();
        }

        [ZAction("warhead.lever", "Move the warhead lever", "Warhead kolunu oynat",
            Sentence = "Put the warhead lever {on}", SentenceTr = "Warhead kolunu {on} konuma getir",
            Help = "The lever has to be on before players can start the warhead at the surface panel.", HelpTr = "Oyuncuların yüzeydeki panelden warhead'i başlatabilmesi için kolun açık olması gerekir.",
            Keywords = "warhead lever switch panel kol")]
        public static void Lever([ZParam("On", "Açık")] bool on = true)
        {
            if (Warhead.Exists)
                Warhead.LeverStatus = on;
        }

        [ZAction("warhead.lock", "Lock the warhead", "Warhead'i kilitle",
            Sentence = "Lock the warhead: {locked}", SentenceTr = "Warhead'i kilitle: {locked}",
            Help = "A locked warhead cannot be started or stopped by players.", HelpTr = "Kilitli warhead oyuncular tarafından başlatılamaz ya da durdurulamaz.",
            Keywords = "warhead nuke lock kilit")]
        public static void Lock([ZParam("Locked", "Kilitli")] bool locked = true)
        {
            if (Warhead.Exists)
                Warhead.IsLocked = locked;
        }

        [ZAction("warhead.shake", "Shake the screen like the warhead", "Ekranı warhead gibi salla",
            Sentence = "Shake everybody's screen", SentenceTr = "Herkesin ekranını salla",
            Help = "The shaking you feel when the warhead goes off, without the explosion.", HelpTr = "Warhead patladığında hissedilen sarsıntı, patlama olmadan.",
            Keywords = "warhead shake earthquake sarsıntı salla")]
        public static void Shake()
        {
            if (Warhead.Exists)
                Warhead.Shake();
        }

        [ZAction("warhead.blastopen", "Open the blast doors", "Blast kapılarını aç",
            Sentence = "Open the blast doors", SentenceTr = "Blast kapılarını aç",
            Help = "The big doors that close in the last seconds of the warhead.", HelpTr = "Warhead'in son saniyelerinde kapanan büyük kapılar.",
            Keywords = "warhead blast doors open kapı aç")]
        public static void BlastOpen()
        {
            if (Warhead.Exists)
                Warhead.OpenBlastDoors();
        }

        [ZAction("warhead.blastclose", "Close the blast doors", "Blast kapılarını kapat",
            Sentence = "Close the blast doors", SentenceTr = "Blast kapılarını kapat",
            Help = "The big doors that close in the last seconds of the warhead.", HelpTr = "Warhead'in son saniyelerinde kapanan büyük kapılar.",
            Keywords = "warhead blast doors close kapı kapat")]
        public static void BlastClose()
        {
            if (Warhead.Exists)
                Warhead.CloseBlastDoors();
        }

        [ZAction("decontamination.start", "Start the decontamination now", "Dekontaminasyonu şimdi başlat",
            Sentence = "Start the decontamination of the light containment zone now", SentenceTr = "Hafif koruma bölgesinin dekontaminasyonunu şimdi başlat",
            Help = "Skips the waiting. Everyone left in the light containment zone starts to melt.", HelpTr = "Beklemeyi atlar. Hafif koruma bölgesinde kalan herkes erimeye başlar.",
            Keywords = "decontamination decon lcz start dekontaminasyon başlat")]
        public static void DecontaminationStart()
        {
            if (DecontaminationController.Singleton == null || Decontamination.IsDecontaminating && Decontamination.Status == DecontaminationController.DecontaminationStatus.Forced)
                return;
            Decontamination.Status = DecontaminationController.DecontaminationStatus.Forced;
        }

        [ZAction("decontamination.stop", "Stop the decontamination", "Dekontaminasyonu durdur",
            Sentence = "Stop the decontamination", SentenceTr = "Dekontaminasyonu durdur",
            Help = "Switches it off, also when it has already started. 'Allow the decontamination' brings it back.", HelpTr = "Başlamış olsa bile kapatır. 'Dekontaminasyona izin ver' geri getirir.",
            Keywords = "decontamination decon lcz stop cancel dekontaminasyon durdur")]
        public static void DecontaminationStop()
        {
            if (DecontaminationController.Singleton != null)
                Decontamination.Status = DecontaminationController.DecontaminationStatus.Disabled;
        }

        [ZAction("decontamination.allow", "Allow the decontamination", "Dekontaminasyona izin ver",
            Sentence = "Let the decontamination follow its normal schedule", SentenceTr = "Dekontaminasyon normal programını izlesin",
            Help = "Undoes 'Stop the decontamination'.", HelpTr = "'Dekontaminasyonu durdur'u geri alır.",
            Keywords = "decontamination decon lcz allow normal dekontaminasyon izin")]
        public static void DecontaminationAllow()
        {
            if (DecontaminationController.Singleton != null)
                Decontamination.Status = DecontaminationController.DecontaminationStatus.None;
        }

        [ZAction("decontamination.delay", "Delay the decontamination", "Dekontaminasyonu ertele",
            Sentence = "Delay the decontamination by {seconds} seconds", SentenceTr = "Dekontaminasyonu {seconds} saniye ertele",
            Help = "Moves the whole schedule back. A negative number brings it closer. It has no effect once the decontamination has started or was stopped.",
            HelpTr = "Bütün programı geriye alır. Negatif sayı yaklaştırır. Dekontaminasyon başladıysa ya da durdurulduysa etkisi olmaz.",
            Keywords = "decontamination decon lcz delay postpone dekontaminasyon ertele")]
        public static void DecontaminationDelay([ZParam("Seconds", "Saniye")] float seconds = 60f)
        {
            if (DecontaminationController.Singleton != null)
                Decontamination.Offset -= Mathf.Clamp(seconds, -86400f, 86400f);
        }

        private static void SetSecondsLeft(float seconds)
        {
            AlphaWarheadController controller = AlphaWarheadController.Singleton;
            AlphaWarheadSyncInfo info = controller.Info;
            info.StartTime = NetworkTime.time + seconds - controller.CurScenario.TotalTime;
            controller.NetworkInfo = info;
        }
    }
}
