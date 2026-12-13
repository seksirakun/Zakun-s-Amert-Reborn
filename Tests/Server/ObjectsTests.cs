using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AdminToys;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using ProjectMER.Features;
using ProjectMER.Features.Objects;
using UnityEngine;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace ZamertNext.ServerTests
{
    internal sealed class Rig
    {
        public const string Name = "ZTestRig";
        private static int _count;
        private static bool _written;

        public SchematicObject Schematic { get; private set; }
        public Vector3 At { get; private set; }

        public static Rig Spawn(Test t)
        {
            Write();
            Rig rig = new Rig { At = new Vector3(300f + _count++ * 70f, 800f, 300f) };
            rig.Schematic = ObjectSpawner.SpawnSchematic(Name, rig.At, Vector3.zero);
            t.Own(rig.Schematic.gameObject);
            return rig;
        }

        public ZObject Find(string path) => ZObject.Of(ZObjectFinder.Find(Schematic, new ZObjectRef { Path = path }));

        public Vector3 World(float x, float y, float z) => At + new Vector3(x, y, z);

        public ZProject Start(Test t, ZBundle bundle)
        {
            bundle.Name = bundle.Name ?? "Rig" + _count;
            ZProject project = ZNextgen.StartProject(bundle, Schematic);
            foreach (ZDiagnostic item in project.Program.Diagnostics.Items)
                t.True(false, "compiler: " + item);
            return project;
        }

        private static string Vector(float x, float y, float z)
        {
            return "{\"x\":" + x.ToString(CultureInfo.InvariantCulture) + ",\"y\":" + y.ToString(CultureInfo.InvariantCulture) + ",\"z\":" + z.ToString(CultureInfo.InvariantCulture) + "}";
        }

        private static string Block(int id, int parent, string name, int type, Vector3 position, Vector3 rotation, Vector3 scale, string properties)
        {
            return "{\"Name\":\"" + name + "\",\"ObjectId\":" + id + ",\"ParentId\":" + parent + ",\"Position\":" + Vector(position.x, position.y, position.z)
                + ",\"Rotation\":" + Vector(rotation.x, rotation.y, rotation.z) + ",\"Scale\":" + Vector(scale.x, scale.y, scale.z) + ",\"BlockType\":" + type + ",\"Properties\":{" + properties + "}}";
        }

        private static string Cube(string color, int flags = 3) => "\"PrimitiveType\":3,\"Color\":\"" + color + "\",\"PrimitiveFlags\":" + flags;

        private static void Write()
        {
            if (_written)
                return;

            _written = true;
            string folder = Path.Combine(ProjectMER.ProjectMER.SchematicsDir, Name);
            Directory.CreateDirectory(folder);
            List<string> blocks = new List<string>
            {
                Block(2, 1, "Floor", 1, new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(60f, 1f, 60f), Cube("#808080FF")),
                Block(3, 1, "Door", 1, new Vector3(0f, 1f, 6f), Vector3.zero, new Vector3(2f, 2f, 0.2f), Cube("#FF0000FF")),
                Block(4, 1, "Panel", 1, new Vector3(8f, 1f, 0f), new Vector3(0f, 45f, 0f), new Vector3(3f, 1f, 1f), Cube("#00FF00FF")),
                Block(5, 1, "Group", 0, new Vector3(-8f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one, string.Empty),
                Block(6, 5, "G1", 1, new Vector3(0f, 1f, 0f), Vector3.zero, Vector3.one, Cube("#0000FFFF")),
                Block(7, 5, "G2", 1, new Vector3(4f, 1f, 0f), Vector3.zero, new Vector3(2f, 2f, 2f), "\"PrimitiveType\":0,\"Color\":\"#FFFF00FF\",\"PrimitiveFlags\":3"),
                Block(8, 1, "Lamp", 2, new Vector3(0f, 4f, 0f), Vector3.zero, Vector3.one, "\"Color\":\"#FFFFFFFF\",\"Intensity\":2,\"Range\":10,\"Shadows\":false"),
                Block(9, 1, "Area", 1, new Vector3(0f, 1f, -8f), Vector3.zero, new Vector3(4f, 2f, 4f), Cube("#FFFFFF40", 2)),
                Block(10, 1, "Marker", 0, new Vector3(0f, 1f, 12f), Vector3.zero, Vector3.one, string.Empty),
            };
            File.WriteAllText(Path.Combine(folder, Name + ".json"), "{\"RootObjectId\":1,\"Blocks\":[" + string.Join(",", blocks) + "]}");
        }
    }

    public static partial class ObjectsTests
    {
        private static ZProject RunOn(Test t, Rig rig, string path, Player player, IEnumerable<ZVariableDef> variables, params ZBlockDef[] blocks)
        {
            ZBundle bundle = t.Bundle("Signal.Received", blocks);
            string signal = "rig" + Guid.NewGuid().ToString("N");
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg(signal);
            bundle.Scripts[0].Object = new ZObjectRef { Path = path };
            bundle.Kind = ZBundle.SchematicKind;
            if (variables != null)
                bundle.Variables.AddRange(variables);
            ZProject project = rig.Start(t, bundle);
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", signal, "player", player);
            return project;
        }

        private static ZObject Obj(ZProject project, string variable) => Test.Value(project, variable) as ZObject;

        private static bool Close(Vector3 a, Vector3 b, float tolerance = 0.05f) => (a - b).magnitude <= tolerance;

        private static string FirstProblem() => ZLog.Recent.Select(x => x.Message).FirstOrDefault() ?? string.Empty;

        [ZTest("objects.spawn", ExpectsProblems = true)]
        public static IEnumerator<float> Spawning(Test t)
        {
            Player player = t.Dummy("spawner");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = RunOn(t, rig, "Marker", player,
                new[] { Test.Var("shape", "SceneObject"), Test.Var("lamp", "SceneObject"), Test.Var("sign", "SceneObject"), Test.Var("short", "SceneObject"), Test.Var("plane", "SceneObject"), Test.Var("capsule", "SceneObject") },
                Test.Store(t.B("object.spawnshape", "Shape", "cylinder", "Position", "this.Position + vec(0, 2, 0)", "Size", "vec(2, 4, 2)", "Color", "#FF0000", "Solid", "true"), "shape"),
                Test.Store(t.B("object.spawnshape", "Shape", "plane", "Position", "this.Position", "Size", "vec(20, 1, 10)", "Solid", "false"), "plane"),
                Test.Store(t.B("object.spawnshape", "Shape", "capsule", "Position", "this.Position", "Size", "vec(1, 2, 1)"), "capsule"),
                Test.Store(t.B("object.spawnshape", "Shape", "cube", "Position", "this.Position", "Seconds", "0.3"), "short"),
                Test.Store(t.B("object.spawnlight", "Position", "this.Position", "Color", "#00FF00", "Brightness", "3", "Range", "7"), "lamp"),
                Test.Store(t.B("object.spawntext", "Text", "Hello {player.Nickname}", "Position", "this.Position + vec(0, 3, 0)"), "sign"));

            yield return Timing.WaitForSeconds(0.2f);
            ZObject shape = Obj(project, "shape");
            t.True(shape != null && shape.Exists, "a shape was spawned and handed back");
            if (shape != null && shape.Exists)
            {
                PrimitiveObjectToy toy = shape.GameObject.GetComponent<PrimitiveObjectToy>();
                t.Equal(PrimitiveType.Cylinder, toy.PrimitiveType, "shape type");
                t.True(Close(shape.Transform.localScale, new Vector3(2f, 2f, 2f)), "a cylinder of 4 metres is as tall as asked (half of Unity's 2 metre cylinder): " + shape.Transform.localScale);
                t.True(Close(shape.Position, rig.Find("Marker").Position + new Vector3(0f, 2f, 0f)), "shape position");
                t.True(toy.PrimitiveFlags.HasFlag(PrimitiveFlags.Collidable) && toy.PrimitiveFlags.HasFlag(PrimitiveFlags.Visible), "solid and visible");
                t.True(toy.MaterialColor.r > 0.9f && toy.MaterialColor.g < 0.1f, "colour");
                t.True(toy.netId != 0, "it is spawned for players");
            }

            ZObject plane = Obj(project, "plane");
            t.True(plane != null && Close(plane.Transform.localScale, new Vector3(2f, 1f, 1f)) && !plane.Solid, "a plane of 20 by 10 metres is made of 10 metre planes and not solid: " + plane?.Transform.localScale);
            ZObject capsule = Obj(project, "capsule");
            t.True(capsule != null && Close(capsule.Transform.localScale, Vector3.one), "capsule size");

            ZObject lamp = Obj(project, "lamp");
            t.True(lamp != null && Mathf.Abs(lamp.Intensity - 3f) < 0.01f && Mathf.Abs(lamp.Range - 7f) < 0.01f && lamp.Color.g > 0.9f, "a light with its settings");
            ZObject sign = Obj(project, "sign");
            t.Equal("Hello " + player.Nickname, sign?.Text, "text with a name in it");

            ZObject quick = Obj(project, "short");
            yield return Timing.WaitForSeconds(0.6f);
            t.True(quick == null || !quick.Exists, "seconds to stay: it removed itself");
            t.True(shape != null && shape.Exists, "the others stay");

            t.Stop(project);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(shape == null || !shape.Exists, "stopping the project removes what it spawned");
            t.True(lamp == null || !lamp.Exists, "also lights");
            t.True(sign == null || !sign.Exists, "also texts");
        }

        [ZTest("objects.spawn-odd", ExpectsProblems = true)]
        public static IEnumerator<float> SpawningOddThings(Test t)
        {
            Player player = t.Dummy("odd");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            GameObject playerPrefab = NetworkClient.prefabs.Values.FirstOrDefault(x => x != null && x.GetComponent<ReferenceHub>() != null);
            GameObject toyPrefab = NetworkClient.prefabs.Values.FirstOrDefault(x => x != null && x.GetComponent<PrimitiveObjectToy>() != null);
            t.True(playerPrefab != null && toyPrefab != null, "the game has prefabs to try");

            ZProject project = RunOn(t, rig, "Marker", player,
                new[] { Test.Var("none1", "SceneObject"), Test.Var("none2", "SceneObject"), Test.Var("none3", "SceneObject"), Test.Var("toy", "SceneObject"), Test.Var("hub", "SceneObject"), Test.Var("real", "SceneObject") },
                Test.Store(t.B("map.spawnschematic", "Name", "NoSuchSchematic"), "none1"),
                Test.Store(t.B("map.spawnschematic", "Name", "..\\..\\evil"), "none2"),
                Test.Store(t.B("map.spawnschematic", "Name", "\"<b>{{x}}|?*"), "none3"),
                t.B("map.loadmap", "Name", "NoSuchMap"),
                t.B("map.loadmap", "Name", "a:b|c"),
                t.B("map.unloadmap", "Name", "NoSuchMap"),
                Test.Store(t.B("object.spawnprefab", "Name", "NoSuchPrefab"), "toy"),
                Test.Store(t.B("object.spawnprefab", "Name", playerPrefab?.name ?? "Player"), "hub"),
                Test.Store(t.B("object.spawnprefab", "Name", toyPrefab?.name ?? "x", "Position", "this.Position"), "real"),
                t.B("map.removeschematic", "Target", "player.GameObject"),
                t.B("object.remove", "Target", "player.GameObject"),
                Test.Store(t.B("object.copy", "Target", "player.GameObject"), "none1"));

            yield return Timing.WaitForSeconds(0.2f);
            t.True(Obj(project, "none1") == null && Obj(project, "none2") == null && Obj(project, "none3") == null, "unknown or odd schematic names give nothing");
            t.True(Obj(project, "toy") == null, "unknown prefab gives nothing");
            t.True(Obj(project, "hub") == null, "a player prefab is refused");
            ZObject real = Obj(project, "real");
            t.True(real != null && real.Exists && real.GameObject.GetComponent<NetworkIdentity>().netId != 0, "a real prefab is spawned");
            t.True(player.GameObject != null && !player.IsDestroyed, "the player is still there after trying to remove it");

            List<ZLog.Entry> problems = ZLog.Recent.ToList();
            t.True(problems.Any(x => x.Message.Contains("NoSuchSchematic")), "the unknown schematic is named in a message: " + string.Join(" | ", problems.Select(x => x.Message)));
            t.True(problems.Any(x => x.Message.Contains("NoSuchMap")), "the unknown map is named");
            t.True(problems.Any(x => x.Message.Contains("NoSuchPrefab")), "the unknown prefab is named");
            t.True(problems.All(x => x.Details == null), "none of it threw: " + string.Join(" | ", problems.Where(x => x.Details != null).Select(x => x.Message)));
        }

        [ZTest("objects.schematic", ExpectsProblems = true)]
        public static IEnumerator<float> Schematics(Test t)
        {
            Player player = t.Dummy("builder");
            Rig host = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = RunOn(t, host, "Marker", player,
                new[] { Test.Var("made", "SceneObject"), Test.Var("found", "SceneObject"), Test.Var("deep", "SceneObject"), Test.Var("count"), Test.Var("child", "SceneObject"), Test.Var("missing", "SceneObject"), Test.Var("byName", "SceneObject"), Test.Var("spot", "vector") },
                Test.Store(t.B("map.spawnschematic", "Name", Rig.Name, "Position", "vec(5000, 800, 5000)"), "made"),
                t.B("var.set", "Target", "found", "Value", "findObject(\"Door\")"),
                t.B("var.set", "Target", "deep", "Value", "findObject(\"Group/G2\")"),
                t.B("var.set", "Target", "count", "Value", "count(findObjects(\"G1\"))"),
                t.B("var.set", "Target", "child", "Value", "childOf(findObject(\"Group\"), \"G2\")"),
                t.B("var.set", "Target", "missing", "Value", "findObject(\"NoSuchThing\")"),
                t.B("var.set", "Target", "byName", "Value", "schematic(\"" + Rig.Name + "\")"),
                t.B("flow.wait", "Seconds", "0.6"),
                t.B("map.removeschematic", "Target", "made"));

            yield return Timing.WaitForSeconds(0.3f);
            ZObject made = Obj(project, "made");
            t.True(made != null && made.Exists, "a schematic was spawned and handed back");
            t.True(made != null && made.Schematic != null && made.SchematicName == Rig.Name, "it is a real schematic with the right name");
            t.True(made != null && Close(made.Position, new Vector3(5000f, 800f, 5000f)), "at the position asked");
            t.True(Obj(project, "found") != null && Obj(project, "found").Name == "Door" && Obj(project, "found").Schematic.Equals(ZObject.Of(host.Schematic.gameObject)), "findObject looks in the script's own schematic and not in the other one");
            t.True(Obj(project, "deep") != null && Obj(project, "deep").Name == "G2", "a path finds a part in a group");
            t.Equal(1d, Test.Value(project, "count"), "findObjects counts only the own schematic");
            t.True(Obj(project, "child") != null && Obj(project, "child").Name == "G2", "childOf finds a part inside an object");
            t.True(Obj(project, "missing") == null, "nothing for an unknown name");
            t.True(Obj(project, "byName") != null && Obj(project, "byName").Schematic != null, "schematic(name) finds a spawned schematic");

            yield return Timing.WaitForSeconds(0.9f);
            t.True(made == null || !made.Exists, "a schematic can be removed with its object");
            t.True(host.Schematic != null, "the schematic of the script itself is not touched");
        }

        [ZTest("objects.schematic-owned")]
        public static IEnumerator<float> SchematicsBelongToTheProject(Test t)
        {
            Player player = t.Dummy("owner");
            Rig host = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = RunOn(t, host, "Marker", player, new[] { Test.Var("made", "SceneObject") },
                Test.Store(t.B("map.spawnschematic", "Name", Rig.Name, "Position", "vec(6000, 800, 6000)"), "made"));
            yield return Timing.WaitForSeconds(0.3f);
            ZObject own = Obj(project, "made");
            t.True(own != null && own.Exists, "schematic spawned");
            t.Stop(project);
            yield return Timing.WaitForSeconds(0.4f);
            t.True(own == null || !own.Exists, "a schematic spawned by a project goes away with it");
        }
    }
}
