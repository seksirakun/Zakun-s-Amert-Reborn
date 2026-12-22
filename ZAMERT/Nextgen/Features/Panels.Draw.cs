using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using DisplayKit.Elements;
using LabApi.Features.Wrappers;
using Mirror;
using UnityEngine;
using UnityEngine.UIElements;
using DestroyCanvasMessage = DisplayKit.Messages.DestroyCanvasMessage;

namespace ZamertNext.Features
{
    public enum PanelKind
    {
        Box,
        Bar,
        Table,
        Title,
        Fade,
        Cinema,
    }

    public sealed class PanelLook
    {
        public static readonly Color DefaultAccent = new Color(1f, 0.71f, 0.25f, 1f);
        public static readonly Color DefaultBack = new Color(0.035f, 0.043f, 0.063f, 0.8f);

        public PanelKind Kind { get; set; }

        public string Place { get; set; } = "topright";

        public string Title { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        public float Value { get; set; }

        public List<string[]> Rows { get; set; } = new List<string[]>();

        public float Width { get; set; } = 420f;

        public float Size { get; set; } = 24f;

        public Color Accent { get; set; } = DefaultAccent;

        public Color Back { get; set; } = DefaultBack;

        public float Opacity { get; set; } = 1f;

        public static List<string[]> ReadRows(string text, int max)
        {
            List<string[]> rows = new List<string[]>();
            if (string.IsNullOrEmpty(text))
                return rows;
            foreach (string line in text.Replace("\r", string.Empty).Split('\n'))
            {
                if (rows.Count >= max)
                    break;
                if (!string.IsNullOrWhiteSpace(line))
                    rows.Add(line.Split('|').Take(PanelSheet.MaxColumns).Select(x => x.Trim()).ToArray());
            }

            return rows;
        }
    }

    public sealed class PanelSheet
    {
        public const int MaxColumns = 6;

        private static readonly Color Ink = new Color(0.95f, 0.96f, 0.98f, 1f);
        private static readonly Color Soft = new Color(0.8f, 0.83f, 0.88f, 1f);
        private static readonly Color Track = new Color(1f, 1f, 1f, 0.14f);
        private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        private static readonly List<KeyValuePair<float, DisplayCanvas>> Retired = new List<KeyValuePair<float, DisplayCanvas>>();

        private sealed class Part
        {
            public DisplayElement Box;
            public DisplayText Title;
            public DisplayText Text;
            public DisplayText Number;
            public DisplayElement Fill;
            public DisplayElement Rest;
            public readonly List<DisplayText> Cells = new List<DisplayText>();
            public string LastTitle;
            public string LastText;
            public string LastNumber;
            public string[] LastCells;
            public float LastValue = float.NaN;
            public float LastOpacity = float.NaN;
            public Color? LastAccent;
            public Color? LastBack;
        }

        private readonly Player _player;
        private readonly string _place;
        private readonly List<Part> _parts = new List<Part>();
        private List<PanelLook> _looks = new List<PanelLook>();
        private string _shape = string.Empty;

        public PanelSheet(Player player, string place)
        {
            _player = player;
            _place = place;
        }

        public DisplayCanvas Canvas { get; private set; }

        public int Builds { get; private set; }

        public void Show(List<PanelLook> looks)
        {
            _looks = looks;
            if (looks.Count == 0)
            {
                Close();
                return;
            }

            string shape = Shape(looks);
            if (Canvas == null || shape != _shape)
            {
                DisplayCanvas old = Canvas;
                _shape = shape;
                Build();
                Retire(old);
                return;
            }

            Fill(false);
        }

        public void Close()
        {
            DisplayCanvas old = Canvas;
            Canvas = null;
            _parts.Clear();
            _shape = string.Empty;
            Retire(old);
        }

        public static void Sweep(float now)
        {
            for (int i = Retired.Count - 1; i >= 0; i--)
            {
                if (Retired[i].Key > now)
                    continue;
                DisplayCanvas canvas = Retired[i].Value;
                Retired.RemoveAt(i);
                canvas.Destroy();
            }
        }

