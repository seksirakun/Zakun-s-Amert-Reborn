using LabApi.Features.Wrappers;
using RoundRestarting;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Round)]
    public static class RoundActions
    {
        private const string WinnerChoices = "auto=Let the game decide=Oyun karar versin|facility=Facility forces=Tesis güçleri|chaos=Chaos Insurgency=Kaos İsyanı|anomalies=SCPs=SCP'ler|flamingos=Flamingos=Flamingolar|draw=Draw=Berabere";

        [ZGlobal("roundTime", "Seconds since the round started. 0 while players are still in the lobby.", "Raunt başladığından beri geçen saniye. Oyuncular lobideyken 0.")]
        public static float RoundTime() => Round.IsRoundStarted ? (float)Round.Duration.TotalSeconds : 0f;

        [ZGlobal("roundNumber", "How many rounds this server has played since it started, counting the current one.", "Sunucu açıldığından beri oynanan raunt sayısı, şimdikiyle birlikte.")]
        public static int RoundNumber() => RoundRestart.UptimeRounds + 1;

        [ZAction("round.start", "Start the round", "Rauntu başlat",
            Sentence = "Start the round now", SentenceTr = "Rauntu şimdi başlat",
            Help = "Skips the lobby countdown. Does nothing when the round has already started.", HelpTr = "Lobi geri sayımını atlar. Raunt zaten başladıysa bir şey yapmaz.",
            Keywords = "round begin start raunt başla")]
        public static void Start()
        {
            if (!Round.IsRoundStarted)
                Round.Start();
        }

        [ZAction("round.end", "End the round", "Rauntu bitir",
            Sentence = "End the round, winner: {winner}", SentenceTr = "Rauntu bitir, kazanan: {winner}",
            Help = "Shows the end screen and restarts the round after a few seconds. It ends even when the round is locked. It takes up to three seconds to show. Does nothing in the lobby or when the round is already over.",
            HelpTr = "Bitiş ekranını gösterir ve birkaç saniye sonra rauntu yeniden başlatır. Raunt kilitli olsa bile biter. Görünmesi üç saniyeye kadar sürebilir. Lobide ya da raunt zaten bittiyse bir şey yapmaz.",
            Keywords = "round end finish win winner raunt bitir kazanan")]
        public static void End([ZParam("Winner", "Kazanan", Choices = WinnerChoices)] string winner = "auto")
        {
            RoundControl.RequestEnd(Winner(winner));
        }

        [ZAction("round.restart", "Restart the round", "Rauntu yeniden başlat",
            Sentence = "Restart the round", SentenceTr = "Rauntu yeniden başlat",
            Help = "Ends the round at once, without the end screen. Fast restart skips the loading of the map where the game allows it.",
            HelpTr = "Rauntu bitiş ekranı olmadan hemen bitirir. Hızlı yeniden başlatma, oyun izin veriyorsa haritanın yüklenmesini atlar.",
            Keywords = "round restart reset raunt yeniden")]
        public static void Restart([ZParam("Fast restart", "Hızlı yeniden başlat")] bool fast = false) => Round.Restart(fast);

        [ZAction("round.lock", "Lock the round", "Rauntu kilitle",
            Sentence = "Lock the round: {locked}", SentenceTr = "Rauntu kilitle: {locked}",
            Help = "A locked round cannot end by itself, however few players are left. The 'End the round' block still works. Undone when the round is over or this project goes away.",
            HelpTr = "Kilitli raunt, kaç oyuncu kalırsa kalsın kendiliğinden bitmez. 'Rauntu bitir' bloğu yine çalışır. Raunt bitince ya da bu proje kaldırılınca geri alınır.",
            Keywords = "round lock keep going raunt kilit")]
        public static void LockRound(ZContext context, [ZParam("Locked", "Kilitli")] bool locked = true) => RoundControl.RoundLock.Set(context.Project, locked);

        [ZAction("round.manualend", "Only my scripts end the round", "Rauntu sadece scriptlerim bitirsin",
            Sentence = "Only scripts end the round: {manual}", SentenceTr = "Rauntu sadece scriptler bitirsin: {manual}",
            Help = "While on, the normal end of the round (everyone on one side is gone) does not end it. Use it for game modes and end the round with 'End the round'. Undone when the round is over or this project goes away.",
            HelpTr = "Açıkken rauntun normal bitişi (bir tarafın kalmaması) rauntu bitirmez. Oyun modları için kullan ve rauntu 'Rauntu bitir' ile bitir. Raunt bitince ya da bu proje kaldırılınca geri alınır.",
            Keywords = "round end condition game mode raunt bitiş koşul oyun modu")]
        public static void ManualEnd(ZContext context, [ZParam("On", "Açık")] bool manual = true) => RoundControl.ManualEnd.Set(context.Project, manual);

        [ZAction("round.lobbylock", "Lock the lobby", "Lobiyi kilitle",
            Sentence = "Lock the lobby: {locked}", SentenceTr = "Lobiyi kilitle: {locked}",
            Help = "While the lobby is locked its countdown does not run and the round does not start. Undone when the round is over or this project goes away.",
            HelpTr = "Lobi kilitliyken geri sayım işlemez ve raunt başlamaz. Raunt bitince ya da bu proje kaldırılınca geri alınır.",
            Keywords = "lobby lock wait lobi kilit")]
        public static void LockLobby(ZContext context, [ZParam("Locked", "Kilitli")] bool locked = true) => RoundControl.LobbyLock.Set(context.Project, locked);

        [ZAction("round.lobbytime", "Change the lobby countdown", "Lobi geri sayımını değiştir",
            Sentence = "Set the lobby countdown to {seconds} seconds", SentenceTr = "Lobi geri sayımını {seconds} saniyeye ayarla",
            Help = "Only works in the lobby, before the round has started. The countdown still waits for at least two players.",
            HelpTr = "Sadece lobide, raunt başlamadan önce çalışır. Geri sayım yine en az iki oyuncu bekler.",
            Keywords = "lobby countdown timer wait lobi geri sayım")]
        public static void LobbyTime([ZParam("Seconds", "Saniye", Min = 0)] float seconds = 20f) => RoundControl.SetLobbyTime(seconds);

        private static RoundSummary.LeadingTeam? Winner(string choice)
        {
            switch ((choice ?? string.Empty).ToLowerInvariant())
            {
                case "facility": return RoundSummary.LeadingTeam.FacilityForces;
                case "chaos": return RoundSummary.LeadingTeam.ChaosInsurgency;
                case "anomalies": return RoundSummary.LeadingTeam.Anomalies;
                case "flamingos": return RoundSummary.LeadingTeam.Flamingos;
                case "draw": return RoundSummary.LeadingTeam.Draw;
                default: return null;
            }
        }
    }
}
