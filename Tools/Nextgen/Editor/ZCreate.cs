using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    internal static class ZCreate
    {
        public static GenericMenu Menu(Transform target)
        {
            GenericMenu menu = new GenericMenu();
            Transform root = target == null ? null : ZProjectBuilder.RootOf(target);
            void Item(string en, string tr, Action create) => menu.AddItem(new GUIContent(ZText.Pick(en, tr)), false, () => create());

            if (root == null)
            {
                menu.AddDisabledItem(new GUIContent(ZText.Pick("Select an object of a schematic to add things to it", "Schematic'e bir şey eklemek için bir objesini seç")));
            }
            else
            {
                GameObject selected = Selection.activeGameObject;
                if (selected != null && ZProjectBuilder.RootOf(selected.transform) == root && !selected.TryGetComponent(out ZamertLogic _))
                    Item(ZText.F("Logic on '{0}'", Clean(selected.name)), ZText.FTr("'{0}' objesine mantık", Clean(selected.name)), () => Add<ZamertLogic>(selected));
                Item("Logic on a new object", "Yeni objeye mantık", () => Child<ZamertLogic>(root, "Logic", "Mantık"));
                menu.AddSeparator(string.Empty);
                Item("Custom item", "Özel eşya", () => Child<ZamertItem>(root, "Item", "Eşya"));
                Item("Custom role", "Özel rol", () => Child<ZamertRole>(root, "Role", "Rol"));
                Item("Command", "Komut", () => Child<ZamertCommand>(root, "Command", "Komut"));
                Item("Settings menu and keys", "Ayar menüsü ve tuşlar", () => Child<ZamertMenu>(root, "Menu", "Menü"));
                Item("HUD text", "HUD yazısı", () => Child<ZamertHud>(root, "Hud", "Hud"));
                Item("914 recipe", "914 tarifi", () => Child<ZamertRecipe>(root, "Recipe", "Tarif"));
                Item("Loot table", "Ganimet tablosu", () => Child<ZamertLoot>(root, "Loot", "Ganimet"));
                menu.AddSeparator(string.Empty);
                Item("Zone", "Bölge", () => Child<ZamertZone>(root, "Zone", "Bölge"));
                Item("Point", "Nokta", () => Child<ZamertPoint>(root, "Point", "Nokta"));
                Item("NPC", "NPC", () => Child<ZamertNpc>(root, "Npc", "Npc"));
                menu.AddSeparator(string.Empty);
                Item("Project settings", "Proje ayarları", () => Selection.activeGameObject = Project(root).gameObject);
            }

            menu.AddSeparator(string.Empty);
            Item("New package (whole server)", "Yeni paket (bütün sunucu)", () => Package());
            Item("Make this scene a mod", "Bu sahneyi mod yap", () => Mod());
            return menu;
        }

        private static string Clean(string name) => name.Replace('/', '∕').Replace("&", string.Empty);

        public static T Add<T>(GameObject target) where T : ZamertComponent
        {
            if (target == null)
                return null;
            if (target.TryGetComponent(out T existing))
                return existing;
            T component = Undo.AddComponent<T>(target);
            component.Save();
            EditorUtility.SetDirty(component);
            Selection.activeGameObject = target;
            ZChecker.Touch();
            return component;
        }

        private static T Child<T>(Transform root, string en, string tr) where T : ZamertComponent
        {
            int group = Undo.GetCurrentGroup();
            GameObject made = Object(root, ZText.Pick(en, tr));
            bool placed = typeof(T) == typeof(ZamertZone) || typeof(T) == typeof(ZamertPoint) || typeof(T) == typeof(ZamertNpc);
            if (placed && SceneView.lastActiveSceneView != null)
                made.transform.position = SceneView.lastActiveSceneView.pivot;

            T component = Add<T>(made);
            if (component is ZamertCommand || component is ZamertZone || component is ZamertMenu)
                AddLogicFor(component);
            Undo.CollapseUndoOperations(group);
            return component;
        }

        public static GameObject Object(Transform parent, string name)
        {
            GameObject made = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(made, "ZAMERT " + name);
            if (parent != null)
                Undo.SetTransformParent(made.transform, parent, "ZAMERT " + name);
            GameObjectUtility.EnsureUniqueNameForSibling(made);
            made.transform.localPosition = Vector3.zero;
            made.transform.localRotation = Quaternion.identity;
            made.transform.localScale = Vector3.one;
            return made;
        }

        public static ZamertLogic AddLogicFor(ZamertComponent owner)
        {
            if (owner.TryGetComponent(out ZamertLogic existing))
                return existing;
            ZamertLogic logic = Add<ZamertLogic>(owner.gameObject);
            ZEventDef first = owner.OwnerKind == null ? null : ZCatalogStore.Catalog.Events.FirstOrDefault(x => x.Owner == owner.OwnerKind && !x.Advanced);
            if (first != null)
            {
                logic.Data.Triggers.Add(ZScriptEdit.NewTrigger(first));
                logic.Save();
            }

            return logic;
        }

        public static ZamertProject Project(Transform root)
        {
            if (root == null)
                return null;
            if (root.TryGetComponent(out ZamertProject project))
                return project;
            project = Undo.AddComponent<ZamertProject>(root.gameObject);
            project.Save();
            EditorUtility.SetDirty(project);
            return project;
        }

        public static ZamertLogic Package()
        {
            return Child<ZamertLogic>(EmptyPackage(ZText.Pick("My Package", "Paketim")), "Logic", "Mantık");
        }

        public static ZamertMod Mod()
        {
            ZamertMod mod = ZModExporter.Find() ?? Add<ZamertMod>(Object(null, "Mod"));
            Selection.activeGameObject = mod.gameObject;
            return mod;
        }

        public static Transform EmptyPackage(string name)
        {
            GameObject made = Object(null, name);
            Add<ZamertPackage>(made);
            return made.transform;
        }

        private const string Path = "GameObject/ZAMERT Nextgen/";

        private static Transform Root => Selection.activeTransform == null ? null : ZProjectBuilder.RootOf(Selection.activeTransform);

        [MenuItem(Path + "Package (server-wide)", false, 10)]
        private static void MakePackage() => Package();

        [MenuItem(Path + "Mod (map and logic in one file)", false, 11)]
        private static void MakeMod() => Mod();

        [MenuItem(Path + "Logic", false, 21)]
        private static void MakeLogic(MenuCommand command) => Add<ZamertLogic>(command.context as GameObject ?? Selection.activeGameObject);

        [MenuItem(Path + "Custom Item", false, 22)]
        private static void MakeItem() => Child<ZamertItem>(Root, "Item", "Eşya");

        [MenuItem(Path + "Custom Role", false, 23)]
        private static void MakeRole() => Child<ZamertRole>(Root, "Role", "Rol");

        [MenuItem(Path + "Command", false, 24)]
        private static void MakeCommand() => Child<ZamertCommand>(Root, "Command", "Komut");

        [MenuItem(Path + "Settings Menu", false, 25)]
        private static void MakeMenu() => Child<ZamertMenu>(Root, "Menu", "Menü");

        [MenuItem(Path + "HUD Text", false, 26)]
        private static void MakeHud() => Child<ZamertHud>(Root, "Hud", "Hud");

        [MenuItem(Path + "Zone", false, 41)]
        private static void MakeZone() => Child<ZamertZone>(Root, "Zone", "Bölge");

        [MenuItem(Path + "Point", false, 42)]
        private static void MakePoint() => Child<ZamertPoint>(Root, "Point", "Nokta");

        [MenuItem(Path + "NPC", false, 43)]
        private static void MakeNpc() => Child<ZamertNpc>(Root, "Npc", "Npc");

        [MenuItem(Path + "Logic", true)]
        [MenuItem(Path + "Custom Item", true)]
        [MenuItem(Path + "Custom Role", true)]
        [MenuItem(Path + "Command", true)]
        [MenuItem(Path + "Settings Menu", true)]
        [MenuItem(Path + "HUD Text", true)]
        [MenuItem(Path + "Zone", true)]
        [MenuItem(Path + "Point", true)]
        [MenuItem(Path + "NPC", true)]
        private static bool HasRoot() => Root != null;
    }
}
