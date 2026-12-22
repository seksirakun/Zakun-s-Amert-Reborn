using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    public sealed partial class ZStudioWindow
    {
        private static readonly string[] VariableTypes =
        {
            "number", "text", "bool", "vector", "color", "Player", "SceneObject", "enum:RoleTypeId", "enum:ItemType", "enum:Team",
            "list:Player", "list:number", "list:text", "list:SceneObject", "list:vector", "Item", "Pickup", "Door", "Room", "any",
        };

        private ZamertProject ProjectComponent
        {
            get
            {
                Transform root = Root;
                return root != null && root.TryGetComponent(out ZamertProject project) ? project : null;
            }
        }

        private void VariableSection()
        {
            ZamertProject project = ProjectComponent;
            int count = Script.Variables.Count + (project == null ? 0 : project.Data.Variables.Count);
            bool open = !IsOpen("closed:variables");
            if (GUILayout.Button((open ? "▾ " : "▸ ") + ZText.Pick("VARIABLES", "DEĞİŞKENLER") + " (" + count + ")", ZStyles.Section))
                Toggle("closed:variables");
            if (!open)
                return;

            using (new EditorGUILayout.VerticalScope(new GUIStyle(ZStyles.Card) { padding = new RectOffset(8, 8, 6, 6) }))
            {
                if (count == 0)
                    GUILayout.Label(ZText.Pick("A variable remembers something: a score, who is in the lead, whether a door was opened.", "Değişken bir şeyi aklında tutar: puan, kimin önde olduğu, bir kapının açılıp açılmadığı."), ZStyles.SmallWrap);

                foreach (ZVariableDef variable in Script.Variables.ToArray())
                    VariableRow(variable, _logic, Script.Variables);
                if (project != null)
                    foreach (ZVariableDef variable in project.Data.Variables.ToArray())
                        VariableRow(variable, project, project.Data.Variables);

                if (GUILayout.Button(ZText.Pick("+ variable", "+ değişken"), ZStyles.Chip, GUILayout.Width(100f)))
                {
                    List<ZVariableDef> all = Script.Variables.Concat(project?.Data.Variables ?? new List<ZVariableDef>()).ToList();
                    string name = ZScriptEdit.Unique(ZText.Pick("score", "puan"), taken => all.Any(x => ZNames.Same(x.Name, taken)));
                    ChangeLater(ZText.Pick("Add variable", "Değişken ekle"), () => Script.Variables.Add(new ZVariableDef { Name = name, Type = "number", Scope = ZScopes.Script, Default = new ZArg("0") }));
                }
            }
        }

        private bool NarrowRows => position.width - (ShowsPalette ? 460f : 210f) < 680f;

        private void VariableRow(ZVariableDef variable, ZamertComponent component, List<ZVariableDef> list)
        {
            string what = ZText.Pick("Change variable", "Değişkeni değiştir");
            bool narrow = NarrowRows;
            void Delete()
            {
                if (GUILayout.Button(new GUIContent("✕", ZText.Pick("Delete this variable", "Bu değişkeni sil")), ZStyles.IconButton))
                    _later.Add(() => ChangeOn(component, ZText.Pick("Delete variable", "Değişkeni sil"), () => list.Remove(variable)));
            }

            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginChangeCheck();
                string name = EditorGUILayout.DelayedTextField(variable.Name, GUILayout.Width(110f));
                if (EditorGUI.EndChangeCheck() && !string.IsNullOrWhiteSpace(name))
                    RenameVariable(variable, component, name.Trim());

                TypePopup(variable.Type, false, type => ChangeOn(component, what, () =>
                {
                    variable.Type = type;
                    variable.Default = StartOf(type);
                }));
                DefaultField(variable, component, what);
                if (narrow)
                {
                    Delete();
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(16f);
                }

                EditorGUI.BeginChangeCheck();
                bool each = GUILayout.Toggle(variable.PerPlayer, new GUIContent(ZText.Pick("per player", "oyuncu başına"), ZText.Pick("Every player has their own value, like money", "Her oyuncunun kendi değeri olur, para gibi")), GUILayout.ExpandWidth(false));
                bool saved = GUILayout.Toggle(variable.Saved, new GUIContent(ZText.Pick("saved", "kayıtlı"), ZText.Pick("Kept when the round or the server restarts", "Raunt ya da sunucu yeniden başlasa da kalır")), GUILayout.ExpandWidth(false));
                if (EditorGUI.EndChangeCheck())
                {
                    ChangeOn(component, what, () =>
                    {
                        variable.PerPlayer = each;
                        variable.Saved = saved;
                    });
                }

                ScopePopup(variable, component, list);
                if (narrow)
                    GUILayout.FlexibleSpace();
                else
                    Delete();
                EditorGUILayout.EndHorizontal();
            }

            ZChecker.Result result = Checked;
            string script = component == _logic ? result.IdOf(_logic) : null;
            string definition = component == _logic ? null : ZProjectBuilder.KindOf(component) + ":";
            foreach (ZDiagnostic problem in result.Problems.Where(x => x.Place != null && x.Place.Trigger == null && x.Place.Definition == definition && x.Place.Field == variable.Name && x.Place.Script == script))
                GUILayout.Label("✖ " + problem.Message, problem.Severity == ZSeverity.Error ? ZStyles.Error : ZStyles.Warning);
        }

        private void RenameVariable(ZVariableDef variable, ZamertComponent component, string typed)
        {
            string before = variable.Name;
            string name = ZRenaming.Tidy(typed);
            if (before == name)
                return;

            bool shared = component != _logic;
            bool everywhere = shared && ZNames.Same(variable.Scope, ZScopes.Server);
            Transform own = ZProjectBuilder.RootOf(component.transform);
            List<Transform> roots = shared ? ZProjectBuilder.Roots().Where(x => x == own || everywhere && SharesOnServer(x, before)).ToList()
                : new List<Transform> { Root }.Where(x => x != null).ToList();

            ZText refusal = ZRenaming.Refusal(before, name, Catalog, TakenNames(roots, shared));
            if (refusal != null)
            {
                ShowNotification(new GUIContent(refusal.ToString()));
                return;
            }

            Dictionary<Transform, ZBuiltProject> snapshot = roots.ToDictionary(x => x, x => ZChecker.Of(x, true).Project);

            int group = Undo.GetCurrentGroup();
            ChangeOn(component, ZText.Pick("Rename variable", "Değişkeni adlandır"), () => variable.Name = name);

            int places = 0;
            if (!shared)
            {
                ZBundle project = Root != null && snapshot.TryGetValue(Root, out ZBuiltProject built) ? ProjectFor(built, _logic) : null;
                places += Follow(_logic, () => ZRenaming.InScript(_logic.Data, before, name, Catalog, SharedRoutines(Root), project));
            }
            else
            {
                foreach (Transform root in roots)
                    places += FollowProject(root, before, name, snapshot[root], root == own);
            }

            Undo.CollapseUndoOperations(group);
            if (places > 0)
                ShowNotification(new GUIContent(ZText.Pick(ZText.F("The new name was put into {0} places.", places), ZText.FTr("Yeni ad {0} yere yazıldı.", places))));
        }

        private IEnumerable<string> TakenNames(List<Transform> roots, bool shared)
        {
            List<string> taken = shared ? new List<string>() : ZRenaming.NamesIn(Script, Catalog).ToList();
            foreach (Transform root in roots)
            {
                if (root.TryGetComponent(out ZamertProject project) && !project.IsBroken)
                {
                    taken.AddRange(project.Data.Variables.Select(x => x.Name));
                    taken.AddRange(project.Data.Settings.Select(x => x.Name));
                    foreach (ZRoutineDef routine in project.Data.Functions)
                        taken.AddRange(ZRenaming.NamesIn(routine, Catalog));
                }

                taken.AddRange(ZProjectBuilder.ComponentsOf<ZamertCommand>(root).Where(x => !x.IsBroken).SelectMany(x => x.Data.Inputs).Select(x => x.Name));
                if (shared)
                    foreach (ZamertLogic logic in ZProjectBuilder.ComponentsOf<ZamertLogic>(root).Where(x => !x.IsBroken))
                        taken.AddRange(ZRenaming.NamesIn(logic.Data, Catalog));
            }

            return taken;
        }

        private static List<ZRoutineDef> SharedRoutines(Transform root)
        {
            return root != null && root.TryGetComponent(out ZamertProject project) ? project.Data.Functions : new List<ZRoutineDef>();
        }

        private static bool SharesOnServer(Transform root, string name)
        {
            return root.TryGetComponent(out ZamertProject project) && project.Data.Variables.Any(x => ZNames.Same(x.Name, name) && ZNames.Same(x.Scope, ZScopes.Server));
        }

        private int FollowProject(Transform root, string before, string after, ZBuiltProject built, bool own)
        {
            List<ZRoutineDef> routines = SharedRoutines(root);
            ZBundle bundle = built?.Bundle;
            int places = 0;
            if (root.TryGetComponent(out ZamertProject project))
            {
                places += Follow(project, () => ZRenaming.InRoutines(project.Data.Functions, before, after, Catalog, routines, bundle));

                if (!own)
                    places += Follow(project, () => RenameShared(project.Data.Variables, before, after));
            }

            foreach (ZamertLogic logic in ZProjectBuilder.ComponentsOf<ZamertLogic>(root).Where(x => !x.IsBroken && !x.Data.Variables.Any(v => ZNames.Same(v.Name, before))).ToArray())
                places += Follow(logic, () => ZRenaming.InScript(logic.Data, before, after, Catalog, routines, ProjectFor(built, logic)));

            ZScope players = bundle == null ? null : ZCompiler.PlayerScope(Catalog, ZJson.Copy(bundle));
            string Text(string value) => ZRenaming.InText(value, before, after, Catalog, players);
            foreach (ZamertHud hud in ZProjectBuilder.ComponentsOf<ZamertHud>(root).ToArray())
            {
                places += Follow(hud, () => Rewrite(() => hud.Data.Text, x => hud.Data.Text = x, Text)
                    + Rewrite(() => hud.Data.Title, x => hud.Data.Title = x, Text)
                    + Rewrite(() => hud.Data.Value, x => hud.Data.Value = x, x => ZRenaming.InExpression(x, before, after, Catalog, players, ZType.Number))
                    + Rewrite(() => hud.Data.VisibleWhen, x => hud.Data.VisibleWhen = x, x => ZRenaming.InExpression(x, before, after, Catalog, players, ZType.Bool)));
            }

            foreach (ZamertRole role in ZProjectBuilder.ComponentsOf<ZamertRole>(root).ToArray())
            {
                places += Follow(role, () => Rewrite(() => role.Data.Info, x => role.Data.Info = x, Text)
                    + Rewrite(() => role.Data.SpawnHint, x => role.Data.SpawnHint = x, Text)
                    + Rewrite(() => role.Data.SpawnBroadcast, x => role.Data.SpawnBroadcast = x, Text)
                    + Rewrite(() => role.Data.SpawnCassie, x => role.Data.SpawnCassie = x, Text)
                    + Rewrite(() => role.Data.DeathCassie, x => role.Data.DeathCassie = x, Text));
            }

            return places;
        }

        private static ZBundle ProjectFor(ZBuiltProject built, ZamertLogic logic)
        {
            return built != null && built.Scripts.TryGetValue(logic.Data.Id, out ZamertLogic found) && found == logic ? built.Bundle : null;
        }

        private static int RenameShared(List<ZVariableDef> variables, string before, string after)
        {
            int count = 0;
            foreach (ZVariableDef variable in variables.Where(x => ZNames.Same(x.Name, before) && ZNames.Same(x.Scope, ZScopes.Server)))
            {
                variable.Name = after;
                count++;
            }

            return count;
        }

        private static int Rewrite(Func<string> read, Action<string> write, Func<string, string> rename)
        {
            string text = read();
            string changed = rename(text);
            if (changed == text)
                return 0;
            write(changed);
            return 1;
        }

        private int Follow(ZamertComponent component, Func<int> rename)
        {
            Undo.RecordObject(component, ZText.Pick("Rename", "Adlandır"));
            int places = rename();
            if (places == 0)
                return 0;
            component.Save();
            EditorUtility.SetDirty(component);
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            ZChecker.Touch();
            return places;
        }

        private static ZArg StartOf(string type)
        {
            switch (type)
            {
                case "number": return new ZArg("0");
                case "bool": return new ZArg("false");
                default: return null;
            }
        }

        private void DefaultField(ZVariableDef variable, ZamertComponent component, string what)
        {
            ZType type = variable.ValueType;
            string text = variable.Default?.Value ?? string.Empty;
            void Set(string value) => ChangeOn(component, what, () => variable.Default = string.IsNullOrEmpty(value) ? null : new ZArg(value));

            GUILayout.Label("=", GUILayout.Width(10f));
            switch (type.Kind)
            {
                case ZKind.Number:
                    ZNames.TryNumber(text, out double number);
                    EditorGUI.BeginChangeCheck();
                    number = EditorGUILayout.DoubleField(number, GUILayout.MinWidth(50f));
                    if (EditorGUI.EndChangeCheck())
                        Set(ZFieldModel.Number(number));
                    return;
                case ZKind.Bool:
                    EditorGUI.BeginChangeCheck();
                    bool on = EditorGUILayout.Toggle(ZParser.IsTrue(text), GUILayout.MinWidth(50f));
                    if (EditorGUI.EndChangeCheck())
                        Set(on ? "true" : "false");
                    return;
                case ZKind.Vector:
                    ZFieldModel.TryVector(text, out double x, out double y, out double z);
                    EditorGUI.BeginChangeCheck();
                    Vector3 vector = EditorGUILayout.Vector3Field(GUIContent.none, new Vector3((float)x, (float)y, (float)z), GUILayout.MinWidth(130f));
                    if (EditorGUI.EndChangeCheck())
                        Set(ZFieldModel.Vector(vector.x, vector.y, vector.z));
                    return;
                case ZKind.Color:
                    ZColorValue color = ZParser.ReadColor(text) ?? new ZColorValue { R = 1f, G = 1f, B = 1f };
                    EditorGUI.BeginChangeCheck();
                    Color picked = EditorGUILayout.ColorField(new Color(color.R, color.G, color.B, color.A), GUILayout.MinWidth(50f));
                    if (EditorGUI.EndChangeCheck())
                        Set(ZFieldModel.Color(picked.r, picked.g, picked.b, picked.a));
                    return;
                case ZKind.Enum when Catalog.FindEnum(type.Name) is ZEnumDef enumeration:
                    GUIContent label = new GUIContent(enumeration.FindValue(text) is string value ? enumeration.LabelOf(value) : "-");
                    Rect rect = GUILayoutUtility.GetRect(label, EditorStyles.popup, GUILayout.MinWidth(80f));
                    if (GUI.Button(rect, label, EditorStyles.popup))
                        ZPickers.Enum(rect, enumeration, Set);
                    return;
                case ZKind.Object when type == ZType.SceneObject:
                    EditorGUI.BeginChangeCheck();
                    GameObject target = (GameObject)EditorGUILayout.ObjectField(component.Resolve(variable.Default?.Object), typeof(GameObject), true, GUILayout.MinWidth(100f));
                    if (EditorGUI.EndChangeCheck() && (target == null || ZBroken.Belongs(component, target)))
                        ChangeOn(component, what, () => variable.Default = target == null ? null : new ZArg(component.Reference(target)));
                    return;
                case ZKind.Text:
                    EditorGUI.BeginChangeCheck();
                    string typed = EditorGUILayout.TextField(text, GUILayout.MinWidth(60f));
                    if (EditorGUI.EndChangeCheck())
                        Set(typed);
                    return;
                default:
                    GUILayout.Label(type.IsList ? ZText.Pick("empty list", "boş liste") : ZText.Pick("nothing", "boş"), ZStyles.Small, GUILayout.MinWidth(50f));
                    GUILayout.FlexibleSpace();
                    return;
            }
        }

        private void ScopePopup(ZVariableDef variable, ZamertComponent component, List<ZVariableDef> list)
        {
            int current = component == _logic ? 0 : ZNames.Same(variable.Scope, ZScopes.Server) ? 2 : 1;
            bool package = InPackage;
            string[] names =
            {
                ZText.Pick("this script", "bu script"),
                package ? ZText.Pick("whole package", "bütün paket") : ZText.Pick("whole schematic", "bütün schematic"),
                ZText.Pick("whole server", "bütün sunucu"),
            };
            EditorGUI.BeginChangeCheck();
            int chosen = EditorGUILayout.Popup(current, names, GUILayout.Width(118f));
            if (!EditorGUI.EndChangeCheck() || chosen == current)
                return;

            _later.Add(() => MoveVariable(variable, component, list, chosen));
        }

        private void MoveVariable(ZVariableDef variable, ZamertComponent component, List<ZVariableDef> list, int scope)
        {
            string what = ZText.Pick("Move variable", "Değişkeni taşı");
            string name = scope == 0 ? ZScopes.Script : scope == 1 ? ZScopes.Project : ZScopes.Server;
            int group = Undo.GetCurrentGroup();
            ZamertComponent target = scope == 0 ? (ZamertComponent)_logic : ProjectComponent ?? ZCreate.Project(Root);
            if (target == null)
                return;
            if (target.IsBroken)
            {
                ShowNotification(new GUIContent(ZText.Pick(ZText.F("The shared variables cannot be read, so nothing is moved there. Select the object of the {0} to see why.", InPackage ? "package" : "schematic"),
                    ZText.FTr("Paylaşılan değişkenler okunamıyor, oraya bir şey taşınmaz. Nedenini görmek için {0} objesini seç.", InPackage ? "paket" : "schematic"))));
                return;
            }

            if (target == component)
            {
                ChangeOn(component, what, () => variable.Scope = name);
                return;
            }

            List<ZVariableDef> other = target == _logic ? Script.Variables : ((ZamertProject)target).Data.Variables;
            if (other.Any(x => ZNames.Same(x.Name, variable.Name)))
            {
                ShowNotification(new GUIContent(ZText.Pick(ZText.F("There is already a variable called '{0}' there.", variable.Name),
                    ZText.FTr("Orada '{0}' adında bir değişken zaten var.", variable.Name))));
                return;
            }

            ChangeOn(target, what, () =>
            {
                if (variable.Default?.Object != null)
                    variable.Default.Object = target.Adopt(component, variable.Default.Object);
                variable.Scope = name;
                other.Add(variable);
            });
            ChangeOn(component, what, () => list.Remove(variable));
            Undo.CollapseUndoOperations(group);
        }

        private static string TypeLabel(string type)
        {
            if (string.IsNullOrEmpty(type))
                return ZText.Pick("nothing", "hiçbir şey");
            switch (type)
            {
                case "enum:RoleTypeId": return ZText.Pick("role", "rol");
                case "enum:ItemType": return ZText.Pick("kind of item", "eşya türü");
                case "enum:Team": return ZText.Pick("team", "takım");
                case "Item": return ZText.Pick("item", "eşya");
                case "Pickup": return ZText.Pick("item on the ground", "yerdeki eşya");
                case "Door": return ZText.Pick("door", "kapı");
                case "Room": return ZText.Pick("room", "oda");
                default: return ZType.Parse(type).Label();
            }
        }

        private static void TypePopup(string type, bool mayBeNothing, Action<string> chosen)
        {
            GUIContent label = new GUIContent(TypeLabel(type));
            Rect rect = GUILayoutUtility.GetRect(label, EditorStyles.popup, GUILayout.Width(112f));
            if (!GUI.Button(rect, label, EditorStyles.popup))
                return;

            GenericMenu menu = new GenericMenu();
            if (mayBeNothing)
                menu.AddItem(new GUIContent(TypeLabel(null)), string.IsNullOrEmpty(type), () => chosen(null));
            foreach (string option in VariableTypes)
                menu.AddItem(new GUIContent(TypeLabel(option).Replace('/', '∕')), option == type, () => chosen(option));
            menu.DropDown(rect);
        }
    }
}
