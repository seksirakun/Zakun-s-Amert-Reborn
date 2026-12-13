using System.Collections.Generic;
using GameCore;
using LabApi.Features.Wrappers;
using PlayerRoles;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Round)]
    public static class LobbyActions
    {
        [ZGlobal("inLobby", "Yes while the server waits for the round to start.", "Sunucu rauntun başlamasını beklerken evet.")]
        public static bool InLobby() => !Round.IsRoundStarted;

        [ZGlobal("lobbyTime", "Seconds left on the lobby countdown. -1 while it waits for more players, 0 once the round has started.",
            "Lobi geri sayımında kalan saniye. Daha fazla oyuncu beklenirken -1, raunt başladıktan sonra 0.")]
        public static float LobbyTime()
        {
            if (Round.IsRoundStarted)
                return 0f;
            short timer = RoundStart.singleton == null ? (short)-2 : RoundStart.singleton.Timer;
            return timer < 0 ? -1f : timer;
        }

        [ZGlobal("lobbyGuests", "The players who are in the lobby of your mod.", "Modunun lobisinde bulunan oyuncular.")]
        public static List<Player> LobbyGuests() => LobbyFeature.Instance?.Guests ?? new List<Player>();

        [ZAction("lobby.screen", "Show or hide the waiting screen", "Bekleme ekranını göster ya da gizle",
            Sentence = "Hide the waiting screen: {hidden}", SentenceTr = "Bekleme ekranını gizle: {hidden}",
            Help = "The game's own \"waiting for players\" screen. Hide it to show your own messages instead. It comes back by itself when this project goes away, and each new round starts with it shown, so hide it again at every start.",
            HelpTr = "Oyunun kendi \"oyuncular bekleniyor\" ekranı. Yerine kendi mesajlarını göstermek için gizle. Bu proje kaldırılınca kendiliğinden geri gelir; her yeni rauntta ekran yine açık başlar, bu yüzden her başlangıçta yeniden gizle.",
            Keywords = "lobby waiting screen ui hide lobi bekleme ekran gizle")]
        public static void Screen(ZContext context, [ZParam("Hidden", "Gizli")] bool hidden = true)
        {
            LobbyFeature.Instance?.SetScreenHidden(context.Project, hidden);
        }

        [ZAction("lobby.join", "Bring players into my lobby", "Oyuncuları kendi lobime al",
            Sentence = "Bring {players} into the lobby at {point} as {role}", SentenceTr = "{players}: {point} noktasındaki lobiye {role} olarak al",
            Help = "Only before the round starts. The players get the role, appear at the point and cannot be hurt. When the round starts they are handed back and get a role like everyone else, without you doing anything.",
            HelpTr = "Sadece raunt başlamadan önce çalışır. Oyuncular rolü alır, noktada belirir ve zarar görmez. Raunt başlayınca bir şey yapmana gerek kalmadan geri verilirler ve herkes gibi rol alırlar.",
            Keywords = "lobby waiting join teleport lobi bekleme al")]
        public static void Join(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Point", "Nokta", Picker = "point")] string point,
            [ZParam("Role", "Rol")] RoleTypeId role = RoleTypeId.Tutorial,
            [ZParam("Cannot be hurt", "Zarar görmesin")] bool godMode = true)
        {
            if (players == null)
                return;
            if (!ZPlaces.TryPoint(context.Project, point, out Vector3 position, out Quaternion rotation))
            {
                context.Report(ZText.Pick(ZText.F("There is no point called '{0}'.", point), ZText.FTr("'{0}' adında bir nokta yok.", point)));
                return;
            }

            if (role == RoleTypeId.None || role == RoleTypeId.Spectator)
                role = RoleTypeId.Tutorial;
            Vector3 ahead = rotation * Vector3.forward;
            float yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            foreach (Player player in players)
                LobbyFeature.Instance?.Join(context.Project, player, role, position, yaw, godMode);
        }

        [ZAction("lobby.release", "Give players back to the game", "Oyuncuları oyuna geri ver",
            Sentence = "Take {players} out of the lobby", SentenceTr = "{players}: lobiden çıkar",
            Help = "Takes players out of your lobby before the round starts: they have no role again, like players who just connected. At the start of the round this happens by itself.",
            HelpTr = "Oyuncuları raunt başlamadan lobinden çıkarır: yeni bağlanmış oyuncu gibi yine rolsüz kalırlar. Raunt başlarken bu kendiliğinden olur.",
            Keywords = "lobby leave release lobi çık")]
        public static void Release([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            if (players == null)
                return;
            foreach (Player player in players)
                LobbyFeature.Instance?.Release(player);
        }
    }
}
