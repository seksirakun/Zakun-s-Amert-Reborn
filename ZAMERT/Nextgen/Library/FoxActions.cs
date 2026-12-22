using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp953;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Scp)]
    public static class FoxActions
    {
        [ZAction("scp953.disguise", "Disguise SCP-953", "SCP-953'ü kılığa sok",
            Sentence = "Make {players} look like {role}", SentenceTr = "{players}: {role} kılığına sok",
            Help = "Works on players who are SCP-953. Choose SCP-953 to show the real form. The result tells if at least one of them changed.",
            HelpTr = "SCP-953 olan oyuncularda çalışır. Gerçek hâlini göstermek için SCP-953'ü seç. Sonuç en az birinin değişip değişmediğini söyler.",
            Keywords = "scp 953 fox disguise reveal look tilki kılık göster")]
        public static bool Disguise(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Role", "Rol")] RoleTypeId role,
            [ZParam("Pay with essence", "Özle öde", Help = "On: only works when there is enough essence and the ability is ready.", HelpTr = "Açıksa sadece yeterli öz varken ve yetenek hazırken çalışır.")] bool pay = false)
        {
            bool any = false;
            foreach (Player player in players.Where(x => x != null).ToList())
                any |= Foxes.Disguise(player, role, pay);
            return any;
        }

        [ZMember("Essence of SCP-953, 0 to 100. It pays for its disguises and for bewitching. 0 for everybody else.", "SCP-953'ün özü, 0 ile 100 arası. Kılıklarını ve büyülemesini bununla öder. Diğer herkeste 0.", Setter = nameof(SetEssence))]
        public static float Essence(Player player) => StatOf(player)?.CurValue ?? 0f;

        public static void SetEssence(Player player, float value)
        {
            EssenceStat stat = StatOf(player);
            if (stat != null && !float.IsNaN(value))
                stat.CurValue = Mathf.Clamp(value, 0f, stat.MaxValue);
        }

        [ZMember("The role the player looks like. Different from the real role only for a disguised SCP-953.", "Oyuncunun göründüğü rol. Sadece kılık değiştirmiş SCP-953'te gerçek rolden farklıdır.")]
        public static RoleTypeId LooksLike(Player player) => Foxes.LookOf(player);

        private static EssenceStat StatOf(Player player)
        {
            return player != null && !player.IsDestroyed && player.RoleBase is Scp953Role && player.ReferenceHub.playerStats.TryGetModule(out EssenceStat stat) ? stat : null;
        }
    }
}
