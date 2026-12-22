using System;
using System.Collections.Generic;
using System.Linq;
using DisplayKit.Elements;
using DisplayKit.Interfaces;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using UnityEngine;
using UnityEngine.UIElements;
using ZamertNext.Features;

namespace ZamertNext.ServerTests
{
    public static class PanelsTests
    {
        private static ZProject Build(Test t, bool odd, Dictionary<string, ZBlockDef[]> scripts, IEnumerable<ZHudDef> huds, params ZVariableDef[] variables)
        {
            ZBundle bundle = new ZBundle { Kind = ZBundle.PackageKind };
            ZScriptDef script = new ZScriptDef { Id = "s1", Name = "script" };
            foreach (KeyValuePair<string, ZBlockDef[]> pair in scripts)
            {
                ZTriggerDef trigger = t.Trigger("Signal.Received", pair.Value);
                trigger.Args["Name"] = new ZArg(pair.Key);
                script.Triggers.Add(trigger);
            }

            bundle.Scripts.Add(script);
            if (huds != null)
                bundle.Huds.AddRange(huds);
            bundle.Variables.AddRange(variables);
            return t.Start(bundle, odd);
        }

        private static void Fire(ZProject project, string signal, Player player) => ZSignalEvent.Instance.Fire(x => x.Project == project && ZNames.Same(x.ArgText("Name"), signal), "signal", signal, "player", player);

        private static List<PanelLook> Looks(Player player) => Panels.Instance.LooksOf(player);

        private static PanelSheet Sheet(Player player, string place) => Panels.Instance.SheetsOf(player).TryGetValue(place, out PanelSheet sheet) ? sheet : null;

        private static IEnumerable<IDisplayElement> All(IDisplayElement element) => new[] { element }.Concat(element.Children.SelectMany(x => All(x)));

        private static List<string> Texts(PanelSheet sheet) => sheet?.Canvas == null ? new List<string>() : All(sheet.Canvas).OfType<DisplayText>().Select(x => x.Content).ToList();

        private static int Bytes(PanelSheet sheet)
        {
            using (NetworkWriterPooled writer = NetworkWriterPool.Get())
            {
                sheet.Canvas.InternalSerialize(writer, true);
                return writer.Position;
            }
        }

