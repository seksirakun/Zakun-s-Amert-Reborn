using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using LabApi.Events.Handlers;
using Mirror;
using MER.Features.Objects;
using UnityEngine;

namespace ZamertNext
{
    public sealed class ZSettings
    {
        [Description("Turns ZAMERT Nextgen on or off. The classic components keep working either way.")]
        public bool Enabled { get; set; } = true;

        [Description("Language of messages: en (English), tr, ru, zh, ko, or auto to follow the computer.")]
        public string Language { get; set; } = "en";

        [Description("Reload packages and schematic logic when their files change.")]
        public bool HotReload { get; set; } = true;

        [Description("Blocks one script may run in a single frame before it gives the frame back.")]
        public int MaxBlocksPerFrame { get; set; } = 2000;

        [Description("Lets scripts run server commands. Turn it off if you install packages you do not trust.")]
        public bool AllowServerCommands { get; set; } = true;

        [Description("Lets scripts kick, ban and mute players.")]
        public bool AllowModeration { get; set; } = true;

        [Description("Lets scripts send web requests, for example to a Discord webhook.")]
        public bool AllowWebRequests { get; set; } = false;

        [Description("Seconds between refreshes of HUD texts.")]
        public float HudRefreshSeconds { get; set; } = 0.5f;

        [Description("Adds the technical part of an error to the console message.")]
        public bool ShowDetails { get; set; } = false;

        [Description("Packages that stay off.")]
        public List<string> DisabledPackages { get; set; } = new List<string>();

        [Description("Loads mods (map and logic in one file) from LabAPI/configs/ZAMERT/Mods.")]
        public bool ModsEnabled { get; set; } = true;

        [Description("Ids of mods that stay off.")]
        public List<string> DisabledMods { get; set; } = new List<string>();
    }

    public static class ZNextgen
    {
        private sealed class CachedProgram
        {
            public DateTime Written;
            public ZProgram Program;
        }

        private static readonly List<ZProject> Loaded = new List<ZProject>();
        private static readonly Dictionary<string, CachedProgram> Programs = new Dictionary<string, CachedProgram>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> ChangedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly object ChangedLock = new object();
        private static readonly Dictionary<string, DateTime> OwnWrites = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<FileSystemWatcher> Watchers = new List<FileSystemWatcher>();
        private static readonly List<KeyValuePair<float, Action>> Delayed = new List<KeyValuePair<float, Action>>();
        private static float _reloadAt;
        private static bool _mapReady;

        public static bool Active { get; private set; }

        public static ZSettings Settings { get; private set; } = new ZSettings();

        public static IReadOnlyList<ZProject> Projects => Loaded;

        internal static IReadOnlyList<ZFeature> Features { get; private set; } = new List<ZFeature>();

        public static bool Tracing { get; set; }

        public static bool MapReady => _mapReady;

        public static event Action<ZProject> ProjectStarted;

        public static event Action<ZProject> ProjectStopping;

        public static T Feature<T>() where T : ZFeature => Features.OfType<T>().FirstOrDefault();

        internal static void Enable(ZSettings settings)
        {
            Settings = settings ?? new ZSettings();
            if (!Settings.Enabled || Active)
                return;

            LoadTranslations();
            ZText.Language = LanguageOf(Settings.Language);
            ZPaths.Create();
            ZRegistry.Build();
            Features = typeof(ZNextgen).Assembly.GetTypes()
                .Where(x => !x.IsAbstract && typeof(ZFeature).IsAssignableFrom(x) && x.GetConstructor(Type.EmptyTypes) != null)
                .Select(x => (ZFeature)Activator.CreateInstance(x))
                .OrderBy(x => x.Order).ThenBy(x => x.GetType().Name, StringComparer.Ordinal)
                .ToList();

            Active = true;
            foreach (ZFeature feature in Features)
                Protect(feature.Enable, feature);

            StaticUnityMethods.OnUpdate += Tick;
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundRestarted += OnRoundRestarted;
            ServerEvents.Shutdown += ZStorage.Flush;

            WriteCatalog();
            LoadPackages();
            ZMods.LoadAll();
            Watch();
        }

        internal static void Disable()
        {
            if (!Active)
                return;

            StaticUnityMethods.OnUpdate -= Tick;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            ServerEvents.Shutdown -= ZStorage.Flush;
            foreach (FileSystemWatcher watcher in Watchers)
                watcher.Dispose();
            Watchers.Clear();

            ZMods.UnloadAll();
            foreach (ZProject project in Loaded.ToArray())
                Stop(project);
            Loaded.Clear();
            ZScheduler.Clear();
            ZamertNext.Features.ZGamePatches.Remove();
            foreach (ZFeature feature in Features.Reverse())
                Protect(feature.Disable, feature);
            Features = new List<ZFeature>();
            Programs.Clear();
            Delayed.Clear();
            ZNavigation.Clear();
            ZStorage.Close();
            ZVariables.ResetServer();
            Tracing = false;
            _mapReady = false;
            Active = false;
        }

