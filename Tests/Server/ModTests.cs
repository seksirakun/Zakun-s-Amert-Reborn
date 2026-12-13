using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using MEC;
using ProjectMER.Features;
using ProjectMER.Features.Serializable;
using ProjectMER.Features.Serializable.Schematics;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    public static class ModTests
    {
        private const string Id = "ztest-mod";
        private const float Noticed = 3.5f;

        private static string SchematicFile(string name, string file) => Path.Combine(ProjectMER.ProjectMER.SchematicsDir, name, file);
        private static string MapFile => Path.Combine(ProjectMER.ProjectMER.MapsDir, "zmodmap.yml");
        private static string AudioFile => Path.Combine(ZAMERT.ZAMERTPlugin.AudioDir, "zmodbeep.ogg");
        private static string ModFile => Path.Combine(ZPaths.Mods, Id + ZModDef.Extension);

        private static byte[] Utf8(string text) => new UTF8Encoding(false).GetBytes(text);

        private static string Cube(string color) => "{\"RootObjectId\":1,\"Blocks\":[{\"Name\":\"Box\",\"ObjectId\":2,\"ParentId\":1,\"Position\":{\"x\":0,\"y\":0,\"z\":0},\"Rotation\":{\"x\":0,\"y\":0,\"z\":0},\"Scale\":{\"x\":1,\"y\":1,\"z\":1},\"BlockType\":1,"
            + "\"Properties\":{\"PrimitiveType\":3,\"Color\":\"" + color + "\",\"PrimitiveFlags\":3}}]}";

        private static void Pack(string path, Dictionary<string, byte[]> files)
        {
            string temporary = path + ".tmp";
            using (FileStream stream = new FileStream(temporary, FileMode.Create))
            using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                foreach (KeyValuePair<string, byte[]> pair in files)
                {
                    using (Stream entry = zip.CreateEntry(pair.Key).Open())
                        entry.Write(pair.Value, 0, pair.Value.Length);
                }
            }

            if (File.Exists(path))
                File.Delete(path);
            File.Move(temporary, path);
        }

        private static ZBundle Counting(Test t, string name, string variable, params ZBlockDef[] extra)
        {
            ZBundle bundle = t.Bundle("Project.Started", new[] { t.B("var.add", "Target", variable) }.Concat(extra).ToArray());
            bundle.Name = name;
            bundle.Variables.Add(Test.Var(variable));
            return bundle;
        }

        private static Dictionary<string, byte[]> Content(Test t, bool withAudio, string amount)
        {
            ZModDef mod = new ZModDef
            {
                Id = Id,
                Name = "Test mod",
                Maps = { new ZModMapDef { Name = "zmodmap" } },
                Spawns = { new ZModSpawnDef { Schematic = "ZModBox", Room = "LczClassDSpawn", Position = new ZVec(0f, 2f, 0f) } },
            };

            ZBundle package = Counting(t, "ZModPack", "starts", t.B("var.add", "Target", "total", "Amount", amount));
            package.Variables.Add(Test.Var("total"));
            ZTriggerDef never = t.Trigger("Signal.Received", t.B("server.command", "Command", "help"));
            never.Args["Name"] = new ZArg("zmod-never");
            package.Scripts[0].Triggers.Add(never);
            ZBundle logic = Counting(t, "ZModBox", "seen");
            logic.Kind = ZBundle.SchematicKind;

            MapSchematic map = new MapSchematic("zmodmap");
            map.Schematics.Add("one", new SerializableSchematic { SchematicName = "ZModBox", Room = "Outside", Position = new Vector3(20f, 1020f, 20f) });

            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>
            {
                { ZModDef.ManifestFile, Utf8(mod.ToJson()) },
                { "packages/ZModPack.json", Utf8(package.ToJson()) },
                { "schematics/ZModBox/ZModBox.json", Utf8(Cube("FF0000FF")) },
                { "schematics/ZModBox/ZModBox-Nextgen.json", Utf8(logic.ToJson()) },
                { "schematics/ZModTaken/ZModTaken.json", Utf8(Cube("00FF00FF")) },
                { "maps/zmodmap.yml", Utf8(YamlParser.Serializer.Serialize(map)) },
                { "../zmod-evil.txt", Utf8("no") },
                { "schematics/../../zmod-evil.json", Utf8("no") },
                { "packages/sub/too-deep.json", Utf8("{}") },
            };
            if (withAudio)
                files["audio/zmodbeep.ogg"] = new byte[] { 79, 103, 103, 83 };
            return files;
        }

        private static ZProject Pack(ZMod mod) => mod?.Projects.FirstOrDefault(x => x.Name == "ZModPack");

        private static int Boxes() => ZNextgen.Projects.Count(x => x.Name == "ZModBox" && x.Schematic != null);

        [ZTest("mods.lifecycle", ExpectsProblems = true, Timeout = 90f)]
        public static IEnumerator<float> Lifecycle(Test t)
        {
            string taken = SchematicFile("ZModTaken", "ZModTaken.json");
            Cleanup();
            Directory.CreateDirectory(Path.GetDirectoryName(taken));
            File.WriteAllText(taken, Cube("0000FFFF"));
            try
            {
                Pack(ModFile, Content(t, true, "5"));
                yield return Timing.WaitForSeconds(Noticed);
                ZMod mod = ZMods.Find(Id);
                t.True(mod != null && mod.Enabled, "a dropped file is loaded by itself");
                if (mod == null)
                    yield break;

                t.True(File.Exists(SchematicFile("ZModBox", "ZModBox.json")) && File.Exists(SchematicFile("ZModBox", "ZModBox-Nextgen.json")), "the schematic is installed for ProjectMER");
                t.True(File.Exists(MapFile) && File.Exists(AudioFile), "the map and the sound are installed");
                t.True(!File.Exists(Path.Combine(ZPaths.ModData, "zmod-evil.txt")) && !File.Exists(Path.Combine(ZPaths.Root, "zmod-evil.txt")) && !File.Exists(Path.Combine(ZPaths.ModData, "zmod-evil.json")), "nothing is written outside");
                t.True(mod.Problems.Count(x => x.Contains("zmod-evil") || x.Contains("too-deep")) == 3, "ignored files are said: " + string.Join(" | ", mod.Problems));
                t.Equal("0000FFFF", File.ReadAllText(taken).Contains("0000FFFF") ? "0000FFFF" : "changed", "a schematic of the owner is kept");
                t.True(mod.Problems.Any(x => x.Contains("ZModTaken")), "and it is said");

                ZProject package = Pack(mod);
                t.True(package != null && package.Running, "its package runs");
                t.Equal(1d, package == null ? 0d : Test.Value(package, "starts"), "it started once");
                t.Equal(5d, package == null ? 0d : Test.Value(package, "total"), "with its own logic");
                t.True(MapUtils.LoadedMaps.ContainsKey("zmodmap"), "its map is loaded");
                t.Equal(2, Boxes(), "one box from the map and one in the room, both with their logic");
                t.True(mod.Powers().Contains("command"), "it says that it runs server commands");

                t.True(ZMods.SetEnabled(Id, false), "it can be turned off");
                yield return Timing.WaitForSeconds(0.5f);
                t.True(package == null || !package.Running, "its package stops");
                t.Equal(0, Boxes(), "its schematics are gone from the map");
                t.True(!MapUtils.LoadedMaps.ContainsKey("zmodmap"), "its map is unloaded");
                t.True(!File.Exists(SchematicFile("ZModBox", "ZModBox.json")) && !Directory.Exists(Path.GetDirectoryName(SchematicFile("ZModBox", "x"))), "its schematic is uninstalled");
                t.True(!File.Exists(MapFile) && !File.Exists(AudioFile), "its map and sound are uninstalled");
                t.True(File.Exists(taken), "the owner's schematic stays");

                ZMods.SetEnabled(Id, true);
                yield return Timing.WaitForSeconds(0.8f);
                t.True(Pack(ZMods.Find(Id))?.Running == true && File.Exists(MapFile) && Boxes() == 2, "turned on again everything is back");

                File.AppendAllText(MapFile, "\n# edited by the owner\n");
                Pack(ModFile, Content(t, false, "700"));
                yield return Timing.WaitForSeconds(Noticed);
                mod = ZMods.Find(Id);
                t.True(Pack(mod) != null && Convert.ToDouble(Test.Value(Pack(mod), "total")) == 700d, "an update replaces the logic");
                t.True(!File.Exists(AudioFile), "files the mod no longer has are removed");
                t.True(File.ReadAllText(MapFile).Contains("edited by the owner"), "a file the owner changed is kept");
                t.True(mod != null && mod.Problems.Any(x => x.Contains("zmodmap.yml")), "and it is said: " + (mod == null ? "" : string.Join(" | ", mod.Problems)));

                File.WriteAllText(ModFile + ".part", "half");
                File.WriteAllBytes(ModFile, new byte[] { 80, 75, 3, 4, 1, 2 });
                yield return Timing.WaitForSeconds(Noticed);
                t.True(ZMods.Find(Id) != null && Pack(ZMods.Find(Id))?.Running == true, "a half copied file leaves the mod running");

                File.Delete(ModFile);
                yield return Timing.WaitForSeconds(Noticed);
                t.True(ZMods.Find(Id) == null && Boxes() == 0, "removing the file removes the mod");
                t.True(!File.Exists(SchematicFile("ZModBox", "ZModBox.json")), "with its files");
                t.True(File.Exists(MapFile), "except what the owner changed");
            }
            finally
            {
                Cleanup();
            }
        }

        private static Dictionary<string, byte[]> Small(string id, string schematic, string map = null, string extra = null, string color = "123456FF")
        {
            Dictionary<string, byte[]> files = new Dictionary<string, byte[]>
            {
                { ZModDef.ManifestFile, Utf8(new ZModDef { Id = id, Name = id }.ToJson()) },
                { "schematics/" + schematic + "/" + schematic + ".json", Utf8(Cube(color)) },
            };
            if (map != null)
                files["maps/zmodmap.yml"] = Utf8(map);
            if (extra != null)
                files["schematics/" + schematic + "/" + schematic + "-Objects.json"] = Utf8(extra);
            return files;
        }

        [ZTest("mods.owner", ExpectsProblems = true, Timeout = 90f)]
        public static IEnumerator<float> Owner(Test t)
        {
            string first = Path.Combine(ZPaths.Mods, "ztest-one" + ZModDef.Extension);
            string second = Path.Combine(ZPaths.Mods, "ztest-two" + ZModDef.Extension);
            string shared = SchematicFile("ZModShared", "ZModShared.json");
            const string map = "# made by hand\n";
            CleanupOwner(first, second);
            try
            {
                File.WriteAllText(MapFile, map);
                Pack(first, Small("ztest-one", "ZModShared", map, "{\"HealthObjects\":[{\"commandings\":[{\"CommandContext\":\"help\"}]}]}"));
                Pack(second, Small("ztest-two", "ZModShared"));
                ZMods.Rescan();
                yield return Timing.WaitForSeconds(0.3f);
                ZMod one = ZMods.Find("ztest-one");
                t.True(one != null && File.Exists(shared), "both are loaded");
                if (one == null)
                    yield break;
                t.True(one.Powers().Contains("command"), "commands of older components are told too");
                t.True(ZMods.Find("ztest-two").Problems.Count == 0, "two mods may ship the same file: " + string.Join(" | ", ZMods.Find("ztest-two").Problems));

                ZMods.SetEnabled("ztest-one", false);
                t.True(File.Exists(MapFile) && File.ReadAllText(MapFile) == map, "the owner's own map stays");
                t.True(File.Exists(shared), "what another mod ships too stays");

                Pack(second, Small("ztest-three", "ZModShared"));
                ZMods.Rescan();
                yield return Timing.WaitForSeconds(0.3f);
                ZMod renamed = ZMods.Find("ztest-three");
                t.True(renamed != null && ZMods.Find("ztest-two") == null, "a changed id replaces the mod");
                t.True(renamed != null && renamed.Problems.Count == 0, "and finds its places free: " + (renamed == null ? "" : string.Join(" | ", renamed.Problems)));

                File.Delete(second);
                ZMods.Rescan();
                t.True(!File.Exists(shared), "with the last mod the shared file goes");
            }
            finally
            {
                CleanupOwner(first, second);
            }
        }

        [ZTest("mods.shared", ExpectsProblems = true, Timeout = 90f)]
        public static IEnumerator<float> Shared(Test t)
        {
            string first = Path.Combine(ZPaths.Mods, "ztest-one" + ZModDef.Extension);
            string second = Path.Combine(ZPaths.Mods, "ztest-two" + ZModDef.Extension);
            string shared = SchematicFile("ZModShared", "ZModShared.json");
            CleanupOwner(first, second);
            try
            {
                Pack(first, Small("ztest-one", "ZModShared"));
                Pack(second, Small("ztest-two", "ZModShared"));
                ZMods.Rescan();
                yield return Timing.WaitForSeconds(0.3f);

                Pack(first, Small("ztest-one", "ZModShared", color: "654321FF"));
                ZMods.Rescan();
                yield return Timing.WaitForSeconds(0.3f);
                t.True(File.ReadAllText(shared).Contains("123456FF") && ZMods.Find("ztest-one")?.Problems.Count > 0, "the file in use is not changed, and it is said");
                ZMods.SetEnabled("ztest-two", false);
                yield return Timing.WaitForSeconds(0.3f);
                t.True(File.Exists(shared) && File.ReadAllText(shared).Contains("654321FF"), "when the other mod is off the new file is installed");
                t.True(ZMods.Find("ztest-one")?.Problems.Count == 0, "with nothing left to say");
                ZMods.SetEnabled("ztest-two", true);

                File.Delete(second);
                ZMods.Rescan();
                Pack(second, Small("ztest-new", "ZModShared", color: "ABCDEFFF"));
                ZMods.Rescan();
                yield return Timing.WaitForSeconds(0.3f);
                t.True(ZMods.Find("ztest-new")?.Problems.Count > 0, "it has to wait while the old one is there");
                File.Delete(first);
                ZMods.Rescan();
                yield return Timing.WaitForSeconds(0.3f);
                t.True(File.Exists(shared) && File.ReadAllText(shared).Contains("ABCDEFFF") && ZMods.Find("ztest-new")?.Problems.Count == 0, "and takes over by itself");
            }
            finally
            {
                CleanupOwner(first, second);
            }
        }

        private static void CleanupOwner(string first, string second)
        {
            if (ZMods.Find("ztest-one") != null)
                ZMods.SetEnabled("ztest-one", true);
            foreach (string file in new[] { first, second })
                if (File.Exists(file))
                    File.Delete(file);
            ZMods.Rescan();
            string folder = Path.Combine(ProjectMER.ProjectMER.SchematicsDir, "ZModShared");
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
            if (File.Exists(MapFile))
                File.Delete(MapFile);
        }

        private static void Cleanup()
        {
            foreach (string file in new[] { ModFile, ModFile + ".part", ModFile + ".tmp" })
                if (File.Exists(file))
                    File.Delete(file);
            ZMods.Rescan();
            MapUtils.UnloadMap("zmodmap");
            foreach (string folder in new[] { "ZModBox", "ZModTaken" })
            {
                string path = Path.Combine(ProjectMER.ProjectMER.SchematicsDir, folder);
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }

            foreach (string file in new[] { MapFile, AudioFile })
                if (File.Exists(file))
                    File.Delete(file);
        }
    }
}
