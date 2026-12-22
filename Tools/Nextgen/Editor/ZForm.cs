using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    internal sealed class ZForm
    {
        private readonly ZamertComponent _component;
        private readonly List<Action> _later = new List<Action>();

        public ZForm(ZamertComponent component)
        {
            _component = component;
        }

        public static string Say(string both)
        {
            int cut = both.IndexOf('|');
            return cut < 0 ? both : ZText.Pick(both.Substring(0, cut), both.Substring(cut + 1));
        }

        private static GUIContent Label(string label, string help) => new GUIContent(Say(label), help == null ? null : Say(help));

        public void Begin()
        {
            ZStyles.Prepare();
            EditorGUI.BeginChangeCheck();
        }

        public void End()
        {
            bool changed = EditorGUI.EndChangeCheck();
            if (!changed && _later.Count == 0)
                return;
            Action[] actions = _later.ToArray();
            _later.Clear();
            Store(() =>
            {
                foreach (Action action in actions)
                    action();
            });
        }

        private void Store(Action change)
        {
            if (_component == null)
                return;
            Undo.RecordObject(_component, "ZAMERT " + _component.name);
            change();
            _component.Save();
            EditorUtility.SetDirty(_component);
            if (PrefabUtility.IsPartOfPrefabInstance(_component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(_component);
            ZChecker.Touch();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        public void Section(string title) => GUILayout.Label(Say(title).ToUpper(ZText.Turkish ? Turkish : System.Globalization.CultureInfo.InvariantCulture), ZStyles.Section);

        private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");

        public void Note(string text) => GUILayout.Label(Say(text), ZStyles.SmallWrap);

        public string Text(string label, string value, string help = null, bool keepEmpty = false)
        {
            string typed = EditorGUILayout.TextField(Label(label, help), value ?? string.Empty);
            return string.IsNullOrEmpty(typed) && !keepEmpty ? null : typed;
        }

        public string Area(string label, string value, string help = null)
        {
            EditorGUILayout.LabelField(Label(label, help));
            string typed = EditorGUILayout.TextArea(value ?? string.Empty, ZStyles.TextArea, GUILayout.MinHeight(42f));
            return string.IsNullOrEmpty(typed) ? null : typed;
        }

        public void Template(string label, string value, Action<string> set, bool tall = false, string help = null)
        {
            if (tall)
            {
                EditorGUILayout.LabelField(Label(label, help));
                string typed = EditorGUILayout.TextArea(value ?? string.Empty, ZStyles.TextArea, GUILayout.MinHeight(42f));
                if (typed != (value ?? string.Empty))
                    set(string.IsNullOrEmpty(typed) ? null : typed);
                Rect below = GUILayoutUtility.GetRect(70f, 18f, GUILayout.Width(70f));
                InsertButton(below, () => value, set);
                return;
            }

            Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), Label(label, help));
            string text = EditorGUI.TextField(new Rect(rect.x, rect.y, rect.width - 62f, rect.height), value ?? string.Empty);
            if (text != (value ?? string.Empty))
                set(string.IsNullOrEmpty(text) ? null : text);
            InsertButton(new Rect(rect.xMax - 60f, rect.y, 60f, rect.height), () => value, set);
        }

        public void Formula(string label, string value, Action<string> set, string help = null)
        {
            Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), Label(label, help));
            string text = EditorGUI.TextField(new Rect(rect.x, rect.y, rect.width - 62f, rect.height), value ?? string.Empty);
            if (text != (value ?? string.Empty))
                set(string.IsNullOrEmpty(text) ? null : text);
            Rect button = new Rect(rect.xMax - 60f, rect.y, 60f, rect.height);
            if (GUI.Button(button, new GUIContent(ZText.Pick("+ value", "+ değer"), ZText.Pick("Puts in a value such as the player's health", "Oyuncunun canı gibi bir değer koyar")), EditorStyles.miniButton))
                ZPickers.Values(button, PlayerScope(), ZType.Number, NamesFor, choice => Store(() => set(value + choice.Insert)));
        }

        private void InsertButton(Rect rect, Func<string> read, Action<string> set)
        {
            if (GUI.Button(rect, new GUIContent(ZText.Pick("+ value", "+ değer"), ZText.Pick("Puts a value such as the player's name into the text", "Yazının içine oyuncunun adı gibi bir değer koyar")), EditorStyles.miniButton))
                ZPickers.Values(rect, PlayerScope(), ZType.Text, NamesFor, choice => Store(() => set(read() + "{" + choice.Insert + "}")));
        }

        private ZScope PlayerScope()
        {
            ZBuiltProject project = ZChecker.Of(ZProjectBuilder.RootOf(_component.transform), true).Project;
            return ZCompiler.PlayerScope(ZCatalogStore.Catalog, project == null ? new ZBundle() : ZJson.Copy(project.Bundle));
        }

        public void Condition(string label, string value, Action<string> set, string help = null)
        {
            if (string.IsNullOrEmpty(value))
            {
                Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), Label(label, help));
                if (GUI.Button(new Rect(rect.x, rect.y, 120f, rect.height), ZText.Pick("+ add condition", "+ koşul ekle"), EditorStyles.miniButton))
                    _later.Add(() => set("true"));
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(Label(label, help));
                if (GUILayout.Button(ZText.Pick("remove condition", "koşulu kaldır"), EditorStyles.miniButton, GUILayout.Width(110f)))
                    _later.Add(() => set(null));
            }

            ZChecker.Result result = Checked();
            ZFieldPlace place = new ZFieldPlace
            {
                Component = _component, Bundle = result.Project?.Bundle ?? new ZBundle(), Known = result.Known,
                Key = _component.GetInstanceID() + label, Scope = PlayerScope, FreshScope = PlayerScope,
            };
            ZFieldGui.Condition(place.Key, value, place, text => Store(() => set(text)), () => Store(() => set(null)));
        }

        public float Number(string label, float value, string help = null, float min = 0f, float max = 1000000f) => Mathf.Clamp(EditorGUILayout.FloatField(Label(label, help), value), min, max);

        public int Whole(string label, int value, string help = null, int min = 0, int max = 1000000) => Mathf.Clamp(EditorGUILayout.IntField(Label(label, help), value), min, max);

        public float Slider(string label, float value, float min, float max, string help = null) => EditorGUILayout.Slider(Label(label, help), value, min, max);

        public bool Toggle(string label, bool value, string help = null) => EditorGUILayout.Toggle(Label(label, help), value);

        public ZVec Size(string label, ZVec value, string help = null)
        {
            Vector3 typed = EditorGUILayout.Vector3Field(Label(label, help), value == null ? Vector3.one : ZProjectBuilder.ToVector(value));
            return typed == Vector3.one ? null : ZProjectBuilder.Vector(typed);
        }

        public ZVec Vector(string label, ZVec value, string help = null) => ZProjectBuilder.Vector(EditorGUILayout.Vector3Field(Label(label, help), ZProjectBuilder.ToVector(value)));

        public string Color(string label, string value, string help = null)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                ZColorValue current = ZParser.ReadColor(value ?? string.Empty);
                bool on = EditorGUILayout.Toggle(Label(label, help), current != null, GUILayout.Width(EditorGUIUtility.labelWidth + 20f));
                if (!on)
                    return null;
                if (current == null)
                    current = new ZColorValue { R = 1f, G = 0.8f, B = 0.2f };
                Color picked = EditorGUILayout.ColorField(new Color(current.R, current.G, current.B, current.A));
                return ZFieldModel.Color(picked.r, picked.g, picked.b, picked.a);
            }
        }

        public string Choice(string label, string value, string options, string help = null)
        {
            string[] pairs = options.Split(';');
            string[] values = pairs.Select(x => x.Substring(0, x.IndexOf('='))).ToArray();
            GUIContent[] names = pairs.Select(x => new GUIContent(Say(x.Substring(x.IndexOf('=') + 1)))).ToArray();
            int chosen = EditorGUILayout.Popup(Label(label, help), Math.Max(0, Array.FindIndex(values, x => ZNames.Same(x, value))), names);
            return values[chosen];
        }

        public void Enum(string label, string enumName, string value, Action<string> set, string help = null, bool mayBeEmpty = false)
        {
            ZEnumDef enumeration = ZCatalogStore.Catalog.FindEnum(enumName);
            if (enumeration == null)
            {
                set(Text(label, value, help));
                return;
            }

            Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), Label(label, help));
            Pick(rect, enumeration, value, set, mayBeEmpty);
        }

        private void Pick(Rect rect, ZEnumDef enumeration, string value, Action<string> set, bool mayBeEmpty)
        {
            string known = enumeration.FindValue(value);
            string shown = known != null ? enumeration.LabelOf(known) : string.IsNullOrEmpty(value) ? mayBeEmpty ? "-" : ZText.Pick("choose…", "seç…") : value + " ?";
            if (mayBeEmpty && !string.IsNullOrEmpty(value))
            {
                if (GUI.Button(new Rect(rect.xMax - 20f, rect.y, 20f, rect.height), "✕", EditorStyles.miniButton))
                    _later.Add(() => set(null));
                rect.width -= 22f;
            }

            if (GUI.Button(rect, shown, EditorStyles.popup))
                ZPickers.Enum(rect, enumeration, chosen => Store(() => set(chosen)));
        }

        public void Name(string label, string picker, string value, Action<string> set, string help = null)
        {
            Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), Label(label, help));
            NameField(rect, picker, value, set, Say(label));
        }

        private void NameField(Rect rect, string picker, string value, Action<string> set, string title)
        {
            List<ZChoice> names = NamesFor(picker);
            string label = names.FirstOrDefault(x => ZNames.Same(x.Value, value))?.Label?.ToString();
            bool translated = label != null && label != value;
            Rect field = new Rect(rect.x, rect.y, rect.width - 22f, rect.height);
            string typed = EditorGUI.TextField(field, value ?? string.Empty);
            if (typed != (value ?? string.Empty))
                set(string.IsNullOrEmpty(typed) ? null : typed.Trim());
            if (translated)
                GUI.Label(field, new GUIContent(string.Empty, label));
            if (GUI.Button(new Rect(rect.xMax - 20f, rect.y, 20f, rect.height), "▾", EditorStyles.miniButton))
                Choose(rect, title, picker, names, chosen => Store(() => set(chosen)));
        }

        private static void Choose(Rect rect, string title, string picker, List<ZChoice> names, Action<string> chosen)
        {
            if (names.Count > 0)
                ZPickers.Names(rect, title, names, chosen);
            else
                ZPickers.Tell(EditorWindow.focusedWindow, ZFieldModel.WhyEmpty(picker).ToString());
        }

        private ZChecker.Result Checked() => ZChecker.Of(ZProjectBuilder.RootOf(_component.transform));

        private List<ZChoice> NamesFor(string picker)
        {
            ZChecker.Result result = Checked();
            return ZSceneNames.For(picker, _component, result.Project?.Bundle ?? new ZBundle(), null, result.Known);
        }

        public void Names(string label, string picker, List<string> values, string help = null)
        {
            EditorGUILayout.LabelField(Label(label, help));
            for (int i = 0; i < values.Count; i++)
            {
                int index = i;
                Rect rect = EditorGUI.IndentedRect(EditorGUILayout.GetControlRect());
                rect.xMin += 14f;
                Rect field = new Rect(rect.x, rect.y, rect.width - 22f, rect.height);
                void Set(string value)
                {
                    if (index < values.Count)
                        values[index] = value ?? string.Empty;
                }

                if (picker == null)
                    values[i] = EditorGUI.TextField(field, values[i] ?? string.Empty);
                else
                    NameField(field, picker, values[i], Set, Say(label));
                if (GUI.Button(new Rect(rect.xMax - 20f, rect.y, 20f, rect.height), "✕", EditorStyles.miniButton))
                    _later.Add(() => values.RemoveAt(index));
            }

            Rect add = EditorGUILayout.GetControlRect(GUILayout.Width(110f));
            add.xMin += 14f;
            if (!GUI.Button(add, ZText.Pick("+ add", "+ ekle"), EditorStyles.miniButton))
                return;
            if (picker == null)
                _later.Add(() => values.Add(string.Empty));
            else
                Choose(add, Say(label), picker, NamesFor(picker), chosen => Store(() => values.Add(chosen)));
        }

        public void List<T>(string label, List<T> values, Action<T> draw, Func<T> make, string help = null) where T : class
        {
            EditorGUILayout.LabelField(Label(label, help), EditorStyles.boldLabel);
            for (int i = 0; i < values.Count; i++)
            {
                int index = i;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    draw(values[i]);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.FlexibleSpace();
                        if (index > 0 && GUILayout.Button("▲", ZStyles.IconButton))
                            _later.Add(() => Swap(values, index, index - 1));
                        if (index < values.Count - 1 && GUILayout.Button("▼", ZStyles.IconButton))
                            _later.Add(() => Swap(values, index, index + 1));
                        if (GUILayout.Button("✕", ZStyles.IconButton))
                            _later.Add(() => values.RemoveAt(index));
                    }
                }
            }

            if (GUILayout.Button(ZText.Pick("+ add", "+ ekle"), EditorStyles.miniButton, GUILayout.Width(96f)))
                _later.Add(() => values.Add(make()));
        }

        private static void Swap<T>(List<T> values, int a, int b)
        {
            T value = values[a];
            values[a] = values[b];
            values[b] = value;
        }

        public void Problems()
        {
            foreach (ZDiagnostic problem in Checked().About(_component))
                EditorGUILayout.HelpBox(problem.ToString(), problem.Severity == ZSeverity.Error ? MessageType.Error : MessageType.Warning);
        }
    }
}
