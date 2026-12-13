using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using Hints;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using PlayerRoles;
using UnityEngine;
using ZamertNext.Features;
using ZamertNext.Library;

namespace ZamertNext.ServerTests
{
    internal static class Watch
    {
        public sealed class Seen
        {
            public uint Player;
            public string Text;
            public float Seconds;
        }

        public static readonly List<Seen> Hints = new List<Seen>();
        public static readonly List<string> Broadcasts = new List<string>();
        public static readonly List<string> Cleared = new List<string>();
        public static readonly List<string> Console = new List<string>();

        private static readonly PropertyInfo TextOf = typeof(TextHint).GetProperty("Text", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static Harmony _harmony;

        public static void Begin()
        {
            Hints.Clear();
            Broadcasts.Clear();
            Cleared.Clear();
            Console.Clear();
            _harmony = new Harmony("zamert-tests-screen");
            _harmony.CreateClassProcessor(typeof(HintRecorder)).Patch();
            _harmony.CreateClassProcessor(typeof(BroadcastRecorder)).Patch();
            _harmony.CreateClassProcessor(typeof(ClearRecorder)).Patch();
            _harmony.CreateClassProcessor(typeof(ConsoleRecorder)).Patch();
        }

        public static void End()
        {
            _harmony?.UnpatchAll("zamert-tests-screen");
            _harmony = null;
        }

        public static string LastText(Player player) => Hints.LastOrDefault(x => x.Player == player.NetworkId)?.Text;

        [HarmonyPatch(typeof(HintDisplay), nameof(HintDisplay.Show))]
        private static class HintRecorder
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(HintDisplay __instance, Hint hint)
            {
                if (hint is TextHint && ReferenceHub.TryGetHub(__instance.gameObject, out ReferenceHub hub))
                    Hints.Add(new Seen { Player = hub.netId, Text = TextOf.GetValue(hint) as string, Seconds = hint.DurationScalar });
            }
        }

        [HarmonyPatch(typeof(Broadcast), nameof(Broadcast.TargetAddElement))]
        private static class BroadcastRecorder
        {
            private static void Prefix(string data) => Broadcasts.Add(data);
        }

        [HarmonyPatch(typeof(Broadcast), nameof(Broadcast.TargetClearElements))]
        private static class ClearRecorder
        {
            private static void Prefix() => Cleared.Add("clear");
        }

        [HarmonyPatch(typeof(GameConsoleTransmission), nameof(GameConsoleTransmission.SendToClient))]
        private static class ConsoleRecorder
        {
            private static void Prefix(string text, string color) => Console.Add(color + ":" + text);
        }
    }

    internal static class Screen
    {
        public sealed class Line
        {
            public string Text;
            public string Raw;

            public float Baseline;
        }

        private static float First(string line, string tag, float fallback)
        {
            Match match = Regex.Match(line, "<" + tag + "=([-0-9.]+)");
            return match.Success ? float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : fallback;
        }

        public static string[] Rows(string hint) => hint.Replace("\n</align>", "</align>\n").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

        public static List<Line> Lines(string hint)
        {
            string[] raw = Rows(hint);
            float top = 0.928f * First(raw[0], "size", 34.7f) + Math.Max(0f, First(raw[0], "voffset", 0f));
            float bottom = raw.Min(x => -0.244f * First(x, "size", 34.7f) + Math.Min(0f, First(x, "voffset", 0f)));
            float middle = (top + bottom) / 2f;
            return raw.Skip(1).Take(raw.Length - 2).Select(x => new Line
            {
                Raw = x,
                Text = Regex.Replace(x, "<[^<>]*>", string.Empty),
                Baseline = HudLayout.ScreenHeight - (HudLayout.HintCentre + First(x, "voffset", 0f) - middle),
            }).ToList();
        }

        public static float BaselineOf(string hint, string text) => Lines(hint).First(x => x.Text.Contains(text)).Baseline;
    }

    public static class ScreenTests
    {
        private static ZProject Build(Test t, Dictionary<string, ZBlockDef[]> scripts, IEnumerable<ZHudDef> huds, params ZVariableDef[] variables)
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
            return t.Start(bundle);
        }

        private static void Fire(ZProject project, string signal, Player player = null)
        {
            ZSignalEvent.Instance.Fire(x => x.Project == project && ZNames.Same(x.ArgText("Name"), signal), "signal", signal, "player", player);
        }

        private static ZHudDef Element(string id, string text, float height, bool always, string visibleWhen = null, string align = "center", int size = 24)
        {
            return new ZHudDef { Id = id, Text = text, Height = height, AlwaysOn = always, VisibleWhen = visibleWhen, Align = align, Size = size };
        }

        private static HudFrame Frame(string text, float height, string align = "center", float size = 24f) => new HudFrame { Text = text, Height = height, Align = align, Size = size };

        private static string Draw(params HudFrame[] frames) => HudLayout.Build(frames.ToList());

        private static bool Balanced(string line)
        {
            List<string> open = new List<string>();
            line = Regex.Replace(line, "<noparse>.*?</noparse>", string.Empty);
            foreach (Match match in Regex.Matches(line, "<(/?)([a-z-]+|#)[^<>]*>"))
            {
                string name = match.Groups[2].Value;
                if (name == "alpha" || name == "pos" || name == "space" || name == "sprite")
                    continue;
                if (match.Groups[1].Value == "/")
                {
                    if (open.Count == 0 || open[open.Count - 1] != name)
                        return false;
                    open.RemoveAt(open.Count - 1);
                }
                else
                {
                    open.Add(name);
                }
            }

            return open.Count == 0;
        }

