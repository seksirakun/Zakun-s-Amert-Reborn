using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdminToys;
using Interactables.Interobjects;
using InventorySystem.Items.Pickups;
using MapGeneration;
using Mirror;
using MER.Features;
using MER.Features.Objects;
using UnityEngine;
using LightSourceToy = AdminToys.LightSourceToy;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;
using TextToy = AdminToys.TextToy;

namespace ZamertNext.Library
{
    internal static class ZSpawns
    {
        private const int ProjectLimit = 3000;
        private const int SchematicLimit = 200;
        private const int CopyLimit = 1000;

        private static readonly Dictionary<ZProject, List<GameObject>> Owned = new Dictionary<ZProject, List<GameObject>>();
        private static readonly List<GameObject> Schematics = new List<GameObject>();

        public static bool CanSpawn(ZContext context, bool schematic = false, int count = 1)
        {
            if (Owned.TryGetValue(context.Project, out List<GameObject> list) && list.Count + count > ProjectLimit)
            {
                list.RemoveAll(x => x == null);
                if (list.Count + count > ProjectLimit)
                {
                    context.Report(ZText.Pick(ZText.F("This project has spawned {0} objects that still exist. It will not spawn more until some are gone.", ProjectLimit),
                        ZText.FTr("Bu proje hâlâ duran {0} obje oluşturdu. Bazıları gidene kadar yenisini oluşturmayacak.", ProjectLimit)));
                    return false;
                }
            }

            if (!schematic)
                return true;

            Schematics.RemoveAll(x => x == null);
            if (Schematics.Count < SchematicLimit)
                return true;
            context.Report(ZText.Pick(ZText.F("There are already {0} schematics spawned by scripts. A script that spawns a schematic which spawns itself again would never end.", SchematicLimit),
                ZText.FTr("Scriptlerin oluşturduğu {0} schematic zaten var. Kendini yeniden oluşturan bir schematic hiç bitmezdi.", SchematicLimit)));
            return false;
        }

        public static void Own(ZProject project, GameObject spawned, bool schematic = false)
        {
            if (!Owned.TryGetValue(project, out List<GameObject> list))
            {
                list = new List<GameObject>();
                Owned[project] = list;
                project.OnStop(() =>
                {
                    Owned.Remove(project);
                    foreach (GameObject item in list)
                        if (item != null)
                            NetworkServer.Destroy(item);
                });
            }

            list.Add(spawned);
            if (schematic)
                Schematics.Add(spawned);
        }

        public static void RemoveAfter(GameObject spawned, float seconds)
        {
            if (seconds > 0f)
                ZNextgen.Later(seconds, () =>
                {
                    if (spawned != null)
                        NetworkServer.Destroy(spawned);
                });
        }

        public static void Smooth(AdminToyBase toy) => toy.NetworkMovementSmoothing = 60;

        public static bool IsPlainName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name.Trim() != "." && name.Trim() != "..";
        }

        public static bool SchematicExists(string name)
        {
            if (!IsPlainName(name) || string.IsNullOrEmpty(MER.MER.SchematicsDir))
                return false;
            string folder = Path.Combine(MER.MER.SchematicsDir, name.Trim());
            return File.Exists(Path.Combine(folder, name.Trim() + ".json")) || File.Exists(folder + ".json");
        }

        public static bool MapExists(string name)
        {
            return IsPlainName(name) && !string.IsNullOrEmpty(MER.MER.MapsDir) && File.Exists(Path.Combine(MER.MER.MapsDir, name.Trim() + ".yml"));
        }

        public static GameObject FindPrefab(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;
            foreach (GameObject prefab in NetworkClient.prefabs.Values)
                if (prefab != null && ZNames.Same(prefab.name, name.Trim()))
                    return prefab;
            return null;
        }

