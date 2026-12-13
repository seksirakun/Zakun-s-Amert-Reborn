using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ZamertNext.Features
{
    public sealed class HudFrame
    {
        public string Text;

        public float Height = 50f;

        public bool Centred;

        public string Align = "center";

        public float Size = 24f;
    }

    public static class HudLayout
    {
        public const float ScreenHeight = 1080f;
        public const float LineWidth = 1200f;

        public const float HintCentre = 395f;

        private const float Ascent = 0.928f;
        private const float Descent = 0.244f;
        private const float LineSpacing = 1.2f;
        private const float BoldExtra = 0.07f;

        private const float Origin = ScreenHeight - HintCentre + (Ascent - Descent) / 2f;

        private const float Spare = 0.97f;

        private const int MaxText = 3000;
        private const int MaxHint = 20000;
        private const int MaxTagLength = 80;
        private const string TopMark = "<line-height=0><voffset=1200px><size=1><color=#00000000>.</color></size></voffset>\n";
        private const string BottomMark = "<voffset=-1200px><size=1><color=#00000000>.</color></size></voffset>";

        private static readonly HashSet<string> Paired = new HashSet<string>(StringComparer.Ordinal)
        {
            "a", "align", "allcaps", "b", "color", "cspace", "font", "font-weight", "gradient", "i", "indent", "line-indent", "link",
            "lowercase", "margin", "margin-left", "margin-right", "mark", "material", "mspace", "nobr", "noparse", "rotate", "s",
            "scale", "size", "smallcaps", "style", "sub", "sup", "u", "uppercase", "voffset", "width",
        };

        private static readonly HashSet<string> Single = new HashSet<string>(StringComparer.Ordinal)
        {
            "alpha", "br", "cr", "lang", "line-height", "nbsp", "pos", "shy", "space", "sprite", "zwj", "zwsp",
        };

        private static readonly float[] Ascii =
        {
            21.89f, 20.3f, 25.84f, 52.34f, 49.88f, 66.48f, 55.38f, 15.3f, 28.7f, 29.31f, 38.19f, 50.8f, 17.23f, 25.75f, 21.48f, 35.73f,
            49.88f, 49.88f, 49.88f, 49.88f, 49.88f, 49.88f, 49.88f, 49.88f, 49.88f, 49.88f, 18.89f, 17.53f, 46.02f, 49.8f, 46.62f, 40.88f,
            82.17f, 56.2f, 55.16f, 58.45f, 58.94f, 51.2f, 50.62f, 61.53f, 63.67f, 23.95f, 49.53f, 56.78f, 47.42f, 77.88f, 63.89f, 60.91f,
            55.42f, 60.91f, 57.12f, 53.31f, 53.75f, 59.16f, 55.5f, 80.69f, 55.06f, 53.88f, 53.83f, 21.58f, 35.47f, 21.58f, 37.44f, 38.84f,
            25.7f, 48.2f, 49.88f, 46.36f, 50.02f, 46.5f, 29.8f, 49.92f, 49.39f, 20.17f, 20.52f, 44.08f, 20.17f, 79.77f, 49.44f, 50.41f,
            49.88f, 50.19f, 30.28f, 45.58f, 28.92f, 49.44f, 43.28f, 67.86f, 43.77f, 42.77f, 43.77f, 29.7f, 19.86f, 29.7f, 61.61f,
        };

        private static readonly float[] Latin =
        {
            21.89f, 19.86f, 49f, 51.42f, 65.08f, 46.41f, 19.52f, 54.45f, 38.72f, 71.94f, 39.81f, 41f, 49.09f, 25.75f, 72.16f, 38.41f,
            34.02f, 47.69f, 32.52f, 32.52f, 25.31f, 50.09f, 42.77f, 22.11f, 21.89f, 32.52f, 40.52f, 40.78f, 65.22f, 68.03f, 69.88f, 41.31f,
            56.2f, 56.2f, 56.2f, 56.2f, 56.2f, 56.2f, 81.95f, 58.45f, 51.2f, 51.2f, 51.2f, 51.2f, 23.95f, 23.95f, 23.95f, 23.95f,
            60.25f, 63.89f, 60.91f, 60.91f, 60.91f, 60.91f, 60.91f, 47.11f, 60.91f, 59.16f, 59.16f, 59.16f, 59.16f, 53.88f, 53.34f, 52.73f,
            48.2f, 48.2f, 48.2f, 48.2f, 48.2f, 48.2f, 76.11f, 46.36f, 46.5f, 46.5f, 46.5f, 46.5f, 20.05f, 20.05f, 20.05f, 20.05f,
            52.34f, 49.44f, 50.41f, 50.41f, 50.41f, 50.41f, 50.41f, 51.16f, 50.09f, 49.44f, 49.44f, 49.44f, 49.44f, 42.77f, 50.53f, 42.77f,
        };

        private struct Atom
        {
            public string Text;

            public string Tag;

            public bool Closing;
            public bool Newline;
            public bool Space;
            public float Width;
            public float Size;

            public float Offset;

            public float Limit;

            public float? Jump;
        }

        private sealed class Style
        {
            private readonly List<KeyValuePair<string, float>> _values = new List<KeyValuePair<string, float>>();

            public void Push(string name, float value) => _values.Add(new KeyValuePair<string, float>(name, value));

            public void Pop(string name)
            {
                int index = _values.FindLastIndex(x => x.Key == name);
                if (index >= 0)
                    _values.RemoveAt(index);
                if (name == "margin")
                    _values.RemoveAll(x => x.Key.StartsWith("margin", StringComparison.Ordinal));
            }

            public float Get(string name, float fallback)
            {
                int index = _values.FindLastIndex(x => x.Key == name);
                return index >= 0 ? _values[index].Value : fallback;
            }

            public float Limit => Math.Max(100f, Math.Min(Get("width", LineWidth), LineWidth)
                - Get("indent", 0f) - 2f * Get("margin", 0f) - Get("margin-left", 0f) - Get("margin-right", 0f)) * Spare;
        }

        public struct Placement
        {
            public float Top;
            public float Bottom;
            public int Lines;
        }

        public static string Build(IReadOnlyList<HudFrame> frames) => Build(frames, null);

        public static string Build(IReadOnlyList<HudFrame> frames, List<Placement> placements)
        {
            StringBuilder result = new StringBuilder();
            foreach (HudFrame frame in frames)
            {
                if (frame == null || string.IsNullOrWhiteSpace(frame.Text))
                    continue;

                int before = result.Length;
                Placement placement = Draw(result, frame);
                if (result.Length > MaxHint)
                {
                    result.Length = before;
                    break;
                }

                if (result.Length > before)
                    placements?.Add(placement);
            }

            return result.Length == 0 ? string.Empty : TopMark + result + BottomMark;
        }

        public static Placement Measure(HudFrame frame) => Draw(null, frame);

        public static string Clean(string text, int max)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            int length = Math.Min(text.Length, max);
            char[] repaired = null;
            for (int i = 0; i < length; i++)
            {
                if (char.IsHighSurrogate(text[i]) && i + 1 < length && char.IsLowSurrogate(text[i + 1]))
                {
                    i++;
                    continue;
                }

                if (char.IsSurrogate(text[i]))
                {
                    repaired = repaired ?? text.ToCharArray(0, length);
                    repaired[i] = '�';
                }
            }

            return repaired != null ? new string(repaired) : length < text.Length ? text.Substring(0, length) : text;
        }

        private static Placement Draw(StringBuilder output, HudFrame frame)
        {
            float baseSize = Clamp(frame.Size, 4f, 200f);
            List<List<Atom>> lines = Break(Atoms(Clean(frame.Text, MaxText), baseSize));
            List<float> sizes = lines.Select(line => line.Where(x => x.Tag == null).Select(x => x.Size).DefaultIfEmpty(baseSize).Max()).ToList();

            int count = 0;
            float total = 0f;
            while (count < lines.Count && (count == 0 || total + sizes[count] * LineSpacing <= ScreenHeight))
                total += sizes[count++] * LineSpacing;

            float top = (100f - Clamp(frame.Height, 0f, 100f)) / 100f * ScreenHeight - (frame.Centred ? total / 2f : 0f);
            top = Math.Max(0f, Math.Min(top, ScreenHeight - total));
            Placement placement = new Placement { Top = top, Bottom = top + total, Lines = count };
            if (output == null)
                return placement;

            string align = AlignOf(frame.Align);
            List<Atom> open = new List<Atom>();
            string alpha = null;
            float y = top;
            for (int i = 0; i < count; i++)
            {
                float offset = Origin - (y + sizes[i] * Ascent);
                y += sizes[i] * LineSpacing;

                StringBuilder body = new StringBuilder(alpha);
                foreach (Atom tag in open)
                    body.Append(tag.Tag == "voffset" ? Voffset(offset + tag.Offset) : tag.Text);

                bool visible = false;
                foreach (Atom atom in lines[i])
                {
                    if (atom.Tag == null || !Paired.Contains(atom.Tag))
                    {
                        body.Append(atom.Text);
                        visible |= atom.Width > 0f && !atom.Space;
                        if (atom.Tag == "alpha")
                            alpha = atom.Text;
                    }
                    else if (!atom.Closing)
                    {
                        open.Add(atom);
                        body.Append(atom.Tag == "voffset" ? Voffset(offset + atom.Offset) : atom.Text);
                    }
                    else
                    {
                        string group = Group(atom.Tag);
                        int index = open.FindLastIndex(x => Group(x.Tag) == group);
                        if (index < 0)
                            continue;
                        open.RemoveAt(index);
                        if (group == "margin")
                            open.RemoveAll(x => Group(x.Tag) == group);

                        if (group == "voffset")
                            body.Append(Voffset(offset + open.LastOrDefault(x => x.Tag == "voffset").Offset));
                        else
                            body.Append("</").Append(group).Append('>');
                    }
                }

                for (int k = open.Count - 1; k >= 0; k--)
                    body.Append("</").Append(Group(open[k].Tag)).Append('>');
                if (alpha != null)
                    body.Append("<alpha=#FF>");

                if (visible)
                {
                    output.Append("<align=").Append(align).Append('>').Append(Voffset(offset)).Append("<size=").Append(Number(baseSize)).Append('>')
                        .Append(body).Append("</size></voffset>\n</align>");
                }
            }

            return placement;
        }

        private static string Voffset(float offset) => "<voffset=" + Number(offset) + "px>";

        private static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        private static string Group(string tag) => tag.StartsWith("margin", StringComparison.Ordinal) ? "margin" : tag;

        private static string AlignOf(string align)
        {
            switch ((align ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "left": return "left";
                case "right": return "right";
                default: return "center";
            }
        }

        private static float Clamp(float value, float min, float max) => float.IsNaN(value) ? min : Math.Max(min, Math.Min(max, value));

        private static List<Atom> Atoms(string text, float baseSize)
        {
            List<Atom> atoms = new List<Atom>();
            Style style = new Style();
            bool noparse = false;
            text = text.Replace("\r\n", "\n").Replace('\r', '\n');

            void Character(string characters, float width)
            {
                float size = style.Get("size", baseSize);
                atoms.Add(new Atom { Text = characters, Space = characters[0] == ' ', Width = width, Size = size, Limit = style.Limit });
            }

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<' && TryTag(text, i, out string name, out bool closing, out string value, out int length) && (!noparse || closing && name == "noparse"))
                {
                    string whole = text.Substring(i, length);
                    i += length - 1;
                    if (name == "br")
                        atoms.Add(new Atom { Newline = true });
                    else if (name != "line-height")
                        atoms.Add(Tagged(whole, name, closing, value, style, baseSize));

                    if (name == "noparse")
                        noparse = !closing;
                    continue;
                }

                if (c == '\\')
                {
                    char next = i + 1 < text.Length ? text[i + 1] : '\0';
                    if (next == 'n' || next == 'v')
                        atoms.Add(new Atom { Newline = true });
                    else if (next == 't')
                        Character("    ", 4f * Width(' ', style, baseSize));
                    else if (next != 'r')
                        Character("\\\\", Width('\\', style, baseSize));
                    if (next == 'n' || next == 'v' || next == 't' || next == 'r' || next == '\\')
                        i++;
                    continue;
                }

                if (c == '\n')
                    atoms.Add(new Atom { Newline = true });
                else if (c == '\t')
                    Character("    ", 4f * Width(' ', style, baseSize));
                else if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    Character(text.Substring(i++, 2), 1.2f * style.Get("size", baseSize));
                else if (!char.IsControl(c))
                    Character(c.ToString(), Width(c, style, baseSize));
            }

            return atoms;
        }

        private static Atom Tagged(string whole, string name, bool closing, string value, Style style, float baseSize)
        {
            Atom atom = new Atom { Text = whole, Tag = name, Closing = closing };
            float size = style.Get("size", baseSize);
            string key = name == "uppercase" || name == "allcaps" || name == "lowercase" || name == "smallcaps" ? "case" : name;
            if (closing)
            {
                style.Pop(key);
                if (name == "alpha")
                    atom.Text = "<alpha=#FF>";
            }
            else
            {
                switch (name)
                {
                    case "size":
                        float number = Length(value, baseSize, baseSize, float.NaN);
                        bool relative = value.StartsWith("+", StringComparison.Ordinal) || value.StartsWith("-", StringComparison.Ordinal);
                        float wanted = float.IsNaN(number) ? size : Clamp(relative ? size + number : number, 4f, 200f);
                        style.Push("size", wanted);
                        atom.Text = "<size=" + Number(wanted) + ">";
                        break;
                    case "voffset":
                        atom.Offset = Clamp(Length(value, size, 0f, 0f), -200f, 200f);
                        break;
                    case "b":
                        style.Push("b", 1f);
                        break;
                    case "uppercase":
                    case "allcaps":
                        style.Push("case", 1f);
                        break;
                    case "lowercase":
                        style.Push("case", -1f);
                        break;
                    case "smallcaps":
                        style.Push("case", 0f);
                        break;
                    case "cspace":
                    case "mspace":
                    case "indent":
                    case "margin":
                    case "margin-left":
                    case "margin-right":
                    case "width":
                        style.Push(name, Length(value, size, LineWidth, name == "width" ? LineWidth : 0f));
                        break;
                    case "space":
                        atom.Width = Length(value, size, LineWidth, 0f);
                        break;
                    case "nbsp":
                        atom.Width = Ascii[0] / 90f * size;
                        break;
                    case "sprite":
                        atom.Width = 1.2f * size;
                        break;
                    case "pos":
                        atom.Jump = Length(value, size, LineWidth, 0f);
                        break;
                }
            }

            atom.Size = size;
            atom.Limit = style.Limit;
            return atom;
        }

        private static float Length(string value, float em, float whole, float fallback)
        {
            string number = value;
            float factor = 1f;
            if (number.EndsWith("%", StringComparison.Ordinal))
            {
                factor = whole / 100f;
                number = number.Substring(0, number.Length - 1);
            }
            else if (number.EndsWith("em", StringComparison.OrdinalIgnoreCase))
            {
                factor = em;
                number = number.Substring(0, number.Length - 2);
            }
            else if (number.EndsWith("px", StringComparison.OrdinalIgnoreCase))
            {
                number = number.Substring(0, number.Length - 2);
            }

            return float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) && !float.IsNaN(parsed) && !float.IsInfinity(parsed)
                ? parsed * factor
                : fallback;
        }

        private static float Width(char c, Style style, float baseSize)
        {
            float spacing = style.Get("cspace", 0f);
            float monospace = style.Get("mspace", 0f);
            if (monospace > 0f)
                return monospace + spacing;

            int letterCase = (int)style.Get("case", 0f);
            float scale = 1f;
            if (letterCase < 0)
                c = char.ToLowerInvariant(c);
            else if (char.IsLower(c))
            {
                c = char.ToUpperInvariant(c);
                scale = letterCase == 0 ? 0.8f : 1f;
            }

            float size = style.Get("size", baseSize);
            return Advance(c) / 90f * size * scale + (style.Get("b", 0f) > 0f ? BoldExtra * size : 0f) + spacing;
        }

        private static float Advance(char c)
        {
            if (c >= ' ' && c <= '~')
                return Ascii[c - ' '];
            if (c >= ' ' && c <= 'ÿ')
                return Latin[c - ' '];

            switch (c)
            {
                case 'Ğ':
                case 'ğ':
                    return Advance(c == 'Ğ' ? 'G' : 'g');
                case 'Ş':
                case 'ş':
                    return Advance(c == 'Ş' ? 'S' : 's');
                case 'İ':
                    return Advance('I');
                case 'ı':
                    return Advance('i');
            }

            if (c >= '̀' && c <= 'ͯ' || c >= '​' && c <= '‏' || c >= '︀' && c <= '️' || c == '⁠')
                return 0f;
            return c >= '⺀' ? 90f : 70f;
        }

        private static bool TryTag(string text, int start, out string name, out bool closing, out string value, out int length)
        {
            name = null;
            value = null;
            closing = false;
            length = 0;
            int end = text.IndexOf('>', start + 1);
            if (end < 0 || end - start > MaxTagLength)
                return false;

            closing = text[start + 1] == '/';
            int from = start + (closing ? 2 : 1);
            string inner = text.Substring(from, Math.Max(0, end - from));
            if (inner.IndexOf('<') >= 0 || inner.IndexOf('\n') >= 0)
                return false;

            int split = inner.IndexOfAny(new[] { '=', ' ' });
            name = (split < 0 ? inner : inner.Substring(0, split)).ToLowerInvariant();
            value = split < 0 ? string.Empty : inner.Substring(split + 1).Trim().Trim('"', '\'');
            if (name.StartsWith("#", StringComparison.Ordinal))
            {
                value = name;
                name = "color";
            }

            length = end - start + 1;
            return Paired.Contains(name) || Single.Contains(name);
        }

        private static List<List<Atom>> Break(List<Atom> atoms)
        {
            List<List<Atom>> lines = new List<List<Atom>>();
            List<Atom> line = new List<Atom>();
            float width = 0f;
            int characters = 0;
            int space = -1;
            foreach (Atom atom in atoms)
            {
                if (atom.Newline)
                {
                    lines.Add(line);
                    line = new List<Atom>();
                    width = 0f;
                    characters = 0;
                    space = -1;
                    continue;
                }

                line.Add(atom);
                width = (atom.Jump ?? width) + atom.Width;
                if (atom.Tag != null)
                    continue;

                characters++;
                if (atom.Space)
                {
                    space = line.Count - 1;
                    continue;
                }

                if (width <= atom.Limit || characters < 2)
                    continue;

                int cut = space >= 0 ? space + 1 : line.Count - 1;
                List<Atom> rest = line.GetRange(cut, line.Count - cut);
                line.RemoveRange(cut, line.Count - cut);
                lines.Add(line);
                line = rest;
                width = rest.Sum(x => x.Width);
                characters = rest.Count(x => x.Tag == null);
                space = -1;
            }

            lines.Add(line);
            return lines;
        }
    }
}