        private static ZLanguage LanguageOf(string language)
        {
            string code = (language ?? string.Empty).Trim().ToLowerInvariant();
            if (code == "auto")
                code = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
            switch (code)
            {
                case "tr": return ZLanguage.Tr;
                case "ru": return ZLanguage.Ru;
                case "zh": return ZLanguage.Zh;
                case "ko": return ZLanguage.Ko;
                default: return ZLanguage.En;
            }
        }

        private static void LoadTranslations()
        {
            foreach (ZLanguage language in new[] { ZLanguage.Ru, ZLanguage.Zh, ZLanguage.Ko })
            {
                using (Stream stream = typeof(ZNextgen).Assembly.GetManifestResourceStream("ZAMERT.Lang." + language.ToString().ToLowerInvariant() + ".json"))
                {
                    if (stream == null)
                        continue;
                    using (StreamReader reader = new StreamReader(stream))
                        ZTranslations.Load(language, reader.ReadToEnd());
                }
            }
        }

        internal static bool IsAllowed(string guard)
        {
            switch (guard)
            {
                case null:
                case "": return true;
                case "command": return Settings.AllowServerCommands;
                case "moderation": return Settings.AllowModeration;
                case "web": return Settings.AllowWebRequests;
                default: return true;
            }
        }

        private static void Protect(Action action, ZFeature feature)
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = feature.GetType().Name }, error);
            }
        }

        public static void Later(float seconds, Action action)
        {
            Delayed.Add(new KeyValuePair<float, Action>(Time.time + seconds, action));
        }

        private static void Tick()
        {
            if (!Active || !NetworkServer.active)
                return;

            for (int i = 0; i < Delayed.Count; i++)
            {
                if (Delayed[i].Key > Time.time)
                    continue;
                Action action = Delayed[i].Value;
                Delayed.RemoveAt(i--);
                try
                {
                    action();
                }
                catch (Exception error)
                {
                    ZLog.Problem(null, null, error);
                }
            }

            foreach (ZFeature feature in Features)
                Protect(feature.Tick, feature);
            ZScheduler.Tick();
            ZStorage.Tick();
            ReloadChanged();
            ZMods.Tick();
        }

        private static void OnWaitingForPlayers()
        {
            _mapReady = true;
            foreach (ZFeature feature in Features)
                Protect(feature.RoundReady, feature);
            ZMods.RoundReady();
            foreach (ZProject project in Loaded.ToArray())
                if (project.IsPackage)
                    RaiseStarted(project);
        }

        private static void OnRoundRestarted()
        {
            _mapReady = false;
            ZScheduler.Clear();
            ZNavigation.Clear();
            ZMods.RoundOver();
            foreach (ZProject project in Loaded.ToArray())
                Stop(project);
            Loaded.RemoveAll(x => !x.IsPackage);
            foreach (ZFeature feature in Features)
                Protect(feature.RoundOver, feature);
            Delayed.Clear();
            ZVariables.ResetServer();
            ZStorage.Flush();

            foreach (ZProject project in Loaded)
                Start(project);
        }

        private static void Start(ZProject project)
        {
            project.Start();
            ProjectStarted?.Invoke(project);
        }

        private static void Stop(ZProject project)
        {
            if (!project.Running)
                return;
            ProjectStopping?.Invoke(project);
            project.Stop();
        }

        private static void RaiseStarted(ZProject project)
        {
            if (project.Running)
                ZProjectStartedEvent.Instance?.Fire(x => x.Project == project);
        }

        private static ZProgram Compile(string file)
        {
            DateTime written = File.GetLastWriteTimeUtc(file);
            if (Programs.TryGetValue(file, out CachedProgram cached) && cached.Written == written)
                return cached.Program;

            ZBundle bundle;
            try
            {
                bundle = ZBundle.FromJson(File.ReadAllText(file));
            }
            catch (Exception error)
            {
                ZLog.Error(ZText.Pick("Cannot read ", "Okunamadı: ") + file + ": " + error.Message);
                return null;
            }

            if (string.IsNullOrEmpty(bundle.Name))
                bundle.Name = Path.GetFileNameWithoutExtension(file);
            ZProgram program = ZCompiler.Compile(ZRegistry.Catalog, bundle, ZKnownNames.From(Loaded.Select(x => x.Bundle)));
            ZLog.Forget(bundle.Name);
            ZLog.Compile(program, file);
            Programs[file] = new CachedProgram { Written = written, Program = program };
            return program;
        }

        public static int LoadPackages()
        {
            foreach (ZProject project in Loaded.Where(x => x.IsPackage && x.Mod == null).ToArray())
                Unload(project);

            foreach (string file in Directory.GetFiles(ZPaths.Packages, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                LoadPackage(file);
            return Loaded.Count(x => x.IsPackage);
        }

        internal static ZProject LoadPackage(string file, string mod = null)
        {
            ZProgram program = Compile(file);
            if (program == null || Settings.DisabledPackages.Any(x => ZNames.Same(x, program.Bundle.Name)))
                return null;

            if (Loaded.FirstOrDefault(x => x.IsPackage && ZNames.Same(x.Name, program.Bundle.Name)) is ZProject twin)
            {
                if (mod != null && twin.Mod != null && !ZNames.Same(twin.Mod, mod))
                    ZMods.Refuse(mod);
                ZLog.Warn(ZText.Pick(ZText.F("Two packages are called '{0}'. Only the first is used: ", twin.Name),
                    ZText.FTr("'{0}' adında iki paket var. Sadece ilki kullanılıyor: ", twin.Name)) + twin.SourceFile);
                return null;
            }

            ZProject project = new ZProject(program, null) { SourceFile = file, Mod = mod };
            Loaded.Add(project);
            Start(project);
            ZLog.Info(ZText.Pick(ZText.F("Package '{0}' is running ({1} events).", project.Name, project.Scripts.Sum(x => x.Triggers.Count)),
                ZText.FTr("'{0}' paketi çalışıyor ({1} olay).", project.Name, project.Scripts.Sum(x => x.Triggers.Count))));
            if (_mapReady)
                Later(0f, () => RaiseStarted(project));
            return project;
        }

        public static ZProject StartProject(ZBundle bundle, SchematicObject schematic = null)
        {
            if (!Active)
                throw new InvalidOperationException("ZAMERT Nextgen is not running.");
            ZProgram program = ZCompiler.Compile(ZRegistry.Catalog, bundle, ZKnownNames.From(Loaded.Select(x => x.Bundle)));
            ZLog.Compile(program, null);
            ZProject project = new ZProject(program, schematic);
            Loaded.Add(project);
            Start(project);
            if (_mapReady)
                RaiseStarted(project);
            return project;
        }

        public static void StopProject(ZProject project)
        {
            if (project != null)
                Unload(project);
        }

        private static void Unload(ZProject project)
        {
            Stop(project);
            Loaded.Remove(project);
        }

        internal static void OnSchematicSpawned(SchematicObject schematic)
        {
            ZNavigation.Invalidate();
            if (!Active || schematic == null || string.IsNullOrEmpty(schematic.DirectoryPath))
                return;

            string file = Path.Combine(schematic.DirectoryPath, schematic.Name + ZBundle.SchematicSuffix);
            if (File.Exists(file))
                LoadSchematic(schematic, file);
        }

        private static void LoadSchematic(SchematicObject schematic, string file)
        {
            ZProgram program = Compile(file);
            if (program == null)
                return;

            ZProject project = new ZProject(program, schematic) { SourceFile = file };
            Loaded.Add(project);
            Start(project);

            Later(0f, () =>
            {
                if (schematic != null)
                    RaiseStarted(project);
            });
        }

        internal static void OnSchematicDestroyed(SchematicObject schematic)
        {
            ZNavigation.Invalidate();
            if (!Active)
                return;
            foreach (ZProject project in Loaded.Where(x => ReferenceEquals(x.Schematic, schematic) && !x.IsPackage).ToArray())
                Unload(project);
        }

        public static SchematicObject FindSchematic(string name)
        {
            ZProject project = Loaded.FirstOrDefault(x => x.Schematic != null && ZNames.Same(x.Schematic.Name, name));
            if (project != null)
                return project.Schematic;
            return UnityEngine.Object.FindObjectsByType<SchematicObject>(FindObjectsSortMode.None).FirstOrDefault(x => x != null && ZNames.Same(x.Name, name));
        }

        private static void Watch()
        {
            if (!Settings.HotReload)
                return;

            Watch(ZPaths.Packages, "*.json", false);
            Watch(ZPaths.Settings, "*.json", false);
            if (!string.IsNullOrEmpty(MER.MER.SchematicsDir) && Directory.Exists(MER.MER.SchematicsDir))
                Watch(MER.MER.SchematicsDir, "*" + ZBundle.SchematicSuffix, true);
        }

        private static void Watch(string directory, string filter, bool deep)
        {
            try
            {
                FileSystemWatcher watcher = new FileSystemWatcher(directory, filter)
                {
                    IncludeSubdirectories = deep,
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
                };
                watcher.Changed += (_, change) => Mark(change.FullPath);
                watcher.Created += (_, change) => Mark(change.FullPath);
                watcher.Deleted += (_, change) => Mark(change.FullPath);
                watcher.Renamed += (_, change) =>
                {
                    Mark(change.OldFullPath);
                    Mark(change.FullPath);
                };
                watcher.EnableRaisingEvents = true;
                Watchers.Add(watcher);
            }
            catch (Exception error)
            {
                ZLog.Warn(ZText.Pick("Cannot watch for changes in ", "Değişiklikler izlenemiyor: ") + directory + ": " + error.Message);
            }
        }

        internal static void Wrote(string file) => OwnWrites[file] = File.GetLastWriteTimeUtc(file);

        private static void Mark(string file)
        {
            if (file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
                return;
            lock (ChangedLock)
                ChangedFiles.Add(file);
            _reloadAt = 0f;
        }

        private static void ReloadChanged()
        {
            string[] files;
            lock (ChangedLock)
            {
                if (ChangedFiles.Count == 0)
                    return;

                if (_reloadAt <= 0f)
                {
                    _reloadAt = Time.unscaledTime + 0.7f;
                    return;
                }

                if (Time.unscaledTime < _reloadAt)
                    return;
                files = ChangedFiles.ToArray();
                ChangedFiles.Clear();
                _reloadAt = 0f;
            }

            foreach (string file in files)
            {
                try
                {
                    Reload(file);
                }
                catch (Exception error)
                {
                    ZLog.Problem(null, new ZPlace { Label = file }, error);
                }
            }
        }

        private static void Reload(string file)
        {
            if (OwnWrites.TryGetValue(file, out DateTime own) && File.Exists(file) && File.GetLastWriteTimeUtc(file) == own)
                return;

            if (SameFolder(file, ZPaths.Settings))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                foreach (ZProject project in Loaded.Where(x => ZNames.Same(ZPaths.SafeName(x.Name), name)).ToArray())
                    Reload(project);
                return;
            }

            ZProject[] affected = Loaded.Where(x => string.Equals(x.SourceFile, file, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (!File.Exists(file))
            {
                foreach (ZProject project in affected)
                    Unload(project);
                return;
            }

            if (affected.Length > 0 && Programs.TryGetValue(file, out CachedProgram cached) && cached.Written == File.GetLastWriteTimeUtc(file))
                return;

            if (affected.Length == 0)
            {
                if (SameFolder(file, ZPaths.Packages))
                {
                    LoadPackage(file);
                    return;
                }

                string schematicName = Path.GetFileName(Path.GetDirectoryName(file));
                foreach (SchematicObject schematic in UnityEngine.Object.FindObjectsByType<SchematicObject>(FindObjectsSortMode.None))
                    if (schematic != null && ZNames.Same(schematic.Name, schematicName))
                        LoadSchematic(schematic, file);
                return;
            }

            foreach (ZProject project in affected)
                Reload(project);
        }

        public static bool Reload(ZProject project)
        {
            string file = project.SourceFile;
            SchematicObject schematic = project.Schematic;

            if (file != null && File.Exists(file) && Compile(file) == null)
                return false;

            Unload(project);
            if (file == null || !File.Exists(file))
                return false;

            if (project.IsPackage)
                LoadPackage(file, project.Mod);
            else if (schematic != null)
                LoadSchematic(schematic, file);
            ZLog.Info(ZText.Pick(ZText.F("Reloaded '{0}'.", project.Name), ZText.FTr("'{0}' yeniden yüklendi.", project.Name)));
            return true;
        }

        private static bool SameFolder(string file, string folder)
        {
            return string.Equals(Path.GetFullPath(Path.GetDirectoryName(file) ?? string.Empty).TrimEnd('\\', '/'), Path.GetFullPath(folder).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
        }

        internal static bool WriteCatalog()
        {
            try
            {
                string json = ZRegistry.Catalog.ToJson();
                if (File.Exists(ZPaths.Catalog) && File.ReadAllText(ZPaths.Catalog) == json)
                    return false;
                File.WriteAllText(ZPaths.Catalog, json);
                return true;
            }
            catch (Exception error)
            {
                ZLog.Error(error.Message);
                return false;
            }
        }

        public static void RegisterLibrary(Assembly assembly)
        {
            ZRegistry.Register(assembly);
            if (Active)
                WriteCatalog();
        }
    }
}
