using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ZamertNext.Editor
{
    internal static class ZStyles
    {
        private static readonly Dictionary<Color, Texture2D> Textures = new Dictionary<Color, Texture2D>();
        private static readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>();
        private static bool _dark;

        public static GUIStyle Card;
        public static GUIStyle Block;
        public static GUIStyle BlockSelected;
        public static GUIStyle Nested;
        public static GUIStyle Sentence;
        public static GUIStyle EventTitle;
        public static GUIStyle Small;
        public static GUIStyle SmallWrap;
        public static GUIStyle Section;
        public static GUIStyle Error;
        public static GUIStyle Warning;
        public static GUIStyle IconButton;
        public static GUIStyle AddButton;
        public static GUIStyle PaletteItem;
        public static GUIStyle PaletteHeader;
        public static GUIStyle TextArea;
        public static GUIStyle Chip;
        public static GUIStyle Pane;
        public static GUIStyle OutlineItem;

        public static void Prepare()
        {
            if (Card != null && _dark == EditorGUIUtility.isProSkin && Card.normal.background != null)
                return;

            _dark = EditorGUIUtility.isProSkin;
            Color ink = _dark ? new Color(0.86f, 0.86f, 0.86f) : new Color(0.1f, 0.1f, 0.1f);
            Color faint = _dark ? new Color(0.62f, 0.62f, 0.62f) : new Color(0.36f, 0.36f, 0.36f);

            Card = Box(_dark ? 0.235f : 0.86f, new RectOffset(0, 0, 0, 8), new RectOffset(4, 4, 4, 8));
            Block = Box(_dark ? 0.285f : 0.93f, new RectOffset(10, 6, 4, 4), new RectOffset(0, 0, 2, 2));
            BlockSelected = new GUIStyle(Block) { normal = { background = Texture(_dark ? new Color(0.2f, 0.31f, 0.44f) : new Color(0.74f, 0.84f, 0.97f)) } };
            Nested = new GUIStyle { margin = new RectOffset(18, 0, 2, 2), padding = new RectOffset(6, 0, 0, 0) };
            Pane = Box(_dark ? 0.2f : 0.8f, new RectOffset(6, 6, 6, 6), new RectOffset());

            Sentence = new GUIStyle(EditorStyles.label) { richText = true, wordWrap = true, fontSize = 12, normal = { textColor = ink }, padding = new RectOffset(2, 2, 2, 2) };
            EventTitle = new GUIStyle(Sentence) { fontStyle = FontStyle.Bold, fontSize = 13, normal = { textColor = Color.white } };
            Small = new GUIStyle(EditorStyles.miniLabel) { richText = true, normal = { textColor = faint } };
            SmallWrap = new GUIStyle(Small) { wordWrap = true };
            Section = new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = faint }, margin = new RectOffset(2, 2, 6, 2) };
            Error = new GUIStyle(SmallWrap) { normal = { textColor = _dark ? new Color(1f, 0.49f, 0.45f) : new Color(0.74f, 0.1f, 0.08f) } };
            Warning = new GUIStyle(SmallWrap) { normal = { textColor = _dark ? new Color(1f, 0.79f, 0.36f) : new Color(0.6f, 0.4f, 0f) } };
            IconButton = new GUIStyle(EditorStyles.miniButton) { fixedWidth = 22, fixedHeight = 18, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(1, 1, 2, 0), alignment = TextAnchor.MiddleCenter };
            AddButton = new GUIStyle(EditorStyles.miniButton) { fixedHeight = 20, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(8, 8, 0, 0) };
            PaletteItem = new GUIStyle(EditorStyles.label) { wordWrap = true, padding = new RectOffset(16, 4, 3, 3), normal = { textColor = ink }, hover = { textColor = _dark ? Color.white : Color.black, background = Texture(_dark ? new Color(0.3f, 0.3f, 0.3f) : new Color(0.72f, 0.72f, 0.72f)) } };
            PaletteHeader = new GUIStyle(EditorStyles.foldoutHeader) { fontSize = 11 };
            TextArea = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            Chip = new GUIStyle(EditorStyles.miniButton) { fixedHeight = 18, margin = new RectOffset(2, 2, 2, 2) };
            OutlineItem = new GUIStyle(EditorStyles.miniButton) { fixedHeight = 19, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(8, 4, 0, 0), margin = new RectOffset(10, 2, 1, 1) };
        }

        private static GUIStyle Box(float gray, RectOffset padding, RectOffset margin)
        {
            return new GUIStyle { normal = { background = Texture(new Color(gray, gray, gray)) }, padding = padding, margin = margin };
        }

        public static Texture2D Texture(Color color)
        {
            if (Textures.TryGetValue(color, out Texture2D texture) && texture != null)
                return texture;
            texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            Textures[color] = texture;
            return texture;
        }

        public static Color CategoryColor(string category)
        {
            string hex = ZCatalogStore.Catalog.FindCategory(category)?.Color ?? "#868E96";
            if (!Colors.TryGetValue(hex, out Color color))
            {
                if (!ColorUtility.TryParseHtmlString(hex, out color))
                    color = Color.gray;
                Colors[hex] = color;
            }

            return color;
        }

        public static string ValueColor => _dark ? "#8FD3FF" : "#0B5CAD";

        public static string EmptyColor => _dark ? "#FF9F8A" : "#B3261E";

        public static string Escape(string text) => (text ?? string.Empty).Replace("<", "<\u200B");
    }
}