        private static void Retire(DisplayCanvas canvas)
        {
            if (canvas == null)
                return;

            using (NetworkWriterPooled writer = NetworkWriterPool.Get())
            {
                writer.WriteUShort(NetworkMessageId<DestroyCanvasMessage>.Id);
                writer.WriteInt(canvas.Id ?? 0);
                foreach (int id in canvas.Observers.Keys.ToList())
                    if (NetworkServer.connections.TryGetValue(id, out NetworkConnectionToClient connection))
                        connection.Send(writer.ToArraySegment());
            }

            canvas.Observers.Clear();
            Retired.Add(new KeyValuePair<float, DisplayCanvas>(Time.time + 15f, canvas));
        }

        private static string Shape(List<PanelLook> looks)
        {
            StringBuilder text = new StringBuilder();
            foreach (PanelLook look in looks)
            {
                text.Append((int)look.Kind).Append(string.IsNullOrEmpty(look.Title) ? '-' : 't').Append(string.IsNullOrEmpty(look.Text) ? '-' : 'x')
                    .Append(look.Width.ToString(CultureInfo.InvariantCulture)).Append('/').Append(look.Size.ToString(CultureInfo.InvariantCulture));
                if (look.Kind == PanelKind.Table)
                    text.Append('[').Append(string.Join(",", look.Rows.Select(x => x.Length))).Append(']');
                text.Append(';');
            }

            return text.ToString();
        }

        private void Build()
        {
            Builds++;
            _parts.Clear();
            DisplayCanvas canvas = DisplayCanvas.Create();
            Canvas = canvas;
            canvas.Position.Position = Position.Absolute;
            canvas.Position.Left = Pixels(0f);
            canvas.Position.Right = Pixels(0f);
            canvas.Position.Top = Pixels(0f);
            canvas.Position.Bottom = Pixels(0f);

            PanelKind first = _looks[0].Kind;
            canvas.SortOrder = first == PanelKind.Fade ? 20 : first == PanelKind.Cinema ? 30 : first == PanelKind.Title ? 40 : 10;
            DisplayElement area = first == PanelKind.Fade || first == PanelKind.Cinema ? null : Area(canvas);
            foreach (PanelLook look in _looks)
                _parts.Add(Make(look, area, canvas));
            Fill(true);

            canvas.OnPlayerCanvasConstructed += _ =>
            {
                if (Canvas == canvas)
                    Fill(true);
            };
            if (_player != null && !_player.IsDestroyed && _player.IsPlayer)
                canvas.Spawn(_player.ReferenceHub);
        }

        private DisplayElement Area(DisplayCanvas canvas)
        {
            DisplayElement area = canvas.AddElement();
            area.Position.Position = Position.Absolute;
            area.Flex.Direction = FlexDirection.Column;
            area.Position.Left = Percent(2.2f);
            area.Position.Right = Percent(2.2f);

            bool top = _place.StartsWith("top", StringComparison.Ordinal);
            bool bottom = _place.StartsWith("bottom", StringComparison.Ordinal);
            if (_place == "title")
            {
                area.Position.Top = Percent(20f);
            }
            else if (top)
            {
                area.Position.Top = Percent(4f);
            }
            else if (bottom)
            {
                area.Position.Bottom = Percent(18f);
            }
            else
            {
                area.Position.Top = Percent(4f);
                area.Position.Bottom = Percent(18f);
                area.Align.JustifyContent = Justify.Center;
            }

            area.Align.AlignItems = _place.EndsWith("left", StringComparison.Ordinal) ? Align.FlexStart
                : _place.EndsWith("right", StringComparison.Ordinal) ? Align.FlexEnd : Align.Center;
            return area;
        }

        private static Part Make(PanelLook look, DisplayElement area, DisplayCanvas canvas)
        {
            switch (look.Kind)
            {
                case PanelKind.Fade: return MakeFade(canvas);
                case PanelKind.Cinema: return MakeCinema(canvas);
                case PanelKind.Title: return MakeTitle(look, area);
                default: return MakeBox(look, area);
            }
        }

        private static Part MakeFade(DisplayCanvas canvas)
        {
            Part part = new Part { Box = canvas.AddElement() };
            part.Box.Position.Position = Position.Absolute;
            part.Box.Position.Left = Pixels(-20f);
            part.Box.Position.Right = Pixels(-20f);
            part.Box.Position.Top = Pixels(-20f);
            part.Box.Position.Bottom = Pixels(-20f);
            return part;
        }

