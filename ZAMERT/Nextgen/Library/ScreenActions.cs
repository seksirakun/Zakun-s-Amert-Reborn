using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Hints;
using LabApi.Features.Wrappers;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Screen)]
    public static class ScreenActions
    {
        private const string Aligns = "left=Left=Sol|center=Center=Orta|right=Right=Sağ";
        private const string Colors = "green=Green=Yeşil|red=Red=Kırmızı|yellow=Yellow=Sarı|cyan=Cyan=Turkuaz|blue=Blue=Mavi|magenta=Magenta=Mor|white=White=Beyaz|grey=Grey=Gri";

        private const int MaxText = 4000;

        private static IEnumerable<Player> Present(List<Player> players) => players == null ? Enumerable.Empty<Player>() : players.Where(x => x != null && !x.IsDestroyed && !x.IsHost).ToList();

        private static Hud Engine(ZContext context)
        {
            Hud hud = Hud.Instance;
            if (hud == null)
                context.Report(ZText.Pick("The screen texts are not running.", "Ekran yazıları çalışmıyor."));
            return hud;
        }

        private static void CheckHud(ZContext context, bool found, string id)
        {
            if (!found)
                context.Report(ZText.Pick(ZText.F("This project has no HUD element called '{0}'.", id), ZText.FTr("Bu projede '{0}' adında bir HUD öğesi yok.", id)));
        }

        private static void Send(string block, Action send)
        {
            try
            {
                send();
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = block }, error);
            }
        }

        [ZAction("screen.hint", "Show a hint", "İpucu göster",
            Sentence = "Show {players} the hint {text} for {seconds} seconds", SentenceTr = "{players}: {text} ipucunu {seconds} saniye göster",
            Help = "Without a HUD a new hint replaces the one before it. Next to a HUD the newest three are shown under each other.",
            HelpTr = "HUD yoksa yeni ipucu öncekinin yerine geçer. HUD varken en yeni üç ipucu alt alta görünür.",
            Keywords = "message text screen mesaj yazı ekran")]
        public static void Hint(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("Seconds", "Saniye", Min = 0.1)] float seconds = 5f)
        {
            foreach (Player player in Present(players))
                ZScreen.Hint(player, text, seconds);
        }

        [ZAction("screen.keyhint", "Show a hint with the player's own key", "Oyuncunun kendi tuşuyla ipucu göster",
            Sentence = "Show {players} the hint {text} with the key of {entry}", SentenceTr = "{players}: {entry} tuşuyla {text} ipucunu göster",
            Help = "[key] in the text becomes the key this player has chosen for the menu entry, so the hint is right for everybody. The HUD steps aside while the hint is on the screen.",
            HelpTr = "Yazıdaki [key], oyuncunun bu menü öğesi için seçtiği tuş olur; böylece ipucu herkes için doğru olur. İpucu ekrandayken HUD kenara çekilir.",
            Keywords = "key bind press button hint message tuş ipucu mesaj")]
        public static void KeyHint(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı", Picker = "multiline", Default = "[key]")] string text,
            [ZParam("Key", "Tuş", Picker = "menuentry")] string entry,
            [ZParam("Seconds", "Saniye", Min = 0.1)] float seconds = 5f)
        {
            int? setting = ZMenus.SettingIdOf(context.Project, entry);
            if (setting == null)
            {
                context.Report(ZText.Pick(ZText.F("The key '{0}' is not in the settings menu now.", entry), ZText.FTr("'{0}' tuşu şu an ayar menüsünde yok.", entry)));
                return;
            }

            string shown = HudLayout.Clean(text, MaxText).Replace("{", "(").Replace("}", ")");
            shown = Regex.Replace(shown, @"\[key\]", "{0}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            seconds = float.IsNaN(seconds) ? 5f : Mathf.Clamp(seconds, 0.1f, 3600f);
            foreach (Player player in Present(players))
                Send("screen.keyhint", () => player.ReferenceHub.hints.Show(new TextHint(shown, new HintParameter[] { new SSKeybindHintParameter(setting.Value) }, null, seconds)));
        }

        [ZAction("screen.broadcast", "Show an announcement", "Duyuru göster",
            Sentence = "Announce {text} to {players} for {seconds} seconds", SentenceTr = "{players}: {text} duyurusunu {seconds} saniye göster",
            Help = "The big message at the top of the screen. Turn on 'Replace earlier ones' to remove the announcements still on the screen.",
            HelpTr = "Ekranın üstündeki büyük mesaj. Ekranda duran duyuruları kaldırmak için 'Öncekileri sil' seçeneğini aç.",
            Keywords = "broadcast message bc yayın mesaj")]
        public static void Broadcast(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("Seconds", "Saniye", Min = 1, Max = 600)] float seconds = 5f,
            [ZParam("Replace earlier ones", "Öncekileri sil")] bool replace = true)
        {
            if (string.IsNullOrEmpty(text))
                return;

            ushort duration = (ushort)Mathf.RoundToInt(float.IsNaN(seconds) ? 5f : Mathf.Clamp(seconds, 1f, 600f));
            string shown = HudLayout.Clean(text, MaxText);
            foreach (Player player in Present(players))
                Send("screen.broadcast", () => player.SendBroadcast(shown, duration, global::Broadcast.BroadcastFlags.Normal, replace));
        }

        [ZAction("screen.clearbroadcast", "Remove announcements", "Duyuruları kaldır",
            Sentence = "Remove the announcements of {players}", SentenceTr = "{players}: duyurularını kaldır",
            Help = "Removes every announcement that is still on the screen.", HelpTr = "Ekranda kalan bütün duyuruları kaldırır.",
            Keywords = "broadcast clear bc yayın temizle")]
        public static void ClearBroadcast([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in Present(players))
                Send("screen.clearbroadcast", player.ClearBroadcasts);
        }

        [ZAction("screen.console", "Write to the player console", "Oyuncunun konsoluna yaz",
            Sentence = "Write {text} to the console of {players}", SentenceTr = "{players}: konsoluna {text} yaz",
            Help = "The player opens the console with the key below Escape.",
            HelpTr = "Oyuncu konsolu Escape'in altındaki tuşla açar.",
            Keywords = "console message log konsol mesaj")]
        public static void Console(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("Color", "Renk", Choices = Colors, Default = "green")] string color = "green")
        {
            if (string.IsNullOrEmpty(text))
                return;

            string chosen = (color ?? string.Empty).Trim().ToLowerInvariant();
            if (!Colors.Split('|').Any(x => x.StartsWith(chosen + "=", StringComparison.Ordinal)))
                chosen = "green";

            string shown = HudLayout.Clean(text, MaxText);
            foreach (Player player in Present(players))
                Send("screen.console", () => player.SendConsoleMessage(shown, chosen));
        }

        [ZAction("screen.showhud", "Show a HUD element", "HUD öğesini göster",
            Sentence = "Show the HUD {hud} to {players}", SentenceTr = "{players}: {hud} HUD öğesini göster",
            Help = "Shows an element made in the HUD list of the project. It stays until you hide it. Its 'Visible when' condition still applies.",
            HelpTr = "Projenin HUD listesinde yaptığın öğeyi gösterir. Sen gizleyene kadar kalır. 'Ne zaman görünür' koşulu yine geçerlidir.",
            Keywords = "hud screen text ekran yazı")]
        public static void ShowHud(
            ZContext context,
            [ZParam("HUD element", "HUD öğesi", Picker = "hud")] string hud,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            Hud engine = Engine(context);
            if (engine != null)
                CheckHud(context, engine.ShowElement(context.Project, hud, players, true), hud);
        }

        [ZAction("screen.hidehud", "Hide a HUD element", "HUD öğesini gizle",
            Sentence = "Hide the HUD {hud} from {players}", SentenceTr = "{players}: {hud} HUD öğesini gizle",
            Help = "Also hides elements that are set to be always on.", HelpTr = "Her zaman açık olarak ayarlanmış öğeleri de gizler.",
            Keywords = "hud screen text ekran yazı")]
        public static void HideHud(
            ZContext context,
            [ZParam("HUD element", "HUD öğesi", Picker = "hud")] string hud,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            Hud engine = Engine(context);
            if (engine != null)
                CheckHud(context, engine.ShowElement(context.Project, hud, players, false), hud);
        }

        [ZAction("screen.hudtext", "Change the text of a HUD element", "HUD öğesinin yazısını değiştir",
            Sentence = "Change the text of the HUD {hud} for {players} to {text}", SentenceTr = "{hud} HUD öğesinin yazısını {players} için {text} yap",
            Help = "The text is worked out now and stays as it is until the project stops. Leave it empty to get the original text back.",
            HelpTr = "Yazı şimdi hesaplanır ve proje duruncaya kadar öyle kalır. Boş bırakırsan ilk yazı geri gelir.",
            Keywords = "hud screen text set ekran yazı")]
        public static void SetHudText(
            ZContext context,
            [ZParam("HUD element", "HUD öğesi", Picker = "hud")] string hud,
            [ZParam("Text", "Yazı", Picker = "multiline", Optional = true)] string text,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            Hud engine = Engine(context);
            if (engine != null)
                CheckHud(context, engine.SetElementText(context.Project, hud, players, text), hud);
        }

        [ZAction("screen.showtext", "Show a text on the screen", "Ekranda yazı göster",
            Sentence = "Show {text} to {players} at height {height}", SentenceTr = "{players}: {text} yazısını {height} yüksekliğinde göster",
            Help = "A text without a HUD element. Showing another one with the same name replaces it, and an empty text removes it.",
            HelpTr = "HUD öğesi olmadan yazı. Aynı adla yeni bir yazı göstermek eskisinin yerine geçer, boş yazı onu kaldırır.",
            Keywords = "hud text screen temporary ekran yazı geçici")]
        public static void ShowText(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("Height", "Yükseklik", Min = 0, Max = 100, Help = "0 is the bottom of the screen, 100 the top. The text hangs down from there.", HelpTr = "0 ekranın altı, 100 üstüdür. Yazı bu çizgiden aşağı doğru yazılır.")] float height = 50f,
            [ZParam("Alignment", "Hizalama", Choices = Aligns, Default = "center")] string align = "center",
            [ZParam("Size", "Boyut", Min = 6, Max = 120)] int size = 24,
            [ZParam("Seconds", "Saniye", Min = 0, Help = "0 keeps the text until you remove it.", HelpTr = "0 olursa yazı sen kaldırana kadar kalır.")] float seconds = 5f,
            [ZParam("Name", "Ad", Default = "text", Help = "Use it to replace or remove the text later.", HelpTr = "Yazıyı sonra değiştirmek ya da kaldırmak için kullan.")] string name = "text")
        {
            Engine(context)?.ShowText(context.Project, name, players, text, height, align, size, seconds);
        }

        [ZAction("screen.removetext", "Remove a text from the screen", "Ekrandaki yazıyı kaldır",
            Sentence = "Remove the text {name} from {players}", SentenceTr = "{players}: {name} yazısını kaldır",
            Help = "Works for texts and countdowns shown by this project. A countdown that is removed never sends its signal.",
            HelpTr = "Bu projenin gösterdiği yazılar ve geri sayımlar için çalışır. Kaldırılan geri sayım sinyalini göndermez.",
            Keywords = "hud text countdown ekran yazı geri sayım")]
        public static void RemoveText(
            ZContext context,
            [ZParam("Name", "Ad", Default = "text")] string name,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            Engine(context)?.RemoveText(context.Project, name, players);
        }

        [ZAction("screen.countdown", "Start a countdown", "Geri sayım başlat",
            Sentence = "Count down {seconds} seconds for {players}", SentenceTr = "{players} için {seconds} saniye geri say",
            Help = "Shows the time that is left and sends the signal once at 0. Starting one with the same name replaces it.",
            HelpTr = "Kalan süreyi gösterir ve 0 olunca sinyali bir kez gönderir. Aynı adla başlatmak eskisinin yerine geçer.",
            Keywords = "timer clock time sayaç zaman süre")]
        public static void StartCountdown(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Seconds", "Saniye", Min = 1)] float seconds = 10f,
            [ZParam("Text", "Yazı", Default = "[time]", Help = "[time] becomes the time that is left, such as 12 or 1:05. For example: Warhead in [time].", HelpTr = "[time] kalan süre olur, örneğin 12 ya da 1:05. Örnek: Warhead [time] sonra.")] string text = "[time]",
            [ZParam("Signal at the end", "Sonunda sinyal", Picker = "signal", Optional = true)] string signal = null,
            [ZParam("Height", "Yükseklik", Min = 0, Max = 100)] float height = 85f,
            [ZParam("Alignment", "Hizalama", Choices = Aligns, Default = "center")] string align = "center",
            [ZParam("Size", "Boyut", Min = 6, Max = 120)] int size = 36,
            [ZParam("Name", "Ad", Default = "countdown", Help = "Use it to remove the countdown before it ends.", HelpTr = "Geri sayımı bitmeden kaldırmak için kullan.")] string name = "countdown")
        {
            Engine(context)?.StartCountdown(context.Project, name, players, text, seconds, height, align, size, signal);
        }
    }
}
