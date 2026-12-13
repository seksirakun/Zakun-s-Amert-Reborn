using System.Linq;
using Cassie;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerStatsSystem;
using Subtitles;
using UnityEngine;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Audio)]
    public static class AnnouncerActions
    {
        [ZFunction("How many seconds an announcement takes to say, for example cassieSeconds(\"BELL_START\").", "Bir duyurunun söylenmesinin kaç saniye sürdüğü, örneğin cassieSeconds(\"BELL_START\").")]
        public static float CassieSeconds(string text) => string.IsNullOrWhiteSpace(text) ? 0f : (float)Announcer.CalculateDuration(text, new CassiePlaybackModifiers());

        [ZAction("cassie.say", "Say something with CASSIE", "CASSIE ile bir şey söyle", Waits = true,
            Sentence = "CASSIE says {text}", SentenceTr = "CASSIE şunu söylesin: {text}",
            Help = "The facility voice. It only speaks words from the CASSIE word list; other words are skipped. Subtitles are made from the words unless you write your own.",
            HelpTr = "Tesis anonsu. Sadece CASSIE kelime listesindeki kelimeleri söyler; diğer kelimeler atlanır. Altyazıyı kendin yazmazsan kelimelerden yapılır.",
            Keywords = "cassie announcement announce voice speak say duyuru anons söyle")]
        public static ZWait Say(
            [ZParam("Words", "Kelimeler", Picker = "cassie")] string text,
            [ZParam("Subtitle", "Altyazı", Help = "Leave empty to make the subtitle from the words.", HelpTr = "Boş bırakırsan altyazı kelimelerden yapılır.")] string subtitle = "",
            [ZParam("Background noise", "Arka plan sesi")] bool noise = true,
            [ZParam("Glitches", "Cızırtı", Min = 0, Max = 10, Help = "0 is clean, 1 is like the game, more is more broken.", HelpTr = "0 temiz, 1 oyundaki gibi, fazlası daha bozuk.")] float glitches = 0f,
            [ZParam("Wait until it is said", "Söylenene kadar bekle")] bool wait = false)
        {
            if (string.IsNullOrWhiteSpace(text))
                return ZWait.None;

            CassieTtsPayload payload = string.IsNullOrEmpty(subtitle) ? new CassieTtsPayload(text, true, noise) : new CassieTtsPayload(text, subtitle, noise);
            Announcer.Message(payload, 0f, Mathf.Clamp(glitches, 0f, 10f));

            CassieAnnouncement queued = CassieAnnouncementDispatcher.AllAnnouncementsPreview.LastOrDefault();
            return wait && queued != null ? ZWait.Until(() => Said(queued), 600f) : ZWait.None;
        }

        [ZAction("cassie.scpdeath", "Announce the death of an SCP", "Bir SCP'nin ölümünü duyur",
            Sentence = "Announce that {scp} is gone, cause: {cause}", SentenceTr = "{scp} öldü diye duyur, sebep: {cause}",
            Help = "Says 'SCP number … terminated' like the game does. Use it while the player is still that SCP; the game announces real deaths by itself. Does nothing for players who are not SCPs. Several announcements close together are said as one.",
            HelpTr = "Oyundaki gibi 'SCP numarası … etkisiz hale getirildi' der. Oyuncu hâlâ o SCP iken kullan; gerçek ölümleri oyun kendisi duyurur. SCP olmayan oyuncular için bir şey yapmaz. Peş peşe duyurular tek duyuru olarak söylenir.",
            Keywords = "cassie scp terminated death announce duyuru ölüm")]
        public static void ScpDeath(
            [ZParam("SCP", "SCP")] Player scp,
            [ZParam("Cause", "Sebep", Choices = "unknown=Unspecified=Belirtilmemiş|security=Security system=Güvenlik sistemi|warhead=Alpha Warhead=Alpha Warhead|own=My own words=Kendi sözlerim")] string cause = "unknown",
            [ZParam("Own words", "Kendi sözlerim", Optional = true, Help = "Used when the cause is 'My own words', for example SUCCESSFULLY TERMINATED BY TESLA. Only words from the CASSIE list are spoken.", HelpTr = "Sebep 'Kendi sözlerim' ise kullanılır, örneğin SUCCESSFULLY TERMINATED BY TESLA. Sadece CASSIE listesindeki kelimeler söylenir.")] string words = "")
        {
            if (scp == null || scp.IsDestroyed)
                return;

            DamageHandlerBase handler;
            switch ((cause ?? string.Empty).ToLowerInvariant())
            {
                case "warhead":
                    handler = new WarheadDamageHandler();
                    break;
                case "security":
                    handler = new UniversalDamageHandler(0f, DeathTranslations.Tesla, new DamageHandlerBase.CassieAnnouncement
                    {
                        Announcement = "SUCCESSFULLY TERMINATED BY AUTOMATIC SECURITY SYSTEM",
                        SubtitleParts = new[] { new SubtitlePart(SubtitleType.TerminatedBySecuritySystem, (string[])null) },
                    });
                    break;
                case "own" when !string.IsNullOrWhiteSpace(words):
                    handler = new CustomReasonDamageHandler(string.Empty, 0f, words);
                    break;
                default:
                    handler = new UniversalDamageHandler(0f, DeathTranslations.Unknown);
                    break;
            }

            Announcer.ScpTermination(scp, handler);
        }

        [ZAction("cassie.stop", "Stop CASSIE", "CASSIE'yi sustur",
            Sentence = "Stop CASSIE and clear what is waiting to be said", SentenceTr = "CASSIE'yi sustur ve söylenmeyi bekleyenleri sil",
            Help = "Cuts off the announcement that is being said and drops the ones waiting.", HelpTr = "Söylenmekte olan duyuruyu keser ve bekleyenleri siler.",
            Keywords = "cassie announcement stop silence clear duyuru sustur")]
        public static void Stop() => Announcer.Clear();

        private static bool Said(CassieAnnouncement announcement)
        {
            if (CassieAnnouncementDispatcher.AllAnnouncementsPreview.Contains(announcement))
                return false;
            return CassieAnnouncementDispatcher.CurrentAnnouncement != announcement || NetworkTime.time >= CassieAnnouncementDispatcher.AnnouncementFinishTime;
        }
    }
}
