using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Paths;
using MapGeneration;
using Newtonsoft.Json;
using ProjectMER.Features;
using ProjectMER.Features.Objects;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext
{
    public sealed class ZMod
    {
        internal ZMod(ZModDef definition, string source)
        {
            Definition = definition;
            Source = source;
        }

        public ZModDef Definition { get; }
        public string Id => Definition.Id;

        public string Source { get; }

        public string Folder { get; internal set; }

        public bool Enabled { get; internal set; }

        internal bool Refused { get; set; }

        public List<string> Problems { get; } = new List<string>();

        public List<string> LoadedMaps { get; } = new List<string>();

        internal List<SchematicObject> Spawned { get; } = new List<SchematicObject>();
        internal string Stamp { get; set; }

        public IEnumerable<ZProject> Projects => ZNextgen.Projects.Where(x => ZNames.Same(x.Mod, Id));

        public List<string> Powers()
        {
            SortedSet<string> powers = new SortedSet<string>(StringComparer.Ordinal);
            foreach (ZBundle bundle in Bundles())
            {
                IEnumerable<ZBlockDef> blocks = bundle.Scripts.SelectMany(x => x.Triggers.SelectMany(t => t.Blocks).Concat(x.Functions.SelectMany(f => f.Blocks)))
                    .Concat(bundle.Functions.SelectMany(f => f.Blocks));
                foreach (ZBlockDef block in Flatten(blocks))
                {
                    string guard = ZRegistry.Catalog.FindAction(block.Type)?.Guard;
                    if (!string.IsNullOrEmpty(guard))
                        powers.Add(guard);
                }
            }

            if (ClassicRunsCommands())
                powers.Add("command");

            return powers.ToList();
        }

        private static readonly Regex ClassicCommand = new Regex("\"CommandContext\"\\s*:\\s*(\"[^\"]|\\{)", RegexOptions.CultureInvariant);
        private static readonly Regex LuaCommand = new Regex("\\.\\s*command\\s*\\(", RegexOptions.CultureInvariant);

        private bool ClassicRunsCommands()
        {
            string schematics = Folder == null ? null : Path.Combine(Folder, ZModDef.SchematicsFolder);
            if (schematics == null || !Directory.Exists(schematics))
                return false;

            foreach (string file in Directory.GetFiles(schematics, "*.json", SearchOption.AllDirectories))
            {
                try
                {
                    string text = File.ReadAllText(file);
                    if (ClassicCommand.IsMatch(text) || text.Contains("\"InlineScript\"") && LuaCommand.IsMatch(text))
                        return true;
                }
                catch (IOException)
                {
                }
            }

            return false;
        }

        private static IEnumerable<ZBlockDef> Flatten(IEnumerable<ZBlockDef> blocks)
        {
            foreach (ZBlockDef block in blocks)
            {
                if (block == null)
                    continue;
                yield return block;
                foreach (ZBlockDef inner in Flatten(block.Body.Concat(block.Else)))
                    yield return inner;
            }
        }

        private IEnumerable<ZBundle> Bundles()
        {
            if (Folder == null || !Directory.Exists(Folder))
                yield break;

            IEnumerable<string> files = Files(Path.Combine(Folder, ZModDef.PackagesFolder), "*.json")
                .Concat(Directory.Exists(Path.Combine(Folder, ZModDef.SchematicsFolder))
                    ? Directory.GetFiles(Path.Combine(Folder, ZModDef.SchematicsFolder), "*" + ZBundle.SchematicSuffix, SearchOption.AllDirectories)
                    : new string[0]);
            foreach (string file in files)
            {
                ZBundle bundle;
                try
                {
                    bundle = ZBundle.FromJson(File.ReadAllText(file));
                }
                catch (Exception)
                {
                    continue;
                }

                yield return bundle;
            }
        }

        internal static string[] Files(string folder, string pattern)
        {
            return Directory.Exists(folder) ? Directory.GetFiles(folder, pattern).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray() : new string[0];
        }
    }

    public static class ZMods
    {
        private const float Settle = 1.5f;
        private const float MapDelay = 0.5f;

        private sealed class State
        {
            public List<string> Disabled { get; set; } = new List<string>();

            public Dictionary<string, string> Sources { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            public Dictionary<string, Dictionary<string, string>> Installed { get; set; } = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        }

        private static readonly List<ZMod> Loaded = new List<ZMod>();
        private static readonly Dictionary<string, (string Stamp, string Message)> Broken = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
        private static State _state = new State();
        private static FileSystemWatcher _watcher;
        private static int _changes;
        private static int _seen;
        private static float _rescanAt;
        private static bool _freed;

        public static IReadOnlyList<ZMod> All => Loaded;

        public static IEnumerable<KeyValuePair<string, string>> Unreadable => Broken.Select(x => new KeyValuePair<string, string>(Path.GetFileName(x.Key), x.Value.Message));

        public static ZMod Find(string id) => Loaded.FirstOrDefault(x => ZNames.Same(x.Id, id)) ?? Loaded.FirstOrDefault(x => ZNames.Same(x.Definition.Name, id));

        private static string StateFile => Path.Combine(ZPaths.ModData, "state.json");

        internal static void LoadAll()
        {
            if (!ZNextgen.Settings.ModsEnabled)
                return;

            ReadState();
            List<string> sources = Sources().ToList();
            UninstallGone(sources);
            foreach (string source in sources)
                Add(source);
            _freed = false;
            SaveState();
            Watch();
        }

        private static void UninstallGone(List<string> sources)
        {
            HashSet<string> present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string source in sources)
            {
                string id;
                try
                {
                    id = ReadManifest(source).Id;
                }
                catch (Exception)
                {
                    _state.Sources.TryGetValue(Path.GetFileName(source), out id);
                }

                if (id != null)
                    present.Add(id);
            }

            foreach (string id in _state.Installed.Keys.Where(x => !present.Contains(x)).ToList())
                Uninstall(id);
        }

        internal static void UnloadAll()
        {
            _watcher?.Dispose();
            _watcher = null;
            foreach (ZMod mod in Loaded.ToArray())
                Stop(mod);
            Loaded.Clear();
            Broken.Clear();
            _rescanAt = 0f;
        }

        private static IEnumerable<string> Sources()
        {
            IEnumerable<string> folders = Directory.GetDirectories(ZPaths.Mods).Where(x => File.Exists(Path.Combine(x, ZModDef.ManifestFile)));
            IEnumerable<string> files = Directory.GetFiles(ZPaths.Mods, "*" + ZModDef.Extension);
            return folders.Concat(files).Where(x => !Path.GetFileName(x).StartsWith(".", StringComparison.Ordinal) && !Path.GetFileName(x).StartsWith("_", StringComparison.Ordinal))
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string StampOf(string source)
        {
            if (File.Exists(source))
            {
                FileInfo file = new FileInfo(source);
                return file.Length + ":" + file.LastWriteTimeUtc.Ticks;
            }

            string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
            long latest = files.Length == 0 ? 0 : files.Max(x => File.GetLastWriteTimeUtc(x).Ticks);
            return files.Length + ":" + latest + ":" + files.Sum(x => new FileInfo(x).Length);
        }

        private static ZMod Add(string source)
        {
            string stamp = null;
            try
            {
                stamp = StampOf(source);
                ZModDef definition = ReadManifest(source);
                string file = Path.GetFileName(source);
                if (_state.Sources.TryGetValue(file, out string old) && !ZNames.Same(old, definition.Id) && Loaded.All(x => !ZNames.Same(x.Id, old)))
                    Uninstall(old);
                _state.Sources[file] = definition.Id;
                if (Loaded.FirstOrDefault(x => ZNames.Same(x.Id, definition.Id)) is ZMod twin)
                {
                    Complain(source, stamp, ZText.Pick(ZText.F("Two mods have the id '{0}'. Only {1} is used.", definition.Id, Path.GetFileName(twin.Source)),
                        ZText.FTr("İki modun kimliği '{0}'. Sadece {1} kullanılıyor.", definition.Id, Path.GetFileName(twin.Source))));
                    return null;
                }

                ZMod mod = new ZMod(definition, source) { Stamp = stamp };
                mod.Enabled = !_state.Disabled.Any(x => ZNames.Same(x, definition.Id)) && !ZNextgen.Settings.DisabledMods.Any(x => ZNames.Same(x, definition.Id));
                mod.Folder = Open(mod);
                Loaded.Add(mod);
                Broken.Remove(source);
                if (mod.Enabled)
                    Activate(mod);
                return mod;
            }
            catch (Exception error)
            {
                Complain(source, stamp, ZText.Pick("The mod cannot be loaded: ", "Mod yüklenemiyor: ") + error.Message);
                return null;
            }
        }

        private static void Complain(string source, string stamp, string message)
        {
            if (Broken.TryGetValue(source, out (string Stamp, string Message) before) && before.Stamp == stamp)
                return;
            Broken[source] = (stamp, message);
            ZLog.Warn(Path.GetFileName(source) + ": " + message);
        }

        private static ZModDef ReadManifest(string source)
        {
            if (Directory.Exists(source))
                return ZModDef.FromJson(File.ReadAllText(Path.Combine(source, ZModDef.ManifestFile)));

            using (FileStream stream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                ZipArchiveEntry entry = zip.Entries.FirstOrDefault(x => x.FullName == ZModDef.ManifestFile);
                if (entry == null)
                    throw new FormatException(ZText.Pick("There is no mod.json in it.", "İçinde mod.json yok."));
                if (entry.Length > 1024 * 1024)
                    throw new FormatException("mod.json is too large.");
                using (StreamReader reader = new StreamReader(entry.Open()))
                    return ZModDef.FromJson(reader.ReadToEnd());
            }
        }

        private static string Open(ZMod mod)
        {
            if (Directory.Exists(mod.Source))
                return mod.Source;

            string target = Path.Combine(ZPaths.ModData, mod.Id);
            string marker = Path.Combine(target, ".stamp");
            if (File.Exists(marker) && File.ReadAllText(marker) == mod.Stamp)
                return target;

            if (Directory.Exists(target))
                Directory.Delete(target, true);
            Directory.CreateDirectory(target);

            long total = 0;
            int count = 0;
            using (FileStream stream = new FileStream(mod.Source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    if (name.EndsWith("/", StringComparison.Ordinal))
                        continue;
                    if (!ZModDef.IsAllowedEntry(name))
                    {
                        mod.Problems.Add(ZText.Pick("Ignored a file a mod may not hold: ", "Bir modda olamayacak dosya yok sayıldı: ") + name);
                        continue;
                    }

                    if (++count > ZModDef.MaxFiles)
                        throw new InvalidDataException(ZText.Pick("The mod has too many files.", "Modda çok fazla dosya var."));
                    string path = Path.Combine(new[] { target }.Concat(name.Split('/')).ToArray());
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    total += Extract(entry, path);
                    if (total > ZModDef.MaxTotalBytes)
                        throw new InvalidDataException(ZText.Pick("The mod is too large.", "Mod çok büyük."));
                }
            }

            File.WriteAllText(marker, mod.Stamp);
            return target;
        }

        private static long Extract(ZipArchiveEntry entry, string path)
        {
            byte[] buffer = new byte[81920];
            long written = 0;
            using (Stream from = entry.Open())
            using (FileStream to = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                int read;
                while ((read = from.Read(buffer, 0, buffer.Length)) > 0)
                {
                    written += read;
                    if (written > ZModDef.MaxFileBytes)
                        throw new InvalidDataException(entry.FullName + ": " + ZText.Pick("file too large.", "dosya çok büyük."));
                    to.Write(buffer, 0, read);
                }
            }

            return written;
        }

        private static void Activate(ZMod mod)
        {
            Install(mod);
            foreach (string file in ZMod.Files(Path.Combine(mod.Folder, ZModDef.PackagesFolder), "*.json"))
                ZNextgen.LoadPackage(file, mod.Id);
            if (ZNextgen.MapReady)
                Place(mod);
            ZLog.Info(ZText.Pick(ZText.F("Mod '{0}' {1} is on.", mod.Definition.Name, mod.Definition.Version),
                ZText.FTr("'{0}' {1} modu açık.", mod.Definition.Name, mod.Definition.Version)));
            foreach (string problem in mod.Problems)
                ZLog.Warn(mod.Definition.Name + ": " + problem);
        }

        private static void Stop(ZMod mod)
        {
            foreach (ZProject project in mod.Projects.ToArray())
                ZNextgen.StopProject(project);
            foreach (string map in mod.LoadedMaps)
            {
                try
                {
                    MapUtils.UnloadMap(map);
                }
                catch (Exception error)
                {
                    ZLog.Warn(mod.Id + ": " + error.Message);
                }
            }

            mod.LoadedMaps.Clear();
            foreach (SchematicObject schematic in mod.Spawned)
                if (schematic != null)
                    schematic.Destroy();
            mod.Spawned.Clear();
        }

        public static bool SetEnabled(string id, bool enabled)
        {
            ZMod mod = Find(id);
            if (mod == null)
                return false;

            _state.Disabled.RemoveAll(x => ZNames.Same(x, mod.Id));
            if (!enabled)
                _state.Disabled.Add(mod.Id);
            SaveState();
            if (enabled == mod.Enabled)
                return true;

            mod.Enabled = enabled;
            mod.Problems.Clear();
            mod.Refused = false;
            if (enabled)
                Activate(mod);
            else
            {
                Stop(mod);
                Uninstall(mod.Id);
                SaveState();
                ZLog.Info(ZText.Pick(ZText.F("Mod '{0}' is off.", mod.Definition.Name), ZText.FTr("'{0}' modu kapalı.", mod.Definition.Name)));
                RetryRefused();
            }

            return true;
        }

        public static bool Reload(string id)
        {
            ZMod mod = Find(id);
            if (mod == null)
                return false;

            Renew(mod);
            RetryRefused();
            SaveState();
            return true;
        }

        private static void Renew(ZMod mod)
        {
            Stop(mod);
            Loaded.Remove(mod);
            Add(mod.Source);
        }

        private static void RetryRefused()
        {
            if (!_freed)
                return;

            foreach (ZMod mod in Loaded.Where(x => x.Enabled && x.Refused).ToArray())
                Renew(mod);
            _freed = false;
        }

        internal static void Refuse(string id)
        {
            ZMod mod = Find(id);
            if (mod != null)
                mod.Refused = true;
        }

        public static bool OffInConfig(string id) => ZNextgen.Settings.DisabledMods.Any(x => ZNames.Same(x, id));

        private static void Install(ZMod mod)
        {
            _state.Installed.TryGetValue(mod.Id, out Dictionary<string, string> before);
            before = before ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> now = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            List<KeyValuePair<string, string>> plan = new List<KeyValuePair<string, string>>();

            string schematics = Path.Combine(mod.Folder, ZModDef.SchematicsFolder);
            foreach (string folder in Directory.Exists(schematics) ? Directory.GetDirectories(schematics) : new string[0])
            {
                string name = Path.GetFileName(folder);
                if (!ZModDef.IsSafeName(name) || !File.Exists(Path.Combine(folder, name + ".json")))
                {
                    mod.Problems.Add(ZText.Pick(ZText.F("The schematic folder '{0}' has no {0}.json.", name), ZText.FTr("'{0}' schematic klasöründe {0}.json yok.", name)));
                    continue;
                }

                string target = Path.Combine(ProjectMER.ProjectMER.SchematicsDir, name);
                if (Directory.Exists(target) && !Owns(before, target) && !File.Exists(Path.Combine(target, ZModDef.SentMarker)) && !SameFiles(folder, target))
                {
                    mod.Refused |= _state.Installed.Any(x => !ZNames.Same(x.Key, mod.Id) && Owns(x.Value, target));
                    mod.Problems.Add(ZText.Pick(ZText.F("A schematic called '{0}' is on the server already and was not installed by this mod. It is kept, the mod's one is not used.", name),
                        ZText.FTr("Sunucuda zaten '{0}' adında, bu modun kurmadığı bir schematic var. O korunuyor, modunki kullanılmıyor.", name)));
                    continue;
                }

                foreach (string file in ZMod.Files(folder, "*"))
                    plan.Add(new KeyValuePair<string, string>(Path.Combine(target, Path.GetFileName(file)), file));
            }

            foreach (string file in ZMod.Files(Path.Combine(mod.Folder, ZModDef.MapsFolder), "*"))
                plan.Add(new KeyValuePair<string, string>(Path.Combine(ProjectMER.ProjectMER.MapsDir, Path.GetFileName(file)), file));

            string audio = ZAMERT.ZAMERTPlugin.Singleton?.Config?.AudioFolderPath;
            foreach (string file in ZMod.Files(Path.Combine(mod.Folder, ZModDef.AudioFolder), "*.ogg"))
            {
                if (string.IsNullOrEmpty(audio))
                    break;
                plan.Add(new KeyValuePair<string, string>(Path.Combine(audio, Path.GetFileName(file)), file));
            }

            foreach (KeyValuePair<string, string> pair in plan)
                InstallFile(mod, pair.Value, pair.Key, before, now);

            foreach (KeyValuePair<string, string> old in before.Where(x => !now.ContainsKey(x.Key)))
                Remove(mod.Id, old.Key, old.Value);
            _state.Installed[mod.Id] = now;
            SaveState();
        }

        private static void InstallFile(ZMod mod, string source, string target, Dictionary<string, string> before, Dictionary<string, string> now)
        {
            try
            {
                string hash = Hash(source);
                string owner = _state.Installed.FirstOrDefault(x => !ZNames.Same(x.Key, mod.Id) && x.Value.ContainsKey(target)).Key;
                if (owner != null)
                {
                    if (File.Exists(target) && Hash(target) == hash)
                    {
                        now[target] = hash;
                        return;
                    }

                    if (before.ContainsKey(target) && File.Exists(target))
                        now[target] = Hash(target);
                    mod.Refused = true;
                    mod.Problems.Add(ZText.Pick(ZText.F("'{0}' belongs to the mod {1} already.", Path.GetFileName(target), owner),
                        ZText.FTr("'{0}' zaten {1} modunun.", Path.GetFileName(target), owner)));
                    return;
                }

                if (File.Exists(target))
                {
                    string current = Hash(target);
                    bool mine = before.TryGetValue(target, out string recorded);
                    if (current == hash)
                    {
                        if (mine || File.Exists(Path.Combine(Path.GetDirectoryName(target), ZModDef.SentMarker)))
                            now[target] = hash;
                        return;
                    }

                    if (mine && recorded != current)
                    {
                        now[target] = recorded;
                        mod.Problems.Add(ZText.Pick(ZText.F("'{0}' was changed on the server, so it is kept.", target),
                            ZText.FTr("'{0}' sunucuda değiştirilmiş, bu yüzden korunuyor.", target)));
                        return;
                    }

                    if (!mine && !File.Exists(Path.Combine(Path.GetDirectoryName(target), ZModDef.SentMarker)))
                    {
                        mod.Problems.Add(ZText.Pick(ZText.F("'{0}' was not installed by this mod, so it is kept.", target),
                            ZText.FTr("'{0}' bu modun kurduğu bir dosya değil, korunuyor.", target)));
                        return;
                    }
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(source, target, true);
                now[target] = hash;
                if (target.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                    RenewSound(Path.GetFileName(target));
            }
            catch (Exception error)
            {
                mod.Problems.Add("'" + Path.GetFileName(target) + "': " + error.Message);
            }
        }

        private static void RenewSound(string clip)
        {
            try
            {
                ZAMERT.ZamertAudio.Reload(clip);
            }
            catch (Exception)
            {
            }
        }

        private static void Uninstall(string id)
        {
            if (!_state.Installed.TryGetValue(id, out Dictionary<string, string> files))
                return;

            foreach (KeyValuePair<string, string> pair in files)
                Remove(id, pair.Key, pair.Value);
            _state.Installed.Remove(id);
            _freed = true;

            string cache = Path.Combine(ZPaths.ModData, id);
            if (Directory.Exists(cache) && Loaded.All(x => !ZNames.Same(x.Id, id)))
                Directory.Delete(cache, true);
        }

        private static void Remove(string id, string path, string hash)
        {
            try
            {
                if (!File.Exists(path) || _state.Installed.Any(x => !ZNames.Same(x.Key, id) && x.Value.ContainsKey(path)))
                    return;
                if (Hash(path) != hash)
                {
                    ZLog.Warn(id + ": " + ZText.Pick(ZText.F("'{0}' was changed on the server, so it is kept.", path),
                        ZText.FTr("'{0}' sunucuda değiştirilmiş, silinmedi.", path)));
                    return;
                }

                File.Delete(path);
                string folder = Path.GetDirectoryName(path);
                if (folder != null && IsInside(folder, ProjectMER.ProjectMER.SchematicsDir) && !Directory.EnumerateFileSystemEntries(folder).Any())
                    Directory.Delete(folder);
            }
            catch (Exception error)
            {
                ZLog.Warn(id + ": " + path + ": " + error.Message);
            }
        }

        private static bool Owns(Dictionary<string, string> files, string folder) => files.Keys.Any(x => IsInside(x, folder));

        private static bool IsInside(string path, string folder)
        {
            string root = Path.GetFullPath(folder).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            return Path.GetFullPath(path).StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        private static bool SameFiles(string from, string to)
        {
            return ZMod.Files(from, "*").All(x => File.Exists(Path.Combine(to, Path.GetFileName(x))) && Hash(x) == Hash(Path.Combine(to, Path.GetFileName(x))));
        }

        private static string Hash(string file)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
        }

        private static void ReadState()
        {
            _state = new State();
            try
            {
                if (File.Exists(StateFile))
                {
                    State read = JsonConvert.DeserializeObject<State>(File.ReadAllText(StateFile));
                    if (read != null)
                    {
                        _state.Disabled = read.Disabled ?? new List<string>();
                        foreach (KeyValuePair<string, string> pair in read.Sources ?? new Dictionary<string, string>())
                            _state.Sources[pair.Key] = pair.Value;
                        foreach (KeyValuePair<string, Dictionary<string, string>> pair in read.Installed ?? new Dictionary<string, Dictionary<string, string>>())
                            _state.Installed[pair.Key] = new Dictionary<string, string>(pair.Value, StringComparer.OrdinalIgnoreCase);
                    }
                }
            }
            catch (Exception error)
            {
                ZLog.Error(ZText.Pick("The record of installed mods cannot be read, mod files already on the server are treated as yours: ",
                    "Kurulu mod kaydı okunamıyor, sunucudaki mod dosyaları senin sayılacak: ") + StateFile + ": " + error.Message);
            }
        }

        private static void SaveState()
        {
            try
            {
                ZPaths.WriteSafely(StateFile, JsonConvert.SerializeObject(_state, Formatting.Indented));
            }
            catch (Exception error)
            {
                ZLog.Error(error.Message);
            }
        }

        internal static void RoundReady()
        {
            foreach (ZMod mod in Loaded)
            {
                mod.LoadedMaps.Clear();
                mod.Spawned.Clear();
            }

            ZNextgen.Later(MapDelay, () =>
            {
                foreach (ZMod mod in Loaded.Where(x => x.Enabled).ToArray())
                    Place(mod);
            });
        }

        internal static void RoundOver()
        {
            foreach (ZMod mod in Loaded)
            {
                mod.LoadedMaps.Clear();
                mod.Spawned.Clear();
            }
        }

        private static void Place(ZMod mod)
        {
            foreach (ZModMapDef map in mod.Definition.Maps)
            {
                if (string.IsNullOrEmpty(map.Name) || MapUtils.LoadedMaps.ContainsKey(map.Name) || !Roll(map.Chance))
                    continue;
                try
                {
                    MapUtils.LoadMap(map.Name);
                    mod.LoadedMaps.Add(map.Name);
                }
                catch (Exception error)
                {
                    ZLog.Warn(mod.Definition.Name + ": " + ZText.Pick(ZText.F("the map '{0}' cannot be loaded: ", map.Name),
                        ZText.FTr("'{0}' haritası yüklenemiyor: ", map.Name)) + error.Message);
                }
            }

            foreach (ZModSpawnDef spawn in mod.Definition.Spawns)
            {
                if (string.IsNullOrEmpty(spawn.Schematic) || !Roll(spawn.Chance))
                    continue;
                Room room = ZPlaces.FindRoom(spawn.Room);
                if (room == null)
                {
                    ZLog.Warn(mod.Definition.Name + ": " + ZText.Pick(ZText.F("there is no room '{0}' on this map for {1}.", spawn.Room, spawn.Schematic),
                        ZText.FTr("bu haritada {0} için '{1}' odası yok.", spawn.Schematic, spawn.Room)));
                    continue;
                }

                try
                {
                    Vector3 position = room.Transform.TransformPoint(ZPlaces.ToVector(spawn.Position));
                    Quaternion rotation = room.Rotation * Quaternion.Euler(ZPlaces.ToVector(spawn.Rotation));
                    Vector3 scale = spawn.Scale == null ? Vector3.one : ZPlaces.ToVector(spawn.Scale);
                    SchematicObject schematic = ObjectSpawner.SpawnSchematic(spawn.Schematic, position, rotation, scale);
                    if (schematic == null)
                        ZLog.Warn(mod.Definition.Name + ": " + ZText.Pick(ZText.F("the schematic '{0}' could not be spawned.", spawn.Schematic),
                            ZText.FTr("'{0}' schematic'i oluşturulamadı.", spawn.Schematic)));
                    else
                        mod.Spawned.Add(schematic);
                }
                catch (Exception error)
                {
                    ZLog.Warn(mod.Definition.Name + ": " + spawn.Schematic + ": " + error.Message);
                }
            }
        }

        private static bool Roll(float chance) => chance >= 100f || Random.Range(0f, 100f) < chance;

        private static void Watch()
        {
            if (!ZNextgen.Settings.HotReload)
                return;

            try
            {
                _watcher = new FileSystemWatcher(ZPaths.Mods) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size };
                FileSystemEventHandler changed = (_, __) => System.Threading.Interlocked.Increment(ref _changes);
                _watcher.Changed += changed;
                _watcher.Created += changed;
                _watcher.Deleted += changed;
                _watcher.Renamed += (_, __) => System.Threading.Interlocked.Increment(ref _changes);
                _watcher.EnableRaisingEvents = true;
            }
            catch (Exception error)
            {
                ZLog.Warn(error.Message);
            }
        }

        internal static void Tick()
        {
            int changes = System.Threading.Volatile.Read(ref _changes);
            if (changes != _seen)
            {
                _seen = changes;
                _rescanAt = Time.unscaledTime + Settle;
            }

            if (_rescanAt <= 0f || Time.unscaledTime < _rescanAt)
                return;
            _rescanAt = 0f;
            Rescan();
        }

        public static void Rescan()
        {
            if (!ZNextgen.Settings.ModsEnabled)
                return;

            List<string> sources = Sources().ToList();
            foreach (string removed in Broken.Keys.Where(x => !sources.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList())
                Broken.Remove(removed);
            foreach (ZMod gone in Loaded.Where(x => !sources.Contains(x.Source, StringComparer.OrdinalIgnoreCase)).ToArray())
            {
                Stop(gone);
                Loaded.Remove(gone);
                Uninstall(gone.Id);
                _state.Sources.Remove(Path.GetFileName(gone.Source));
                ZLog.Info(ZText.Pick(ZText.F("Mod '{0}' was removed.", gone.Definition.Name), ZText.FTr("'{0}' modu kaldırıldı.", gone.Definition.Name)));
            }

            foreach (string source in sources)
            {
                ZMod existing = Loaded.FirstOrDefault(x => ZNames.Same(x.Source, source));
                if (existing == null)
                {
                    Add(source);
                    continue;
                }

                string stamp;
                try
                {
                    stamp = StampOf(source);
                }
                catch (IOException)
                {
                    continue;
                }

                if (stamp == existing.Stamp)
                    continue;

                try
                {
                    ReadManifest(source);
                }
                catch (Exception error)
                {
                    Complain(source, stamp, error.Message);
                    continue;
                }

                Renew(existing);
            }

            RetryRefused();
            SaveState();
        }
    }
}
