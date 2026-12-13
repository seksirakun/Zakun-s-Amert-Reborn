using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    internal sealed class ZSceneNode : IZSceneNode
    {
        private readonly Transform _transform;

        public ZSceneNode(Transform transform)
        {
            _transform = transform;
        }

        public Transform Transform => _transform;
        public string Name => _transform.name;
        public int Id => _transform.GetInstanceID();

        public bool IsExported => _transform.gameObject.activeInHierarchy && !_transform.CompareTag("EditorOnly") && _transform.TryGetComponent(out SchematicBlock _);

        public IZSceneNode Parent => _transform.parent == null ? null : new ZSceneNode(_transform.parent);

        public IEnumerable<IZSceneNode> Children
        {
            get
            {
                foreach (Transform child in _transform)
                    yield return new ZSceneNode(child);
            }
        }

        public bool IsSame(IZSceneNode other) => other is ZSceneNode node && node._transform == _transform;
    }

    public sealed class ZBuiltProject
    {
        public ZBundle Bundle;
        public Transform Root;
        public readonly Dictionary<string, ZamertLogic> Scripts = new Dictionary<string, ZamertLogic>(StringComparer.Ordinal);
        public readonly Dictionary<object, ZamertComponent> Definitions = new Dictionary<object, ZamertComponent>();

        public readonly List<ZDiagnostic> Notes = new List<ZDiagnostic>();

        public readonly Dictionary<ZDiagnostic, ZamertComponent> NoteSources = new Dictionary<ZDiagnostic, ZamertComponent>();

        public readonly List<ZDiagnostic> Blocking = new List<ZDiagnostic>();
    }

    public static class ZProjectBuilder
    {
        public static Transform RootOf(Transform transform)
        {
            for (Transform current = transform; current != null; current = current.parent)
                if (IsRoot(current))
                    return current;
            return null;
        }

        public static bool IsRoot(Transform transform) => transform.TryGetComponent(out Schematic _) || transform.TryGetComponent(out ZamertPackage _);

        public static bool IsPackage(Transform root) => root.TryGetComponent(out ZamertPackage _);

        public static List<Transform> Roots()
        {
            return Resources.FindObjectsOfTypeAll<ZamertComponent>()
                .Where(x => x != null && x.gameObject.scene.IsValid() && x.hideFlags == HideFlags.None)
                .Select(x => RootOf(x.transform))
                .Where(x => x != null)
                .Distinct()
                .OrderBy(x => x.GetSiblingIndex())
                .ToList();
        }

        public static IEnumerable<T> ComponentsOf<T>(Transform root) where T : ZamertComponent
        {
            return root.GetComponentsInChildren<T>(true).Where(x => RootOf(x.transform) == root);
        }

        public static string KindOf(ZamertComponent component) => component.GetType().Name.Substring("Zamert".Length).ToLowerInvariant();

        public static string DefinitionId(object definition) => definition?.GetType().GetProperty("Id")?.GetValue(definition) as string;

        public static string IdOf(ZamertComponent component, string id)
        {
            if (!string.IsNullOrWhiteSpace(id))
                return id.Trim();

            if (component is ZamertCommand command && !command.IsBroken && !string.IsNullOrWhiteSpace(command.Data.Name))
                return command.Data.Name.Trim();
            return component is ZamertCommand ? CommandWord(component) : ZIds.FromName(component.name);
        }

        private static string CommandWord(ZamertComponent command) => ZIds.FromName(command.name).ToLowerInvariant();

        public static ZBuiltProject Build(Transform root, bool forExport = false)
        {
            bool package = IsPackage(root);
            ZBuiltProject built = new ZBuiltProject { Root = root };
            ZBundle bundle = new ZBundle();
            bool Counts(Component component) => !forExport || component.gameObject.activeInHierarchy;
            foreach (ZamertComponent broken in ComponentsOf<ZamertComponent>(root).Where(x => x.IsBroken && Counts(x)))
            {
                Block(built, broken, ZText.F("The stored data of '{0}' cannot be read. Select it and reset it, or bring the scene back from a copy.", broken.name),
                    ZText.FTr("'{0}' objesinin kayıtlı verisi okunamıyor. Seçip sıfırla ya da sahneyi bir yedekten geri getir.", broken.name));
            }

            IEnumerable<T> Usable<T>() where T : ZamertComponent => ComponentsOf<T>(root).Where(x => !x.IsBroken && Counts(x));

            if (root.TryGetComponent(out ZamertProject project) && !project.IsBroken && Counts(project))
            {
                bundle = Copy(built, root, project, project.Data);
                built.Definitions[bundle] = project;
            }

            built.Bundle = bundle;
            bundle.Kind = package ? ZBundle.PackageKind : ZBundle.SchematicKind;
            bundle.Name = root.name;
            bundle.Generator = "ZAMERT Nextgen " + ZCatalogStore.Catalog.ZamertVersion;

            T Take<T>(ZamertComponent component, T definition)
            {
                T copy = Copy(built, root, component, definition);
                built.Definitions[copy] = component;
                return copy;
            }

            Dictionary<string, ZamertComponent> claimed = new Dictionary<string, ZamertComponent>(ZNames.Comparer);
            string Claim(ZamertComponent component, string id)
            {
                string kind = KindOf(component) + ":";
                string free = id;
                while (claimed.ContainsKey(kind + free))
                    free += "_";
                if (free != id)
                {
                    Note(built, component, null, ZSeverity.Error, ZText.F("'{0}' and '{1}' share the id '{2}'. Give one of them another Id.", component.name, claimed[kind + id].name, id),
                        ZText.FTr("'{0}' ve '{1}' aynı kimliği kullanıyor: '{2}'. Birine başka bir Id ver.", component.name, claimed[kind + id].name, id));
                }

                claimed[kind + free] = component;
                return free;
            }

            foreach (ZamertItem item in Usable<ZamertItem>())
            {
                ZItemDef copy = Take(item, item.Data);
                copy.Id = Claim(item, IdOf(item, copy.Id));
                copy.Name = string.IsNullOrEmpty(copy.Name) ? item.name : copy.Name;
                bundle.Items.Add(copy);
            }

            foreach (ZamertRole role in Usable<ZamertRole>())
            {
                ZRoleDef copy = Take(role, role.Data);
                copy.Id = Claim(role, IdOf(role, copy.Id));
                copy.Name = string.IsNullOrEmpty(copy.Name) ? role.name : copy.Name;
                bundle.Roles.Add(copy);
            }

            foreach (ZamertCommand command in Usable<ZamertCommand>())
            {
                ZCommandDef copy = Take(command, command.Data);
                copy.Id = Claim(command, IdOf(command, copy.Id));
                copy.Name = string.IsNullOrWhiteSpace(copy.Name) ? CommandWord(command) : copy.Name.Trim();
                bundle.Commands.Add(copy);
            }

            foreach (ZamertMenu menu in Usable<ZamertMenu>())
            {
                ZMenuDef copy = Take(menu, menu.Data);
                copy.Id = Claim(menu, IdOf(menu, copy.Id));
                copy.Title = string.IsNullOrEmpty(copy.Title) ? menu.name : copy.Title;
                HashSet<string> entries = new HashSet<string>(ZNames.Comparer);
                foreach (ZMenuEntryDef entry in copy.Entries)
                {
                    if (string.IsNullOrWhiteSpace(entry.Id))
                        entry.Id = ZIds.FromName(entry.Label);
                    if (ZNames.Same(entry.Kind, "label") || entries.Add(entry.Id))
                        continue;
                    Note(built, menu, null, ZSeverity.Error, ZText.F("Two entries of the menu '{0}' share the id '{1}'. Change the label or the Id of one.", menu.name, entry.Id),
                        ZText.FTr("'{0}' menüsünde iki öğenin kimliği aynı: '{1}'. Birinin etiketini ya da Id'sini değiştir.", menu.name, entry.Id));
                    while (!entries.Add(entry.Id))
                        entry.Id += "_";
                }

                bundle.Menus.Add(copy);
            }

            foreach (ZamertPoint point in Usable<ZamertPoint>())
            {
                ZPointDef copy = Take(point, point.Data);
                copy.Id = Claim(point, IdOf(point, copy.Id));
                Place(root, package, point.transform, out ZObjectRef target, out Vector3 position, out Quaternion rotation, out _);
                copy.Object = target;
                copy.Position = Vector(position);
                copy.Rotation = Vector(rotation.eulerAngles);
                bundle.Points.Add(copy);
            }

            foreach (ZamertZone zone in Usable<ZamertZone>())
            {
                ZZoneDef copy = Take(zone, zone.Data);
                copy.Id = Claim(zone, IdOf(zone, copy.Id));
                Transform anchor = Place(root, package, zone.transform, out ZObjectRef target, out _, out Quaternion rotation, out Vector3 unscale);
                copy.Object = target;
                copy.Center = Vector(Vector3.Scale(anchor.InverseTransformPoint(zone.transform.TransformPoint(ToVector(copy.Center))), unscale));
                copy.Size = Vector(Vector3.Scale(ToVector(copy.Size), Stretch(zone.transform, anchor, unscale)));
                copy.Rotation = Vector(rotation.eulerAngles);
                bundle.Zones.Add(copy);
            }

            foreach (ZamertNpc npc in Usable<ZamertNpc>())
            {
                ZNpcDef copy = Take(npc, npc.Data);
                copy.Id = Claim(npc, IdOf(npc, copy.Id));
                copy.Name = string.IsNullOrEmpty(copy.Name) ? npc.name : copy.Name;
                Place(root, package, npc.transform, out ZObjectRef target, out Vector3 position, out Quaternion rotation, out _);
                copy.Object = null;
                copy.Point = new ZPointDef { Id = copy.Id, Object = target, Position = Vector(position), Rotation = Vector(rotation.eulerAngles), Room = copy.Point?.Room };
                bundle.Npcs.Add(copy);
            }

            foreach (ZamertHud hud in Usable<ZamertHud>())
            {
                ZHudDef copy = Take(hud, hud.Data);
                copy.Id = Claim(hud, IdOf(hud, copy.Id));
                bundle.Huds.Add(copy);
            }

            foreach (ZamertRecipe recipe in Usable<ZamertRecipe>())
            {
                ZRecipeDef copy = Take(recipe, recipe.Data);
                copy.Id = Claim(recipe, IdOf(recipe, copy.Id));
                bundle.Recipes.Add(copy);
            }

            foreach (ZamertLoot loot in Usable<ZamertLoot>())
            {
                ZLootDef copy = Take(loot, loot.Data);
                copy.Id = Claim(loot, IdOf(loot, copy.Id));
                bundle.Loot.Add(copy);
            }

            ZCatalog catalog = ZCatalogStore.Catalog;
            foreach (ZamertLogic logic in Usable<ZamertLogic>())
            {
                List<ZPlace> places = new List<ZPlace>();
                ZScriptDef copy = CopyScript(built, root, logic, catalog, places);
                while (string.IsNullOrEmpty(copy.Id) || built.Scripts.ContainsKey(copy.Id))
                    copy.Id = string.IsNullOrEmpty(copy.Id) ? ZScriptEdit.NewId() : copy.Id + "_";
                copy.Name = string.IsNullOrEmpty(copy.Name) ? logic.name : copy.Name;
                copy.Object = null;
                if (!package)
                {
                    ZPlace own = new ZPlace { Label = logic.name };
                    places.Add(own);
                    copy.Object = ReferenceTo(built, root, logic.transform, logic, own, true);
                    WarnThis(built, root, logic, copy, catalog, own);
                }

                copy.Owners = Owners(logic, built).ToList();
                copy.Disabled |= !logic.enabled;
                places.ForEach(x => x.Script = copy.Id);
                built.Scripts[copy.Id] = logic;
                bundle.Scripts.Add(copy);
            }

            foreach (ZamertProject stray in Usable<ZamertProject>().Where(x => x.transform != root))
            {
                bool content = stray.Data.Variables.Count + stray.Data.Settings.Count + stray.Data.Functions.Count > 0;
                Note(built, stray, null, content ? ZSeverity.Error : ZSeverity.Warning,
                    ZText.F("The Project component on '{0}' is ignored: shared variables and settings only count on the {1} object itself.", stray.name, package ? "package" : "schematic"),
                    ZText.FTr("'{0}' üzerindeki Project bileşeni yok sayılıyor: paylaşılan değişkenler ve ayarlar sadece {1} objesinin kendisinde geçerli.", stray.name, package ? "paket" : "schematic"));
            }

            WarnUnseen(built, catalog);

            foreach (KeyValuePair<ZDiagnostic, ZamertComponent> pair in built.NoteSources)
            {
                if (pair.Value is ZamertLogic)
                    continue;
                object definition = built.Definitions.FirstOrDefault(x => x.Value == pair.Value).Key;
                if (definition != null)
                    pair.Key.Place.Definition = KindOf(pair.Value) + ":" + DefinitionId(definition);
            }

            return built;
        }

        public static List<ZDiagnostic> Locate(Transform root, List<ZDiagnostic> problems)
        {
            if (!root.TryGetComponent(out ZamertProject project) || project.IsBroken)
                return problems;
            HashSet<string> shared = new HashSet<string>(project.Data.Settings.Select(x => x.Name).Concat(project.Data.Variables.Select(x => x.Name)).Where(x => x != null), ZNames.Comparer);
            foreach (ZDiagnostic problem in problems)
            {
                ZPlace place = problem.Place;
                if (place != null && place.Script == null && place.Trigger == null && place.Definition == null && place.Field != null && shared.Contains(place.Field))
                    place.Definition = KindOf(project) + ":";
            }

            return problems;
        }

        private static void WarnThis(ZBuiltProject built, Transform root, ZamertLogic logic, ZScriptDef script, ZCatalog catalog, ZPlace place)
        {
            Transform stands = ((ZSceneNode)ZScenePaths.Exported(new ZSceneNode(root), new ZSceneNode(logic.transform))).Transform;
            bool looksLikeAThing = logic.GetComponent<Renderer>() != null || logic.GetComponent<Collider>() != null || logic.GetComponent<Light>() != null;
            if (stands == logic.transform || !logic.gameObject.activeInHierarchy || stands != root && !looksLikeAThing || !ZScriptEdit.UsesThis(script, catalog))
                return;

            string en = stands == root ? "the whole schematic" : "'" + stands.name + "'";
            string tr = stands == root ? "bütün schematic" : "'" + stands.name + "'";
            Note(built, logic, place, ZSeverity.Warning,
                ZText.F("'{0}' is not a MER block, so 'this object' in its blocks is {1}. Put the logic on the object it should work on.", logic.name, en),
                ZText.FTr("'{0}' bir MER bloğu değil, bu yüzden bloklarındaki 'bu obje' {1} demektir. Mantığı çalışacağı objeye koy.", logic.name, tr));
        }

        private static void WarnUnseen(ZBuiltProject built, ZCatalog catalog)
        {
            HashSet<string> shown = ZScriptEdit.NamesUsed(built.Bundle, catalog, "hud");
            if (shown == null)
                return;
            foreach (ZHudDef hud in built.Bundle.Huds.Where(x => !x.AlwaysOn && !shown.Contains(x.Id)))
            {
                Note(built, built.Definitions[hud], null, ZSeverity.Warning,
                    "This HUD is never shown. Tick 'Everyone sees it', or show it with the 'Show a HUD element' block.",
                    "Bu HUD hiç görünmüyor. 'Herkes görsün' seç ya da bir blokla göster.");
            }
        }

        private static IEnumerable<string> Owners(ZamertLogic logic, ZBuiltProject built)
        {
            foreach (ZamertComponent beside in logic.GetComponents<ZamertComponent>())
            {
                if (beside.OwnerKind == null)
                    continue;
                string id = DefinitionId(built.Definitions.FirstOrDefault(x => x.Value == beside).Key);
                if (!string.IsNullOrEmpty(id))
                    yield return beside.OwnerKind + ":" + id;
            }
        }

        private static T Copy<T>(ZBuiltProject built, Transform root, ZamertComponent component, T definition)
        {
            T copy = ZJson.Copy(definition);
            ZReferences.Replace(copy, reference => Resolve(built, root, component, reference, null));
            return copy;
        }

        private static ZScriptDef CopyScript(ZBuiltProject built, Transform root, ZamertLogic logic, ZCatalog catalog, List<ZPlace> places)
        {
            ZScriptDef copy = ZJson.Copy(logic.Data);
            void Bind(object value, string trigger, string block, string field, string label)
            {
                ZPlace place = new ZPlace { Trigger = trigger, Block = block, Field = field, Label = logic.name + (label == null ? string.Empty : " › " + label) };
                places.Add(place);
                ZReferences.Replace(value, reference => Resolve(built, root, logic, reference, place));
            }

            void Blocks(List<ZBlockDef> blocks, string trigger)
            {
                foreach (ZBlockDef block in blocks.Where(x => x != null))
                {
                    foreach (KeyValuePair<string, ZArg> pair in block.Args)
                        Bind(pair.Value, trigger, block.Id, pair.Key, catalog.FindAction(block.Type)?.Title?.ToString() ?? block.Type);
                    Blocks(block.Body, trigger);
                    Blocks(block.Else, trigger);
                }
            }

            foreach (ZTriggerDef trigger in copy.Triggers)
            {
                foreach (KeyValuePair<string, ZArg> pair in trigger.Args)
                    Bind(pair.Value, trigger.Id, null, pair.Key, catalog.FindEvent(trigger.Event)?.Title?.ToString() ?? trigger.Event);
                Blocks(trigger.Blocks, trigger.Id);
            }

            foreach (ZRoutineDef routine in copy.Functions)
                Blocks(routine.Blocks, routine.Id);
            foreach (ZVariableDef variable in copy.Variables)
                Bind(variable, null, null, variable.Name, variable.Name);

            ZPlace rest = new ZPlace { Label = logic.name };
            places.Add(rest);
            ZReferences.Replace(copy, reference => ZamertComponent.IsLocal(reference) ? Resolve(built, root, logic, reference, rest) : reference);
            return copy;
        }

        private static ZObjectRef Resolve(ZBuiltProject built, Transform root, ZamertComponent component, ZObjectRef reference, ZPlace place)
        {
            if (reference == null)
                return null;
            GameObject target = component.Resolve(reference);
            if (target != null)
                return ReferenceTo(built, root, target.transform, component, place, false);

            if (!ZamertComponent.IsLocal(reference))
            {
                string path = string.IsNullOrEmpty(reference.Path) ? reference.Schematic : reference.Path;
                Note(built, component, place, reference.Schematic == null ? ZSeverity.Error : ZSeverity.Warning,
                    ZText.F("'{0}' is not in this scene. Pick the object again.", path), ZText.FTr("'{0}' bu sahnede yok. Objeyi yeniden seç.", path));
                return new ZObjectRef { Schematic = reference.Schematic, Path = reference.Path };
            }

            Note(built, component, place, ZSeverity.Error, "An object that was picked here is gone. Pick it again.", "Burada seçilmiş bir obje artık yok. Yeniden seç.");
            return new ZObjectRef { Path = "(deleted object)" };
        }

        private static ZObjectRef ReferenceTo(ZBuiltProject built, Transform root, Transform target, ZamertComponent from, ZPlace place, bool own)
        {
            Transform owner = RootOf(target);
            if (owner == null || IsPackage(owner) && target != owner)
            {
                Note(built, from, place, own ? ZSeverity.Warning : ZSeverity.Error,
                    ZText.F("'{0}' is not part of a schematic, so the server does not know it.", target.name),
                        ZText.FTr("'{0}' bir schematic'in parçası değil, sunucu onu tanımaz.", target.name));
                return new ZObjectRef { Path = "(not in a schematic)" };
            }

            ZSceneNode rootNode = new ZSceneNode(owner);
            ZSceneNode node = new ZSceneNode(target);
            ZSceneNode exported = (ZSceneNode)ZScenePaths.Exported(rootNode, node);
            if (!own && !exported.IsSame(node))
            {
                Note(built, from, place, ZSeverity.Error,
                    ZText.F("'{0}' is switched off or is not a MER block, so ProjectMER leaves it out and '{1}' would be used instead. Pick another object.", target.name, exported.Name),
                    ZText.FTr("'{0}' kapalı ya da MER bloğu değil, ProjectMER onu dışarıda bırakır ve yerine '{1}' kullanılır. Başka bir obje seç.", target.name, exported.Name));
            }

            ZObjectRef reference = ZScenePaths.Reference(rootNode, exported);
            if (owner != root)
                reference.Schematic = owner.name;
            return reference;
        }

        private static Transform Place(Transform root, bool package, Transform target, out ZObjectRef reference, out Vector3 position, out Quaternion rotation, out Vector3 unscale)
        {
            Transform anchor = root;
            reference = null;
            if (!package)
            {
                anchor = ((ZSceneNode)ZScenePaths.Exported(new ZSceneNode(root), new ZSceneNode(target))).Transform;
                reference = ZScenePaths.Reference(new ZSceneNode(root), new ZSceneNode(anchor));
            }

            unscale = WaypointScale(anchor, root);
            position = Vector3.Scale(anchor.InverseTransformPoint(target.position), unscale);
            rotation = Quaternion.Inverse(anchor.rotation) * target.rotation;
            return anchor;
        }

        public static Vector3 WaypointScale(Transform anchor, Transform root) => anchor != root && anchor.GetComponent("WaypointComponent") != null ? anchor.localScale : Vector3.one;

        private static Vector3 Stretch(Transform from, Transform to, Vector3 unscale)
        {
            float Length(Vector3 axis) => Vector3.Scale(to.InverseTransformVector(from.TransformVector(axis)), unscale).magnitude;
            return new Vector3(Length(Vector3.right), Length(Vector3.up), Length(Vector3.forward));
        }

        private static void Note(ZBuiltProject built, ZamertComponent from, ZPlace place, ZSeverity severity, string en, string tr)
        {
            ZDiagnostic note = new ZDiagnostic { Severity = severity, Message = new ZText(en, tr), Place = place ?? new ZPlace { Label = from.name } };
            if (from is ZamertLogic logic && !from.IsBroken)
                note.Place.Script = logic.Data.Id;
            built.Notes.Add(note);
            built.NoteSources[note] = from;
        }

        private static void Block(ZBuiltProject built, ZamertComponent from, string en, string tr)
        {
            ZDiagnostic problem = new ZDiagnostic { Severity = ZSeverity.Error, Message = new ZText(en, tr), Place = new ZPlace { Label = from.name } };
            built.Notes.Add(problem);
            built.NoteSources[problem] = from;
            built.Blocking.Add(problem);
        }

        internal static ZVec Vector(Vector3 vector) => new ZVec(Round(vector.x), Round(vector.y), Round(vector.z));

        internal static Vector3 ToVector(ZVec vector) => vector == null ? Vector3.zero : new Vector3(vector.X, vector.Y, vector.Z);

        private static float Round(float value) => Mathf.Abs(value) < 1e-5f ? 0f : (float)Math.Round(value, 4);
    }
}
