using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    internal sealed class ZImportResult
    {
        public Transform Root;

        public ZamertLogic Logic;

        public GameObject Made;

        public readonly SortedSet<string> Missing = new SortedSet<string>(StringComparer.Ordinal);
    }

    internal static class ZImporter
    {
        [MenuItem("ZAMERT Nextgen/Open a project file…", priority = 20)]
        private static void OpenFile()
        {
            string path = EditorUtility.OpenFilePanel(ZText.Pick("Package or schematic logic", "Paket ya da schematic mantığı"), ZExporter.ExportRoot(), "json");
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                string json = File.ReadAllText(path);
                if (!IsProjectFile(json))
                {
                    string name = Path.GetFileNameWithoutExtension(path);
                    EditorUtility.DisplayDialog("ZAMERT", ZText.Pick(ZText.F("This is not a ZAMERT logic file. Pick {0}{1} for a schematic, or a package file.", name, ZBundle.SchematicSuffix),
                        ZText.FTr("Bu bir ZAMERT mantık dosyası değil. Schematic için {0}{1} dosyasını ya da bir paket dosyasını seç.", name, ZBundle.SchematicSuffix)), "OK");
                    return;
                }

                ZBundle bundle = ZBundle.FromJson(json);
                Transform root = Selection.activeTransform == null ? null : ZProjectBuilder.RootOf(Selection.activeTransform);
                if (!bundle.IsPackage && root == null)
                {
                    EditorUtility.DisplayDialog("ZAMERT", ZText.Pick("This logic belongs to a schematic. Select the schematic first, then open the file again.", "Bu mantık bir schematic'e ait. Önce schematic'i seç, sonra dosyayı tekrar aç."), "OK");
                    return;
                }

                ZImportResult result = Import(bundle, bundle.IsPackage ? null : root, null, true);
                if (result.Missing.Count > 0)
                {
                    EditorUtility.DisplayDialog("ZAMERT", ZText.Pick("These objects are not in this scene. Pick them again in the blocks that use them:\n\n", "Bu objeler sahnede yok. Onları kullanan bloklarda yeniden seç:\n\n")
                        + string.Join("\n", result.Missing.Take(15).Select(x => "• " + x)) + (result.Missing.Count > 15 ? "\n… +" + (result.Missing.Count - 15) : string.Empty), "OK");
                }

                if (result.Logic != null)
                    ZStudioWindow.Open(result.Logic);
                else if (result.Made != null)
                    Selection.activeGameObject = result.Made;
                else
                    Selection.activeGameObject = result.Root.gameObject;
                if (result.Logic == null)
                {
                    EditorUtility.DisplayDialog("ZAMERT", result.Made != null
                        ? ZText.Pick(ZText.F("Added to '{0}'.", result.Root.name), ZText.FTr("'{0}' içine eklendi.", result.Root.name))
                        : ZText.Pick(ZText.F("Everything in this file is in '{0}' already, or it is empty.", result.Root.name),
                            ZText.FTr("Bu dosyadaki her şey '{0}' içinde zaten var ya da dosya boş.", result.Root.name)), "OK");
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("ZAMERT", ZText.Pick("The file cannot be opened: ", "Dosya açılamadı: ") + error.Message, "OK");
            }
        }

        private static bool IsProjectFile(string json)
        {
            try
            {
                return JObject.Parse(json).Property("Format") != null;
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return false;
            }
        }

        public static ZImportResult Import(ZBundle bundle, Transform root, GameObject host, bool keepIds)
        {
            int group = Undo.GetCurrentGroup();
            ZImportResult result = new ZImportResult();
            bool created = root == null;
            if (root == null)
                root = ZCreate.EmptyPackage(string.IsNullOrEmpty(bundle.Name) ? ZText.Pick("My Package", "Paketim") : bundle.Name);
            result.Root = root;

            bool fresh = created || !ZProjectBuilder.ComponentsOf<ZamertComponent>(root).Any(x => !(x is ZamertProject));
            if (bundle.Settings.Count + bundle.Variables.Count + bundle.Functions.Count > 0 || ZProjectBuilder.IsPackage(root)
                || !string.IsNullOrEmpty(bundle.Version) || !string.IsNullOrEmpty(bundle.Author) || !string.IsNullOrEmpty(bundle.Description))
                Merge(ZCreate.Project(root), bundle, fresh, result);

            Dictionary<string, GameObject> owners = new Dictionary<string, GameObject>(ZNames.Comparer);
            HashSet<string> kept = new HashSet<string>(ZNames.Comparer);
            T Make<T>(string id, object definition, ZObjectRef anchor = null, ZVec position = null, ZVec rotation = null) where T : ZamertComponent
            {
                string key = typeof(T).Name.Substring("Zamert".Length).ToLowerInvariant() + ":" + id;
                if (ZProjectBuilder.ComponentsOf<T>(root).Any(x => ZNames.Same(ZProjectBuilder.KindOf(x) + ":" + ZProjectBuilder.IdOf(x, ZProjectBuilder.DefinitionId(x.Definition)), key)))
                {
                    kept.Add(key);
                    return null;
                }

                Transform parent = Stand(root, anchor, result);
                GameObject made = ZCreate.Object(parent, string.IsNullOrEmpty(id) ? typeof(T).Name : id);

                Vector3 scale = ZProjectBuilder.WaypointScale(parent, root);
                made.transform.localPosition = Divide(ZProjectBuilder.ToVector(position), scale);
                made.transform.localRotation = Quaternion.Euler(ZProjectBuilder.ToVector(rotation));
                if (definition is ZZoneDef zone && zone.Size != null)
                    zone.Size = ZProjectBuilder.Vector(Divide(ZProjectBuilder.ToVector(zone.Size), scale));
                T component = Undo.AddComponent<T>(made);
                Fill(component, definition, root, result);
                owners[key] = made;
                result.Made = result.Made != null ? result.Made : made;
                return component;
            }

            foreach (ZItemDef item in bundle.Items)
                Make<ZamertItem>(item.Id, item);
            foreach (ZRoleDef role in bundle.Roles)
                Make<ZamertRole>(role.Id, role);
            foreach (ZCommandDef command in bundle.Commands)
                Make<ZamertCommand>(command.Id, command);
            foreach (ZMenuDef menu in bundle.Menus)
                Make<ZamertMenu>(menu.Id, menu);
            foreach (ZHudDef hud in bundle.Huds)
                Make<ZamertHud>(hud.Id, hud);
            foreach (ZRecipeDef recipe in bundle.Recipes)
                Make<ZamertRecipe>(recipe.Id, recipe);
            foreach (ZLootDef loot in bundle.Loot)
                Make<ZamertLoot>(loot.Id, loot);
            foreach (ZPointDef point in bundle.Points)
                Make<ZamertPoint>(point.Id, new ZPointDef { Id = point.Id, Room = point.Room }, point.Object, point.Position, point.Rotation);
            foreach (ZZoneDef zone in bundle.Zones)
                Make<ZamertZone>(zone.Id, new ZZoneDef { Id = zone.Id, Shape = zone.Shape, Size = zone.Size, Room = zone.Room, Disabled = zone.Disabled }, zone.Object, zone.Center, zone.Rotation);
            foreach (ZNpcDef npc in bundle.Npcs)
            {
                ZPointDef place = npc.Point;
                ZNpcDef copy = ZJson.Copy(npc);
                copy.Object = null;
                copy.Point = place?.Room == null ? null : new ZPointDef { Room = place.Room };
                Make<ZamertNpc>(npc.Id, copy, place?.Object ?? npc.Object, place?.Position, place?.Rotation);
            }

            HashSet<string> used = new HashSet<string>(Resources.FindObjectsOfTypeAll<ZamertLogic>()
                .Where(x => x.gameObject.scene.IsValid() && !x.IsBroken).Select(x => x.Data.Id), StringComparer.Ordinal);
            foreach (ZScriptDef script in bundle.Scripts)
            {
                string owner = script.Owners.FirstOrDefault(x => owners.ContainsKey(x));
                if (owner == null && script.Owners.Any(kept.Contains))
                    continue;

                Transform stands = script.Object == null ? null : Stand(root, script.Object, result);
                GameObject target = owner != null ? owners[owner] : stands != null ? stands.gameObject : host;

                if (owner != null && stands != null && stands != root)
                {
                    Undo.SetTransformParent(target.transform, stands, "ZAMERT");
                    if (!target.TryGetComponent(out ZamertZone _) && !target.TryGetComponent(out ZamertNpc _))
                    {
                        target.transform.localPosition = Vector3.zero;
                        target.transform.localRotation = Quaternion.identity;
                    }
                }

                if (owner == null && script.Object == null && host != null && host.TryGetComponent(out ZamertLogic existing) && !existing.IsBroken)
                {
                    AddInto(existing, script, root, result);
                    result.Logic = result.Logic != null ? result.Logic : existing;
                    continue;
                }

                if (target == null || target.TryGetComponent(out ZamertLogic _))
                    target = ZCreate.Object(stands != null ? stands : root, string.IsNullOrEmpty(script.Name) ? "Logic" : script.Name);

                ZScriptDef copy = ZJson.Copy(script);

                copy.Id = keepIds && !string.IsNullOrEmpty(script.Id) && used.Add(script.Id) ? script.Id : ZScriptEdit.NewId();
                copy.Object = null;
                copy.Owners.Clear();
                bool off = copy.Disabled;
                copy.Disabled = false;
                ZScriptEdit.RepairIds(copy);
                ZamertLogic logic = Undo.AddComponent<ZamertLogic>(target);
                Fill(logic, copy, root, result);

                logic.enabled = !off;
                result.Logic = result.Logic != null ? result.Logic : logic;
                result.Made = result.Made != null ? result.Made : target;
            }

            Undo.CollapseUndoOperations(group);
            ZChecker.Touch();
            return result;
        }

        private static Vector3 Divide(Vector3 value, Vector3 by)
        {
            return new Vector3(by.x == 0f ? value.x : value.x / by.x, by.y == 0f ? value.y : value.y / by.y, by.z == 0f ? value.z : value.z / by.z);
        }

        private static Transform Stand(Transform root, ZObjectRef reference, ZImportResult result)
        {
            Transform found = reference == null ? root : Find(root, reference);
            if (found != null)
                return found;
            result.Missing.Add(Describe(reference));
            return root;
        }

        private static string Describe(ZObjectRef reference) => reference.Schematic == null ? reference.Path : reference.Schematic + " › " + (string.IsNullOrEmpty(reference.Path) ? "(root)" : reference.Path);

        private static ZObjectRef Link(ZamertComponent component, Transform root, ZObjectRef reference, ZImportResult result)
        {
            Transform found = Find(root, reference);
            if (found != null)
                return component.Reference(found.gameObject);

            result.Missing.Add(Describe(reference));
            return reference;
        }

        private static void Fill(ZamertComponent component, object definition, Transform root, ZImportResult result)
        {
            ZReferences.Replace(definition, reference => Link(component, root, reference, result));
            component.Replace(definition);
            EditorUtility.SetDirty(component);
        }

        private static void AddInto(ZamertLogic logic, ZScriptDef from, Transform root, ZImportResult result)
        {
            Undo.RecordObject(logic, "ZAMERT");
            ZScriptDef copy = Bound(from, logic, root, result);
            ZScriptDef into = logic.Data;
            into.Triggers.AddRange(copy.Triggers.Select(ZScriptEdit.Copy));
            into.Variables.AddRange(copy.Variables.Where(x => into.Variables.All(y => !ZNames.Same(x.Name, y.Name))));
            into.Functions.AddRange(copy.Functions.Where(x => into.Functions.All(y => !ZNames.Same(x.Name, y.Name))).Select(ZScriptEdit.Copy));
            ZScriptEdit.RepairIds(into);
            logic.Save();
            EditorUtility.SetDirty(logic);
        }

        private static void Merge(ZamertProject project, ZBundle from, bool fresh, ZImportResult result)
        {
            Undo.RecordObject(project, "ZAMERT");
            Transform root = result.Root;
            ZBundle into = project.Data;
            into.Author = into.Author ?? from.Author;
            into.Description = into.Description ?? from.Description;
            if (fresh && !string.IsNullOrEmpty(from.Version))
                into.Version = from.Version;
            into.Settings.AddRange(from.Settings.Where(x => into.Settings.All(y => !ZNames.Same(x.Name, y.Name))));
            into.Variables.AddRange(from.Variables.Where(x => into.Variables.All(y => !ZNames.Same(x.Name, y.Name))).Select(x => Bound(x, project, root, result)));
            into.Functions.AddRange(from.Functions.Where(x => into.Functions.All(y => !ZNames.Same(x.Name, y.Name))).Select(x => ZScriptEdit.Copy(Bound(x, project, root, result))));
            project.Save();
            EditorUtility.SetDirty(project);
        }

        private static T Bound<T>(T definition, ZamertComponent component, Transform root, ZImportResult result)
        {
            T copy = ZJson.Copy(definition);
            ZReferences.Replace(copy, reference => Link(component, root, reference, result));
            return copy;
        }

        private static Transform Find(Transform root, ZObjectRef reference)
        {
            Transform current = root;
            if (!string.IsNullOrEmpty(reference.Schematic))
            {
                Schematic other = UnityEngine.Object.FindObjectsOfType<Schematic>().FirstOrDefault(x => x.name == reference.Schematic);
                if (other == null)
                    return null;
                current = other.transform;
            }

            if (string.IsNullOrEmpty(reference.Path))
                return current;

            foreach (string step in ZScenePaths.Steps(reference.Path))
            {
                ZScenePaths.Step(step, out string name, out int ordinal);
                Transform next = null;
                foreach (Transform child in current)
                {
                    if (child.name != name || !new ZSceneNode(child).IsExported || ordinal-- > 0)
                        continue;
                    next = child;
                    break;
                }

                if (next == null)
                    return null;
                current = next;
            }

            return current;
        }
    }

    internal sealed class ZTemplates : EditorWindow
    {
        private sealed class Entry
        {
            public ZProjectTemplate Template;
            public string Path;
        }

        private List<Entry> _entries;
        private Vector2 _scroll;
        private string _search = string.Empty;

        [MenuItem("ZAMERT Nextgen/Templates", priority = 2)]
        private static void Open()
        {
            ZTemplates window = GetWindow<ZTemplates>(true, "ZAMERT " + ZText.Pick("Templates", "Şablonlar"));
            window.minSize = new Vector2(520f, 420f);
            window.Show();
        }

        public static void Menu(Transform root)
        {
            if (root != null && (Selection.activeTransform == null || ZProjectBuilder.RootOf(Selection.activeTransform) == null))
                Selection.activeTransform = root;
            EditorApplication.delayCall += Open;
        }

        private static List<Entry> Load()
        {
            List<Entry> entries = new List<Entry>();
            string catalog = ZCatalogStore.AssetPath;
            string folder = catalog == null ? null : Path.GetDirectoryName(Path.GetDirectoryName(catalog))?.Replace('\\', '/') + "/Templates";
            if (folder == null || !AssetDatabase.IsValidFolder(folder))
                return entries;

            foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                try
                {
                    entries.Add(new Entry { Template = ZProjectTemplate.FromJson(File.ReadAllText(path)), Path = path });
                }
                catch (Exception error)
                {
                    Debug.LogWarning("ZAMERT: " + path + ": " + error.Message);
                }
            }

            return entries.OrderBy(x => x.Template.Order).ThenBy(x => x.Path, StringComparer.Ordinal).ToList();
        }

        private void OnEnable() => _entries = null;

        private void OnSelectionChange() => Repaint();

        private void OnGUI()
        {
            ZStyles.Prepare();
            _entries = _entries ?? Load();
            Transform selected = Selection.activeTransform;
            Transform root = selected == null ? null : ZProjectBuilder.RootOf(selected);
            bool schematic = root != null && !ZProjectBuilder.IsPackage(root);
            GUILayout.Label(schematic
                ? ZText.Pick("Templates for a schematic go to: ", "Schematic şablonları şuraya eklenir: ") + root.name + (selected == root ? string.Empty : " › " + selected.name)
                : ZText.Pick("Templates for the whole server become a new package. For the others, select an object of a schematic.", "Bütün sunucu şablonları yeni bir paket olur. Diğerleri için schematic'in bir objesini seç."), ZStyles.SmallWrap);
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);

            string wanted = ZNames.Fold(_search);
            string category = null;
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (Entry entry in _entries)
            {
                ZProjectTemplate template = entry.Template;
                if (wanted.Length > 0 && !wanted.Split(' ').All(ZNames.Fold(template.Title.En + " " + template.Title.Tr + " " + template.Help.En + " " + template.Help.Tr).Contains))
                    continue;

                if (category != template.Category.ToString())
                {
                    category = template.Category.ToString();
                    GUILayout.Label(category, EditorStyles.boldLabel);
                }

                bool needsObject = !template.IsPackage && !schematic;
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.VerticalScope())
                    {
                        GUILayout.Label("<b>" + template.Title + "</b>", ZStyles.Sentence);
                        GUILayout.Label(template.Help.ToString(), ZStyles.SmallWrap);
                        if (needsObject)
                            GUILayout.Label(template.On == ZProjectTemplate.OnObject ? ZText.Pick("Select the object it should work on.", "Çalışacağı objeyi seç.") : ZText.Pick("Select an object of the schematic it belongs to.", "Ait olacağı schematic'ten bir obje seç."), ZStyles.Warning);
                    }

                    using (new EditorGUI.DisabledScope(needsObject))
                        if (GUILayout.Button(ZText.Pick("Add", "Ekle"), GUILayout.Width(64f), GUILayout.Height(28f)))
                            EditorApplication.delayCall += () => Add(template);
                }
            }

            if (_entries.Count == 0)
                GUILayout.Label(ZText.Pick("The Templates folder is missing. Copy the whole Nextgen folder into Assets/ZAMERT again.", "Templates klasörü yok. Nextgen klasörünün tamamını Assets/ZAMERT içine yeniden kopyala."), ZStyles.Error);
            EditorGUILayout.EndScrollView();
        }

        private void Add(ZProjectTemplate template)
        {
            Transform selected = Selection.activeTransform;
            Transform root = selected == null ? null : ZProjectBuilder.RootOf(selected);

            if (template.IsPackage && root != null && !ZProjectBuilder.IsPackage(root))
                root = null;
            GameObject host = template.On == ZProjectTemplate.OnObject && selected != null ? selected.gameObject : null;
            ZImportResult result = ZImporter.Import(template.Open(), root, host, false);
            if (result.Logic != null)
            {
                Selection.activeGameObject = result.Logic.gameObject;
                ZStudioWindow.Open(result.Logic);
                return;
            }

            GameObject shown = result.Made != null ? result.Made : result.Root.gameObject;
            Selection.activeGameObject = shown;
            EditorGUIUtility.PingObject(shown);
            ShowNotification(new GUIContent(result.Made != null
                ? ZText.Pick(ZText.F("Added to '{0}'.", result.Root.name), ZText.FTr("'{0}' içine eklendi.", result.Root.name))
                : ZText.Pick(ZText.F("It is in '{0}' already.", result.Root.name), ZText.FTr("'{0}' içinde zaten var.", result.Root.name))));
        }
    }
}