        [ZTest("screen.layout")]
        public static IEnumerator<float> Layout(Test t)
        {
            t.Equal(string.Empty, Draw(), "nothing to show");
            t.Equal(string.Empty, Draw(Frame(null, 50f), Frame("   ", 50f), Frame("<b></b>", 50f)), "empty texts are nothing");

            List<HudLayout.Placement> places = new List<HudLayout.Placement>();
            string text = HudLayout.Build(new List<HudFrame> { Frame("one\ntwo\nthree", 80f), Frame("low", 40f), Frame("bottom\nline", 0f), Frame("top\nof\nthe\nscreen", 100f) }, places);
            t.Equal(4, places.Count, "four texts drawn");
            t.True(places[0].Bottom <= places[1].Top, "a text at 40 does not touch a text at 80 that is three lines tall: " + places[0].Bottom + " vs " + places[1].Top);
            t.True(places[2].Bottom <= HudLayout.ScreenHeight + 0.01f, "text at the bottom stays on the screen: " + places[2].Bottom);
            t.Near(0f, places[3].Top, 0.01f, "text at the top starts at the top");
            t.Equal(3, places[0].Lines, "lines of the first text");

            string[] output = Screen.Rows(text);
            t.Equal(places.Sum(x => x.Lines) + 2, output.Length, "one output line per text line, and the two marks of the frame");
            t.True(output[0].StartsWith("<line-height=0>", StringComparison.Ordinal) && output[0].Contains("<voffset=1200px>") && output.Last().Contains("<voffset=-1200px>"), "lines do not push each other, inside a fixed frame: " + text);
            t.True(output.All(x => Balanced(x.Replace("<line-height=0>", string.Empty))), "every line is closed by itself: " + text);

            float at80 = 0.2f * HudLayout.ScreenHeight + 0.928f * 24f;
            t.Near(at80, Screen.BaselineOf(Draw(Frame("alone", 80f)), "alone"), 0.2f, "a text at 80 on its own");
            t.Near(at80, Screen.BaselineOf(Draw(Frame("x\ny\nz", 10f), Frame("alone", 80f), Frame("big", 100f, "center", 90f)), "alone"), 0.2f, "the same text beside others");
            t.Near(at80 + 24f * 1.2f, Screen.BaselineOf(Draw(Frame("first\nsecond", 80f)), "second"), 0.2f, "the second line one line further down");
            t.True(Screen.Lines(Draw(Frame("edge", 0f))).All(x => x.Baseline < HudLayout.ScreenHeight && x.Baseline > HudLayout.ScreenHeight - 30f), "a text at 0 sits at the bottom edge");

            text = Draw(Frame("<size=40><b>Big\nsecond</b> small</size>\n<color=#ff0000>red", 60f, "left"));
            List<Screen.Line> lines = Screen.Lines(text);
            t.True(lines[1].Raw.Contains("<size=40><b>second</b> small</size>"), "tags of the first line carry on in the next: " + lines[1].Raw);
            t.True(lines[2].Raw.Contains("<color=#ff0000>red</color>"), "a tag opened in the last line is closed there: " + lines[2].Raw);
            t.True(lines.All(x => x.Raw.Contains("<align=left>") && x.Raw.Contains("<size=24>")), "alignment and size of the text: " + text);

            HudLayout.Placement small = HudLayout.Measure(Frame("a", 50f, "center", 20f));
            HudLayout.Placement big = HudLayout.Measure(Frame("<size=80>a</size>", 50f, "center", 20f));
            t.True(big.Bottom - big.Top > small.Bottom - small.Top, "a bigger size inside a text makes its line taller");

            text = Draw(Frame("<size=150%>half more</size> <size=+10>ten more</size> <size=2em>twice", 50f));
            t.True(text.Contains("<size=36>half more</size>") && text.Contains("<size=34>ten more</size>") && text.Contains("<size=48>twice</size>"), "relative sizes count from the size of the text: " + text);

            HudLayout.Placement wrapped = HudLayout.Measure(Frame(string.Concat(Enumerable.Repeat("word ", 400)), 50f));
            t.True(wrapped.Lines > 1, "a long text is broken into lines: " + wrapped.Lines);
            t.True(wrapped.Bottom <= HudLayout.ScreenHeight + 0.01f && wrapped.Top >= 0f, "a long text stays on the screen");

            List<Screen.Line> wide = Screen.Lines(Draw(Frame(new string('W', 120), 50f)));
            t.Equal(3, wide.Count, "a word wider than the box is cut");
            t.True(wide.All(x => x.Text.Length <= 54), "no line is wider than the box: " + string.Join(",", wide.Select(x => x.Text.Length)));
            t.True(Screen.Lines(Draw(Frame(new string('w', 120), 50f))).Count == 2, "small capitals are narrower");
            t.True(Screen.Lines(Draw(Frame("<b>" + new string('W', 108), 50f))).Count == 3, "bold letters are wider");
            t.True(Screen.Lines(Draw(Frame("<mspace=100>" + new string('i', 30), 50f))).Count == 3, "a fixed width per letter is counted");
            t.True(Screen.Lines(Draw(Frame("<margin=300>" + new string('W', 54), 50f))).Count == 2, "a margin leaves less room");

            yield break;
        }