        public static IEnumerable<string> PrefabNames() => NetworkClient.prefabs.Values.Where(x => x != null).Select(x => x.name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

        public static ZObject Copy(ZContext context, ZObject source, Vector3 position, Quaternion rotation)
        {
            if (ReferenceHub.TryGetHub(source.GameObject, out ReferenceHub _) || source.GameObject.GetComponentInParent<RoomIdentifier>() != null)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' is part of the facility and cannot be copied.", source.Name),
                    ZText.FTr("'{0}' tesisin bir parçası, kopyalanamaz.", source.Name)));
                return null;
            }

            int parts = source.GameObject.GetComponentsInChildren<Transform>(true).Count(x => !ZObjectShape.IsHelper(x));
            if (parts > CopyLimit)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' has {1} parts; only up to {2} can be copied at once.", source.Name, parts, CopyLimit),
                    ZText.FTr("'{0}' {1} parçalı; bir seferde en çok {2} parça kopyalanabilir.", source.Name, parts, CopyLimit)));
                return null;
            }

            if (!CanSpawn(context, false, parts))
                return null;

            List<GameObject> made = new List<GameObject>();
            int copied = 0;
            int skipped = 0;
            GameObject root = CopyPart(source.Transform, null, made, ref copied, ref skipped);
            if (copied == 0 && skipped > 0)
            {
                UnityEngine.Object.Destroy(root);
                context.Report(ZText.Pick(ZText.F("Nothing in '{0}' can be copied: only shapes, lights and texts can.", source.Name),
                    ZText.FTr("'{0}' içinde kopyalanabilecek bir şey yok: sadece şekiller, ışıklar ve yazılar kopyalanır.", source.Name)));
                return null;
            }

            root.transform.SetPositionAndRotation(position, rotation);
            foreach (GameObject part in made)
            {
                NetworkServer.Spawn(part);
                Own(context.Project, part);
            }

            if (skipped > 0)
                context.Report(ZText.Pick(ZText.F("Doors, items and other things in '{0}' that are not shapes, lights or texts were not copied ({1}).", source.Name, skipped),
                    ZText.FTr("'{0}' içindeki şekil, ışık ya da yazı olmayan şeyler (kapı, eşya gibi) kopyalanmadı ({1} tane).", source.Name, skipped)));
            return ZObject.Of(root);
        }

        private static GameObject CopyPart(Transform from, Transform parent, List<GameObject> made, ref int copied, ref int skipped)
        {
            Vector3 scale = parent == null ? from.lossyScale : from.localScale;
            AdminToyBase original = null;
            GameObject part;
            if (from.TryGetComponent(out PrimitiveObjectToy shape))
            {
                LabApi.Features.Wrappers.PrimitiveObjectToy toy = LabApi.Features.Wrappers.PrimitiveObjectToy.Create(from.localPosition, from.localRotation, scale, parent, false);
                toy.Type = shape.PrimitiveType;
                toy.Color = shape.MaterialColor;
                toy.Flags = ZParked.Flags(shape);
                part = toy.GameObject;
                original = shape;
                if (ZVisibility.HasShape(shape))
                    copied++;
            }
            else if (from.TryGetComponent(out LightSourceToy light))
            {
                LabApi.Features.Wrappers.LightSourceToy toy = LabApi.Features.Wrappers.LightSourceToy.Create(from.localPosition, from.localRotation, scale, parent, false);
                toy.Type = light.LightType;
                toy.Intensity = ZParked.Intensity(light);
                toy.Range = light.LightRange;
                toy.Color = light.LightColor;
                toy.ShadowType = light.ShadowType;
                toy.ShadowStrength = light.ShadowStrength;
                toy.Shape = light.LightShape;
                toy.SpotAngle = light.SpotAngle;
                toy.InnerSpotAngle = light.InnerSpotAngle;
                part = toy.GameObject;
                original = light;
                copied++;
            }
            else if (from.TryGetComponent(out TextToy text))
            {
                LabApi.Features.Wrappers.TextToy toy = LabApi.Features.Wrappers.TextToy.Create(from.localPosition, from.localRotation, scale, parent, false);
                toy.TextFormat = ZParked.Text(text);
                toy.DisplaySize = text.DisplaySize;
                foreach (string argument in text.Arguments)
                    toy.Arguments.Add(argument);
                part = toy.GameObject;
                original = text;
                copied++;
            }
            else
            {
                if (from.TryGetComponent(out NetworkIdentity _))
                    skipped++;
                LabApi.Features.Wrappers.PrimitiveObjectToy toy = LabApi.Features.Wrappers.PrimitiveObjectToy.Create(from.localPosition, from.localRotation, scale, parent, false);
                toy.Flags = PrimitiveFlags.None;
                part = toy.GameObject;
            }

            part.name = from.name;
            Smooth(part.GetComponent<AdminToyBase>());
            made.Add(part);
            if (parent != null)
                part.transform.SetLocalPositionAndRotation(from.localPosition, from.localRotation);
            if (original != null && ZParked.IsHidden(original))
                ZVisibility.Set(part, false);
            foreach (Transform child in from)
                if (!ZObjectShape.IsHelper(child))
                    CopyPart(child, part.transform, made, ref copied, ref skipped);
            return part;
        }

        public static Transform RootOf(ZContext context)
        {
            return context.Project?.Schematic != null ? context.Project.Schematic.transform : context.This?.SchematicObject?.transform;
        }

        public static IEnumerable<Transform> Below(Transform root)
        {
            Queue<Transform> queue = new Queue<Transform>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                Transform current = queue.Dequeue();
                foreach (Transform child in current)
                {
                    if (ZObjectShape.IsHelper(child))
                        continue;
                    yield return child;
                    queue.Enqueue(child);
                }
            }
        }

        public static IEnumerable<Transform> Named(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name))
                return Enumerable.Empty<Transform>();
            if (name.IndexOf('/') < 0)
                return Below(root).Where(x => ZNames.Same(x.name, name.Trim()));

            string[] path = ZObjectFinder.SplitPath(name);
            Transform current = root;
            foreach (string part in path)
            {
                current = current.Cast<Transform>().FirstOrDefault(x => ZNames.Same(x.name, part.Trim()));
                if (current == null)
                    return Enumerable.Empty<Transform>();
            }

            return new[] { current };
        }
    }

    [ZLibrary(ZCategories.Map)]
    public static class SpawnActions
    {
        private static Vector3 Place(Vector3 position) => ObjectActions.Safe(position);

        [ZAction("object.spawnshape", "Spawn a shape", "Şekil oluştur", Category = ZCategories.Object,
            Sentence = "Spawn a {shape} at {position}", SentenceTr = "{position} konumunda bir {shape} oluştur",
            Help = "Makes a simple shape and gives it back, so you can store it. The size is the real width, height and depth in metres. A plane lies flat, a quad faces forward. 0 seconds keeps it until the project ends.",
            HelpTr = "Basit bir şekil yapar ve geri verir, böylece saklayabilirsin. Boyut metre cinsinden gerçek genişlik, yükseklik ve derinliktir. Düzlem yatık durur, dörtgen öne bakar. 0 saniye proje bitene kadar bırakır.",
            Keywords = "create cube sphere block box yarat doğur küp küre kutu")]
        public static ZObject SpawnShape(ZContext context,
            [ZParam("Shape", "Şekil", Choices = "cube=Cube=Küp|sphere=Sphere=Küre|cylinder=Cylinder=Silindir|capsule=Capsule=Kapsül|plane=Plane=Düzlem|quad=Quad=Dörtgen|cone=Cone=Koni|triangle=Flat triangle=Düz üçgen|trianglesolid=Triangle=Üçgen|triangle90=Flat right triangle=Düz dik üçgen|triangle90solid=Right triangle=Dik üçgen")] string shape,
            [ZParam("Position", "Konum", Default = "this")] Vector3 position,
            [ZParam("Rotation", "Açı", Default = "vec(0, 0, 0)", Type = "vector")] object rotation = null,
            [ZParam("Size", "Boyut", Default = "vec(1, 1, 1)")] Vector3 size = default,
            [ZParam("Colour", "Renk", Default = "#FFFFFF")] Color color = default,
            [ZParam("Solid", "Katı")] bool solid = true,
            [ZParam("Seconds to stay", "Kalma süresi (saniye)", Min = 0, Help = "0 keeps it.", HelpTr = "0 kalıcı yapar.")] float seconds = 0f)
        {
            if (!ZSpawns.CanSpawn(context))
                return null;

            PrimitiveToyType type;
            switch ((shape ?? string.Empty).ToLowerInvariant())
            {
                case "sphere": type = PrimitiveToyType.Sphere; break;
                case "cylinder": type = PrimitiveToyType.Cylinder; break;
                case "capsule": type = PrimitiveToyType.Capsule; break;
                case "plane": type = PrimitiveToyType.Plane; break;
                case "quad": type = PrimitiveToyType.Quad; break;
                case "cone": type = PrimitiveToyType.Cone; break;
                case "triangle": type = PrimitiveToyType.Triangle; break;
                case "trianglesolid": type = PrimitiveToyType.TriangleSolid; break;
                case "triangle90": type = PrimitiveToyType.Triangle90; break;
                case "triangle90solid": type = PrimitiveToyType.Triangle90Solid; break;
                default: type = PrimitiveToyType.Cube; break;
            }

            Vector3 real = ObjectActions.Safe(size, 10000f);
            Vector3 scale = real;
            if (type == PrimitiveToyType.Cylinder || type == PrimitiveToyType.Capsule)
                scale = new Vector3(real.x, real.y / 2f, real.z);
            else if (type == PrimitiveToyType.Plane)
                scale = new Vector3(real.x / 10f, 1f, real.z / 10f);

            LabApi.Features.Wrappers.PrimitiveObjectToy toy = LabApi.Features.Wrappers.PrimitiveObjectToy.Create(Place(position), ObjectActions.Rotation(rotation), scale, null, false);
            toy.Type = type;
            toy.Color = color;
            toy.Flags = solid ? PrimitiveFlags.Visible | PrimitiveFlags.Collidable : PrimitiveFlags.Visible;
            ZSpawns.Smooth(toy.Base);
            toy.Spawn();
            ZSpawns.Own(context.Project, toy.GameObject);
            ZSpawns.RemoveAfter(toy.GameObject, seconds);
            return ZObject.Of(toy.GameObject);
        }

        [ZAction("object.spawnlight", "Spawn a light", "Işık oluştur", Category = ZCategories.Object,
            Sentence = "Spawn a light at {position}", SentenceTr = "{position} konumunda bir ışık oluştur",
            Help = "Makes a lamp that shines in all directions and gives it back. 0 seconds keeps it until the project ends.",
            HelpTr = "Her yöne ışık veren bir lamba yapar ve geri verir. 0 saniye proje bitene kadar bırakır.",
            Keywords = "lamp create lamba yarat doğur")]
        public static ZObject SpawnLight(ZContext context,
            [ZParam("Position", "Konum", Default = "this")] Vector3 position,
            [ZParam("Colour", "Renk", Default = "#FFFFFF")] Color color = default,
            [ZParam("Brightness", "Parlaklık", Min = 0)] float brightness = 1f,
            [ZParam("Reach (metres)", "Menzil (metre)", Min = 0)] float range = 10f,
            [ZParam("Seconds to stay", "Kalma süresi (saniye)", Min = 0, Help = "0 keeps it.", HelpTr = "0 kalıcı yapar.")] float seconds = 0f)
        {
            if (!ZSpawns.CanSpawn(context))
                return null;

            LabApi.Features.Wrappers.LightSourceToy toy = LabApi.Features.Wrappers.LightSourceToy.Create(Place(position), Quaternion.identity, Vector3.one, null, false);
            toy.Color = color;
            toy.Intensity = Mathf.Clamp(brightness, 0f, 10000f);
            toy.Range = Mathf.Clamp(range, 0f, 10000f);
            ZSpawns.Smooth(toy.Base);
            toy.Spawn();
            ZSpawns.Own(context.Project, toy.GameObject);
            ZSpawns.RemoveAfter(toy.GameObject, seconds);
            return ZObject.Of(toy.GameObject);
        }

        [ZAction("object.spawntext", "Spawn a text", "Yazı oluştur", Category = ZCategories.Object,
            Sentence = "Spawn the text {text} at {position}", SentenceTr = "{position} konumunda {text} yazısını oluştur",
            Help = "Makes a text that hangs in the air and gives it back, so you can change it later with 'Change the text of an object'. 0 seconds keeps it until the project ends.",
            HelpTr = "Havada duran bir yazı yapar ve geri verir; sonra 'Objenin yazısını değiştir' ile değiştirebilirsin. 0 saniye proje bitene kadar bırakır.",
            Keywords = "sign label create tabela yarat doğur")]
        public static ZObject SpawnText(ZContext context,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("Position", "Konum", Default = "this")] Vector3 position,
            [ZParam("Rotation", "Açı", Default = "vec(0, 0, 0)", Type = "vector")] object rotation = null,
            [ZParam("Size", "Boyut", Default = "vec(1, 1, 1)")] Vector3 size = default,
            [ZParam("Seconds to stay", "Kalma süresi (saniye)", Min = 0, Help = "0 keeps it.", HelpTr = "0 kalıcı yapar.")] float seconds = 0f)
        {
            if (!ZSpawns.CanSpawn(context))
                return null;

            LabApi.Features.Wrappers.TextToy toy = LabApi.Features.Wrappers.TextToy.Create(Place(position), ObjectActions.Rotation(rotation), ObjectActions.Safe(size, 10000f), null, false);
            toy.TextFormat = text ?? string.Empty;
            ZSpawns.Smooth(toy.Base);
            toy.Spawn();
            ZSpawns.Own(context.Project, toy.GameObject);
            ZSpawns.RemoveAfter(toy.GameObject, seconds);
            return ZObject.Of(toy.GameObject);
        }

        [ZAction("object.spawnprefab", "Spawn a game prefab", "Oyun prefab'ı oluştur",
            Sentence = "Spawn the prefab {name} at {position}", SentenceTr = "{position} konumunda {name} prefab'ını oluştur",
            Help = "Spawns a ready-made thing of the game by its name, for example a workstation or a locker, and gives it back. Players, rooms, elevators and items cannot be spawned this way; items have their own blocks.",
            HelpTr = "Oyunun hazır bir şeyini adıyla oluşturur (örneğin bir tezgah ya da dolap) ve geri verir. Oyuncular, odalar, asansörler ve eşyalar bu şekilde oluşturulamaz; eşyaların kendi blokları var.",
            Keywords = "network prefab workstation locker create doğur dolap")]
        public static ZObject SpawnPrefab(ZContext context,
            [ZParam("Prefab", "Prefab", Picker = "prefab")] string name,
            [ZParam("Position", "Konum", Default = "this")] Vector3 position,
            [ZParam("Rotation", "Açı", Default = "vec(0, 0, 0)", Type = "vector")] object rotation = null,
            [ZParam("Size", "Boyut", Default = "vec(1, 1, 1)")] Vector3 size = default)
        {
            if (!ZSpawns.CanSpawn(context))
                return null;

            GameObject prefab = ZSpawns.FindPrefab(name);
            if (prefab == null)
            {
                string close = ZNames.Closest(name ?? string.Empty, ZSpawns.PrefabNames());
                context.Report(ZText.Pick(ZText.F("There is no prefab called '{0}'.{1}", name, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                    ZText.FTr("'{0}' adında bir prefab yok.{1}", name, close == null ? string.Empty : ZText.FTr(" '{0}' mi demek istedin?", close))));
                return null;
            }

            if (prefab.GetComponent<ReferenceHub>() != null || prefab.GetComponent<RoomIdentifier>() != null || prefab.GetComponent<ElevatorChamber>() != null)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' is a player, a room or an elevator and cannot be spawned here.", prefab.name),
                    ZText.FTr("'{0}' bir oyuncu, oda ya da asansör; burada oluşturulamaz.", prefab.name)));
                return null;
            }

            if (prefab.GetComponent<ItemPickupBase>() != null)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' is an item. Use the block that creates items instead.", prefab.name),
                    ZText.FTr("'{0}' bir eşya. Bunun yerine eşya oluşturan bloğu kullan.", prefab.name)));
                return null;
            }

            Vector3 scale = ObjectActions.Safe(size, 1000f);
            GameObject instance = UnityEngine.Object.Instantiate(prefab, Place(position), ObjectActions.Rotation(rotation));
            instance.transform.localScale = scale.sqrMagnitude < 1e-6f ? Vector3.one : scale;
            if (instance.TryGetComponent(out NetworkIdentity identity) && identity.netId == 0)
                NetworkServer.Spawn(instance);
            ZSpawns.Own(context.Project, instance);
            return ZObject.Of(instance);
        }

        [ZAction("map.spawnschematic", "Spawn a schematic", "Schematic oluştur",
            Sentence = "Spawn the schematic {name} at {position}", SentenceTr = "{position} konumunda {name} schematic'ini oluştur",
            Help = "Spawns a schematic from the MER folder and gives it back, so you can find parts of it or remove it. It goes away when this project ends. A name that does not exist is reported and nothing is spawned.",
            HelpTr = "MER klasöründeki bir schematic'i oluşturur ve geri verir; böylece parçalarını bulabilir ya da silebilirsin. Bu proje bitince kaybolur. Olmayan bir ad bildirilir ve hiçbir şey oluşmaz.",
            Keywords = "load place create yükle yerleştir doğur")]
        public static ZObject SpawnSchematic(ZContext context,
            [ZParam("Schematic", "Schematic", Picker = "schematic")] string name,
            [ZParam("Position", "Konum", Default = "this")] Vector3 position,
            [ZParam("Rotation", "Açı", Default = "vec(0, 0, 0)", Type = "vector")] object rotation = null,
            [ZParam("Size", "Boyut", Default = "vec(1, 1, 1)")] Vector3 size = default)
        {
            if (!ZSpawns.CanSpawn(context, true))
                return null;

            if (!ZSpawns.SchematicExists(name))
            {
                context.Report(ZText.Pick(ZText.F("There is no schematic called '{0}' in the MER Schematics folder.", name),
                    ZText.FTr("MER Schematics klasöründe '{0}' adında bir schematic yok.", name)));
                return null;
            }

            Vector3 scale = ObjectActions.Safe(size, 1000f);
            try
            {
                SchematicObject schematic = ObjectSpawner.SpawnSchematic(name.Trim(), Place(position), ObjectActions.Rotation(rotation).eulerAngles, scale.sqrMagnitude < 1e-6f ? Vector3.one : scale);
                if (schematic == null)
                {
                    context.Report(ZText.Pick(ZText.F("The schematic '{0}' could not be spawned. Another plugin may have stopped it.", name),
                        ZText.FTr("'{0}' schematic'i oluşturulamadı. Başka bir eklenti engellemiş olabilir.", name)));
                    return null;
                }

                ZSpawns.Own(context.Project, schematic.gameObject, true);
                return ZObject.Of(schematic.gameObject);
            }
            catch (Exception error)
            {
                context.Report(ZText.Pick(ZText.F("The schematic '{0}' could not be spawned: {1}", name, error.Message),
                    ZText.FTr("'{0}' schematic'i oluşturulamadı: {1}", name, error.Message)));
                return null;
            }
        }

        [ZAction("map.removeschematic", "Remove a schematic", "Schematic'i sil",
            Sentence = "Remove the schematic of {target}", SentenceTr = "{target}: ait olduğu schematic'i sil",
            Help = "Removes the whole schematic that this object belongs to, with everything inside it. Give it the result of 'Spawn a schematic' or schematic(\"name\").",
            HelpTr = "Bu objenin ait olduğu schematic'i içindekilerle birlikte siler. 'Schematic oluştur' sonucunu ya da schematic(\"ad\") ver.",
            Keywords = "delete destroy kaldır yok et")]
        public static void RemoveSchematic(ZContext context, [ZParam("Object", "Obje", Default = "this")] ZObject target)
        {
            if (target == null)
                return;

            SchematicObject schematic = target.SchematicObject;
            if (schematic == null)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' does not belong to a schematic.", target.Name), ZText.FTr("'{0}' bir schematic'e ait değil.", target.Name)));
                return;
            }

            schematic.Destroy();
        }

        [ZAction("map.loadmap", "Load a map", "Harita yükle",
            Sentence = "Load the map {name}", SentenceTr = "{name} haritasını yükle",
            Help = "Loads a MER map and everything in it. It is unloaded when this project ends, unless it was already loaded before. Loading a map that is already loaded loads it again.",
            HelpTr = "Bir MER haritasını ve içindekileri yükler. Daha önceden yüklü değilse bu proje bitince kaldırılır. Zaten yüklü bir harita yeniden yüklenir.",
            Keywords = "projectmer yaml yükle")]
        public static void LoadMap(ZContext context, [ZParam("Map", "Harita", Picker = "map")] string name)
        {
            if (!ZSpawns.MapExists(name))
            {
                context.Report(ZText.Pick(ZText.F("There is no map called '{0}' in the MER Maps folder.", name),
                    ZText.FTr("MER Maps klasöründe '{0}' adında bir harita yok.", name)));
                return;
            }

            string map = name.Trim();
            bool loaded = MapUtils.LoadedMaps.ContainsKey(map);
            try
            {
                MapUtils.LoadMap(map);
            }
            catch (Exception error)
            {
                context.Report(ZText.Pick(ZText.F("The map '{0}' could not be loaded: {1}", map, error.Message.Split('\n')[0]),
                    ZText.FTr("'{0}' haritası yüklenemedi: {1}", map, error.Message.Split('\n')[0])));
                return;
            }

            if (!loaded)
                context.Project.OnStop(() => MapUtils.UnloadMap(map));
        }

        [ZAction("map.unloadmap", "Unload a map", "Haritayı kaldır",
            Sentence = "Unload the map {name}", SentenceTr = "{name} haritasını kaldır",
            Help = "Removes everything the map spawned. Nothing happens when the map is not loaded.",
            HelpTr = "Haritanın oluşturduğu her şeyi kaldırır. Harita yüklü değilse hiçbir şey olmaz.",
            Keywords = "projectmer yaml kaldır")]
        public static void UnloadMap([ZParam("Map", "Harita", Picker = "map")] string name)
        {
            if (ZSpawns.IsPlainName(name))
                MapUtils.UnloadMap(name.Trim());
        }
    }

    [ZLibrary(ZCategories.Object)]
    public static class SpawnFunctions
    {
        [ZFunction("The object with this name inside the schematic of this script, or nothing. A path works too: findObject(\"Door/Handle\").",
            "Bu scriptin schematic'i içindeki bu adlı obje, yoksa hiçbir şey. Yol da olur: findObject(\"Kapı/Kol\").")]
        public static ZObject FindObject(ZContext context, string name)
        {
            return ZObject.Of(ZSpawns.Named(ZSpawns.RootOf(context), name).FirstOrDefault());
        }

        [ZFunction("Every object with this name inside the schematic of this script.", "Bu scriptin schematic'i içindeki bu adlı bütün objeler.")]
        public static List<ZObject> FindObjects(ZContext context, string name)
        {
            return ZSpawns.Named(ZSpawns.RootOf(context), name).Take(500).Select(x => ZObject.Of(x)).ToList();
        }

        [ZFunction("The object with this name inside another object, or nothing: childOf(door, \"Handle\").", "Başka bir objenin içindeki bu adlı obje, yoksa hiçbir şey: childOf(kapı, \"Kol\").")]
        public static ZObject ChildOf(ZObject parent, string name)
        {
            return parent == null ? null : ZObject.Of(ZSpawns.Named(parent.Transform, name).FirstOrDefault());
        }

        [ZFunction("The top of a spawned schematic by its name, or nothing when it is not there.", "Oluşturulmuş bir schematic'in en üst objesi, yoksa hiçbir şey.")]
        public static ZObject Schematic(string name)
        {
            SchematicObject found = string.IsNullOrWhiteSpace(name) ? null : ZNextgen.FindSchematic(name.Trim());
            return found == null ? null : ZObject.Of(found.gameObject);
        }

        [ZFunction("Where a point of this project is. Points are made in Unity and move with the object or room they belong to.", "Bu projenin bir noktasının bulunduğu yer. Noktalar Unity'de yapılır ve bağlı oldukları obje ya da odayla birlikte hareket eder.", Name = "point")]
        public static Vector3 PointPosition(ZContext context, [ZParam("Point", "Nokta", Picker = "point")] string id)
        {
            if (ZPlaces.TryPoint(context.Project, id, out Vector3 position, out Quaternion _))
                return position;
            context.Report(ZText.Pick(ZText.F("The point '{0}' does not exist or its object or room is not there.", id),
                ZText.FTr("'{0}' noktası yok ya da objesi ya da odası yerinde değil.", id)));
            return Vector3.zero;
        }

        [ZFunction("The rotation of a point of this project, in degrees.", "Bu projenin bir noktasının açısı, derece olarak.", Name = "pointRotation")]
        public static Vector3 PointRotation(ZContext context, [ZParam("Point", "Nokta", Picker = "point")] string id)
        {
            return ZPlaces.TryPoint(context.Project, id, out Vector3 _, out Quaternion rotation) ? rotation.eulerAngles : Vector3.zero;
        }
    }
}
