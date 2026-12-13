using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MEC;
using Newtonsoft.Json.Linq;
using ProjectMER.Features;
using ProjectMER.Features.Objects;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    public static class LoadingTests
    {
        private const float Noticed = 2.2f;

        private static ZProject Find(string name) => ZNextgen.Projects.FirstOrDefault(x => x.Name == name);

        private static ZBundle Counter(Test t, string name, string amount)
        {
            ZBundle bundle = t.Bundle("Project.Started", t.B("var.add", "Target", "starts"));
            bundle.Name = name;
            bundle.Scripts[0].Triggers.Add(t.Trigger("Timer.Every", t.B("var.add", "Target", "sum", "Amount", amount)));
            bundle.Scripts[0].Triggers[1].Args["Seconds"] = new ZArg("0.2");
            bundle.Variables.Add(Test.Var("starts"));
            bundle.Variables.Add(Test.Var("sum"));
            return bundle;
        }

        [ZTest("loading.package", ExpectsProblems = true)]
        public static IEnumerator<float> Package(Test t)
        {
            const string name = "ZTestLoading";
            string file = Path.Combine(ZPaths.Packages, name + ".json");
            string settings = Path.Combine(ZPaths.Settings, name + ".json");
            File.Delete(file);
            File.Delete(settings);
            yield return Timing.WaitForSeconds(Noticed);
            try
            {
                ZBundle bundle = Counter(t, name, "price");
                bundle.Settings.Add(new ZSettingDef { Name = "price", Type = "number", Default = "3" });
                File.WriteAllText(file, bundle.ToJson());
                yield return Timing.WaitForSeconds(Noticed);
                ZProject first = Find(name);
                t.True(first != null && first.Running && first.IsPackage, "a new file starts by itself");
                if (first == null)
                    yield break;
                t.True(Convert.ToDouble(Test.Value(first, "sum")) >= 3d && Convert.ToDouble(Test.Value(first, "sum")) % 3d == 0d, "it uses the default of the setting: " + Test.Value(first, "sum"));
                t.True(File.Exists(settings) && (double)JObject.Parse(File.ReadAllText(settings))["price"] == 3d, "there is a settings file to edit");

                yield return Timing.WaitForSeconds(Noticed);
                t.True(Find(name) == first, "writing its own settings file does not restart it");
                t.Equal(1d, Test.Value(first, "starts"), "it started once");

                File.WriteAllText(settings, "{ \"price\": 10 }");
                yield return Timing.WaitForSeconds(Noticed);
                ZProject second = Find(name);
                t.True(second != null && second != first && !first.Running, "changed settings restart it");
                t.Equal(10d, second?.Setting("price"), "the new value is used");

                File.WriteAllText(file, "{ \"Kind\": \"package\", \"Scripts\": [ ");
                yield return Timing.WaitForSeconds(Noticed);
                t.True(Find(name) == second && second.Running, "a broken file leaves the old one running");

                File.WriteAllText(file, Counter(t, name, "100").ToJson());
                yield return Timing.WaitForSeconds(Noticed);
                ZProject third = Find(name);
                t.True(third != null && third != second && ZNextgen.Projects.Count(x => x.Name == name) == 1, "the repaired file replaces it");
                t.True(third != null && Convert.ToDouble(Test.Value(third, "sum")) >= 100d, "the new logic runs");

                File.Delete(file);
                yield return Timing.WaitForSeconds(Noticed);
                t.True(Find(name) == null && third != null && !third.Running, "a deleted file ends it");
            }
            finally
            {
                File.Delete(file);
                File.Delete(settings);
            }
        }

        [ZTest("loading.schematic")]
        public static IEnumerator<float> Schematic(Test t)
        {
            const string name = "ZTestLoadingMap";
            string folder = Path.Combine(ProjectMER.ProjectMER.SchematicsDir, name);
            string logic = Path.Combine(folder, name + ZBundle.SchematicSuffix);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name + ".json"), "{\"RootObjectId\":1,\"Blocks\":[{\"Name\":\"Box\",\"ObjectId\":2,\"ParentId\":1,\"Position\":{\"x\":0,\"y\":1,\"z\":0},\"Rotation\":{\"x\":0,\"y\":0,\"z\":0},\"Scale\":{\"x\":1,\"y\":1,\"z\":1},\"BlockType\":1,\"Properties\":{\"PrimitiveType\":3,\"Color\":\"FF0000FF\",\"PrimitiveFlags\":3}}]}");
            File.WriteAllText(logic, Counter(t, name, "1").ToJson());
            yield return Timing.WaitForSeconds(Noticed);

            SchematicObject one = ObjectSpawner.SpawnSchematic(name, new Vector3(0f, 870f, 0f), Vector3.zero);
            SchematicObject two = ObjectSpawner.SpawnSchematic(name, new Vector3(20f, 870f, 0f), Vector3.zero);
            t.Own(one.gameObject);
            t.Own(two.gameObject);
            yield return Timing.WaitForSeconds(0.5f);
            ZProject first = ZNextgen.Projects.FirstOrDefault(x => x.Schematic == one);
            ZProject second = ZNextgen.Projects.FirstOrDefault(x => x.Schematic == two);
            t.True(first != null && second != null && first != second, "each copy has its own logic");
            if (first == null || second == null)
                yield break;
            t.Equal(1d, Test.Value(first, "starts"), "it is told once that it started");

            File.WriteAllText(logic, Counter(t, name, "1000").ToJson());
            yield return Timing.WaitForSeconds(Noticed);
            ZProject renewed = ZNextgen.Projects.FirstOrDefault(x => x.Schematic == one);
            t.True(renewed != null && renewed != first && !first.Running, "new logic reaches a schematic that is already there");
            t.True(renewed != null && Convert.ToDouble(Test.Value(renewed, "sum")) >= 1000d, "the new logic runs");
            t.Equal(2, ZNextgen.Projects.Count(x => x.Name == name), "both copies were renewed");

            one.Destroy();
            yield return Timing.WaitForSeconds(0.3f);
            t.True(renewed != null && !renewed.Running && ZNextgen.Projects.Count(x => x.Name == name) == 1, "removing a copy ends its logic only");
        }
    }
}