        [ZTest("screen.tags")]
        public static IEnumerator<float> Tags(Test t)
        {
            string text = Draw(Frame("a<voffset=20>b</voffset>c", 50f));
            float line = 685.342f - (0.5f * 1080f + 0.928f * 24f);
            string Offset(float value) => "<voffset=" + value.ToString("0.#", CultureInfo.InvariantCulture) + "px>";
            t.True(text.Contains("a" + Offset(line + 20f) + "b" + Offset(line) + "c"), "an offset inside a text moves it from its line: " + text);
            t.True(!Draw(Frame("<line-height=200%>x\ny", 50f)).Contains("200%"), "a line height of the mapper is left out, it would move other texts");

            text = Draw(Frame("x</size></color></align></b></voffset>y", 50f));
            t.True(Screen.Lines(text).Single().Raw.Contains(">xy</size></voffset></align>"), "closing tags without an opening one are left out: " + text);

            text = Draw(Frame("<b><i>x</b>y</i>z<color=red>", 60f), Frame("next", 40f));
            List<Screen.Line> lines = Screen.Lines(text);
            t.True(lines[0].Raw.Contains("<b><i>x</b>y</i>z<color=red></color>") && lines[1].Raw.EndsWith("<size=24>next</size></voffset></align>", StringComparison.Ordinal), "nothing leaks into the next text: " + text);

            text = Draw(Frame("<noparse><b>\nmore", 60f), Frame("next", 40f));
            lines = Screen.Lines(text);
            t.True(lines[0].Raw.Contains("<noparse><b></noparse></size>") && lines[1].Raw.Contains("<noparse>more</noparse></size>"), "text that is not read as tags stays so and is closed: " + text);
            t.True(!lines[2].Raw.Contains("noparse"), "and ends with its text");

            text = Draw(Frame("<alpha=#80>half\nstill", 60f), Frame("next", 40f));
            lines = Screen.Lines(text);
            t.True(lines[0].Raw.Contains("<alpha=#80>half<alpha=#FF>") && lines[1].Raw.Contains("<alpha=#80>still<alpha=#FF>") && !lines[2].Raw.Contains("alpha"), "see-through ends with its text: " + text);

            lines = Screen.Lines(Draw(Frame("one\\ntwo C:\\\\Temp \\x", 50f)));
            t.True(lines.Count == 2 && lines[1].Text == "two C:\\\\Temp \\\\x", "\\n is a new line and other backslashes are shown as written: " + string.Join("/", lines.Select(x => x.Text)));

            text = Draw(Frame("<hello> <3 a<b", 50f));
            t.True(text.Contains("<hello> <3 a<b</size>"), "angle brackets that are no tag stay as they are: " + text);

            foreach (string odd in new[] { "<<<>>>", "<b", "</b>", "<size=abc>x</size>", "<size=>y", "<br><br>x", "\r\n\r\nx", "a<color=red\nb>c", "ğüşİıÖç", new string('x', 100000), "<size=1000000>big</size>", "<noparse><b></noparse>", "<size=NaN>x<size=Infinity>y", "\uD83D\uDE00 \uD83D", "<voffset=1e9>x", "<pos=200%>x", "<width=-5>x y z", "x\\", "<indent=50%>" + new string('a', 500) })
            {
                string result = null;
                try { result = Draw(Frame(odd, float.NaN, "weird", float.NaN)); }
                catch (Exception error) { t.True(false, "odd text '" + (odd.Length > 20 ? odd.Substring(0, 20) : odd) + "' threw " + error.Message); }
                t.True(result == null || result.Length < 40000, "odd text stays small");
                t.True(result == null || result.Length == 0 || Screen.Rows(result).All(x => Balanced(x.Replace("<line-height=0>", string.Empty))) || odd.Contains("<<") || odd == "x\\", "odd text stays closed: " + odd + " -> " + result);
            }

            t.Equal("a\uFFFDb", HudLayout.Clean("a\uD83Db", 100), "half a character is repaired");
            t.Equal("ab", HudLayout.Clean("ab\uD83D\uDE00", 3).Substring(0, 2), "cutting does not leave half a character");
            t.Equal("ab\uFFFD", HudLayout.Clean("ab\uD83D\uDE00", 3), "a cut pair becomes one mark");
            yield break;
        }

        [ZTest("screen.hud")]
        public static IEnumerator<float> HudElements(Test t)
        {
            Player a = t.Dummy("Ayşe");
            Player b = t.Dummy("Mehmet", RoleTypeId.Scientist);
            Player c = t.Dummy("Can");
            yield return Timing.WaitForSeconds(0.5f);

            ZProject quiet = Build(t, new Dictionary<string, ZBlockDef[]>(), new[] { Element("never", "never shown", 50f, false) });
            ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
            {
                ["show"] = new[] { t.B("screen.showhud", "Hud", "low") },
                ["hide"] = new[] { t.B("screen.hidehud", "Hud", "top") },
                ["set"] = new[] { t.B("screen.hudtext", "Hud", "top", "Text", "Yeni {player.Nickname}") },
                ["reset"] = new[] { t.B("screen.hudtext", "Hud", "top", "Text", "") },
                ["showtop"] = new[] { t.B("screen.showhud", "Hud", "top") },
            }, new[] { Element("top", "Merhaba {player.Nickname}", 90f, true), Element("low", "LOW", 20f, false), Element("alive", "ALIVE", 60f, true, "player.IsAlive", "left", 30) });
            ZBundle broken = new ZBundle { Kind = ZBundle.PackageKind };
            broken.Huds.Add(Element("secret", "SECRET", 30f, true, "player.IsAlive and ("));
            ZProject mistake = t.Start(broken, true);

            Hud hud = Hud.Instance;
            t.True(hud != null, "the HUD feature runs");
            string first = hud.Compose(a);
            t.True(first.Contains("Merhaba Ayşe") && first.Contains("ALIVE") && !first.Contains("LOW"), "always-on elements, with the player's own name: " + first);
            t.True(first.Contains("<align=left><voffset") && first.Contains("<size=30>"), "alignment and size are used: " + first);
            t.True(!first.Contains("SECRET") && mistake.Program.Diagnostics.HasErrors, "an element with a condition that has a mistake stays hidden");
            t.True(hud.Compose(b).Contains("Merhaba Mehmet"), "the same element for someone else gives their name");
            t.Near(0.1f * 1080f + 0.928f * 24f, Screen.BaselineOf(first, "Merhaba"), 0.2f, "at its height");

            Fire(project, "show", a);
            t.True(hud.Compose(a).Contains("LOW"), "shown for the player who got the block");
            t.True(!hud.Compose(b).Contains("LOW"), "not shown for others");
            Fire(project, "hide", a);
            t.True(!hud.Compose(a).Contains("Merhaba") && hud.Compose(b).Contains("Merhaba"), "an always-on element can be hidden for one player");
            Fire(project, "set", a);
            Fire(project, "showtop", a);
            t.True(hud.Compose(a).Contains("Yeni Ayşe") && !hud.Compose(a).Contains("Merhaba"), "the text of an element is replaced for one player: " + hud.Compose(a));
            t.True(hud.Compose(b).Contains("Merhaba Mehmet"), "and stays for others");
            Fire(project, "reset", a);
            t.True(hud.Compose(a).Contains("Merhaba Ayşe"), "an empty text brings the original back");
            ZLog.ClearProblems();
            Fire(project, "show", a);
            t.True(hud.Compose(a).Contains("LOW"), "second show changes nothing");
            t.Equal(false, hud.ShowElement(project, "nope", new List<Player> { a }, true), "unknown element answers no");

            a.SetRole(RoleTypeId.Spectator);
            yield return Timing.WaitForSeconds(0.3f);
            string spectator = hud.Compose(a);
            t.True(!spectator.Contains("ALIVE") && spectator.Contains("LOW"), "a spectator keeps what is allowed for them: " + spectator);

