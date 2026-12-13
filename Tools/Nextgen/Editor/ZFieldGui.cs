using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    internal sealed class ZFieldPlace
    {
        public ZamertComponent Component;

        public ZBundle Bundle = new ZBundle();
        public ZScriptDef Script;
        public ZKnownNames Known;

        public string Key = string.Empty;

        public Func<ZScope> Scope = () => new ZScope();

        public Func<ZScope> FreshScope = () => new ZScope();

        public Func<string, IEnumerable<ZDiagnostic>> Problems = _ => Enumerable.Empty<ZDiagnostic>();

        public Action<string, Action> Change = (_, action) => action();

        public ZType CaseType;
    }

    internal static class ZFieldGui
    {
        private enum Mode
        {
            Simple,
            SceneObject,
            Formula,
        }

        private const float LabelWidth = 150f;
        private static readonly Dictionary<string, Mode> Forced = new Dictionary<string, Mode>();

        private static readonly Dictionary<string, string> MadeUp = new Dictionary<string, string>();

        public static void Params(List<ZParamDef> definitions, Dictionary<string, ZArg> args, ZFieldPlace place)
        {
            foreach (ZParamDef param in definitions)
                Draw(param, args, place);
        }

        public static void Draw(ZParamDef param, Dictionary<string, ZArg> args, ZFieldPlace place)
        {
            string key = place.Key + "/" + param.Name;
            ZCatalog catalog = ZCatalogStore.Catalog;
            ZWidget widget = ZFieldModel.WidgetOf(param, catalog);
            args.TryGetValue(param.Name, out ZArg arg);
            string text = arg?.Value;
            Mode mode = ModeOf(key, widget, param, arg, catalog);

            if (mode == Mode.Formula)
                Forced[key] = mode;

            void Set(string value) => place.Change(param.Title(), () => args[param.Name] = new ZArg(value));

            void Clear() => place.Change(param.Title(), () => args.Remove(param.Name));

            void Pick(GameObject target)
            {
                if (target != null && !ZBroken.Belongs(place.Component, target))
                    return;
                place.Change(param.Title(), () =>
                {
                    if (target == null)
                        args.Remove(param.Name);
                    else
                        args[param.Name] = new ZArg(place.Component.Reference(target));
                });
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(param.Title() + (IsMissing(param, arg) ? " *" : string.Empty), Tooltip(param)), GUILayout.Width(LabelWidth));
                using (new EditorGUILayout.VerticalScope())
                {
                    switch (mode)
                    {
                        case Mode.SceneObject:
                            SceneObject(arg, param, place, Pick);
                            break;
                        case Mode.Formula:
                            Formula(text ?? param.Default ?? string.Empty, param, place, Set);
                            break;
                        default:
                            Simple(key, widget, param, arg, place, Set, Clear, Pick);
                            break;
                    }
                }

                ModeButton(key, mode, widget, param, args, place);

                bool filled = param.Optional && arg != null && !arg.IsEmpty && (arg.Object != null || arg.Value != param.Default);
                if (filled && GUILayout.Button(new GUIContent("✕", ZText.Pick("Leave this empty again", "Tekrar boş bırak")), ZStyles.IconButton))
                    Clear();
            }

            Problems(param.Name, text, place, Set);
        }

        private static string Tooltip(ZParamDef param)
        {
            string help = param.Help?.ToString();
            string type = ZText.Pick("Holds: ", "Türü: ") + param.ValueType.Label();
            return string.IsNullOrEmpty(help) ? type : help + "\n" + type;
        }

        private static bool IsMissing(ZParamDef param, ZArg arg) => !param.Optional && string.IsNullOrEmpty(param.Default) && (arg == null || arg.IsEmpty);

        private static bool TakesObject(ZParamDef param)
        {
            ZType type = param.ValueType;
            return param.Type != ZParamKind.Condition && param.Type != ZParamKind.Target && param.Type != ZParamKind.LocalName && param.Type != "text"
                && (type.Kind == ZKind.Vector || type.IsAny || type.IsList && (type.Element == ZType.SceneObject || type.Element.IsAny));
        }

        private static Mode ModeOf(string key, ZWidget widget, ZParamDef param, ZArg arg, ZCatalog catalog)
        {
            if (widget == ZWidget.SceneObject)
                return arg?.Object == null && (Forced.TryGetValue(key, out Mode chosen) && chosen == Mode.Formula || !string.IsNullOrEmpty(arg?.Value) && arg.Value != param.Default) ? Mode.Formula : Mode.Simple;
            if (arg?.Object != null)
                return Mode.SceneObject;
            if (Forced.TryGetValue(key, out Mode forced))
                return forced;
            return widget == ZWidget.Formula || !ZFieldModel.FitsSimple(widget, param, arg?.Value, catalog) ? Mode.Formula : Mode.Simple;
        }

        private static void ModeButton(string key, Mode mode, ZWidget widget, ZParamDef param, Dictionary<string, ZArg> args, ZFieldPlace place)
        {
            bool plain = widget != ZWidget.Formula && param.Type != "text" && widget != ZWidget.LocalName && widget != ZWidget.Target;
            if (!plain && !TakesObject(param))
            {
                GUILayout.Space(26f);
                return;
            }

            string face = mode == Mode.Formula ? "ƒ" : mode == Mode.SceneObject ? "▣" : "•";
            if (!GUILayout.Button(new GUIContent(face, ZText.Pick("How to fill this in: simple, a map object, or a formula", "Nasıl doldurulacağı: basit, harita objesi ya da formül")), ZStyles.IconButton))
                return;

            void Switch(Mode to, bool reset)
            {
                Forced[key] = to;
                place.Change(param.Title(), () =>
                {
                    if (!reset)
                        return;
                    if (string.IsNullOrEmpty(param.Default))
                        args.Remove(param.Name);
                    else
                        args[param.Name] = new ZArg(param.Default);
                });
            }

            ZCatalog catalog = ZCatalogStore.Catalog;
            args.TryGetValue(param.Name, out ZArg arg);

            bool lost = mode != Mode.Simple && (arg?.Object != null ? widget != ZWidget.SceneObject
                : widget == ZWidget.SceneObject ? !string.IsNullOrEmpty(arg?.Value) && arg.Value != param.Default
                : !ZFieldModel.FitsSimple(widget, param, arg?.Value, catalog));

            GenericMenu menu = new GenericMenu();
            if (plain)
                menu.AddItem(new GUIContent(ZText.Pick("Simple", "Basit")), mode == Mode.Simple, () => Switch(Mode.Simple, lost));
            if (TakesObject(param))
                menu.AddItem(new GUIContent(ZText.Pick("Map object", "Harita objesi")), mode == Mode.SceneObject, () => Switch(Mode.SceneObject, false));
            menu.AddItem(new GUIContent(ZText.Pick("Formula", "Formül")), mode == Mode.Formula, () => Switch(Mode.Formula, arg?.Object != null));
            menu.ShowAsContext();
        }

        private static void SceneObject(ZArg arg, ZParamDef param, ZFieldPlace place, Action<GameObject> pick)
        {
            GameObject current = place.Component.Resolve(arg?.Object);
            EditorGUI.BeginChangeCheck();
            GameObject chosen = (GameObject)EditorGUILayout.ObjectField(current, typeof(GameObject), true);
            if (EditorGUI.EndChangeCheck())
                pick(chosen);
            if (current == null && arg?.Object != null)
                GUILayout.Label(ZText.Pick("The object picked here is gone. Pick it again.", "Burada seçilen obje artık yok. Yeniden seç."), ZStyles.Error);
            else if (current == null && param.Default == ZCompiler.ThisSymbol)
                GUILayout.Label(ZText.Pick("Empty: the object this script is on", "Boşsa: bu scriptin durduğu obje"), ZStyles.Small);
        }

        private static void Simple(string key, ZWidget widget, ZParamDef param, ZArg arg, ZFieldPlace place, Action<string> set, Action clear, Action<GameObject> pick)
        {
            ZCatalog catalog = ZCatalogStore.Catalog;
            string stored = arg?.Value;
            string text = string.IsNullOrEmpty(stored) ? param.Default ?? string.Empty : stored;

            if (text.Length == 0 && (widget == ZWidget.Number || widget == ZWidget.Toggle || widget == ZWidget.Color
                || widget == ZWidget.Vector && ZFieldModel.PlaceChoices(param, place.Scope()).Count == 0))
            {
                string face = param.Optional ? ZText.Pick("not set (click to set a value)", "boş (değer vermek için tıkla)") : ZText.Pick("click to set a value", "değer vermek için tıkla");
                if (GUILayout.Button(face, EditorStyles.miniButton))
                    set(FirstShown(widget, param));
                return;
            }

            switch (widget)
            {
                case ZWidget.SceneObject:
                    SceneObject(arg, param, place, pick);
                    return;

                case ZWidget.Number:
                    ZNames.TryNumber(text, out double number);
                    EditorGUI.BeginChangeCheck();
                    double typed = param.Min.HasValue && param.Max.HasValue && param.Max.Value - param.Min.Value <= 1000d
                        ? EditorGUILayout.Slider((float)number, (float)param.Min.Value, (float)param.Max.Value)
                        : EditorGUILayout.DoubleField(number);
                    if (EditorGUI.EndChangeCheck())
                    {
                        if (param.Min.HasValue)
                            typed = Math.Max(param.Min.Value, typed);
                        if (param.Max.HasValue)
                            typed = Math.Min(param.Max.Value, typed);
                        set(ZFieldModel.Number(typed));
                    }

                    return;

                case ZWidget.Toggle:
                    EditorGUI.BeginChangeCheck();
                    bool on = EditorGUILayout.Toggle(ZParser.IsTrue(text.Trim()));
                    if (EditorGUI.EndChangeCheck())
                        set(on ? "true" : "false");
                    return;

                case ZWidget.Enum:
                    ZEnumDef enumeration = catalog.FindEnum(param.ValueType.Name);
                    string value = enumeration.FindValue(text.Trim());
                    if (Dropdown(value == null ? ZText.Pick("choose…", "seç…") : enumeration.LabelOf(value), out Rect enumRect))
                        ZPickers.Enum(enumRect, enumeration, set);
                    return;

                case ZWidget.Flags:
                    Flags(catalog.FindEnum(param.ValueType.Name), text, set);
                    return;

                case ZWidget.Choice:
                    int index = param.Choices.FindIndex(x => ZNames.Same(x.Value, text));
                    EditorGUI.BeginChangeCheck();
                    index = EditorGUILayout.Popup(index, param.Choices.Select(x => x.Label.ToString().Replace('/', '∕')).ToArray());
                    if (EditorGUI.EndChangeCheck() && index >= 0)
                        set(param.Choices[index].Value);
                    return;

                case ZWidget.Vector:
                    Position(param, text, place, set);
                    return;

                case ZWidget.Color:
                    ZColorValue color = ZParser.ReadColor(text) ?? new ZColorValue { R = 1f, G = 1f, B = 1f };
                    EditorGUI.BeginChangeCheck();
                    Color picked = EditorGUILayout.ColorField(new Color(color.R, color.G, color.B, color.A));
                    if (EditorGUI.EndChangeCheck())
                        set(ZFieldModel.Color(picked.r, picked.g, picked.b, picked.a));
                    return;

                case ZWidget.Players:
                case ZWidget.Player:
                    Who(widget == ZWidget.Players, param, text.Trim(), place, set, clear);
                    return;

                case ZWidget.Condition:
                    Condition(key, text, place, set);
                    return;

                case ZWidget.Target:
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Text(text, set);
                        if (Button("▾", ZText.Pick("Choose a variable or property", "Değişken ya da özellik seç"), out Rect targetRect))
                            ZPickers.Targets(targetRect, place.FreshScope(), param.Name == "List", choice => set(choice.Insert));
                    }

                    return;

                case ZWidget.MultilineText:
                    EditorGUI.BeginChangeCheck();
                    string area = EditorGUILayout.TextArea(text, ZStyles.TextArea, GUILayout.MinHeight(38f));
                    if (EditorGUI.EndChangeCheck())
                        set(area);
                    InsertButton(text, place, set);
                    return;

                case ZWidget.Name:
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Text(text, set);
                        if (Button("▾", ZText.Pick("Choose from the list", "Listeden seç"), out Rect nameRect))
                        {
                            List<ZChoice> names = Names(param.Picker, place);
                            if (names.Count > 0)
                                ZPickers.Names(nameRect, param.Title(), names, set);
                            else
                                ZPickers.Tell(EditorWindow.focusedWindow, ZFieldModel.WhyEmpty(param.Picker).ToString());
                        }
                    }

                    return;

                case ZWidget.Text:
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Text(text, set);
                        InsertButton(text, place, set);
                    }

                    return;

                default:
                    Text(text, set);
                    return;
            }
        }

        private static string FirstShown(ZWidget widget, ZParamDef param)
        {
            switch (widget)
            {
                case ZWidget.Number: return ZFieldModel.Number(Math.Min(Math.Max(0d, param.Min ?? 0d), param.Max ?? double.MaxValue));
                case ZWidget.Toggle: return "true";
                case ZWidget.Color: return "#FFFFFF";
                default: return ZFieldModel.Vector(0d, 0d, 0d);
            }
        }

        private static void Position(ZParamDef param, string text, ZFieldPlace place, Action<string> set)
        {
            string label = ZFieldModel.PlaceLabel(text);
            if (label != null || text.Length == 0)
            {
                if (!Dropdown(label ?? (param.Optional ? ZText.Pick("not set", "boş") : ZText.Pick("choose…", "seç…")), out Rect rect))
                    return;
                List<ZChoice> choices = ZFieldModel.PlaceChoices(param, place.FreshScope());
                choices.Add(new ZChoice(ZFieldModel.Vector(0d, 0d, 0d), "coordinates (type X, Y, Z)", "koordinat (X, Y, Z yaz)"));
                ZPickers.Names(rect, param.Title(), choices, set);
                return;
            }

            ZFieldModel.TryVector(text, out double x, out double y, out double z);
            EditorGUI.BeginChangeCheck();
            Vector3 vector = EditorGUILayout.Vector3Field(GUIContent.none, new Vector3((float)x, (float)y, (float)z), GUILayout.MinWidth(160f));
            if (EditorGUI.EndChangeCheck())
                set(ZFieldModel.Vector(vector.x, vector.y, vector.z));
            if (ZFieldModel.PlaceChoices(param, place.Scope()).Count > 0 && Button("▾", ZText.Pick("Use a place such as where the player is", "Oyuncunun olduğu yer gibi bir yer kullan"), out Rect back))
                ZPickers.Names(back, param.Title(), ZFieldModel.PlaceChoices(param, place.FreshScope()), set);
        }

        private static void Who(bool many, ZParamDef param, string value, ZFieldPlace place, Action<string> set, Action clear)
        {
            bool npc = ZFieldModel.IsNpc(param);
            string shown;
            if (value.Length == 0)
                shown = param.Optional ? ZFieldModel.EmptyWord(param) : ZText.Pick("choose…", "seç…");
            else if (npc && ZFieldModel.IsThisNpc(value))
                shown = ZFieldModel.EmptyWord(param);
            else if (npc && ZFieldModel.TryNpc(value, out string id))
                shown = id;
            else
                shown = ZFieldModel.PlayerChoices(null, many).FirstOrDefault(x => x.Value == value)?.Label.ToString() ?? value;
            if (!Dropdown(shown, out Rect rect))
                return;

            List<ZChoice> choices = npc ? Npcs(place) : ZFieldModel.PlayerChoices(place.FreshScope(), many);
            if (npc && choices.Count == 0)
                ZPickers.Tell(EditorWindow.focusedWindow, ZFieldModel.WhyEmpty("npc").ToString());
            if (param.Optional)
            {
                string empty = "(" + ZFieldModel.EmptyWord(param) + ")";
                choices.Insert(0, new ZChoice(string.Empty, empty, empty));
            }

            if (choices.Count == 0)
                return;
            ZPickers.Names(rect, ZText.Pick("Who", "Kim"), choices, chosen =>
            {
                if (chosen.Length == 0)
                    clear();
                else
                    set(chosen);
            });
        }

        private static List<ZChoice> Npcs(ZFieldPlace place)
        {
            List<ZChoice> choices = Names("npc", place).Select(x => new ZChoice(ZFieldModel.NpcValue(x.Value), x.Value, x.Value)).ToList();
            choices.AddRange(ZFieldModel.PlayerChoices(place.FreshScope(), false).Where(x => x.Value != "player" && x.Value != "attacker" && x.Value != "target"));
            return choices;
        }

        private static List<ZChoice> Names(string picker, ZFieldPlace place) => ZSceneNames.For(picker, place.Component, place.Bundle, place.Script, place.Known);

        private static void Text(string text, Action<string> set)
        {
            EditorGUI.BeginChangeCheck();
            string changed = EditorGUILayout.TextField(text ?? string.Empty);
            if (EditorGUI.EndChangeCheck())
                set(changed);
        }

        private static bool Dropdown(string label, out Rect rect)
        {
            rect = GUILayoutUtility.GetRect(new GUIContent(label), EditorStyles.popup);
            return GUI.Button(rect, label, EditorStyles.popup);
        }

        private static bool Button(string face, string tooltip, out Rect rect)
        {
            GUIContent content = new GUIContent(face, tooltip);
            rect = GUILayoutUtility.GetRect(content, ZStyles.IconButton);
            return GUI.Button(rect, content, ZStyles.IconButton);
        }

        private static void InsertButton(string text, ZFieldPlace place, Action<string> set)
        {
            GUIContent content = new GUIContent(ZText.Pick("+ value", "+ değer"), ZText.Pick("Puts a value such as the player's name into the text", "Yazının içine oyuncunun adı gibi bir değer koyar"));
            Rect rect = GUILayoutUtility.GetRect(content, ZStyles.Chip, GUILayout.Width(64f));
            if (GUI.Button(rect, content, ZStyles.Chip))
                ZPickers.Values(rect, place.FreshScope(), ZType.Text, picker => Names(picker, place), choice => set(text + "{" + choice.Insert + "}"));
        }

        private static void Formula(string text, ZParamDef param, ZFieldPlace place, Action<string> set)
        {
            ZType compared = param.Name == "Value" ? place.CaseType : null;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                string changed = compared == null ? EditorGUILayout.TextField(text) : EditorGUILayout.DelayedTextField(text);
                if (EditorGUI.EndChangeCheck())
                    set(compared == null ? changed : ZFieldModel.TypedCase(changed, compared, place.Scope(), ZCatalogStore.Catalog));
                if (Button("▾", ZText.Pick("Choose a value", "Değer seç"), out Rect rect))
                    ZPickers.Values(rect, place.FreshScope(), compared ?? param.ValueType, picker => Names(picker, place), choice => set(choice.Insert));
            }
        }

        private static void Flags(ZEnumDef enumeration, string text, Action<string> set)
        {
            ZFieldModel.TryFlags(text, enumeration, out List<string> values);
            string label = values.Count == 0 ? ZText.Pick("none", "yok") : string.Join(", ", values.Select(enumeration.LabelOf));
            if (!Dropdown(label, out _))
                return;

            GenericMenu menu = new GenericMenu();
            foreach (string value in enumeration.Values)
            {
                string name = value;
                menu.AddItem(new GUIContent(enumeration.LabelOf(name).Replace('/', '∕')), values.Contains(name), () =>
                {
                    List<string> next = new List<string>(values);
                    if (!next.Remove(name))
                        next.Add(name);
                    if (next.Count > 1)
                        next.RemoveAll(x => ZNames.Same(x, "None"));
                    set(next.Count == 0 ? enumeration.FindValue("None") ?? "[]" : ZFieldModel.Flags(next));
                });
            }

            menu.ShowAsContext();
        }

        public static void Condition(string key, string text, ZFieldPlace place, Action<string> set, Action remove = null)
        {
            ZConditionModel model = ZConditionModel.TryParse(text);
            if (model == null)
            {
                Text(text, set);
                return;
            }

            if (model.Rows.Count == 0)
                model.Rows.Add(new ZConditionRow());

            for (int i = 0; i < model.Rows.Count; i++)
            {
                ZConditionRow row = model.Rows[i];
                int index = i;
                void Write() => set(model.Rows.Count == 0 ? "true" : model.ToString());
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (i > 0)
                    {
                        EditorGUI.BeginChangeCheck();
                        int joiner = EditorGUILayout.Popup(model.Any ? 1 : 0, new[] { ZText.Pick("and", "ve"), ZText.Pick("or", "veya") }, GUILayout.Width(52f));
                        if (EditorGUI.EndChangeCheck())
                        {
                            model.Any = joiner == 1;
                            Write();
                        }
                    }

                    Line(row, key + "#" + i, place, Write);
                    if (GUILayout.Button(new GUIContent("✕", ZText.Pick("Remove this line", "Bu satırı sil")), ZStyles.IconButton))
                    {
                        model.Rows.RemoveAt(index);
                        if (model.Rows.Count == 0 && remove != null)
                            remove();
                        else
                            Write();
                        GUIUtility.ExitGUI();
                    }
                }
            }

            if (GUILayout.Button(ZText.Pick("+ another check", "+ bir koşul daha"), ZStyles.Chip, GUILayout.Width(110f)))
            {
                model.Rows.Add(new ZConditionRow());
                set(model.ToString());
            }
        }

        private static bool IsMadeUp(string line, ZConditionRow row) => MadeUp.TryGetValue(line, out string made) && made == row.Right;

        private static void Line(ZConditionRow row, string line, ZFieldPlace place, Action write)
        {
            ZCatalog catalog = ZCatalogStore.Catalog;
            void Look(string left, ZType type)
            {
                if (IsMadeUp(line, row))
                    row.Right = string.Empty;
                if (row.LookAt(left, type, place.Scope(), catalog))
                    MadeUp[line] = row.Right;
                else
                    MadeUp.Remove(line);
                write();
            }

            EditorGUI.BeginChangeCheck();
            string typed = EditorGUILayout.DelayedTextField(row.Left, GUILayout.MinWidth(80f));
            if (row.IsBlank && !EditorGUIUtility.editingTextField)
                GUI.Label(GUILayoutUtility.GetLastRect(), ZText.Pick(" choose with ▾", " ▾ ile seç"), ZStyles.Small);
            if (EditorGUI.EndChangeCheck())
                Look(typed.Trim(), ZScopeCache.TypeOf(typed.Trim(), place));

            if (Button("▾", ZText.Pick("What to look at", "Neye bakılacak"), out Rect leftRect))
                ZPickers.Values(leftRect, place.FreshScope(), ZType.Any, picker => Names(picker, place), choice => Look(choice.Insert, choice.Type));

            int symbol = Math.Max(0, Array.IndexOf(ZConditionModel.Operators, row.Operator));
            EditorGUI.BeginChangeCheck();
            symbol = EditorGUILayout.Popup(symbol, ZConditionModel.Operators.Select(ZConditionModel.OperatorLabel).ToArray(), GUILayout.Width(104f));
            if (EditorGUI.EndChangeCheck())
            {
                bool automatic = IsMadeUp(line, row);
                if (row.Compare(ZConditionModel.Operators[symbol], ZScopeCache.TypeOf(row.Left, place), place.Scope(), catalog))
                {
                    if (automatic)
                        MadeUp[line] = row.Right;
                    write();
                }
                else
                {
                    ZPickers.Tell(EditorWindow.focusedWindow, ZText.Pick("Several values are listed. Remove all but one to compare this way.", "Birden çok değer yazılı. Böyle karşılaştırmak için biri kalacak şekilde sil."));
                }
            }

            if (row.NeedsRight)
                Right(row, line, place, write);
        }

        private static void Right(ZConditionRow row, string line, ZFieldPlace place, Action write)
        {
            ZCatalog catalog = ZCatalogStore.Catalog;
            ZType left = ZScopeCache.TypeOf(row.Left, place);
            ZType one = row.RightType(left);
            ZEnumDef enumeration = one != null && one.IsEnum ? catalog.FindEnum(one.Name) : null;
            string single = enumeration?.FindValue(row.Right.Trim());
            if (single != null && !row.TakesList)
            {
                if (Dropdown(enumeration.LabelOf(single), out Rect rect))
                {
                    ZPickers.Enum(rect, enumeration, value =>
                    {
                        row.Right = value;
                        write();
                    });
                }

                return;
            }

            EditorGUI.BeginChangeCheck();
            string typed = EditorGUILayout.DelayedTextField(row.Right, GUILayout.MinWidth(60f));
            if (EditorGUI.EndChangeCheck())
            {
                if (string.IsNullOrWhiteSpace(typed))
                {
                    row.StartOver(left, catalog);
                    MadeUp[line] = row.Right;
                }
                else
                {
                    row.Right = ZFieldModel.Typed(typed, one, row.TakesList, place.Scope(), catalog);
                }

                write();
            }

            if (!Button("▾", ZText.Pick("Compare with", "Neyle karşılaştırılacak"), out Rect rightRect))
                return;

            ZType wanted = one ?? ZType.Any;
            ZPickers.Values(rightRect, place.FreshScope(), row.TakesList ? ZType.List(wanted) : wanted, picker => Names(picker, place), choice =>
            {
                string current = row.Right.Trim();
                bool listed = current.StartsWith("[", StringComparison.Ordinal) && current.EndsWith("]", StringComparison.Ordinal) && !IsMadeUp(line, row);
                if (!row.TakesList || choice.Type.IsList)
                {
                    row.Right = choice.Insert;
                }
                else if (!listed)
                {
                    row.Right = "[" + choice.Insert + "]";
                }
                else
                {
                    string inner = current.Substring(1, current.Length - 2).Trim();
                    row.Right = "[" + (inner.Length == 0 ? choice.Insert : inner + ", " + choice.Insert) + "]";
                }

                MadeUp.Remove(line);
                write();
            });
        }

        public static void Problems(string field, string text, ZFieldPlace place, Action<string> set)
        {
            foreach (ZDiagnostic problem in place.Problems(field))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(LabelWidth + 4f);
                    GUILayout.Label((problem.Severity == ZSeverity.Error ? "✖ " : "⚠ ") + problem.Message, problem.Severity == ZSeverity.Error ? ZStyles.Error : ZStyles.Warning);
                    if (set != null && !string.IsNullOrEmpty(problem.Suggestion) && !string.IsNullOrEmpty(text) && problem.Start >= 0 && problem.Length > 0 && problem.Start + problem.Length <= text.Length
                        && GUILayout.Button("> " + problem.Suggestion, ZStyles.Chip, GUILayout.ExpandWidth(false)))
                    {
                        set(text.Substring(0, problem.Start) + problem.Suggestion + text.Substring(problem.Start + problem.Length));
                        GUIUtility.ExitGUI();
                    }
                }
            }
        }
    }

    internal static class ZScopeCache
    {
        private static readonly Dictionary<string, ZType> Types = new Dictionary<string, ZType>();

        static ZScopeCache() => ZChecker.Renewed += Types.Clear;

        public static ZType TypeOf(string text, ZFieldPlace place)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            string key = place.Key + "|" + text;
            if (Types.TryGetValue(key, out ZType type))
                return type;
            type = new ZBinder(ZCatalogStore.Catalog, place.Scope(), new ZDiagnostics(), new ZPlace()).Expression(text, ZType.Any)?.Type;
            Types[key] = type;
            return type;
        }
    }

    internal static class ZSceneNames
    {
        public static List<ZChoice> For(string picker, ZamertComponent component, ZBundle bundle, ZScriptDef script, ZKnownNames known)
        {
            ZCatalog catalog = ZCatalogStore.Catalog;
            if (picker != null && picker.StartsWith("enum:", StringComparison.Ordinal))
            {
                ZEnumDef enumeration = catalog.FindEnum(picker.Substring(5));
                return enumeration == null ? new List<ZChoice>() : enumeration.Values.Where(x => x != "None").Select(x => new ZChoice(x, enumeration.LabelOf(x), enumeration.LabelOf(x))).ToList();
            }

            switch (picker)
            {
                case "schematic": return Schematics();
                case "audio": return Files("audio", "*.ogg");
                case "map": return Files("configs/ProjectMER/Maps", "*.yml");
                case "animation":
                    return Make(Below<Animator>(component).Where(x => x.runtimeAnimatorController != null).SelectMany(x => x.runtimeAnimatorController.animationClips).Where(x => x != null).Select(x => x.name));
                case "objectname": return Make(Below<Transform>(component).Select(x => x.name));
                case "groovynoise": return Make(Below<ZAMERT.GroovyNoise>(component).Select(x => x.ScriptGroup));
                case "classicfunction": return Make(Below<ZAMERT.FunctionExecutor>(component).Select(x => x.data?.FunctionName));
                default: return ZFieldModel.NamesFor(picker, catalog, bundle, script, known);
            }
        }

        public static string NameOf(ZamertComponent component, ZObjectRef reference)
        {
            GameObject target = component.Resolve(reference);
            if (target != null)
                return target.name;
            return ZamertComponent.IsLocal(reference) ? ZText.Pick("(missing object)", "(kayıp obje)") : reference.ToString();
        }

        private static List<ZChoice> Make(IEnumerable<string> names)
        {
            return names.Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase).Select(x => new ZChoice(x, x, x)).ToList();
        }

        private static IEnumerable<T> Below<T>(ZamertComponent component) where T : Component
        {
            Transform root = component == null ? null : ZProjectBuilder.RootOf(component.transform);
            return root == null ? Enumerable.Empty<T>() : root.GetComponentsInChildren<T>(true);
        }

        private static List<ZChoice> Schematics()
        {
            List<string> names = UnityEngine.Object.FindObjectsOfType<Schematic>().Select(x => x.name).ToList();
            foreach (string folder in new[] { ZExporter.ExportRoot(), System.IO.Path.Combine(ZStudioSettings.ServerConfigs, "ProjectMER", "Schematics") })
                if (System.IO.Directory.Exists(folder))
                    names.AddRange(System.IO.Directory.GetDirectories(folder).Select(System.IO.Path.GetFileName).Where(x => System.IO.File.Exists(System.IO.Path.Combine(folder, x, x + ".json"))));
            return Make(names);
        }

        private static List<ZChoice> Files(string folder, string pattern)
        {
            string labApi = System.IO.Path.GetDirectoryName(ZStudioSettings.ServerConfigs.TrimEnd('/', '\\')) ?? string.Empty;
            string path = System.IO.Path.Combine(labApi, folder);
            if (!System.IO.Directory.Exists(path))
                return new List<ZChoice>();
            bool keepExtension = pattern.EndsWith(".ogg", StringComparison.Ordinal);
            return Make(System.IO.Directory.GetFiles(path, pattern).Select(x => keepExtension ? System.IO.Path.GetFileName(x) : System.IO.Path.GetFileNameWithoutExtension(x)));
        }
    }
}
