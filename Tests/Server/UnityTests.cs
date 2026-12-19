using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LabApi.Features.Wrappers;
using MEC;
using Newtonsoft.Json;
using MER.Features;
using MER.Features.Objects;
using UnityEngine;
using ZamertNext.Editor;
using ZamertNext.Features;
using ZamertNext.Studio;

namespace ZamertNext.ServerTests
{
    public static class UnityTests
    {
        private const string MapName = "ZTestUnityMap";

        private sealed class Scene
        {
            public readonly Transform Root;

            public Scene(string name, bool package)
            {
                GameObject root = new GameObject(name);
                root.transform.position = new Vector3(-200f, 900f, 40f);
                if (package)
                    root.AddComponent<ZamertPackage>().Save();
                else
                    root.AddComponent<Schematic>();
                Root = root.transform;
            }

            public Transform Add(Transform parent, string name, Vector3 position, Vector3 rotation, Vector3 scale, bool block = true, bool shape = true)
            {
                Transform made = new GameObject(name).transform;
                made.SetParent(parent, false);
                made.localPosition = position;
                made.localEulerAngles = rotation;
                made.localScale = scale;
                if (block)
                    made.gameObject.AddComponent<StubBlock>().IsShape = shape;
                return made;
            }

            public string Compile()
            {
                object Vector(Vector3 v) => new { x = v.x, y = v.y, z = v.z };
                List<object> blocks = new List<object>();
                foreach (StubBlock block in Root.GetComponentsInChildren<StubBlock>())
                {
                    if (block.CompareTag("EditorOnly"))
                        continue;
                    Transform t = block.transform;
                    Dictionary<string, object> properties = new Dictionary<string, object> { { "Static", false } };
                    if (block.IsShape)
                    {
                        properties["PrimitiveType"] = 3;
                        properties["Color"] = "FF0000FF";
                        properties["PrimitiveFlags"] = 3;
                    }

                    blocks.Add(new
                    {
                        Name = t.name, ObjectId = t.GetInstanceID(), ParentId = t.parent.GetInstanceID(), Position = Vector(t.localPosition), Rotation = Vector(t.localEulerAngles), Scale = Vector(t.localScale),
                        BlockType = block.IsShape ? 1 : 0, Properties = properties,
                    });
                }

                return JsonConvert.SerializeObject(new { RootObjectId = Root.GetInstanceID(), Blocks = blocks });
            }
        }

        private static T Put<T>(Transform on, Action<T> fill) where T : ZamertComponent
        {
            T component = on.gameObject.AddComponent<T>();
            fill(component);
            component.Save();
            return component;
        }

        private static ZBlockDef B(string type, params string[] pairs)
        {
            ZBlockDef block = ZScriptEdit.NewBlock(ZRegistry.Catalog.FindAction(type), ZRegistry.Catalog);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
                block.Args[pairs[i]] = new ZArg(pairs[i + 1]);
            return block;
        }

        private static ZTriggerDef On(string ev, params ZBlockDef[] blocks)
        {
            ZTriggerDef trigger = ZScriptEdit.NewTrigger(ZRegistry.Catalog.FindEvent(ev));
            trigger.Blocks.AddRange(blocks);
            return trigger;
        }