            yield return Timing.WaitForSeconds(2.6f);
            t.True(!hud.Compose(c).Contains("never shown"), "elements that are not shown stay hidden");
            t.True(hud.Sends(b) >= 1, "someone with a HUD gets it");
            t.True(hud.Sends(b) <= 4, "a HUD that does not change is not sent over and over: " + hud.Sends(b));

            t.Stop(project);
            t.Equal(string.Empty, hud.Compose(b), "everything is gone when the project stops");
            yield return Timing.WaitForSeconds(1f);
            int sends = hud.Sends(b);
            yield return Timing.WaitForSeconds(1.2f);
            t.Equal(sends, hud.Sends(b), "nothing is sent to a player without a HUD");
            t.Stop(quiet);
        }

        [ZTest("screen.silence")]
        public static IEnumerator<float> Silence(Test t)
        {
            Player a = t.Dummy("quiet");
            yield return Timing.WaitForSeconds(0.5f);
            ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>(), new[] { Element("off", "off", 50f, false), Element("never", "never", 50f, true, "false") });
            Hud hud = Hud.Instance;
            Watch.Begin();
            try
            {
                yield return Timing.WaitForSeconds(2f);
                t.Equal(string.Empty, hud.Compose(a), "no visible element");
                t.Equal(0, Watch.Hints.Count(x => x.Player == a.NetworkId), "no hint reaches a player who sees nothing");
                t.Equal(0, hud.Sends(a), "nothing sent");

                a.SendHint("someone else's hint", 2f);
                t.Equal("someone else's hint", Watch.LastText(a), "hints of others are untouched");
                t.Equal(0, hud.Messages(a).Count, "and not taken over");
                yield return Timing.WaitForSeconds(0.7f);
                t.Equal(1, Watch.Hints.Count(x => x.Player == a.NetworkId), "and nothing wipes them");
            }
            finally
            {
                Watch.End();
            }

            t.Stop(project);
        }

        [ZTest("screen.messages")]
        public static IEnumerator<float> Messages(Test t)
        {
            Player a = t.Dummy("hint");
            Player b = t.Dummy("other");
            yield return Timing.WaitForSeconds(0.5f);
            Hud hud = Hud.Instance;
            ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
            {
                ["hint"] = new[] { t.B("screen.hint", "Text", "Merhaba {player.Nickname}", "Seconds", "2") },
                ["two"] = new[] { t.B("screen.hint", "Text", "second one", "Seconds", "6"), t.B("screen.hint", "Text", "third one", "Seconds", "6"), t.B("screen.hint", "Text", "fourth one", "Seconds", "6"), t.B("screen.hint", "Text", "fifth one", "Seconds", "6") },
                ["braces"] = new[] { t.B("screen.hint", "Text", "a {{b}} c", "Seconds", "1") },
            }, new[] { Element("top", "TOP", 90f, false) });
            Watch.Begin();
            try
            {
                Fire(project, "hint", a);
                t.Equal("Merhaba hint", Watch.LastText(a), "without a HUD a hint is the plain hint");
                t.Equal(0, Watch.Hints.Count(x => x.Player == b.NetworkId), "nobody else gets it");
                t.Near(2f, Watch.Hints.Last(x => x.Player == a.NetworkId).Seconds, 0.05f, "time of the hint");
                t.Equal(1, hud.Messages(a).Count, "it is remembered while it runs");

                yield return Timing.WaitForSeconds(2.5f);
                t.Equal(0, hud.Messages(a).Count, "and forgotten when it is over");

                Fire(project, "braces", a);
                t.Equal("a {{b}} c", Watch.LastText(a), "braces are doubled, the game would read them as places to fill in");
                t.Equal("a {b} c", hud.Messages(a).LastOrDefault(), "and are kept as written");
                yield return Timing.WaitForSeconds(1.2f);

                hud.ShowElement(project, "top", new List<Player> { a }, true);
                yield return Timing.WaitForSeconds(0.2f);
                Fire(project, "hint", a);
                string shown = Watch.LastText(a);
                t.True(shown != null && shown.Contains("TOP") && shown.Contains("Merhaba hint"), "the hint and the HUD are in one hint: " + shown);
                t.Near(1080f - 395f + (0.928f - 0.244f) / 2f * 34.7f, Screen.BaselineOf(shown, "Merhaba"), 1.5f, "the hint stays where the game shows its hints");

                int before = Watch.Hints.Count;
                a.SendHint("from a plugin", 4f);
                shown = Watch.LastText(a);
                t.True(Watch.Hints.Count > before + 1, "the outside hint is followed by ours");
                t.True(shown.Contains("TOP") && shown.Contains("from a plugin") && shown.Contains("Merhaba hint"), "all three are on the screen: " + shown);
                t.True(hud.Messages(a).Contains("from a plugin"), "the outside hint is one of the messages");
                t.True(Screen.BaselineOf(shown, "Merhaba hint") < Screen.BaselineOf(shown, "from a plugin"), "the newer one stands below");

                a.SendHint("changed by the plugin", 4f);
                shown = Watch.LastText(a);
                t.True(shown.Contains("changed by the plugin") && !shown.Contains("from a plugin"), "a new hint of others replaces their old one: " + shown);
                a.SendHint("", 1f);
                shown = Watch.LastText(a);
                t.True(shown.Contains("TOP") && !shown.Contains("changed by the plugin"), "an empty hint of others takes theirs away: " + shown);

                Fire(project, "two", a);
                t.Equal(3, hud.Messages(a).Count, "at most three messages are stacked");
                t.Equal("fifth one", hud.Messages(a).Last(), "the newest is the last");
                t.True(!hud.Compose(a).Contains("second one") && hud.Compose(a).Contains("fifth one"), "older ones make room");

                hud.ShowElement(project, "top", new List<Player> { a }, false);
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal(string.Empty, hud.Compose(a), "no HUD, no composed text");
                t.Equal("fifth one", Watch.LastText(a), "the newest message stays as a plain hint");

                hud.ShowElement(project, "top", new List<Player> { a }, true);
                yield return Timing.WaitForSeconds(0.2f);
                a.ReferenceHub.hints.Show(new TextHint("with a value {0}", new HintParameter[] { new StringHintParameter("v") }, null, 1f));
                t.True(!hud.Messages(a).Any(x => x.StartsWith("with a value", StringComparison.Ordinal)), "hints with values pass untouched");
                t.Equal("with a value {0}", Watch.LastText(a), "and are the last thing on the screen");
                yield return Timing.WaitForSeconds(1.6f);
                t.True(Watch.LastText(a).Contains("TOP"), "the HUD comes back after them");

                a.SendHint("fading words", new HintEffect[] { HintEffectPresets.PulseAlpha(0.2f, 1f, 1f) }, 1f);
                t.True(Watch.LastText(a).Contains("fading words") && Watch.LastText(a).Contains("TOP"), "a hint with effects joins the HUD: " + Watch.LastText(a));

                a.SendHint("<line-height=0>their own layout", 1f);
                t.Equal("<line-height=0>their own layout", Watch.LastText(a), "a hint with its own layout is left alone");
                int sent = hud.Sends(a);
                yield return Timing.WaitForSeconds(0.6f);
                t.Equal(sent, hud.Sends(a), "nothing replaces it while it runs");
                yield return Timing.WaitForSeconds(1f);
                t.True(hud.Sends(a) > sent && Watch.LastText(a).Contains("TOP"), "then the HUD is back");

                a.ReferenceHub.hints.Show(new TranslationHint(HintTranslations.MaxItemsAlreadyReached, new HintParameter[] { new ByteHintParameter(8) }, null, 1f));
                sent = hud.Sends(a);
                yield return Timing.WaitForSeconds(0.6f);
                t.Equal(sent, hud.Sends(a), "a hint of the game is shown for its time");
                yield return Timing.WaitForSeconds(1f);
                t.True(hud.Sends(a) > sent, "then the HUD is back");
            }
            finally
            {
                Watch.End();
            }
        }

        [ZTest("screen.messages.odd")]
        public static IEnumerator<float> OddMessages(Test t)
        {
            Player gone = t.Dummy("gone");
            Player dead = t.Dummy("dead", RoleTypeId.Scp173);
            yield return Timing.WaitForSeconds(0.5f);
            Hud hud = Hud.Instance;
            dead.Kill();
            NetworkServer.Destroy(gone.GameObject);
            yield return Timing.WaitForSeconds(0.3f);

            ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
            {
                ["all"] = new[]
                {
                    t.B("screen.hint", "Text", "x", "Seconds", "negative"),
                    t.B("screen.hint", "Text", "{empty}", "Seconds", "huge"),
                    t.B("screen.broadcast", "Text", "x", "Seconds", "negative"),
                    t.B("screen.console", "Text", "x", "Color", "{empty}"),
                    t.B("screen.showtext", "Text", "x", "Height", "huge", "Size", "negative", "Seconds", "negative", "Align", "left", "Name", "{empty}"),
                    t.B("screen.countdown", "Seconds", "negative", "Text", "{empty}", "Name", "{empty}"),
                    t.B("screen.broadcast", "Text", "x", "Seconds", "huge"),
                    t.B("screen.clearbroadcast"),
                    t.B("screen.removetext", "Name", "nothing"),
                },
            }, new[] { Element("top", "TOP {player.Health}", 50f, true) }, Test.Var("empty", "text"), Test.Var("negative", "number", "-5"), Test.Var("huge", "number", "1000000"));

            Fire(project, "all", dead);
            Fire(project, "all", gone);
            Fire(project, "all", null);
            hud.ShowMessage(gone, "x", 1f);
            hud.ShowMessage(null, "x", 1f);
            hud.ShowMessage(Server.Host, "x", 1f);
            hud.ShowText(project, "t", new List<Player> { Server.Host, gone, null }, "x", 50f, "center", 24, 1f);
            hud.ShowMessage(dead, "half \uD83D and " + new string('y', 100000), 1f);
            t.Equal(string.Empty, hud.Compose(gone), "a player who left has nothing");
            t.Equal(string.Empty, hud.Compose(null), "nobody has nothing");
            t.True(hud.Compose(dead).Contains("TOP"), "a dead player keeps the HUD");
            yield return Timing.WaitForSeconds(1.2f);
        }

        [ZTest("screen.texts")]
        public static IEnumerator<float> Texts(Test t)
        {
            Player a = t.Dummy("text");
            Player b = t.Dummy("other");
            yield return Timing.WaitForSeconds(0.5f);
            Hud hud = Hud.Instance;
            ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
            {
                ["one"] = new[] { t.B("screen.showtext", "Text", "First {player.Nickname}", "Height", "10", "Align", "left", "Size", "30", "Seconds", "0", "Name", "note") },
                ["two"] = new[] { t.B("screen.showtext", "Text", "Second", "Height", "10", "Seconds", "0", "Name", "NOTE") },
                ["other"] = new[] { t.B("screen.showtext", "Text", "Other", "Height", "70", "Seconds", "0", "Name", "other") },
                ["short"] = new[] { t.B("screen.showtext", "Text", "Short lived", "Seconds", "1", "Name", "short") },
                ["remove"] = new[] { t.B("screen.removetext", "Name", "note") },
                ["blank"] = new[] { t.B("screen.showtext", "Text", "{empty}", "Name", "other") },
            }, null, Test.Var("empty", "text"));

            Fire(project, "one", a);
            string text = hud.Compose(a);
            t.True(text.Contains("First text") && text.Contains("<align=left>") && text.Contains("<size=30>"), "a text without an element: " + text);
            t.Equal(string.Empty, hud.Compose(b), "only for the chosen player");
            Fire(project, "two", a);
            Fire(project, "other", a);
            text = hud.Compose(a);
            t.True(text.Contains("Second") && !text.Contains("First") && text.Contains("Other"), "the same name replaces, another name stays: " + text);
            Fire(project, "remove", a);
            text = hud.Compose(a);
            t.True(!text.Contains("Second") && text.Contains("Other"), "removed by name: " + text);
            Fire(project, "blank", a);
            t.Equal(string.Empty, hud.Compose(a), "an empty text with the same name removes it");
            Watch.Begin();
            try
            {
                Fire(project, "short", a);
                t.True(hud.Compose(a).Contains("Short lived"), "a text with a time");
                yield return Timing.WaitForSeconds(1.3f);
                t.True(!hud.Compose(a).Contains("Short lived"), "is gone when the time is over");
                t.Equal(" ", Watch.LastText(a), "and taken off the screen");
            }
            finally
            {
                Watch.End();
            }

            t.Stop(project);
            t.Equal(string.Empty, hud.Compose(a), "the project took its texts away");
            hud.RoundOver();
            t.Equal(0, hud.Messages(a).Count, "a round restart leaves nothing");
        }

        [ZTest("screen.countdown", Timeout = 90f)]
        public static IEnumerator<float> Countdown(Test t)
        {
            Player a = t.Dummy("count");
            Player b = t.Dummy("count2");
            yield return Timing.WaitForSeconds(0.5f);
            Hud hud = Hud.Instance;
            ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
            {
                ["start"] = new[] { t.B("screen.countdown", "Seconds", "2", "Text", "Go [TIME] now", "Signal", "cd_done", "Name", "cd") },
                ["never"] = new[] { t.B("screen.countdown", "Seconds", "1", "Signal", "cd_never", "Name", "gone"), t.B("screen.removetext", "Name", "gone") },
                ["long"] = new[] { t.B("screen.countdown", "Seconds", "125", "Name", "long") },
                ["restart"] = new[] { t.B("screen.countdown", "Seconds", "5", "Signal", "cd_restart", "Name", "r"), t.B("screen.countdown", "Seconds", "1", "Signal", "cd_second", "Name", "r") },
                ["covered"] = new[] { t.B("screen.countdown", "Seconds", "1", "Signal", "cd_never", "Name", "c"), t.B("screen.showtext", "Text", "Defused", "Name", "c") },
                ["cd_done"] = new[] { t.B("var.add", "Target", "done") },
                ["cd_both"] = new[] { t.B("var.add", "Target", "both") },
                ["cd_never"] = new[] { t.B("var.add", "Target", "never") },
                ["cd_restart"] = new[] { t.B("var.add", "Target", "first") },
                ["cd_second"] = new[] { t.B("var.add", "Target", "second") },
                ["cd_left"] = new[] { t.B("var.add", "Target", "left") },
            }, null, Test.Var("done"), Test.Var("both"), Test.Var("never"), Test.Var("first"), Test.Var("second"), Test.Var("left"));

            Fire(project, "start", a);
            string text = hud.Compose(a);
            t.True(text.Contains("Go 2 now"), "the time is put where [time] is: " + text);
            t.Equal(string.Empty, hud.Compose(b), "only for its player");
            yield return Timing.WaitForSeconds(1.15f);
            t.True(hud.Compose(a).Contains("Go 1 now"), "it ticks by itself: " + hud.Compose(a));
            t.Equal(0d, Test.Value(project, "done"), "the signal waits for the end");
            yield return Timing.WaitForSeconds(1.1f);
            t.Equal(1d, Test.Value(project, "done"), "the signal comes once at the end, on time");
            t.Equal(string.Empty, hud.Compose(a), "the countdown leaves the screen");

            Watch.Begin();
            try
            {
                hud.StartCountdown(project, "tick", new List<Player> { a }, "tick [time]", 3f, 50f, "center", 24, null);
                yield return Timing.WaitForSeconds(3.2f);
                List<string> ticks = Watch.Hints.Where(x => x.Player == a.NetworkId && x.Text.Contains("tick ")).Select(x => Regex.Match(x.Text, "tick (\\d+)").Groups[1].Value).Distinct().ToList();
                t.Equal("3,2,1", string.Join(",", ticks.Where(x => x != "0")), "the numbers that were shown");
            }
            finally
            {
                Watch.End();
            }

            hud.StartCountdown(project, "both", new List<Player> { a, b }, "x", 1f, 80f, "center", 24, "cd_both");
            yield return Timing.WaitForSeconds(1.3f);
            t.Equal(1d, Test.Value(project, "both"), "one signal for many players");

            Fire(project, "never", a);
            Fire(project, "covered", a);
            List<string> shownNow = Screen.Lines(hud.Compose(a)).Select(x => x.Text).ToList();
            t.True(shownNow.Contains("Defused") && !shownNow.Contains("1"), "a text of the same name takes its place: " + string.Join("/", shownNow));
            yield return Timing.WaitForSeconds(1.8f);
            t.Equal(0d, Test.Value(project, "never"), "a removed or covered countdown sends nothing");

            Fire(project, "long", a);
            t.True(hud.Compose(a).Contains("2:05"), "minutes and seconds: " + hud.Compose(a));
            Fire(project, "restart", a);
            yield return Timing.WaitForSeconds(1.3f);
            t.Equal(1d, Test.Value(project, "second"), "the second countdown with the same name ran");
            t.Equal(0d, Test.Value(project, "first"), "and replaced the first");
            t.Equal("5", Hud.Clock(4.2f), "time is rounded up");
            t.Equal("0", Hud.Clock(-3f), "time stops at zero");

            hud.StartCountdown(project, "odd", new List<Player> { a }, "n [time]", float.NaN, 50f, "center", 24, null);
            t.True(hud.Compose(a).Contains("n 10"), "a time that is no number gives the usual 10 seconds: " + hud.Compose(a));

            hud.StartCountdown(project, "left", new List<Player> { a, b }, "l [time]", 1f, 50f, "center", 24, "cd_left");
            NetworkServer.Destroy(b.GameObject);
            yield return Timing.WaitForSeconds(0.2f);
            hud.RemoveText(project, "left", new List<Player> { a });
            yield return Timing.WaitForSeconds(1.3f);
            t.Equal(0d, Test.Value(project, "left"), "a countdown removed from everyone who is left sends nothing");

            Fire(project, "start", a);
            t.Stop(project);
            t.Equal(string.Empty, hud.Compose(a), "stopping the project stops its countdowns");
            yield return Timing.WaitForSeconds(2.6f);
        }

        [ZTest("screen.output")]
        public static IEnumerator<float> Output(Test t)
        {
            Player a = t.Dummy("out");
            Player b = t.Dummy("out2");
            yield return Timing.WaitForSeconds(0.5f);
            ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
            {
                ["cast"] = new[] { t.B("screen.broadcast", "Text", "Duyuru {player.Nickname}", "Seconds", "4", "Replace", "true") },
                ["keep"] = new[] { t.B("screen.broadcast", "Text", "Kept", "Seconds", "4", "Replace", "false") },
                ["clear"] = new[] { t.B("screen.clearbroadcast") },
                ["console"] = new[] { t.B("screen.console", "Text", "Konsol {player.Nickname}", "Color", "red") },
                ["color"] = new[] { t.B("screen.console", "Text", "a # b", "Color", "{color}") },
            }, null, Test.Var("color", "text", "\"#ff0000\""));

            Watch.Begin();
            try
            {
                Fire(project, "cast", a);
                t.Equal(1, Watch.Broadcasts.Count, "one announcement");
                t.Equal("Duyuru out", Watch.Broadcasts[0], "its text");
                t.Equal(1, Watch.Cleared.Count, "earlier ones are replaced");
                Fire(project, "keep", a);
                t.Equal(2, Watch.Broadcasts.Count, "second announcement");
                t.Equal(1, Watch.Cleared.Count, "earlier ones are kept when asked");
                Fire(project, "clear", b);
                t.Equal(2, Watch.Cleared.Count, "clearing");
                Fire(project, "console", b);
                t.Equal("red:Konsol out2", Watch.Console.LastOrDefault(), "console message and color");
                Fire(project, "color", b);
                t.Equal("green:a # b", Watch.Console.LastOrDefault(), "a color the game does not know would break the text");
            }
            finally
            {
                Watch.End();
            }

            yield break;
        }

        private static Type AudioType(string name)
        {
            Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "AudioPlayerApi");
            return assembly?.GetType(name);
        }

        private static IDictionary Players() => (IDictionary)AudioType("AudioPlayer").GetField("AudioPlayerByName", BindingFlags.Static | BindingFlags.Public).GetValue(null);

        private static List<object> Ours() => Players().Values.Cast<object>().Where(x => ((string)x.GetType().GetProperty("Name").GetValue(x)).StartsWith("ZAMERT-Sound-", StringComparison.Ordinal)).ToList();

        private static Component Speaker(object audioPlayer) => (Component)((IDictionary)audioPlayer.GetType().GetField("SpeakersByName").GetValue(audioPlayer)).Values.Cast<object>().First();

        private static float ClipVolume(object audioPlayer)
        {
            object clip = ((IDictionary)audioPlayer.GetType().GetField("ClipsById").GetValue(audioPlayer)).Values.Cast<object>().First();
            return (float)clip.GetType().GetProperty("Volume").GetValue(clip);
        }

        private static Func<ReferenceHub, bool> Hears(object audioPlayer) => (Func<ReferenceHub, bool>)audioPlayer.GetType().GetProperty("Condition").GetValue(audioPlayer);

        private static int SpeakerToys() => UnityEngine.Object.FindObjectsByType<AdminToys.SpeakerToy>(FindObjectsSortMode.None).Length;

        private static Dictionary<ReferenceHub, float> OwnVolumes() => (Dictionary<ReferenceHub, float>)typeof(ZAMERT.ServerSettings).GetField("_playerVolume", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        [ZTest("audio.missing", ExpectsProblems = true)]
        public static IEnumerator<float> MissingFile(Test t)
        {
            Player a = t.Dummy("deaf");
            yield return Timing.WaitForSeconds(0.5f);
            string folder = ZAMERT.ZAMERTPlugin.Singleton.Config.AudioFolderPath;
            Directory.CreateDirectory(folder);
            string other = Path.Combine(folder, "zamert-test-other.mp3");
            File.WriteAllBytes(other, new byte[] { 1 });
            try
            {
                ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
                {
                    ["missing"] = new[]
                    {
                        t.B("audio.play", "Clip", "no-such-file.ogg", "Name", "x"),
                        t.B("audio.play", "Clip", "no-such-file", "Name", "x", "Loop", "true"),
                        t.B("audio.playon", "Target", "player.GameObject", "Clip", "no-such-file.ogg"),
                        t.B("audio.playfor", "Clip", "no-such-file.ogg"),
                        t.B("audio.play", "Clip", "../escape.ogg"),
                        t.B("audio.play", "Clip", "sub\\escape.ogg"),
                        t.B("audio.play", "Clip", "{empty}"),
                        t.B("audio.play", "Clip", "{{<b>\"ğüşİ}} {player.Nickname}"),
                        t.B("audio.playon", "Target", "player.GameObject", "Clip", "a|b*c?d:e"),
                        t.B("audio.playfor", "Clip", new string('n', 5000)),
                        t.B("audio.play", "Clip", "CON"),
                        t.B("audio.play", "Clip", "zamert-test-other.mp3"),
                        t.B("audio.volume", "Name", "x", "Volume", "10"),
                        t.B("audio.stop", "Name", "x"),
                        t.B("audio.stop"),
                    },
                }, null, Test.Var("empty", "text"));

                int before = Players().Count;
                Fire(project, "missing", a);
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal(0, Sounds.Instance.Count(project), "nothing plays");
                t.Equal(before, Players().Count, "nothing is left behind");
                t.Equal(0, Ours().Count, "no sound players");
                ZLog.Entry[] problems = ZLog.Recent.ToArray();
                t.True(!problems.Any(x => x.Details != null), "never an exception: " + string.Join(" | ", problems.Where(x => x.Details != null).Select(x => x.ToString())));
                string[] said = problems.Select(x => x.Message).ToArray();
                t.True(said.Count(x => x.Contains("not in the audio folder") || x.Contains("ses klasöründe yok")) >= 2, "a missing file is reported: " + string.Join(" | ", said));
                t.True(said.Any(x => x.Contains("cannot be a sound file") || x.Contains("ses dosyası adı olamaz")), "a name that cannot be a file is reported");
                t.True(said.Any(x => x.Contains("is not a .ogg file") || x.Contains(".ogg dosyası değil")), "a file that is no .ogg is reported");
                t.True(said.All(x => x.Length < 400), "messages stay short");
                t.Equal(11, said.Length, "one message for each block with a name that does not work, none for an empty one");
                t.Equal(null, Sounds.FileName("..\\x"), "names that leave the folder are refused");
                t.Equal("Boom.ogg", Sounds.FileName(" Boom.OGG "), "the extension is written small");
                t.Equal("my.sound.ogg", Sounds.FileName("my.sound"), "a dot in a name is part of it");
            }
            finally
            {
                File.Delete(other);
            }
        }

        [ZTest("audio.play")]
        public static IEnumerator<float> Play(Test t)
        {
            Type data = AudioType("AudioClipData");
            if (data == null)
            {
                t.Note("AudioPlayerApi is not installed in the test server, the sound path was not run");
                yield break;
            }

            string folder = ZAMERT.ZAMERTPlugin.Singleton.Config.AudioFolderPath;
            Directory.CreateDirectory(folder);
            string file = "zamert-test-sound.ogg";
            string path = Path.Combine(folder, file);
            File.WriteAllBytes(path, new byte[] { 1 });
            IDictionary clips = (IDictionary)AudioType("AudioClipStorage").GetProperty("AudioClips", BindingFlags.Static | BindingFlags.Public).GetValue(null);
            clips[file] = Activator.CreateInstance(data, file, 48000, 1, new float[48000 * 3]);

            Player a = t.Dummy("listener");
            Player b = t.Dummy("other");
            Player third = t.Dummy("third");
            yield return Timing.WaitForSeconds(0.5f);
            float master = Mathf.Clamp(ZAMERT.ZAMERTPlugin.Singleton.Config.AudioMasterVolume, 0f, 5f);
            int toys = SpeakerToys();
            try
            {
                ZProject project = Build(t, new Dictionary<string, ZBlockDef[]>
                {
                    ["at"] = new[] { t.B("audio.play", "Position", "vec(10, 20, 30)", "Clip", "zamert-test-sound.OGG", "Volume", "50", "Reach", "40", "Loop", "true", "Name", "boom") },
                    ["loud"] = new[] { t.B("audio.volume", "Name", "boom", "Volume", "200") },
                    ["stop"] = new[] { t.B("audio.stop", "Name", "boom") },
                    ["on"] = new[] { t.B("audio.playon", "Target", "player.GameObject", "Clip", file, "Loop", "true", "Name", "follow") },
                    ["for"] = new[] { t.B("audio.playfor", "Clip", file, "Loop", "true", "Name", "private") },
                    ["twice"] = new[] { t.B("audio.play", "Position", "vec(0, 0, 0)", "Clip", file, "Name", "same", "Loop", "true"), t.B("audio.play", "Position", "vec(0, 0, 0)", "Clip", file, "Name", "same", "Loop", "true") },
                    ["all"] = new[] { t.B("audio.stop") },
                    ["once"] = new[] { t.B("audio.play", "Position", "vec(0, 0, 0)", "Clip", file) },
                }, null);

                Fire(project, "at", a);
                Sounds sounds = Sounds.Instance;
                t.True(sounds.IsPlaying(project, "boom"), "a named sound plays");
                t.Equal(1, Ours().Count, "one sound player");
                Component speaker = Speaker(Ours()[0]);
                t.Near(0f, Vector3.Distance(new Vector3(10, 20, 30), speaker.transform.position), 0.01f, "at the place");
                t.Near(40f, (float)speaker.GetType().GetProperty("MaxDistance").GetValue(speaker), 0.01f, "with the reach");
                t.Near(0.5f * master, sounds.VolumeOf(project, "boom"), 0.001f, "volume in percent");
                Fire(project, "loud", a);
                t.Near(2f * master, sounds.VolumeOf(project, "boom"), 0.001f, "volume changed while playing");

                if (ZAMERT.ZAMERTPlugin.Singleton.Config.EnablePerClientAudioVolume)
                {
                    OwnVolumes()[b.ReferenceHub] = 0.5f;
                    yield return Timing.WaitForSeconds(1.2f);
                    List<object> voices = Ours();
                    t.Equal(2, voices.Count, "one more for the player with another volume");
                    object quiet = voices.FirstOrDefault(x => Hears(x)(b.ReferenceHub));
                    t.True(quiet != null && voices.Count(x => Hears(x)(b.ReferenceHub)) == 1 && voices.Count(x => Hears(x)(third.ReferenceHub)) == 1, "everyone hears exactly one of them");
                    t.Near(1f * master, quiet == null ? 0f : ClipVolume(quiet), 0.001f, "half as loud for that player");
                    OwnVolumes()[b.ReferenceHub] = 0f;
                    yield return Timing.WaitForSeconds(1.2f);
                    t.Equal(1, Ours().Count, "no own sound for someone who turned it off");
                    t.True(!Hears(Ours()[0])(b.ReferenceHub) && Hears(Ours()[0])(third.ReferenceHub), "who turned it off hears nothing");
                    OwnVolumes().Remove(b.ReferenceHub);
                    yield return Timing.WaitForSeconds(1.2f);
                }

                Fire(project, "stop", a);
                yield return Timing.WaitForOneFrame;
                yield return Timing.WaitForOneFrame;
                t.True(!sounds.IsPlaying(project, "boom"), "stopped by name");
                t.Equal(0, Ours().Count, "its player is gone");
                t.Equal(toys, SpeakerToys(), "and its speaker too");

                Fire(project, "on", a);
                Vector3 start = a.Position;
                a.Position = start + new Vector3(0f, 0f, 7f);
                yield return Timing.WaitForSeconds(0.3f);
                t.Near(0f, Vector3.Distance(a.Position, Speaker(Ours()[0]).transform.position), 0.5f, "the sound moves with the object");
                NetworkServer.Destroy(a.GameObject);
                yield return Timing.WaitForSeconds(0.5f);
                t.True(!sounds.IsPlaying(project, "follow"), "it stops with the object");

                Fire(project, "for", b);
                object only = Ours().First();
                Func<ReferenceHub, bool> condition = Hears(only);
                t.True(condition != null && condition(b.ReferenceHub), "the chosen player hears it");
                t.True(condition != null && !condition(third.ReferenceHub), "nobody else does");
                Fire(project, "all", b);
                yield return Timing.WaitForOneFrame;
                yield return Timing.WaitForOneFrame;
                t.Equal(0, Ours().Count, "stop without a name stops every sound of the project");

                Fire(project, "twice", b);
                t.Equal(1, sounds.Count(project), "a name plays once, the second start replaces the first");
                Fire(project, "once", b);
                t.Equal(2, sounds.Count(project), "a sound without a name");
                t.Stop(project);
                yield return Timing.WaitForOneFrame;
                yield return Timing.WaitForOneFrame;
                t.Equal(0, sounds.Count(project), "a stopped project has no sounds");
                t.Equal(0, Ours().Count, "and nothing is left behind");
                t.Equal(toys, SpeakerToys(), "no speakers either");
            }
            finally
            {
                OwnVolumes().Clear();
                clips.Remove(file);
                File.Delete(path);
            }
        }
    }
}
