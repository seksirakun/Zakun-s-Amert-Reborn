using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ZamertNext.Editor
{
    internal static class ZModExporter
    {
        public const string Folder = "ZAMERT-Mods";

        public static ZamertMod Find()
        {
            return UnityEngine.Object.FindObjectsOfType<ZamertMod>().Where(x => x.isActiveAndEnabled).OrderBy(x => x.transform.GetSiblingIndex()).FirstOrDefault();
        }

        public static List<ZModSpawnDef> GuideSpawns(ICollection<string> schematics)
        {
            return UnityEngine.Object.FindObjectsOfType<Schematic>()
                .Where(x => schematics.Contains(x.name, StringComparer.OrdinalIgnoreCase) && x.GetComponentInParent<ZamertRoomGuide>() != null)
                .Select(x => x.GetComponentInParent<ZamertRoomGuide>().SpawnOf(x.transform, x.name))
                .ToList();
        }

        public static List<ZDiagnostic> Check(ZamertMod mod, ICollection<string> schematics)
        {
            List<ZDiagnostic> problems = new List<ZDiagnostic>();
            void Add(ZSeverity severity, string en, string tr)
            {
                problems.Add(new ZDiagnostic { Severity = severity, Message = new ZText(en, tr), Place = new ZPlace { Label = mod.name } });
            }

            ZamertMod[] all = UnityEngine.Object.FindObjectsOfType<ZamertMod>().Where(x => x.isActiveAndEnabled).ToArray();
            if (all.Length > 1)
                Add(ZSeverity.Error, ZText.F("The open scenes have {0} mods. A scene makes one mod; remove the others.", all.Length),
                    ZText.FTr("Açık sahnelerde {0} mod var. Bir sahne tek bir mod olur; diğerlerini kaldır.", all.Length));
            if (mod.IsBroken)
            {
                Add(ZSeverity.Error, "The stored data of the mod cannot be read.", "Modun kayıtlı verisi okunamıyor.");
                return problems;
            }

            ZModDef definition = mod.Data;
            if (!ZModDef.IsValidId(definition.Id))
                Add(ZSeverity.Error, "The mod needs an Id of letters, digits, - and _.", "Modun harf, rakam, - ve _ ile yazılmış bir kimliği (Id) olmalı.");

            ZEnumDef rooms = ZCatalogStore.Catalog.FindEnum("RoomName");
            List<ZModSpawnDef> guided = GuideSpawns(schematics);
            foreach (ZModSpawnDef spawn in guided)
                if (definition.Spawns.Any(x => ZNames.Same(x.Schematic, spawn.Schematic)))
                    Add(ZSeverity.Warning, ZText.F("'{0}' stands under a room guide and is also listed in the mod, so it appears twice.", spawn.Schematic),
                        ZText.FTr("'{0}' hem bir oda rehberinin altında hem de modun listesinde, bu yüzden iki kez belirir.", spawn.Schematic));
            foreach (ZModSpawnDef spawn in definition.Spawns.Concat(guided))
            {
                if (string.IsNullOrEmpty(spawn.Schematic))
                    Add(ZSeverity.Error, "A schematic in a room has no schematic chosen.", "Odaya konan bir kayıtta schematic seçilmemiş.");
                else if (!schematics.Contains(spawn.Schematic, StringComparer.OrdinalIgnoreCase))
                    Add(ZSeverity.Warning, ZText.F("The schematic '{0}' is not in the scene, so it has to be on the server already.", spawn.Schematic),
                        ZText.FTr("'{0}' schematic'i sahnede yok; sunucuda zaten bulunması gerekir.", spawn.Schematic));
                if (rooms != null && rooms.FindValue(spawn.Room) == null)
                    Add(ZSeverity.Error, ZText.F("Choose the room '{0}' appears in.", spawn.Schematic), ZText.FTr("'{0}' schematic'inin belireceği odayı seç.", spawn.Schematic));
            }

            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AudioClip clip in mod.Sounds.Where(x => x != null))
            {
                string path = AssetDatabase.GetAssetPath(clip);
                if (!path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                    Add(ZSeverity.Error, ZText.F("'{0}' is not an .ogg file. The server can only play .ogg.", clip.name),
                        ZText.FTr("'{0}' .ogg dosyası değil. Sunucu sadece .ogg çalabilir.", clip.name));
                else if (!names.Add(Path.GetFileName(path)))
                    Add(ZSeverity.Error, ZText.F("Two sounds are called '{0}'.", Path.GetFileName(path)), ZText.FTr("İki sesin adı aynı: '{0}'.", Path.GetFileName(path)));
            }

            return problems;
        }

        public static string Build(ZamertMod mod, string root, IEnumerable<string> schematics, IEnumerable<string> packages, string configs, List<string> done)
        {
            ZModDef definition = ZJson.Copy(mod.Data);
            definition.ZamertVersion = ZCatalogStore.Catalog.ZamertVersion;
            List<string> packed = schematics.ToList();
            definition.Spawns.AddRange(GuideSpawns(packed));
            foreach (ZModSpawnDef spawn in definition.Spawns)
                if (spawn.Scale != null && spawn.Scale.X == 0f && spawn.Scale.Y == 0f && spawn.Scale.Z == 0f)
                    spawn.Scale = null;

            string folder = Path.Combine(root, Folder);
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, definition.Id + ZModDef.Extension);
            string temporary = file + ".tmp";
            using (FileStream stream = new FileStream(temporary, FileMode.Create))
            using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                Add(zip, ZModDef.ManifestFile, Encoding.UTF8.GetBytes(definition.ToJson()));
                foreach (string name in packed)
                    foreach (string path in Directory.GetFiles(Path.Combine(root, name)))
                        AddFile(zip, ZModDef.SchematicsFolder + "/" + name + "/" + Path.GetFileName(path), path, done);
                foreach (string path in packages)
                    AddFile(zip, ZModDef.PackagesFolder + "/" + Path.GetFileName(path), path, done);
                foreach (string map in definition.Maps.Select(x => x.Name).Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    string path = configs == null ? null : Path.Combine(configs, "ProjectMER", "Maps", map + ".yml");
                    if (path != null && File.Exists(path))
                        AddFile(zip, ZModDef.MapsFolder + "/" + map + ".yml", path, done);
                    else
                        done.Add(ZText.Pick(ZText.F("The map '{0}' was not found on your server, so it is not in the mod. The server that uses the mod must have it.", map),
                            ZText.FTr("'{0}' haritası sunucunda bulunamadı, modun içine konmadı. Modu kullanan sunucuda bu harita olmalı.", map)));
                }

                foreach (AudioClip clip in mod.Sounds.Where(x => x != null))
                {
                    string path = Path.GetFullPath(AssetDatabase.GetAssetPath(clip));
                    AddFile(zip, ZModDef.AudioFolder + "/" + Path.GetFileName(path), path, done);
                }
            }

            if (File.Exists(file))
                File.Delete(file);
            File.Move(temporary, file);
            return file;
        }

        public static string Send(string file, string configs)
        {
            string target = Path.Combine(configs, "ZAMERT", "Mods", Path.GetFileName(file));
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            string temporary = target + ".tmp";
            File.Copy(file, temporary, true);
            if (File.Exists(target))
                File.Replace(temporary, target, null);
            else
                File.Move(temporary, target);
            return target;
        }

        public static List<string> Namesakes(string sent)
        {
            List<string> found = new List<string>();
            ZModDef mine = ReadMod(sent);
            if (mine == null)
                return found;

            foreach (string file in Directory.GetFiles(Path.GetDirectoryName(sent), "*" + ZModDef.Extension))
            {
                if (Path.GetFileName(file).StartsWith("_", StringComparison.Ordinal) || Path.GetFileName(file).StartsWith(".", StringComparison.Ordinal))
                    continue;
                ZModDef other = ReadMod(file);
                if (other != null && !ZNames.Same(other.Id, mine.Id) && string.Equals(other.Name, mine.Name, StringComparison.OrdinalIgnoreCase))
                    found.Add(Path.GetFileName(file));
            }

            return found;
        }

        private static ZModDef ReadMod(string file)
        {
            try
            {
                using (FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry entry = zip.GetEntry(ZModDef.ManifestFile);
                    if (entry == null)
                        return null;
                    using (StreamReader reader = new StreamReader(entry.Open()))
                        return ZModDef.FromJson(reader.ReadToEnd());
                }
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException || error is FormatException || error is UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static void AddFile(ZipArchive zip, string entry, string path, List<string> done)
        {
            if (!ZModDef.IsAllowedEntry(entry))
            {
                done.Add(ZText.Pick("Left out of the mod, because mods cannot hold it: ", "Modun içine konmadı, çünkü mod bunu taşıyamaz: ") + entry);
                return;
            }

            Add(zip, entry, File.ReadAllBytes(path));
        }

        private static void Add(ZipArchive zip, string entry, byte[] bytes)
        {
            using (Stream stream = zip.CreateEntry(entry, System.IO.Compression.CompressionLevel.Optimal).Open())
                stream.Write(bytes, 0, bytes.Length);
        }
    }
}
