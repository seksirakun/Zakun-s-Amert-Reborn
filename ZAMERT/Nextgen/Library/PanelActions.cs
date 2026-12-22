using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LabApi.Features.Wrappers;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Panel)]
    public static class PanelActions
    {
        private const string Places = "topleft=Top left=Sol üst|top=Top=Üst|topright=Top right=Sağ üst|left=Left=Sol|center=Middle=Orta|right=Right=Sağ|bottomleft=Bottom left=Sol alt|bottom=Bottom=Alt|bottomright=Bottom right=Sağ alt";
        private const string NameHelp = "Use it to change or remove the panel later. A new panel with the same name takes its place.";
        private const string NameHelpTr = "Paneli sonra değiştirmek ya da kaldırmak için kullan. Aynı adlı yeni panel eskisinin yerine geçer.";
        private const string StayHelp = "0 keeps it until you remove it.";
        private const string StayHelpTr = "0 olursa sen kaldırana kadar kalır.";

        private static Panels Engine(ZContext context)
        {
            Panels panels = Panels.Instance;
            if (panels == null)
                context.Report(ZText.Pick("The screen panels are not running.", "Ekran panelleri çalışmıyor."));
            return panels;
        }

        private static float Size(float value) => float.IsNaN(value) ? 24f : Mathf.Clamp(value, 6f, 200f);

        private static float Width(float value) => float.IsNaN(value) ? 420f : Mathf.Clamp(value, 60f, 1800f);

        [ZAction("panel.show", "Show a panel", "Panel göster",
            Sentence = "Show {players} a panel: {title} {text}", SentenceTr = "{players}: panel göster: {title} {text}",
            Help = "A box with a title and a text. Panels at the same place are stacked under each other. Players can turn these panels off in the game settings.",
            HelpTr = "Başlığı ve yazısı olan bir kutu. Aynı yerdeki paneller alt alta dizilir. Oyuncular bu panelleri oyun ayarlarından kapatabilir.",
            Keywords = "panel box window screen ui display kutu pencere ekran")]
        public static void Show(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Title", "Başlık", Optional = true)] string title,
            [ZParam("Text", "Yazı", Picker = "multiline", Optional = true)] string text,
            [ZParam("Place", "Yer", Choices = Places, Default = "topright")] string place = "topright",
            [ZParam("Seconds", "Saniye", Min = 0, Help = StayHelp, HelpTr = StayHelpTr)] float seconds = 10f,
            [ZParam("Color", "Renk", Default = "#FFB640")] Color? color = null,
            [ZParam("Letter size", "Yazı boyutu", Min = 6, Max = 200)] float size = 24f,
            [ZParam("Width", "Genişlik", Min = 60, Max = 1800, Help = "On a screen of 1920 by 1080.", HelpTr = "1920'ye 1080 ekrana göre.")] float width = 420f,
            [ZParam("Name", "Ad", Default = "panel", Help = NameHelp, HelpTr = NameHelpTr)] string name = "panel")
        {
            Engine(context)?.Show(context.Project, name, players, () => new PanelLook
            {
                Kind = PanelKind.Box, Title = title ?? string.Empty, Text = text ?? string.Empty, Place = Panels.PlaceOf(place, "topright"),
                Accent = color ?? PanelLook.DefaultAccent, Size = Size(size), Width = Width(width),
            }, seconds);
        }

        [ZAction("panel.table", "Show a table", "Tablo göster",
            Sentence = "Show {players} the table {title} with the rows {rows}", SentenceTr = "{players}: {title} tablosunu şu satırlarla göster: {rows}",
            Help = "Every line is a row. Put | between the columns, for example: Kills | 12.",
            HelpTr = "Her satır tablonun bir satırıdır. Sütunların arasına | koy, örneğin: Leş | 12.",
            Keywords = "panel table list rows columns score tablo liste satır sütun")]
        public static void Table(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Title", "Başlık", Optional = true)] string title,
            [ZParam("Rows", "Satırlar", Picker = "multiline")] string rows,
            [ZParam("Place", "Yer", Choices = Places, Default = "topright")] string place = "topright",
            [ZParam("Seconds", "Saniye", Min = 0, Help = StayHelp, HelpTr = StayHelpTr)] float seconds = 10f,
            [ZParam("Color", "Renk", Default = "#FFB640")] Color? color = null,
            [ZParam("Letter size", "Yazı boyutu", Min = 6, Max = 200)] float size = 22f,
            [ZParam("Width", "Genişlik", Min = 60, Max = 1800, Help = "On a screen of 1920 by 1080.", HelpTr = "1920'ye 1080 ekrana göre.")] float width = 420f,
            [ZParam("Name", "Ad", Default = "table", Help = NameHelp, HelpTr = NameHelpTr)] string name = "table")
        {
            Engine(context)?.Show(context.Project, name, players, () => new PanelLook
            {
                Kind = PanelKind.Table, Title = title ?? string.Empty, Rows = PanelLook.ReadRows(rows, Panels.MaxRows), Place = Panels.PlaceOf(place, "topright"),
                Accent = color ?? PanelLook.DefaultAccent, Size = Size(size), Width = Width(width),
            }, seconds);
        }

        [ZAction("panel.ranking", "Show a ranking", "Sıralama göster",
            Sentence = "Show {players} the ranking of {who} by {variable}", SentenceTr = "{players}: {who} için {variable} sıralamasını göster",
            Help = "Sorts players by a variable that is separate for every player, the highest first. It keeps itself up to date while it is on the screen.",
            HelpTr = "Oyuncuları, oyuncu başına ayrı olan bir değişkene göre en yüksekten başlayarak sıralar. Ekranda durduğu sürece kendini günceller.",
            Keywords = "ranking leaderboard scoreboard top score points sıralama skor puan lider tablo")]
        public static void Ranking(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "everyone")] List<Player> players,
            [ZParam("Who is ranked", "Kimler sıralansın", Default = "everyone")] List<Player> who,
            [ZParam("Variable", "Değişken", Picker = "variable")] string variable,
            [ZParam("Title", "Başlık", Optional = true)] string title = null,
            [ZParam("How many", "Kaç kişi", Min = 1, Max = 20)] int count = 5,
            [ZParam("Place", "Yer", Choices = Places, Default = "topleft")] string place = "topleft",
            [ZParam("Seconds", "Saniye", Min = 0, Help = StayHelp, HelpTr = StayHelpTr)] float seconds = 0f,
            [ZParam("Color", "Renk", Default = "#FFB640")] Color? color = null,
            [ZParam("Name", "Ad", Default = "ranking", Help = NameHelp, HelpTr = NameHelpTr)] string name = "ranking")
        {
            ZProject project = context.Project;
            ZScriptInstance script = context.Script;
            ZVariableDef found = script?.Def.Variables.FirstOrDefault(x => ZNames.Same(x.Name, variable)) ?? project.Bundle.Variables.FirstOrDefault(x => ZNames.Same(x.Name, variable));
            if (found == null || !found.PerPlayer)
            {
                context.Report(ZText.Pick(ZText.F("The ranking needs a variable that is separate for every player. '{0}' is not one.", variable),
                    ZText.FTr("Sıralama için oyuncu başına ayrı bir değişken gerekir. '{0}' öyle değil.", variable)));
                return;
            }

            List<Player> ranked = who?.Where(x => x != null).Distinct().ToList() ?? new List<Player>();
            count = Mathf.Clamp(count, 1, 20);
            Engine(context)?.Show(project, name, players, () => new PanelLook
            {
                Kind = PanelKind.Table, Title = title ?? string.Empty, Place = Panels.PlaceOf(place, "topleft"), Accent = color ?? PanelLook.DefaultAccent, Size = 22f, Width = 380f,
            }, seconds, 0f, 0f, (_, look) => look.Rows = Ranked(project, script, found, ranked, count));
        }

        private static List<string[]> Ranked(ZProject project, ZScriptInstance script, ZVariableDef variable, List<Player> players, int count)
        {
            return players.Where(x => !x.IsDestroyed)
                .Select(x => new KeyValuePair<Player, object>(x, project.Variables.Read(variable, script, x)))
                .OrderByDescending(x => ZValues.ToNumber(x.Value)).Take(count)
                .Select((x, i) => new[] { (i + 1).ToString(CultureInfo.InvariantCulture) + ". " + ZValues.ToText(x.Key), ZValues.ToText(x.Value) }).ToList();
        }

        [ZAction("panel.bar", "Show a bar", "Çubuk göster",
            Sentence = "Show {players} the bar {title} at {percent} percent", SentenceTr = "{players}: {title} çubuğunu yüzde {percent} dolu göster",
            Help = "A bar that is as full as you say. Change it later with 'Set a bar'.",
            HelpTr = "Söylediğin kadar dolu bir çubuk. Sonra 'Çubuğu ayarla' ile değiştir.",
            Keywords = "panel bar progress health percent çubuk ilerleme yüzde can")]
        public static void Bar(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Title", "Başlık")] string title,
            [ZParam("Percent", "Yüzde", Min = 0, Max = 100)] float percent = 50f,
            [ZParam("Place", "Yer", Choices = Places, Default = "bottom")] string place = "bottom",
            [ZParam("Seconds", "Saniye", Min = 0, Help = StayHelp, HelpTr = StayHelpTr)] float seconds = 0f,
            [ZParam("Color", "Renk", Default = "#4CC2FF")] Color? color = null,
            [ZParam("Letter size", "Yazı boyutu", Min = 6, Max = 200)] float size = 22f,
            [ZParam("Width", "Genişlik", Min = 60, Max = 1800, Help = "On a screen of 1920 by 1080.", HelpTr = "1920'ye 1080 ekrana göre.")] float width = 480f,
            [ZParam("Name", "Ad", Default = "bar", Help = NameHelp, HelpTr = NameHelpTr)] string name = "bar")
        {
            Engine(context)?.Show(context.Project, name, players, () => BarLook(title, percent, place, color, size, width), seconds);
        }

        [ZAction("panel.fillbar", "Fill a bar over time", "Çubuğu zamanla doldur",
            Sentence = "Fill the bar {title} of {players} in {seconds} seconds", SentenceTr = "{players}: {title} çubuğunu {seconds} saniyede doldur",
            Help = "The bar moves by itself, goes away at the end and sends the signal once. Remove it before the end and the signal is never sent. [time] in the title becomes the time that is left.",
            HelpTr = "Çubuk kendiliğinden ilerler, sonunda kaybolur ve sinyali bir kez gönderir. Bitmeden kaldırırsan sinyal gönderilmez. Başlıktaki [time] kalan süre olur.",
            Keywords = "panel bar progress loading timer capture channel çubuk ilerleme yükleme süre")]
        public static void FillBar(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Title", "Başlık")] string title,
            [ZParam("Seconds", "Saniye", Min = 0.1)] float seconds = 5f,
            [ZParam("Signal at the end", "Sonunda sinyal", Picker = "signal", Optional = true)] string signal = null,
            [ZParam("From percent", "Başlangıç yüzdesi", Min = 0, Max = 100)] float from = 0f,
            [ZParam("To percent", "Bitiş yüzdesi", Min = 0, Max = 100)] float to = 100f,
            [ZParam("Place", "Yer", Choices = Places, Default = "bottom")] string place = "bottom",
            [ZParam("Color", "Renk", Default = "#4CC2FF")] Color? color = null,
            [ZParam("Letter size", "Yazı boyutu", Min = 6, Max = 200)] float size = 22f,
            [ZParam("Width", "Genişlik", Min = 60, Max = 1800, Help = "On a screen of 1920 by 1080.", HelpTr = "1920'ye 1080 ekrana göre.")] float width = 480f,
            [ZParam("Name", "Ad", Default = "bar", Help = NameHelp, HelpTr = NameHelpTr)] string name = "bar")
        {
            Engine(context)?.StartProgress(context.Project, name, players, () => BarLook(title, from, place, color, size, width), seconds, from, to, signal);
        }

        private static PanelLook BarLook(string title, float percent, string place, Color? color, float size, float width) => new PanelLook
        {
            Kind = PanelKind.Bar, Title = title ?? string.Empty, Value = percent, Place = Panels.PlaceOf(place, "bottom"),
            Accent = color ?? new Color(0.3f, 0.76f, 1f, 1f), Size = Size(size), Width = Width(width),
        };

        [ZAction("panel.setbar", "Set a bar", "Çubuğu ayarla",
            Sentence = "Set the bar {name} of {players} to {percent} percent", SentenceTr = "{players}: {name} çubuğunu yüzde {percent} yap",
            Help = "Works on a bar that is on the screen. An empty title leaves the title as it is.",
            HelpTr = "Ekranda duran çubukta çalışır. Boş başlık, başlığı olduğu gibi bırakır.",
            Keywords = "panel bar progress change percent çubuk değiştir yüzde")]
        public static void SetBar(
            ZContext context,
            [ZParam("Name", "Ad", Default = "bar")] string name,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Percent", "Yüzde", Min = 0, Max = 100)] float percent,
            [ZParam("Title", "Başlık", Optional = true)] string title = null)
        {
            Engine(context)?.Change(context.Project, name, players, look =>
            {
                look.Value = percent;
                if (!string.IsNullOrEmpty(title))
                    look.Title = title;
            });
        }

        [ZAction("panel.settext", "Change a panel", "Paneli değiştir",
            Sentence = "Change the text of the panel {name} of {players} to {text}", SentenceTr = "{players}: {name} panelinin yazısını {text} yap",
            Help = "Works on a panel or table that is on the screen. An empty title leaves the title as it is.",
            HelpTr = "Ekranda duran panel ya da tabloda çalışır. Boş başlık, başlığı olduğu gibi bırakır.",
            Keywords = "panel text change update yazı değiştir güncelle")]
        public static void SetText(
            ZContext context,
            [ZParam("Name", "Ad", Default = "panel")] string name,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı", Picker = "multiline", Optional = true)] string text,
            [ZParam("Title", "Başlık", Optional = true)] string title = null)
        {
            Engine(context)?.Change(context.Project, name, players, look =>
            {
                if (look.Kind == PanelKind.Table)
                    look.Rows = PanelLook.ReadRows(text, Panels.MaxRows);
                else
                    look.Text = text ?? string.Empty;
                if (!string.IsNullOrEmpty(title))
                    look.Title = title;
            });
        }

        [ZAction("panel.remove", "Remove a panel", "Paneli kaldır",
            Sentence = "Remove the panel {name} of {players}", SentenceTr = "{players}: {name} panelini kaldır",
            Help = "Works for panels, tables, bars, titles and fades of this project. An empty name removes all of them.",
            HelpTr = "Bu projenin panelleri, tabloları, çubukları, başlıkları ve karartmaları için çalışır. Boş ad hepsini kaldırır.",
            Keywords = "panel hide clear bar table gizle sil temizle çubuk tablo")]
        public static void Remove(
            ZContext context,
            [ZParam("Name", "Ad", Default = "panel", Optional = true)] string name,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            Engine(context)?.Remove(context.Project, name, players);
        }

        [ZAction("panel.notify", "Show a notification", "Bildirim göster",
            Sentence = "Notify {players}: {text}", SentenceTr = "{players}: bildirim: {text}",
            Help = "A small box that fades in and out. Several stand under each other, the oldest goes away when there are more than five.",
            HelpTr = "Belirip kaybolan küçük bir kutu. Birkaç tanesi alt alta durur, beşten fazla olunca en eskisi gider.",
            Keywords = "notification toast alert message bildirim uyarı mesaj")]
        public static void Notify(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("Title", "Başlık", Optional = true)] string title = null,
            [ZParam("Seconds", "Saniye", Min = 0.5, Max = 600)] float seconds = 5f,
            [ZParam("Color", "Renk", Default = "#FFB640")] Color? color = null,
            [ZParam("Place", "Yer", Choices = Places, Default = "topright")] string place = "topright")
        {
            Engine(context)?.Notify(context.Project, players, () => new PanelLook
            {
                Kind = PanelKind.Box, Title = title ?? string.Empty, Text = text ?? string.Empty, Place = Panels.PlaceOf(place, "topright"),
                Accent = color ?? PanelLook.DefaultAccent, Size = 20f, Width = 380f,
            }, seconds);
        }

        [ZAction("panel.title", "Show a big title", "Büyük başlık göster",
            Sentence = "Show {players} the big title {title}", SentenceTr = "{players}: {title} büyük başlığını göster",
            Help = "Big letters in the upper middle of the screen that fade in and out, with a smaller line below.",
            HelpTr = "Ekranın üst ortasında belirip kaybolan büyük harfler ve altında daha küçük bir satır.",
            Keywords = "title headline big text intro chapter başlık büyük yazı giriş")]
        public static void Title(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Title", "Başlık")] string title,
            [ZParam("Line below", "Alt satır", Optional = true)] string text = null,
            [ZParam("Seconds", "Saniye", Min = 0.5)] float seconds = 4f,
            [ZParam("Color", "Renk", Default = "#FFFFFF")] Color? color = null,
            [ZParam("Letter size", "Yazı boyutu", Min = 6, Max = 200)] float size = 72f)
        {
            seconds = float.IsNaN(seconds) ? 4f : Mathf.Max(0.5f, seconds);
            Engine(context)?.Show(context.Project, "title", players, () => new PanelLook
            {
                Kind = PanelKind.Title, Place = "title", Title = title ?? string.Empty, Text = text ?? string.Empty, Accent = color ?? Color.white, Size = Size(size),
            }, seconds, Mathf.Min(0.4f, seconds / 4f), Mathf.Min(0.6f, seconds / 3f));
        }

        [ZAction("panel.fade", "Fade the screen", "Ekranı karart",
            Sentence = "Cover the screen of {players} with {color} for {stay} seconds", SentenceTr = "{players}: ekranını {stay} saniye {color} renkle kapla",
            Help = "The whole screen slowly turns into one colour and back. Useful when moving players. 0 seconds keeps it until 'Fade back'.",
            HelpTr = "Bütün ekran yavaşça tek renge döner ve geri gelir. Oyuncuları taşırken işe yarar. 0 saniye olursa 'Ekranı geri aç' bloğuna kadar kalır.",
            Keywords = "fade black screen blind cutscene transition karart siyah ekran geçiş")]
        public static void Fade(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Color", "Renk", Default = "#000000")] Color? color = null,
            [ZParam("Seconds to cover", "Kapanma süresi", Min = 0, Max = 60)] float cover = 0.5f,
            [ZParam("Seconds covered", "Kapalı kalma süresi", Min = 0)] float stay = 1f,
            [ZParam("Seconds to come back", "Açılma süresi", Min = 0, Max = 60)] float back = 0.5f)
        {
            cover = float.IsNaN(cover) ? 0.5f : Mathf.Clamp(cover, 0f, 60f);
            back = float.IsNaN(back) ? 0.5f : Mathf.Clamp(back, 0f, 60f);
            stay = float.IsNaN(stay) ? 1f : Mathf.Max(0f, stay);
            Engine(context)?.Show(context.Project, "fade", players, () => new PanelLook { Kind = PanelKind.Fade, Place = "fade", Accent = color ?? Color.black, Opacity = cover > 0f ? 0f : 1f },
                stay > 0f ? cover + stay + back : 0f, cover, stay > 0f ? back : 0f);
        }

        [ZAction("panel.fadeback", "Fade back", "Ekranı geri aç",
            Sentence = "Uncover the screen of {players} in {seconds} seconds", SentenceTr = "{players}: ekranını {seconds} saniyede geri aç",
            Help = "Ends a fade of this project.", HelpTr = "Bu projenin karartmasını bitirir.",
            Keywords = "fade black screen uncover karart aç ekran")]
        public static void FadeBack(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Seconds", "Saniye", Min = 0, Max = 60)] float seconds = 1f)
        {
            Engine(context)?.FadeBack(context.Project, players, seconds);
        }

        [ZAction("panel.cinema", "Cinema bars", "Sinema şeritleri",
            Sentence = "Turn the cinema bars of {players} {on}", SentenceTr = "{players}: sinema şeritlerini {on} yap",
            Help = "Two bars slide in at the top and the bottom of the screen, as in a film scene.",
            HelpTr = "Film sahnesindeki gibi ekranın üstünden ve altından iki şerit kayar.",
            Keywords = "cinema letterbox film cutscene bars sinema film sahne şerit")]
        public static void Cinema(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("On", "Açık", Default = "true")] bool on = true,
            [ZParam("Color", "Renk", Default = "#000000")] Color? color = null,
            [ZParam("Seconds to slide", "Kayma süresi", Min = 0.05, Max = 30)] float seconds = 0.6f)
        {
            Engine(context)?.Cinema(context.Project, players, on, color ?? Color.black, seconds);
        }

        [ZMember("Yes while this project shows the player a panel, table or bar with this name.", "Bu proje oyuncuya bu adda bir panel, tablo ya da çubuk gösteriyorsa evet.")]
        public static bool HasPanel(ZContext context, Player player, string name) => Panels.Instance != null && context != null && Panels.Instance.Has(context.Project, name, player);
    }
}
