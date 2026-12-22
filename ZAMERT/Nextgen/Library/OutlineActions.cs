using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Effects)]
    public static class OutlineActions
    {
        private const string WhoHelp = "Empty means everybody. Nobody sees the outline around themselves.";
        private const string WhoHelpTr = "Boşsa herkes. Kimse kendi çevresindeki çizgiyi görmez.";
        private const string NameHelp = "A new outline with the same name takes the place of the old one.";
        private const string NameHelpTr = "Aynı adlı yeni çizgi eskisinin yerine geçer.";
        private const string StayHelp = "0 keeps it until you remove it.";
        private const string StayHelpTr = "0 olursa sen kaldırana kadar kalır.";

        [ZAction("outline.player", "Outline players", "Oyuncuların çevresini çiz",
            Sentence = "Draw a {color} line around {players}", SentenceTr = "{players}: çevrelerine {color} çizgi çiz",
            Help = "A coloured line around the body, if you like also visible through walls. It stays when the player changes role.",
            HelpTr = "Vücudun çevresinde renkli bir çizgi; istersen duvarların arkasından da görünür. Oyuncu rol değiştirince de kalır.",
            Keywords = "outline glow highlight wallhack esp mark player parla çerçeve işaretle duvar")]
        public static void OutlinePlayers(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Color", "Renk", Default = "#FFB640")] Color? color = null,
            [ZParam("Seconds", "Saniye", Min = 0, Help = StayHelp, HelpTr = StayHelpTr)] float seconds = 10f,
            [ZParam("Through walls", "Duvarların arkasından")] bool throughWalls = false,
            [ZParam("Who sees it", "Kim görsün", Optional = true, Help = WhoHelp, HelpTr = WhoHelpTr)] List<Player> viewers = null,
            [ZParam("Thickness", "Kalınlık", Min = 0.5, Max = 20)] float thickness = 3f,
            [ZParam("Fill the body", "Vücudu doldur")] bool fill = false,
            [ZParam("Name", "Ad", Default = "outline", Help = NameHelp, HelpTr = NameHelpTr)] string name = "outline")
        {
            Outlines engine = Outlines.Instance;
            foreach (Player player in players.Where(x => x != null && !x.IsDestroyed && !x.IsHost).Distinct().ToList())
                engine?.Add(context.Project, name, player, null, viewers == null || viewers.Count == 0 ? null : viewers.ToList(), color ?? PanelLook.DefaultAccent, seconds, throughWalls, thickness, fill);
        }

        [ZAction("outline.pickup", "Outline an item on the ground", "Yerdeki eşyanın çevresini çiz",
            Sentence = "Draw a {color} line around {pickup}", SentenceTr = "{pickup}: çevresine {color} çizgi çiz",
            Help = "A coloured line around an item that lies on the ground, if you like also visible through walls. It goes away when somebody takes the item.",
            HelpTr = "Yerde duran eşyanın çevresinde renkli bir çizgi; istersen duvarların arkasından da görünür. Biri eşyayı alınca kaybolur.",
            Keywords = "outline glow highlight mark item pickup loot parla çerçeve işaretle eşya")]
        public static void OutlinePickup(
            ZContext context,
            [ZParam("Item on the ground", "Yerdeki eşya")] Pickup pickup,
            [ZParam("Color", "Renk", Default = "#FFB640")] Color? color = null,
            [ZParam("Seconds", "Saniye", Min = 0, Help = StayHelp, HelpTr = StayHelpTr)] float seconds = 0f,
            [ZParam("Through walls", "Duvarların arkasından")] bool throughWalls = false,
            [ZParam("Who sees it", "Kim görsün", Optional = true, Help = WhoHelp, HelpTr = WhoHelpTr)] List<Player> viewers = null,
            [ZParam("Thickness", "Kalınlık", Min = 0.5, Max = 20)] float thickness = 3f,
            [ZParam("Fill the item", "Eşyayı doldur")] bool fill = false,
            [ZParam("Name", "Ad", Default = "outline", Help = NameHelp, HelpTr = NameHelpTr)] string name = "outline")
        {
            Outlines.Instance?.Add(context.Project, name, null, pickup, viewers == null || viewers.Count == 0 ? null : viewers.ToList(), color ?? PanelLook.DefaultAccent, seconds, throughWalls, thickness, fill);
        }

        [ZAction("outline.remove", "Remove outlines", "Çizgiyi kaldır",
            Sentence = "Remove the line around {players}", SentenceTr = "{players}: çevrelerindeki çizgiyi kaldır",
            Help = "Only outlines of this project. An empty name removes all of them. Give an item on the ground to clear that one too.",
            HelpTr = "Sadece bu projenin çizgileri. Boş ad hepsini kaldırır. Yerdeki bir eşya verirsen onun çizgisi de gider.",
            Keywords = "outline glow highlight clear parla çerçeve sil")]
        public static void RemoveOutline(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player", Optional = true)] List<Player> players,
            [ZParam("Name", "Ad", Optional = true)] string name = null,
            [ZParam("Item on the ground", "Yerdeki eşya", Optional = true)] Pickup pickup = null)
        {
            foreach (Player player in (players ?? new List<Player>()).Where(x => x != null).ToList())
                Outlines.Instance?.Remove(context.Project, name, player, null);
            if (pickup != null)
                Outlines.Instance?.Remove(context.Project, name, null, pickup);
        }

        [ZMember("Yes while this project draws a line around the player.", "Bu proje oyuncunun çevresine çizgi çiziyorsa evet.")]
        public static bool HasOutline(ZContext context, Player player) => Outlines.Instance != null && context != null && Outlines.Instance.Has(context.Project, player);
    }
}