        private static SchematicObject Load(Test t, Scene scene, ZBuiltProject built, Vector3 at, Vector3 rotation)
        {
            string folder = Path.Combine(MER.MER.SchematicsDir, MapName);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, MapName + ".json"), scene.Compile());
            File.WriteAllText(Path.Combine(folder, MapName + ZBundle.SchematicSuffix), built.Bundle.ToJson());
            SchematicObject schematic = ObjectSpawner.SpawnSchematic(MapName, at, rotation);
            t.Own(schematic.gameObject);
            return schematic;
        }

        private static bool Close(Vector3 a, Vector3 b, float tolerance = 0.02f) => (a - b).magnitude <= tolerance;

        [ZTest("unity.mod", Timeout = 60f)]
        public static IEnumerator<float> Mod(Test t)
        {
            const string box = "ZTestUnityModBox";
            const string id = "ztest-unity-mod";
            string export = Path.Combine(Path.GetTempPath(), "zamert-" + Guid.NewGuid().ToString("N"));
            string configs = Path.GetDirectoryName(Path.GetDirectoryName(ZPaths.Mods));

            Scene scene = new Scene(box, false);
            t.Own(scene.Root.gameObject);
            Transform cube = scene.Add(scene.Root, "Cube", Vector3.up, Vector3.zero, Vector3.one);
            Put<ZamertLogic>(cube, logic => logic.Data.Triggers.Add(On("Project.Started", B("cassie.say", "Text", "hello"))));
            Scene pack = new Scene("ZTestUnityModPack", true);
            t.Own(pack.Root.gameObject);
            pack.Root.GetComponent<ZamertPackage>().Data.Variables.Add(new ZVariableDef { Name = "starts" });
            pack.Root.GetComponent<ZamertPackage>().Save();
            Put<ZamertLogic>(pack.Add(pack.Root, "Logic", Vector3.zero, Vector3.zero, Vector3.one, false),
                logic => logic.Data.Triggers.Add(On("Project.Started", B("var.add", "Target", "starts"))));

            string sound = Path.Combine(export, "zunitybeep.ogg");
            Directory.CreateDirectory(export);
            File.WriteAllBytes(sound, new byte[] { 0x4F, 0x67, 0x67, 0x53 });
            AudioClip clip = AudioClip.Create("clip", 16, 1, 8000, false);
            clip.name = sound;
            GameObject holder = new GameObject("Mod");
            t.Own(holder);
            ZamertMod mod = Put<ZamertMod>(holder.transform, x =>
            {
                x.Data.Id = id;
                x.Data.Name = "Unity Mod";
                x.Data.Spawns.Add(new ZModSpawnDef { Schematic = box, Room = "SzExterior", Position = new ZVec(0f, 60f, 0f) });
                x.Sounds.Add(clip);
            });

            foreach (ZDiagnostic problem in ZModExporter.Check(mod, new[] { box }))
                t.True(false, "mod check: " + problem);

            Directory.CreateDirectory(Path.Combine(export, box));
            File.WriteAllText(Path.Combine(export, box, box + ".json"), scene.Compile());
            File.WriteAllText(Path.Combine(export, box, box + ZBundle.SchematicSuffix), ZProjectBuilder.Build(scene.Root).Bundle.ToJson());
            string package = Path.Combine(export, "ZTestUnityModPack.json");
            File.WriteAllText(package, ZProjectBuilder.Build(pack.Root).Bundle.ToJson());

            List<string> done = new List<string>();
            string file = ZModExporter.Build(mod, export, new[] { box }, new[] { package }, configs, done);
            t.True(done.Count == 0, "nothing was left out: " + string.Join("; ", done));
            string sent = ZModExporter.Send(file, configs);
            try
            {
                t.True(File.Exists(Path.Combine(ZPaths.Mods, id + ".zmod")), "the mod is on the server");
                ZMods.Rescan();
                yield return Timing.WaitForSeconds(2f);
                ZMod loaded = ZMods.Find(id);
                t.True(loaded != null && loaded.Enabled && loaded.Problems.Count == 0, "the server runs it: " + (loaded == null ? "not loaded" : string.Join("; ", loaded.Problems)));
                ZProject logic = ZNextgen.Projects.FirstOrDefault(x => x.Schematic != null && x.Schematic.Name == box);
                t.True(logic != null && logic.Scripts.Count == 1, "its schematic stands with the logic");
                if (logic != null)
                    foreach (ZDiagnostic problem in logic.Program.Diagnostics.Items)
                        t.True(false, "compiler: " + problem);
                ZProject running = loaded?.Projects.FirstOrDefault();
                t.True(running != null && ZValues.ToNumber(Test.Value(running, "starts")) == 1d, "its package runs");
                t.True(File.Exists(Path.Combine(ZAMERT.ZAMERTPlugin.AudioDir, "zunitybeep.ogg")), "its sound is installed");
            }
            finally
            {
                File.Delete(sent);
                ZMods.Rescan();
                Directory.Delete(export, true);
            }

            yield return Timing.WaitForSeconds(0.5f);
            t.True(ZMods.Find(id) == null, "removing the file removes the mod");
            t.True(!Directory.Exists(Path.Combine(MER.MER.SchematicsDir, box)), "and its schematic");
        }

        [ZTest("unity.guide")]
        public static IEnumerator<float> Guide(Test t)
        {
            Room room = Room.List.First(x => x.Name == MapGeneration.RoomName.LczClassDSpawn);
            string file = ZRoomGuide.Write(room);
            string[] lines = File.ReadAllLines(file);
            List<Vector3> corners = lines.Where(x => x.StartsWith("v ", StringComparison.Ordinal)).Select(x => x.Split(' '))
                .Select(x => new Vector3(float.Parse(x[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(x[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(x[3], System.Globalization.CultureInfo.InvariantCulture))).ToList();
            int faces = lines.Count(x => x.StartsWith("f ", StringComparison.Ordinal));
            t.True(corners.Count > 100 && faces > 100, "the guide has the shapes of the room: " + corners.Count + " corners, " + faces + " faces");
            t.True(corners.All(x => Mathf.Abs(x.x) < 40f && Mathf.Abs(x.z) < 40f && x.y > -10f && x.y < 30f), "measured from the room");
            t.True(corners.Any(x => Mathf.Abs(x.y) < 0.5f), "with the floor near height 0");

            GameObject holder = new GameObject("Guide");
            t.Own(holder);
            holder.transform.position = new Vector3(100f, 0f, 0f);
            holder.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            holder.AddComponent<ZamertRoomGuide>().Room = room.Name.ToString();
            Scene scene = new Scene("ZTestGuided", false);
            t.Own(scene.Root.gameObject);
            scene.Root.SetParent(holder.transform, false);
            scene.Root.localPosition = new Vector3(2f, 1f, 3f);
            scene.Root.localRotation = Quaternion.Euler(0f, 45f, 0f);
            ZModSpawnDef spawn = ZModExporter.GuideSpawns(new[] { "ZTestGuided" }).Single();
            t.Equal(room.Name.ToString(), spawn.Room, "it appears in the room of the guide");
            t.True(Close(ZPlaces.ToVector(spawn.Position), new Vector3(2f, 1f, 3f)), "where it stands in the guide: " + ZPlaces.ToVector(spawn.Position));
            t.Near(45f, spawn.Rotation.Y, 0.1f, "turned as it is");
            t.True(spawn.Scale == null, "at its normal size");
            File.Delete(file);
            yield break;
        }

        [ZTest("unity.guidemesh")]
        public static IEnumerator<float> GuideMesh(Test t)
        {
            MeshCollider hidden = Room.List.Where(x => x != null && !x.IsDestroyed).SelectMany(x => x.GameObject.GetComponentsInChildren<MeshCollider>())
                .Where(x => x.enabled && !x.isTrigger && x.sharedMesh != null && !x.sharedMesh.isReadable)
                .OrderByDescending(x => x.bounds.size.x * x.bounds.size.z).FirstOrDefault();
            t.True(hidden != null, "the game has a large mesh that cannot be read");
            if (hidden == null)
                yield break;

            t.True(ZRoomGuide.Sample(hidden, out Vector3[] points, out int[] triangles), "its shape is found with rays");
            t.True(triangles.Length >= 300, "as many small faces, not one box: " + triangles.Length / 3);

            Bounds bounds = hidden.bounds;
            bounds.Expand(1.5f);
            t.True(points.All(x => bounds.Contains(x)), "all of them inside the mesh");

            int tried = 0, on = 0;
            for (int i = 0; i + 5 < triangles.Length; i += 6 * 7)
            {
                Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]], d = points[triangles[i + 5]];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                Vector3 middle = (a + b + c + d) / 4f;
                tried++;
                if (Physics.RaycastAll(middle + normal * 0.2f, -normal, 0.4f).Any(x => x.collider == hidden))
                    on++;
            }

            t.True(tried > 0 && on >= tried * 3 / 4, "and they lie on the mesh, facing out of it: " + on + " of " + tried);
        }

        [ZTest("unity.references")]
        public static IEnumerator<float> References(Test t)
        {
            Scene scene = new Scene(MapName, false);
            t.Own(scene.Root.gameObject);
            Transform group = scene.Add(scene.Root, "Room/1", new Vector3(3f, 0f, 2f), new Vector3(0f, 30f, 0f), new Vector3(2f, 2f, 2f), shape: false);
            scene.Add(group, "Cube", new Vector3(0f, 1f, 0f), Vector3.zero, Vector3.one);
            Transform hidden = scene.Add(group, "Cube", new Vector3(5f, 1f, 0f), Vector3.zero, Vector3.one);
            hidden.gameObject.SetActive(false);
            Transform editorOnly = scene.Add(group, "Cube", new Vector3(6f, 1f, 0f), Vector3.zero, Vector3.one);
            editorOnly.tag = "EditorOnly";
            Transform second = scene.Add(group, "Cube", new Vector3(1f, 1f, 1f), new Vector3(0f, 45f, 0f), Vector3.one);
            Transform hash = scene.Add(scene.Root, "Kapı#2", new Vector3(-4f, 1f, 0f), Vector3.zero, Vector3.one);
            Transform slash = scene.Add(hash, "a\\b/c", new Vector3(0f, 1f, 0f), Vector3.zero, Vector3.one);
            Transform folder = scene.Add(group, "Logic", new Vector3(0f, 2f, 0f), Vector3.zero, Vector3.one, false);

            Transform[] wanted = { second, hash, slash, group, scene.Root };
            Put<ZamertLogic>(folder, logic =>
            {
                logic.Data.Name = "finder";
                for (int i = 0; i < wanted.Length; i++)
                {
                    logic.Data.Variables.Add(new ZVariableDef { Name = "found" + i, Type = "SceneObject", Scope = ZScopes.Script, Default = new ZArg(logic.Reference(wanted[i].gameObject)) });
                }

                logic.Data.Variables.Add(new ZVariableDef { Name = "left1", Type = "SceneObject", Scope = ZScopes.Script, Default = new ZArg(logic.Reference(hidden.gameObject)) });
                logic.Data.Variables.Add(new ZVariableDef { Name = "left2", Type = "SceneObject", Scope = ZScopes.Script, Default = new ZArg(logic.Reference(editorOnly.gameObject)) });
            });

            ZamertLogic saved = folder.GetComponent<ZamertLogic>();
            string before = saved.Json;
            saved.Save();
            t.Equal(before, saved.Json, "saving twice writes the same");
            second.SetSiblingIndex(0);
            second.name = "Küp";

            ZBuiltProject built = ZProjectBuilder.Build(scene.Root);
            foreach (ZDiagnostic note in built.Notes)
                t.Note(note.ToString());
            ZProgram program = ZCompiler.Compile(ZRegistry.Catalog, ZJson.Copy(built.Bundle));
            foreach (ZDiagnostic item in program.Diagnostics.Items)
                t.True(false, "compiler: " + item);

            SchematicObject schematic = Load(t, scene, built, new Vector3(420f, 830f, 260f), new Vector3(0f, 110f, 0f));
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = ZNextgen.Projects.FirstOrDefault(x => x.Schematic == schematic);
            t.True(project != null, "the logic was loaded with the schematic");
            if (project == null)
                yield break;

            ZScriptInstance script = project.Scripts.Single();
            for (int i = 0; i < wanted.Length; i++)
            {
                ZVariableDef variable = script.Def.Variables.First(x => x.Name == "found" + i);
                ZObject found = project.Variables.Read(variable, script, null) as ZObject;
                t.True(found != null, wanted[i].name + " was found");
                if (found == null)
                    continue;
                if (wanted[i] != scene.Root)
                    t.Equal(wanted[i].name, found.Name, "the right object");
                t.True(Close(scene.Root.InverseTransformPoint(wanted[i].position), schematic.transform.InverseTransformPoint(found.Position)), wanted[i].name + " is where it was in the scene");
            }

            foreach (string left in new[] { "left1", "left2" })
                t.Equal("Room/1", (project.Variables.Read(script.Def.Variables.First(x => x.Name == left), script, null) as ZObject)?.Name, left + " falls back to what holds it");
            t.Equal("Room/1", script.Object?.Name, "a script on an object that is not exported belongs to the one above");
        }

        [ZTest("unity.places")]
        public static IEnumerator<float> Places(Test t)
        {
            Scene scene = new Scene(MapName, false);
            t.Own(scene.Root.gameObject);
            Transform turned = scene.Add(scene.Root, "Turned", new Vector3(5f, 0f, -3f), new Vector3(0f, 40f, 0f), new Vector3(2f, 2f, 2f), shape: false);
            Transform wide = scene.Add(scene.Root, "Wide", new Vector3(-9f, 1f, 4f), new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 2f));

            Transform box = scene.Add(turned, "Box", new Vector3(1f, 1f, 2f), new Vector3(0f, 25f, 0f), new Vector3(1.5f, 1f, 0.5f), false);
            Transform ball = scene.Add(scene.Root, "Ball", new Vector3(0f, 3f, 9f), Vector3.zero, Vector3.one, false);
            Transform tube = scene.Add(turned, "Tube", new Vector3(-3f, 0f, 0f), new Vector3(90f, 0f, 0f), Vector3.one, false);
            Dictionary<string, Transform> zones = new Dictionary<string, Transform> { { "box", box }, { "ball", ball }, { "tube", tube }, { "own", wide } };
            Put<ZamertZone>(box, x => { x.Data.Id = "box"; x.Data.Size = new ZVec(2f, 1f, 3f); x.Data.Center = new ZVec(0.5f, 0f, 0f); });
            Put<ZamertZone>(ball, x => { x.Data.Id = "ball"; x.Data.Shape = "sphere"; x.Data.Size = new ZVec(3f, 3f, 3f); });
            Put<ZamertZone>(tube, x => { x.Data.Id = "tube"; x.Data.Shape = "cylinder"; x.Data.Size = new ZVec(1f, 4f, 1f); });
            Put<ZamertZone>(wide, x => { x.Data.Id = "own"; x.Data.Size = new ZVec(1f, 2f, 1f); });

            Transform point = scene.Add(turned, "Spawn", new Vector3(0f, 1f, 4f), new Vector3(0f, 70f, 0f), Vector3.one, false);
            Put<ZamertPoint>(point, x => x.Data.Id = "spawn");

            SchematicObject schematic = Load(t, scene, ZProjectBuilder.Build(scene.Root), new Vector3(500f, 830f, 260f), new Vector3(0f, 200f, 0f));
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = ZNextgen.Projects.FirstOrDefault(x => x.Schematic == schematic);
            t.True(project != null, "the logic was loaded with the schematic");
            if (project == null)
                yield break;

            Vector3 ToServer(Vector3 world) => schematic.transform.TransformPoint(scene.Root.InverseTransformPoint(world));
            foreach (KeyValuePair<string, Transform> pair in zones)
            {
                ZoneRuntime zone = ZoneFeature.Find(project, pair.Key);
                t.True(zone != null, "zone " + pair.Key + " exists");
                if (zone == null)
                    continue;
                ZZoneDef data = pair.Value.GetComponent<ZamertZone>().Data;
                Vector3 center = ZPlaces.ToVector(data.Center);
                Vector3 half = ZPlaces.ToVector(data.Size) / 2f;
                foreach (float reach in new[] { 0f, 0.95f, 1.05f })
                {
                    foreach (Vector3 axis in new[] { Vector3.right, Vector3.up, Vector3.forward, Vector3.left, Vector3.down, Vector3.back })
                    {
                        Vector3 local = center + Vector3.Scale(axis, half) * reach;
                        t.Equal(reach < 1f, zone.Contains(ToServer(pair.Value.TransformPoint(local))), pair.Key + " at " + reach + " along " + axis);
                    }
                }
            }

            t.True(ZPlaces.TryPoint(project, "spawn", out Vector3 at, out Quaternion facing), "the point exists");
            t.True(Close(ToServer(point.position), at), "the point is where it was in the scene");
            t.True(Quaternion.Angle(schematic.transform.rotation * Quaternion.Inverse(scene.Root.rotation) * point.rotation, facing) < 0.5f, "the point faces the same way");
        }

        [ZTest("unity.definitions")]
        public static IEnumerator<float> Definitions(Test t)
        {
            Player player = t.Dummy("buyer");
            Scene scene = new Scene("ZTestUnityPackage", true);
            t.Own(scene.Root.gameObject);
            Transform Plain(string name) => scene.Add(scene.Root, name, Vector3.zero, Vector3.zero, Vector3.one, false);

            Put<ZamertItem>(Plain("Med Gun (1)"), x => x.Data.BaseItem = "GunCOM15");
            Put<ZamertRole>(Plain("Çılgın Bilimci"), x => x.Data.Health = 150f);
            Put<ZamertCommand>(Plain("Para Ver"), x => x.Data.Inputs.Add(new ZFieldDef { Name = "miktar", Type = "number" }));
            Put<ZamertMenu>(Plain("Ayarlar"), x => x.Data.Entries.Add(new ZMenuEntryDef { Kind = "key", Label = "Yere yat", Key = "B" }));
            Transform hud = Plain("Para");
            Put<ZamertHud>(hud, x => { x.Data.Text = "Para: {para[player]}"; x.Data.VisibleWhen = "player.IsAlive"; });
            Put<ZamertLoot>(Plain("Sandık"), x => x.Data.Entries.Add(new ZLootEntryDef { Item = "MedGun1" }));
            Put<ZamertRecipe>(Plain("Tarif"), x => { x.Data.Input = "Coin"; x.Data.Outcomes.Add(new ZOutcomeDef { Item = "MedGun1" }); });
            scene.Root.GetComponent<ZamertPackage>().Data.Variables.Add(new ZVariableDef { Name = "para", PerPlayer = true, Default = new ZArg("5") });
            scene.Root.GetComponent<ZamertPackage>().Data.Settings.Add(new ZSettingDef { Name = "fiyat", Type = "number", Default = "3" });
            scene.Root.GetComponent<ZamertPackage>().Save();

            Put<ZamertLogic>(Plain("Dükkan"), x => x.Data.Triggers.Add(On("Player.Joined", B("var.add", "Target", "para[player]", "Amount", "fiyat"))));
            ZamertLogic beside = Put<ZamertLogic>(scene.Root.Find("Med Gun (1)"), x => x.Data.Triggers.Clear());

            ZBuiltProject built = ZProjectBuilder.Build(scene.Root);
            t.True(built.Bundle.IsPackage, "it is a package");
            t.Equal("MedGun1", built.Bundle.Items.Single().Id, "item id from the name of the object");
            t.Equal("ÇılgınBilimci", built.Bundle.Roles.Single().Id, "role id from the name of the object");
            t.Equal("paraver", built.Bundle.Commands.Single().Name, "command name from the name of the object");
            t.Equal("YereYat", built.Bundle.Menus.Single().Entries.Single().Id, "entry id from its label");
            t.Equal("item:MedGun1", built.Bundle.Scripts.First(x => built.Scripts[x.Id] == beside).Owners.Single(), "logic beside an item belongs to it");

            string json = built.Bundle.ToJson();
            t.Equal(json, ZBundle.FromJson(json).ToJson(), "the file survives a round trip");
            ZProject project = ZNextgen.StartProject(ZBundle.FromJson(json));
            foreach (ZDiagnostic item in project.Program.Diagnostics.Items)
                t.True(false, "compiler: " + item);
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(5f, project.Variables.Read(project.Bundle.Variables.Single(), null, player), "variables start with their value");
            ZNextgen.StopProject(project);
        }
    }
}
