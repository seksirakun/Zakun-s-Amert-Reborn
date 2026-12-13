using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    public sealed partial class ZStudioWindow : EditorWindow
    {
        private const string FinishTypingCommand = "ZamertFinishTyping";

        [SerializeField] private ZamertLogic _logic;
        [SerializeField] private List<string> _open = new List<string>();
        [SerializeField] private string _selected;
        [SerializeField] private Vector2 _mainScroll;
        [SerializeField] private Vector2 _leftScroll;
        [SerializeField] private Vector2 _rightScroll;
        [SerializeField] private Vector2 _problemScroll;

        private readonly List<Action> _later = new List<Action>();
        private readonly Dictionary<string, Rect> _rects = new Dictionary<string, Rect>();
        private readonly Dictionary<string, ZScope> _scopes = new Dictionary<string, ZScope>();
        private Rect _view;
        private string _scrollTo;

        private GameObject _without;

        private static ZCatalog Catalog => ZCatalogStore.Catalog;

        private ZScriptDef Script => _logic != null ? _logic.Data : null;

        private Transform Root => _logic == null ? null : ZProjectBuilder.RootOf(_logic.transform);

        private ZChecker.Result Checked => ZChecker.Of(Root);

        private bool ShowsPalette => position.width > 1150f;

        private bool InPackage
        {
            get
            {
                Transform root = Root;
                return root != null && ZProjectBuilder.IsPackage(root);
            }
        }

        [MenuItem("ZAMERT Nextgen/Open the studio _F8", priority = 0)]
        public static void Open()
        {
            ZStudioWindow window = GetWindow<ZStudioWindow>();
            window.titleContent = new GUIContent("ZAMERT Studio", EditorGUIUtility.IconContent("d_cs Script Icon").image);
            window.minSize = new Vector2(840f, 420f);
            window.UseSelection();
            window.Show();
        }

        public static void Open(ZamertLogic logic)
        {
            Open();
            GetWindow<ZStudioWindow>().Show(logic);
        }

        internal static void ShowProblem(ZDiagnostic problem)
        {
            Open();
            GetWindow<ZStudioWindow>().GoTo(problem);
        }

        internal static void FinishTyping()
        {
            if (focusedWindow is ZStudioWindow window)
                window.SendEvent(EditorGUIUtility.CommandEvent(FinishTypingCommand));
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            ZChecker.Renewed += OnRenewed;
            Undo.undoRedoPerformed += Repaint;
            ZChecker.Touch();
        }

        private void OnDisable()
        {
            ZChecker.Renewed -= OnRenewed;
            Undo.undoRedoPerformed -= Repaint;
        }

        private void OnRenewed()
        {
            _scopes.Clear();
            Repaint();
        }

        private void OnSelectionChange()
        {
            UseSelection();
            Repaint();
        }

        private void OnLostFocus() => StopDragging();

        private void UseSelection()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null || EditorUtility.IsPersistent(selected))
                return;

            if (selected.TryGetComponent(out ZamertLogic logic))
                Show(logic);
            else if (_logic == null && ZProjectBuilder.IsRoot(selected.transform))
                Show(ZProjectBuilder.ComponentsOf<ZamertLogic>(selected.transform).FirstOrDefault());
        }

        private void Show(ZamertLogic logic)
        {
            if (logic == null || logic == _logic)
                return;
            _logic = logic;
            _selected = null;
            _mainScroll = Vector2.zero;
            _scopes.Clear();
            Repair();
            Repaint();
        }

        private void Repair()
        {
            if (_logic.IsBroken)
                return;

            bool twin = false;
            Transform root = Root;
            if (root != null)
            {
                foreach (ZamertLogic other in ZProjectBuilder.ComponentsOf<ZamertLogic>(root))
                {
                    if (other == _logic)
                        break;
                    if (!other.IsBroken && other.Data.Id == _logic.Data.Id)
                    {
                        twin = true;
                        break;
                    }
                }
            }

            Undo.RecordObject(_logic, "ZAMERT");
            if (twin)
                _logic.Data.Id = ZScriptEdit.NewId();
            if (!ZScriptEdit.RepairIds(_logic.Data) && !twin)
                return;
            _logic.Save();
            EditorUtility.SetDirty(_logic);
            if (PrefabUtility.IsPartOfPrefabInstance(_logic))
                PrefabUtility.RecordPrefabInstancePropertyModifications(_logic);
            ZChecker.Touch();
        }

        private ZScope ScopeAt(string triggerId, string blockId, bool fresh)
        {
            string key = triggerId + "/" + blockId;
            if (!fresh && _scopes.TryGetValue(key, out ZScope scope))
                return scope;
            ZChecker.Result result = ZChecker.Of(Root, fresh);
            scope = result.Project == null ? null : ZCompiler.ScopeAt(Catalog, ZJson.Copy(result.Project.Bundle), result.IdOf(_logic), triggerId, blockId, result.Known);
            return _scopes[key] = scope ?? new ZScope();
        }

        private void Change(string what, Action action)
        {
            if (_logic == null)
                return;
            ZamertProject shared = Shared;
            if (shared == null)
                ChangeOn(_logic, what, action);
            else
                ChangeOn(shared, what, () => ChangeOn(_logic, what, action));
        }

        private void ChangeOn(ZamertComponent component, string what, Action action)
        {
            Undo.RecordObject(component, what);
            action();
            component.Save();
            EditorUtility.SetDirty(component);
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            ZChecker.Touch();
            Repaint();
        }

        private void ChangeLater(string what, Action action)
        {
            _later.Add(() => Change(what, action));
            Repaint();
        }

        private ZFieldPlace PlaceFor(string triggerId, string blockId)
        {
            ZChecker.Result result = Checked;
            bool shared = IsShared(triggerId);
            return new ZFieldPlace
            {
                Component = shared ? (ZamertComponent)ProjectComponent : _logic,
                Bundle = result.Project?.Bundle ?? new ZBundle(),
                Script = shared ? null : Script,
                Known = result.Known,
                Key = blockId ?? triggerId,
                Scope = () => ScopeAt(triggerId, blockId, false),
                FreshScope = () => ScopeAt(triggerId, blockId, true),
                Problems = field => ProblemsAt(triggerId, blockId).Where(x => x.Place.Field == field),
                Change = Change,
            };
        }

        private IEnumerable<ZDiagnostic> ProblemsAt(string triggerId, string blockId)
        {
            ZChecker.Result result = Checked;
            string script = IsShared(triggerId) ? null : result.IdOf(_logic);
            return result.Problems.Where(x => x.Place != null && x.Place.Script == script && x.Place.Trigger == triggerId && x.Place.Block == blockId);
        }

        private ZSeverity? WorstAt(string triggerId, string blockId)
        {
            ZSeverity? worst = null;
            foreach (ZDiagnostic problem in ProblemsAt(triggerId, blockId))
                if (worst == null || problem.Severity > worst)
                    worst = problem.Severity;
            return worst;
        }

        private void GoTo(ZDiagnostic problem)
        {
            ZPlace place = problem?.Place;
            if (place == null)
                return;

            foreach (Transform root in ZProjectBuilder.Roots().OrderBy(x => x == Root ? 0 : 1))
            {
                ZBuiltProject project = ZChecker.Of(root).Project;
                if (project == null)
                    continue;

                ZamertLogic logic = null;
                if (place.Script != null)
                    project.Scripts.TryGetValue(place.Script, out logic);
                else if (place.Trigger != null && root.TryGetComponent(out ZamertProject own) && !own.IsBroken && own.Data.Functions.Any(x => x.Id == place.Trigger))
                    logic = root == Root ? _logic : ZProjectBuilder.ComponentsOf<ZamertLogic>(root).FirstOrDefault();

                if (logic != null)
                {
                    Show(logic);
                    Selection.activeGameObject = logic.gameObject;
                    string id = place.Block ?? place.Trigger;
                    if (id == null)
                        return;
                    if (place.Block != null && !_open.Contains(id))
                        _open.Add(id);
                    _open.Remove("closed:" + place.Trigger);
                    _selected = id;
                    _scrollTo = id;
                    Repaint();
                    return;
                }

                ZamertComponent component = place.Definition == null
                    ? ZProjectBuilder.ComponentsOf<ZamertComponent>(root).FirstOrDefault(x => x.name == place.Label)
                    : project.Definitions.FirstOrDefault(x => ZProjectBuilder.KindOf(x.Value) + ":" + ZProjectBuilder.DefinitionId(x.Key) == place.Definition).Value;
                if (component == null)
                    continue;
                Selection.activeGameObject = component.gameObject;
                EditorGUIUtility.PingObject(component.gameObject);
                return;
            }
        }

        private void OnGUI()
        {
            ZStyles.Prepare();
            _dragControl = GUIUtility.GetControlID("ZamertStudioDrag".GetHashCode(), FocusType.Passive);
            if (Event.current.type == EventType.ExecuteCommand && Event.current.commandName == FinishTypingCommand)
            {
                GUIUtility.keyboardControl = 0;
                Event.current.Use();
            }

            if (Event.current.type == EventType.Layout)
            {
                Action[] actions = _later.ToArray();
                _later.Clear();
                foreach (Action action in actions)
                    action();
                _without = SelectedWithoutLogic();
            }

            Toolbar();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(ZStyles.Pane, GUILayout.Width(210f), GUILayout.ExpandHeight(true)))
                    Outline();
                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(true)))
                    Main();
                if (ShowsPalette)
                    using (new EditorGUILayout.VerticalScope(ZStyles.Pane, GUILayout.Width(250f), GUILayout.ExpandHeight(true)))
                        Palette();
            }

            ProblemList();
            Keyboard();

            if (Event.current.type == EventType.MouseMove && Event.current.mousePosition.x > position.width - 260f || _later.Count > 0)
                Repaint();
        }

        private void Toolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button(new GUIContent(ZText.Pick("▶ Export and send (F7)", "▶ Aktar ve gönder (F7)"), ZText.Pick("Compiles the schematics of this scene and copies them to your server, which loads the new logic by itself", "Bu sahnedeki schematic'leri derler ve sunucuna kopyalar, sunucu yeni mantığı kendisi yükler")), EditorStyles.toolbarButton))
                    EditorApplication.delayCall += ZExporter.ExportAll;
                if (GUILayout.Button(new GUIContent(ZText.Pick("Templates", "Şablonlar"), ZText.Pick("Ready-made things to start from", "Üzerine kurabileceğin hazır şeyler")), EditorStyles.toolbarDropDown))
                    ZTemplates.Menu(Root);
                if (!ShowsPalette && _logic != null)
                {
                    GUIContent blocks = new GUIContent(ZText.Pick("+ Blocks", "+ Bloklar"), ZText.Pick("Puts a block below the selected one", "Seçili bloğun altına bir blok koyar"));
                    Rect rect = GUILayoutUtility.GetRect(blocks, EditorStyles.toolbarDropDown);
                    if (GUI.Button(rect, blocks, EditorStyles.toolbarDropDown))
                        ZPickers.Blocks(rect, null, null, InsertFromPalette);
                }

                GUILayout.FlexibleSpace();

                if (_logic != null)
                {
                    int errors = Checked.Problems.Count(x => x.Severity == ZSeverity.Error);
                    int warnings = Checked.Problems.Count(x => x.Severity == ZSeverity.Warning);
                    GUILayout.Label(errors > 0 ? "✖ " + errors + ZText.Pick(" to fix", " hata") : warnings > 0 ? "⚠ " + warnings + ZText.Pick(" notes", " uyarı") : "✔ " + ZText.Pick("ready", "hazır"),
                        errors > 0 ? ZStyles.Error : warnings > 0 ? ZStyles.Warning : ZStyles.Small, GUILayout.Width(76f));
                }

                bool advanced = GUILayout.Toggle(ZStudioSettings.ShowAdvanced, new GUIContent(ZText.Pick("Advanced", "Gelişmiş"), ZText.Pick("Also shows rarely needed blocks and events", "Nadir gereken blok ve olayları da gösterir")), EditorStyles.toolbarButton);
                if (advanced != ZStudioSettings.ShowAdvanced)
                    ZStudioSettings.ShowAdvanced = advanced;
                ZLanguage language = (ZLanguage)EditorGUILayout.Popup((int)ZStudioSettings.Language, ZStudioSettings.LanguageNames, EditorStyles.toolbarPopup, GUILayout.Width(72f));
                if (language != ZStudioSettings.Language)
                {
                    ZStudioSettings.Language = language;
                    ZChecker.Touch();
                }

                if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("d_SettingsIcon").image, ZText.Pick("Settings", "Ayarlar")), EditorStyles.toolbarButton, GUILayout.Width(28f)))
                    ZSettingsWindow.Open();
            }
        }

        private void Outline()
        {
            GUILayout.Label(ZText.Pick("PROJECT", "PROJE"), ZStyles.Section);
            _leftScroll = EditorGUILayout.BeginScrollView(_leftScroll);
            List<Transform> roots = ZProjectBuilder.Roots();
            if (roots.Count == 0)
                GUILayout.Label(ZText.Pick("Select a schematic and add logic to it, or make a package.", "Bir schematic seçip mantık ekle ya da bir paket oluştur."), ZStyles.SmallWrap);

            foreach (Transform root in roots)
            {
                if (GUILayout.Button((ZProjectBuilder.IsPackage(root) ? "▣ " : "⌂ ") + root.name, EditorStyles.boldLabel))
                    Selection.activeGameObject = root.gameObject;
                foreach (ZamertComponent component in ZProjectBuilder.ComponentsOf<ZamertComponent>(root).OrderBy(x => x is ZamertLogic ? 0 : 1))
                {
                    if (component is ZamertProject)
                        continue;
                    bool shown = component == _logic;
                    string label = Kind(component) + (component is ZamertLogic logic && !string.IsNullOrEmpty(logic.Data.Name) ? logic.Data.Name : component.name);
                    if (GUILayout.Toggle(shown, label, ZStyles.OutlineItem) == shown)
                        continue;
                    if (component is ZamertLogic other)
                        _later.Add(() => Show(other));
                    Selection.activeGameObject = component.gameObject;
                }
            }

            EditorGUILayout.EndScrollView();
            GUIContent add = new GUIContent(ZText.Pick("+ Add…", "+ Ekle…"));
            Rect rect = GUILayoutUtility.GetRect(add, GUI.skin.button);
            if (!GUI.Button(rect, add))
                return;
            Transform selected = Selection.activeTransform;
            ZCreate.Menu(selected != null && ZProjectBuilder.RootOf(selected) != null ? selected : Root).DropDown(rect);
        }

        private static string Kind(ZamertComponent component)
        {
            switch (component)
            {
                case ZamertLogic _: return string.Empty;
                case ZamertItem _: return ZText.Pick("Item: ", "Eşya: ");
                case ZamertRole _: return ZText.Pick("Role: ", "Rol: ");
                case ZamertCommand _: return ZText.Pick("Command: ", "Komut: ");
                case ZamertMenu _: return ZText.Pick("Menu: ", "Menü: ");
                case ZamertZone _: return ZText.Pick("Zone: ", "Bölge: ");
                case ZamertPoint _: return ZText.Pick("Point: ", "Nokta: ");
                case ZamertHud _: return "HUD: ";
                case ZamertRecipe _: return "914: ";
                case ZamertLoot _: return ZText.Pick("Loot: ", "Ganimet: ");
                default: return "NPC: ";
            }
        }

        private void Main()
        {
            if (_logic == null)
            {
                GUILayout.FlexibleSpace();
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(360f)))
                        Welcome();
                    GUILayout.FlexibleSpace();
                }

                GUILayout.FlexibleSpace();
                return;
            }

            if (Root == null)
                EditorGUILayout.HelpBox(ZText.Pick("This object is not inside a schematic or a package, so its logic is not exported. Drag it into one.", "Bu obje bir schematic'in ya da paketin içinde değil, mantığı aktarılmaz. Birinin içine sürükle."), MessageType.Warning);

            if (_logic.IsBroken)
            {
                ZBroken.Draw(_logic);
                return;
            }

            if (_without != null)
                WithoutLogicBar(_without);
            _mainScroll = EditorGUILayout.BeginScrollView(_mainScroll);
            ScriptHeader();
            VariableSection();
            TriggerSection();
            FunctionSection();
            GUILayout.Space(60f);
            EditorGUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint)
                _view = GUILayoutUtility.GetLastRect();

            Dragging();
            if (_scrollTo == null || Event.current.type != EventType.Repaint || !_rects.TryGetValue(_scrollTo, out Rect target))
                return;

            if (target.y < _mainScroll.y + 20f || target.y + 60f > _mainScroll.y + _view.height)
                _mainScroll.y = Mathf.Max(0f, target.y - 80f);
            _scrollTo = null;
            Repaint();
        }

        private GameObject SelectedWithoutLogic()
        {
            GameObject selected = Selection.activeGameObject;
            if (_logic == null || selected == null || selected == _logic.gameObject || EditorUtility.IsPersistent(selected) || selected.TryGetComponent(out ZamertLogic _))
                return null;
            return ZProjectBuilder.RootOf(selected.transform) == null || ZProjectBuilder.IsRoot(selected.transform) ? null : selected;
        }

        private void WithoutLogicBar(GameObject selected)
        {
            using (new EditorGUILayout.HorizontalScope(ZStyles.Pane))
            {
                GUILayout.Label(ZText.Pick(ZText.F("'{0}' has no logic. Below is the logic of '{1}'.", selected.name, _logic.name),
                    ZText.FTr("'{0}' objesinde mantık yok. Aşağıdaki '{1}' objesinin mantığı.", selected.name, _logic.name)), ZStyles.Warning);
                if (GUILayout.Button(ZText.Pick(ZText.F("Add logic to '{0}'", selected.name),
                    ZText.FTr("'{0}' objesine mantık ekle", selected.name)), ZStyles.Chip, GUILayout.ExpandWidth(false)))
                    _later.Add(() => Show(ZCreate.Add<ZamertLogic>(selected)));
            }
        }

        private void Welcome()
        {
            GUILayout.Label("ZAMERT Studio", EditorStyles.largeLabel);
            GUILayout.Label(ZText.Pick("Build what used to need a plugin, with blocks.", "Eskiden plugin isteyen şeyleri bloklarla yap."), ZStyles.SmallWrap);
            GUILayout.Space(10f);

            Transform selected = Selection.activeTransform;
            Transform root = selected == null ? null : ZProjectBuilder.RootOf(selected);
            string add = root == null
                ? ZText.Pick("Select an object of your schematic first", "Önce schematic'inden bir obje seç")
                : ZText.Pick(ZText.F("Add logic to '{0}'", selected.name), ZText.FTr("'{0}' objesine mantık ekle", selected.name));
            using (new EditorGUI.DisabledScope(root == null))
                if (GUILayout.Button(add, GUILayout.Height(30f)))
                    _later.Add(() => Show(ZCreate.Add<ZamertLogic>(selected.gameObject)));
            if (GUILayout.Button(ZText.Pick("New package (works on the whole server, no schematic)", "Yeni paket (schematic olmadan bütün sunucuda çalışır)"), GUILayout.Height(30f)))
                _later.Add(() => Show(ZCreate.Package()));
            if (GUILayout.Button(ZText.Pick("Start from a template", "Şablondan başla"), GUILayout.Height(30f)))
                ZTemplates.Menu(root);
        }

        private void ProblemList()
        {
            List<ZDiagnostic> problems = Checked.Problems;
            if (problems.Count == 0)
                return;

            using (new EditorGUILayout.VerticalScope(ZStyles.Pane, GUILayout.Height(Mathf.Min(120f, 26f + problems.Count * 18f))))
            {
                _problemScroll = EditorGUILayout.BeginScrollView(_problemScroll);
                foreach (ZDiagnostic problem in problems)
                {
                    GUIStyle style = problem.Severity == ZSeverity.Error ? ZStyles.Error : ZStyles.Warning;
                    GUIContent content = new GUIContent((problem.Severity == ZSeverity.Error ? "✖ " : "⚠ ") + problem);
                    Rect rect = GUILayoutUtility.GetRect(content, style);
                    EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
                    if (GUI.Button(rect, content, style))
                        _later.Add(() => GoTo(problem));
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void Keyboard()
        {
            Event current = Event.current;
            if (_logic == null || _logic.IsBroken || EditorGUIUtility.editingTextField)
                return;

            string wanted = null;
            if (current.type == EventType.ValidateCommand || current.type == EventType.ExecuteCommand)
            {
                wanted = current.commandName == "SoftDelete" ? "Delete" : current.commandName;
            }
            else if (current.type == EventType.KeyDown)
            {
                bool control = current.control || current.command;
                if (current.keyCode == KeyCode.Delete || current.keyCode == KeyCode.Backspace && current.command)
                    wanted = "Delete";
                else if (control)
                    wanted = current.keyCode == KeyCode.C ? "Copy" : current.keyCode == KeyCode.X ? "Cut" : current.keyCode == KeyCode.D ? "Duplicate" : current.keyCode == KeyCode.V ? "Paste" : null;
            }

            if (wanted == null)
                return;

            ZBlockDef block = _selected == null ? null : ZScriptEdit.FindBlock(Editable, _selected);
            bool possible = wanted == "Paste" ? HasClipboard : block != null && (wanted == "Delete" || wanted == "Copy" || wanted == "Cut" || wanted == "Duplicate");
            if (!possible)
                return;

            bool asking = current.type == EventType.ValidateCommand;
            current.Use();
            if (asking)
                return;

            switch (wanted)
            {
                case "Paste":
                    Paste();
                    break;
                case "Delete":
                    Remove(block);
                    break;
                case "Duplicate":
                    Duplicate(block);
                    break;
                case "Copy":
                    Copy(block);
                    break;
                default:
                    Copy(block);
                    Remove(block);
                    break;
            }
        }
    }
}