        [ZTest("panels.show")]
        public static IEnumerator<float> Show(Test t)
        {
            Player player = t.Dummy("viewer");
            Player other = t.Dummy("other");
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = Build(t, false, new Dictionary<string, ZBlockDef[]>
            {
                ["show"] = new[] { t.B("panel.show", "Players", "player", "Title", "Welcome", "Text", "Hello {player.DisplayName}", "Seconds", "0", "Place", "topleft", "Name", "a") },
                ["second"] = new[] { t.B("panel.show", "Players", "player", "Title", "Two", "Text", "below", "Seconds", "0", "Place", "topleft", "Name", "b") },
                ["text"] = new[] { t.B("panel.settext", "Name", "a", "Players", "player", "Text", "Bye"), Test.Store(t.B("var.set", "Target", "has", "Value", "player.HasPanel(\"a\")"), null) },
                ["remove"] = new[] { t.B("panel.remove", "Name", "a", "Players", "player") },
                ["short"] = new[] { t.B("panel.show", "Players", "player", "Title", "Short", "Seconds", "0.4", "Name", "c") },
            }, null, Test.Var("has", "bool"));

            Fire(project, "show", player);
            yield return Timing.WaitForSeconds(0.2f);
            PanelSheet sheet = Sheet(player, "topleft");
            t.True(sheet?.Canvas != null, "a canvas is made");
            t.True(Texts(sheet).Contains("Welcome") && Texts(sheet).Contains("Hello " + player.DisplayName), "title and text are on it: " + string.Join("|", Texts(sheet)));
            t.True(sheet?.Canvas != null && Bytes(sheet) > 100, "it can be written for the client");
            t.Equal(0, Looks(other).Count, "nobody else gets it");

            int builds = sheet.Builds;
            Fire(project, "text", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Texts(sheet).Contains("Bye") && sheet.Builds == builds, "a new text does not rebuild the canvas");
            t.Equal(true, Test.Value(project, "has"), "HasPanel sees it");

            Fire(project, "second", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(ReferenceEquals(Sheet(player, "topleft"), sheet) && sheet.Builds == builds + 1, "a second panel at the place shares the sheet");
            t.Equal(2, Looks(player).Count, "both are there");
            Fire(project, "remove", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Texts(sheet).Contains("Two") && !Texts(sheet).Contains("Bye"), "only the named one goes");

            Fire(project, "short", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(2, Looks(player).Count, "a short one comes");
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1, Looks(player).Count, "and goes by itself");
            t.Stop(project);
            t.True(Looks(player).Count == 0 && Panels.Instance.SheetsOf(player).Count == 0, "a stopped project leaves nothing");
        }

        [ZTest("panels.bars")]
        public static IEnumerator<float> Bars(Test t)
        {
            Player player = t.Dummy("viewer");
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = Build(t, false, new Dictionary<string, ZBlockDef[]>
            {
                ["bar"] = new[] { t.B("panel.bar", "Players", "player", "Title", "Power", "Percent", "25", "Name", "power") },
                ["set"] = new[] { t.B("panel.setbar", "Name", "power", "Players", "player", "Percent", "80", "Title", "More") },
                ["fill"] = new[] { t.B("panel.fillbar", "Players", "player", "Title", "Wait [time]", "Seconds", "1", "Signal", "done", "Name", "fill") },
                ["cancel"] = new[] { t.B("panel.remove", "Name", "fill", "Players", "player") },
                ["done"] = new[] { t.B("var.add", "Target", "count", "Amount", "1"), t.B("var.set", "Target", "who", "Value", "player") },
            }, null, Test.Var("count"), Test.Var("who", "Player"));

            Fire(project, "bar", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Texts(Sheet(player, "bottom")).Contains("25%"), "the bar tells its value");
            Fire(project, "set", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Texts(Sheet(player, "bottom")).Contains("80%") && Texts(Sheet(player, "bottom")).Contains("More"), "and changes");

            Fire(project, "fill", player);
            yield return Timing.WaitForSeconds(0.5f);
            float half = Looks(player).Last().Value;
            t.True(half > 20f && half < 80f, "the bar is on its way: " + half);
            t.True(Texts(Sheet(player, "bottom")).Contains("Wait 1"), "[time] is the time left: " + string.Join("|", Texts(Sheet(player, "bottom"))));
            yield return Timing.WaitForSeconds(0.8f);
            t.Equal(1d, Test.Value(project, "count"), "the signal comes once at the end");
            t.Equal(player, Test.Value(project, "who"), "with the player");
            t.Equal(1, Looks(player).Count, "the filled bar goes away");

            Fire(project, "fill", player);
            yield return Timing.WaitForSeconds(0.3f);
            Fire(project, "cancel", player);
            yield return Timing.WaitForSeconds(1f);
            t.Equal(1d, Test.Value(project, "count"), "a removed bar sends nothing");
        }

        [ZTest("panels.tables")]
        public static IEnumerator<float> Tables(Test t)
        {
            Player first = t.Dummy("Ayse");
            Player second = t.Dummy("Mehmet");
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = Build(t, false, new Dictionary<string, ZBlockDef[]>
            {
                ["table"] = new[] { t.B("panel.table", "Players", "player", "Title", "Stats", "Rows", "Kills | 3\nDeaths|1\n\nOne", "Place", "right", "Seconds", "0") },
                ["points"] = new[] { t.B("var.add", "Target", "points", "Amount", "5") },
                ["rank"] = new[] { t.B("panel.ranking", "Players", "player", "Who", "everyone", "Variable", "points", "Title", "Top", "Count", "2") },
            }, null, Test.Var("points", "number", null, true));

            Fire(project, "table", first);
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal("Stats|Kills|3|Deaths|1|One", string.Join("|", Texts(Sheet(first, "right"))), "rows and columns");
            Fire(project, "points", second);
            Fire(project, "rank", first);
            yield return Timing.WaitForSeconds(0.2f);
            List<string> texts = Texts(Sheet(first, "topleft"));
            t.True(texts.Count >= 5 && texts[1] == "1. " + second.DisplayName && texts[2] == "5", "the best player is first: " + string.Join("|", texts));
            Fire(project, "points", first);
            Fire(project, "points", first);
            yield return Timing.WaitForSeconds(0.8f);
            texts = Texts(Sheet(first, "topleft"));
            t.True(texts.Count >= 5 && texts[1] == "1. " + first.DisplayName && texts[2] == "10", "the ranking follows the points: " + string.Join("|", texts));
        }

        [ZTest("panels.effects")]
        public static IEnumerator<float> Effects(Test t)
        {
            Player player = t.Dummy("viewer");
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = Build(t, false, new Dictionary<string, ZBlockDef[]>
            {
                ["title"] = new[] { t.B("panel.title", "Players", "player", "Title", "CHAPTER", "Text", "one", "Seconds", "1") },
                ["fade"] = new[] { t.B("panel.fade", "Players", "player", "Cover", "0.3", "Stay", "0") },
                ["back"] = new[] { t.B("panel.fadeback", "Players", "player", "Seconds", "0.4") },
                ["on"] = new[] { t.B("panel.cinema", "Players", "player", "On", "true", "Seconds", "0.3") },
                ["off"] = new[] { t.B("panel.cinema", "Players", "player", "On", "false", "Seconds", "0.3") },
                ["many"] = new[] { Test.With(t.B("flow.repeat", "Count", "7"), t.B("panel.notify", "Players", "player", "Text", "note", "Seconds", "1")) },
            }, null);

            Fire(project, "title", player);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(Texts(Sheet(player, "title")).SequenceEqual(new[] { "CHAPTER", "one" }), "the title and its line");
            t.True(Bytes(Sheet(player, "title")) > 50, "the title can be written");
            yield return Timing.WaitForSeconds(0.8f);
            t.True(Sheet(player, "title") == null, "the title is over");

            Fire(project, "fade", player);
            yield return Timing.WaitForSeconds(0.8f);
            t.True(Looks(player).Count == 1 && Looks(player)[0].Opacity > 0.99f, "the screen is covered");
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1, Looks(player).Count, "and stays covered");
            Fire(project, "back", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Looks(player).Count == 1 && Looks(player)[0].Opacity < 0.9f, "it comes back slowly");
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(0, Looks(player).Count, "the fade is gone");

            Fire(project, "on", player);
            yield return Timing.WaitForSeconds(0.7f);
            t.True(Looks(player).Count == 1 && Looks(player)[0].Value > 99f, "the bars are in");
            t.True(Sheet(player, "cinema") != null && Bytes(Sheet(player, "cinema")) > 50, "the bars can be written");
            Fire(project, "off", player);
            yield return Timing.WaitForSeconds(0.6f);
            t.Equal(0, Looks(player).Count, "the bars are out");

            Fire(project, "many", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(5, Looks(player).Count, "at most five notifications");
            yield return Timing.WaitForSeconds(1.2f);
            t.Equal(0, Looks(player).Count, "they go away");
        }

        [ZTest("panels.hud")]
        public static IEnumerator<float> HudLooks(Test t)
        {
            Player player = t.Dummy("viewer");
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = Build(t, false, new Dictionary<string, ZBlockDef[]>
            {
                ["less"] = new[] { t.B("var.set", "Target", "power", "Value", "10") },
            }, new[]
            {
                new ZHudDef { Id = "box", Text = "Power {power}", Title = "Info", Look = "box", Place = "right", AlwaysOn = true, Color = "#00FF00" },
                new ZHudDef { Id = "bar", Text = "Battery", Look = "bar", Value = "power * 2", Place = "bottom", AlwaysOn = true },
                new ZHudDef { Id = "table", Text = "A|{power}\nB|2", Look = "table", Place = "left", AlwaysOn = true, VisibleWhen = "power < 20" },
                new ZHudDef { Id = "bare", Look = "bar", Value = "25", Place = "top", AlwaysOn = true },
                new ZHudDef { Id = "text", Text = "plain", AlwaysOn = true },
            }, Test.Var("power", "number", "40"));

            yield return Timing.WaitForSeconds(1f);
            t.True(Texts(Sheet(player, "right")).SequenceEqual(new[] { "Info", "Power 40" }), "the box: " + string.Join("|", Texts(Sheet(player, "right"))));
            t.True(Texts(Sheet(player, "bottom")).Contains("80%"), "the bar: " + string.Join("|", Texts(Sheet(player, "bottom"))));
            t.True(Texts(Sheet(player, "top")).Contains("25%"), "a bar without a text: " + string.Join("|", Texts(Sheet(player, "top"))));
            t.True(Sheet(player, "left") == null, "a table with a false condition stays away");
            t.Equal(1, Hud.Instance.Visible(player, false).Count, "only the plain text goes through hints");
            int builds = Sheet(player, "right")?.Builds ?? 0;
            Fire(project, "less", player);
            yield return Timing.WaitForSeconds(1f);
            t.True(Texts(Sheet(player, "right")).Contains("Power 10") && Sheet(player, "right").Builds == builds, "the value changes in place");
            t.True(Texts(Sheet(player, "left")).SequenceEqual(new[] { "A", "10", "B", "2" }), "the table appears: " + string.Join("|", Texts(Sheet(player, "left"))));
        }

        [ZTest("panels.odd", ExpectsProblems = true)]
        public static IEnumerator<float> Odd(Test t)
        {
            Player player = t.Dummy("viewer");
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = Build(t, true, new Dictionary<string, ZBlockDef[]>
            {
                ["odd"] = new[]
                {
                    t.B("panel.show", "Players", "player", "Title", "{nothingText}", "Text", new string('x', 9000), "Width", "-5", "Size", "99999", "Seconds", "-1", "Name", ""),
                    t.B("panel.bar", "Players", "player", "Title", "x", "Percent", "0 / 0", "Name", "n"),
                    t.B("panel.setbar", "Name", "n", "Players", "player", "Percent", "1000000"),
                    t.B("panel.table", "Players", "player", "Rows", string.Join("\n", Enumerable.Range(0, 100).Select(x => "a|b|c|d|e|f|g|h")), "Place", "left", "Seconds", "0"),
                    t.B("panel.ranking", "Players", "player", "Variable", "plain"),
                    t.B("panel.remove", "Name", "nothere", "Players", "player"),
                    t.B("panel.fadeback", "Players", "player", "Seconds", "-3"),
                },
            }, null, Test.Var("nothingText", "text"), Test.Var("plain"));
            Fire(project, "odd", player);
            yield return Timing.WaitForSeconds(0.4f);
            foreach (KeyValuePair<string, PanelSheet> sheet in Panels.Instance.SheetsOf(player))
                t.True(Bytes(sheet.Value) > 10, sheet.Key + " can be written");
            t.True(Texts(Sheet(player, "left")).Count == Panels.MaxRows * PanelSheet.MaxColumns, "a huge table is cut");
            t.True(Texts(Sheet(player, "topright")).All(x => x.Length <= Panels.MaxText), "a huge text is cut");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("plain")), "a shared variable cannot be ranked");
            player.Kick("gone");
            yield return Timing.WaitForSeconds(1f);
            t.True(project.Running, "a player who left does no harm");
        }
    }
}