        private static Part MakeCinema(DisplayCanvas canvas)
        {
            Part part = new Part { Fill = canvas.AddElement(), Rest = canvas.AddElement() };
            foreach (DisplayElement bar in new[] { part.Fill, part.Rest })
            {
                bar.Position.Position = Position.Absolute;
                bar.Position.Left = Pixels(-20f);
                bar.Position.Right = Pixels(-20f);
            }

            part.Fill.Position.Top = Pixels(-2f);
            part.Rest.Position.Bottom = Pixels(-2f);
            return part;
        }

        private static Part MakeTitle(PanelLook look, DisplayElement area)
        {
            Part part = new Part { Box = area.AddElement() };
            part.Box.Flex.Direction = FlexDirection.Column;
            part.Box.Align.AlignItems = Align.Center;
            part.Title = Words(part.Box, look.Size, Ink, true, TextAnchor.MiddleCenter);
            Shadow(part.Title);
            if (!string.IsNullOrEmpty(look.Text))
            {
                part.Text = Words(part.Box, Mathf.Max(14f, look.Size * 0.42f), Ink, false, TextAnchor.MiddleCenter);
                Shadow(part.Text);
            }

            return part;
        }

        private static Part MakeBox(PanelLook look, DisplayElement area)
        {
            Part part = new Part { Box = area.AddElement() };
            DisplayElement box = part.Box;
            box.Flex.Direction = FlexDirection.Column;
            box.Flex.Shrink = 0f;
            box.Size.Width = Pixels(look.Width);
            box.Size.MaxWidth = Percent(100f);
            box.Spacing.PaddingLeft = Pixels(16f);
            box.Spacing.PaddingRight = Pixels(16f);
            box.Spacing.PaddingTop = Pixels(10f);
            box.Spacing.PaddingBottom = Pixels(10f);
            box.Spacing.MarginBottom = Pixels(10f);
            box.Border.LeftWidth = 4f;
            box.Border.TopLeftRadius = Pixels(6f);
            box.Border.TopRightRadius = Pixels(6f);
            box.Border.BottomLeftRadius = Pixels(6f);
            box.Border.BottomRightRadius = Pixels(6f);

            float small = Mathf.Max(10f, look.Size * 0.85f);
            if (look.Kind == PanelKind.Bar)
            {
                DisplayElement line = Row(box);
                part.Title = Words(line, look.Size, Ink, true, TextAnchor.MiddleLeft);
                part.Title.Flex.Grow = 1f;
                part.Title.Flex.Shrink = 1f;
                part.Number = Words(line, look.Size, Soft, false, TextAnchor.MiddleRight);
                part.Number.Flex.Shrink = 0f;

                DisplayElement track = box.AddElement();
                track.Flex.Direction = FlexDirection.Row;
                track.Size.Height = Pixels(Mathf.Clamp(look.Size * 0.5f, 6f, 40f));
                track.Spacing.MarginTop = Pixels(6f);
                track.Background.Color = Track;
                track.Display.Overflow = Overflow.Hidden;
                Round(track, 4f);
                part.Fill = track.AddElement();
                part.Fill.Size.Height = Percent(100f);
                Round(part.Fill, 4f);
                if (!string.IsNullOrEmpty(look.Text))
                    part.Text = Words(box, small, Soft, false, TextAnchor.UpperLeft);
                return part;
            }

            if (!string.IsNullOrEmpty(look.Title))
                part.Title = Words(box, look.Size * 1.1f, Ink, true, TextAnchor.UpperLeft);
            if (look.Kind == PanelKind.Table)
            {
                foreach (string[] row in look.Rows)
                {
                    DisplayElement line = Row(box);
                    line.Spacing.MarginTop = Pixels(3f);
                    for (int i = 0; i < row.Length; i++)
                    {
                        DisplayText cell = Words(line, look.Size, Ink, false, i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                        cell.Flex.Basis = Percent(0f);
                        cell.Flex.Grow = i == 0 ? 2f : 1f;
                        cell.Flex.Shrink = 1f;
                        part.Cells.Add(cell);
                    }
                }

                return part;
            }

            if (!string.IsNullOrEmpty(look.Text))
                part.Text = Words(box, look.Size, Ink, false, TextAnchor.UpperLeft);
            return part;
        }

        private static DisplayElement Row(DisplayElement parent)
        {
            DisplayElement line = parent.AddElement();
            line.Flex.Direction = FlexDirection.Row;
            line.Align.JustifyContent = Justify.SpaceBetween;
            line.Align.AlignItems = Align.Center;
            return line;
        }

        private static void Round(DisplayElement element, float radius)
        {
            element.Border.TopLeftRadius = Pixels(radius);
            element.Border.TopRightRadius = Pixels(radius);
            element.Border.BottomLeftRadius = Pixels(radius);
            element.Border.BottomRightRadius = Pixels(radius);
        }

        private static DisplayText Words(DisplayElement parent, float size, Color color, bool bold, TextAnchor anchor)
        {
            DisplayText text = parent.AddText(string.Empty);
            text.Text.FontSize = Pixels(size);
            text.Text.Color = color;
            text.Text.Align = anchor;
            text.Text.Wrap = WhiteSpace.Normal;
            if (bold)
                text.Text.FontStyle = FontStyle.Bold;
            return text;
        }

        private static void Shadow(DisplayText text)
        {
            text.Text.TextShadow = new TextShadow { offset = new Vector2(2f, 2f), blurRadius = 6f, color = new Color(0f, 0f, 0f, 0.85f) };
        }

        private void Fill(bool all)
        {
            for (int i = 0; i < _parts.Count && i < _looks.Count; i++)
                Fill(_parts[i], _looks[i], all);
        }

        private static void Fill(Part part, PanelLook look, bool all)
        {
            Write(part.Title, look.Title, ref part.LastTitle, all);
            Write(part.Text, look.Text, ref part.LastText, all);

            if (part.Cells.Count > 0)
            {
                string[] cells = look.Rows.SelectMany(x => x).ToArray();
                part.LastCells = part.LastCells ?? new string[part.Cells.Count];
                for (int i = 0; i < part.Cells.Count && i < cells.Length; i++)
                    Write(part.Cells[i], cells[i], ref part.LastCells[i], all);
            }

            float value = float.IsNaN(look.Value) ? 0f : Mathf.Clamp(look.Value, 0f, 100f);
            if (all || !Mathf.Approximately(value, part.LastValue))
            {
                part.LastValue = value;
                if (look.Kind == PanelKind.Cinema)
                {
                    part.Fill.Size.Height = Percent(value * 0.12f);
                    part.Rest.Size.Height = Percent(value * 0.12f);
                }
                else if (part.Fill != null)
                {
                    part.Fill.Size.Width = Percent(value);
                }
            }

            if (part.Number != null)
                Write(part.Number, Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture) + "%", ref part.LastNumber, all);

            float opacity = float.IsNaN(look.Opacity) ? 1f : Mathf.Clamp01(look.Opacity);
            if (part.Box != null && (all || !Mathf.Approximately(opacity, part.LastOpacity)))
            {
                part.LastOpacity = opacity;
                part.Box.Display.Opacity = opacity;
            }

            if (all || part.LastAccent != look.Accent || part.LastBack != look.Back)
            {
                part.LastAccent = look.Accent;
                part.LastBack = look.Back;
                Paint(part, look);
            }
        }

        private static void Paint(Part part, PanelLook look)
        {
            switch (look.Kind)
            {
                case PanelKind.Fade:
                    part.Box.Background.Color = look.Accent;
                    break;
                case PanelKind.Cinema:
                    part.Fill.Background.Color = look.Accent;
                    part.Rest.Background.Color = look.Accent;
                    break;
                case PanelKind.Title:
                    part.Box.Background.Color = Clear;
                    part.Title.Text.Color = look.Accent;
                    break;
                default:
                    part.Box.Background.Color = look.Back;
                    part.Box.Border.LeftColor = look.Accent;
                    if (part.Fill != null)
                        part.Fill.Background.Color = look.Accent;
                    else if (part.Title != null)
                        part.Title.Text.Color = look.Accent;
                    break;
            }
        }

        private static void Write(DisplayText target, string text, ref string last, bool all)
        {
            if (target == null)
                return;
            string clean = HudLayout.Clean(text, Panels.MaxText);
            if (!all && clean == last)
                return;
            last = clean;
            target.Content = clean;
        }

        private static StyleLength Pixels(float value) => new StyleLength(new Length(value, LengthUnit.Pixel));

        private static StyleLength Percent(float value) => new StyleLength(new Length(value, LengthUnit.Percent));
    }
}
