using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using DONT_TOUCH.Scripts.Modifiers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZamertNext.Editor
{
    public static class ZExporter
    {
        private const string Pending = "ZamertNext.ExportAfterModifiers";
        private const string Remembered = "ZamertNext.ShowAfterPlaying";
        private const string PackagesFolder = "ZAMERT-Packages";

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.SetBool(Pending, false);
                    ShowRemembered();
                    return;
                }

                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false))
                    return;

                SessionState.SetBool(Pending, false);
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        Run();
                    }
                    finally
                    {
                        EditorApplication.isPlaying = false;
                    }
                };
            };
        }

        [MenuItem("ZAMERT Nextgen/Export and send to the server _F7", priority = 1)]
        public static void ExportAll()
        {
            ZStudioWindow.FinishTyping();
            GiveIds();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && UnityEngine.Object.FindObjectsOfType<ModifierBase>().Length > 0)
            {
                SessionState.SetBool(Pending, true);
                EditorApplication.isPlaying = true;

                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode)
                        SessionState.SetBool(Pending, false);
                };
                return;
            }

            Run();
        }

        private static void Run()
        {
            try
            {
                List<ZBuiltProject> projects = ZProjectBuilder.Roots().Where(x => x.gameObject.activeInHierarchy).Select(x => ZProjectBuilder.Build(x, true)).ToList();
                ZamertMod mod = ZModExporter.Find();
                List<ZDiagnostic> modProblems = mod == null ? new List<ZDiagnostic>()
                    : ZModExporter.Check(mod, UnityEngine.Object.FindObjectsOfType<Schematic>().Select(x => x.name).ToList());
                List<ZDiagnostic> blocking = projects.SelectMany(x => x.Blocking).Concat(Clashes(projects)).Concat(modProblems.Where(x => x.Severity == ZSeverity.Error)).ToList();
                if (blocking.Count > 0)
                {
                    Refuse(blocking);
                    return;
                }

                ZKnownNames known = ZKnownNames.From(projects.Select(x => x.Bundle));
                List<ZDiagnostic> problems = new List<ZDiagnostic>(modProblems);
                foreach (ZBuiltProject project in projects)
                {
                    problems.AddRange(project.Notes);
                    problems.AddRange(ZProjectBuilder.Locate(project.Root, ZCompiler.Compile(ZCatalogStore.Catalog, ZJson.Copy(project.Bundle), known).Diagnostics.Items));
                }

                List<ZDiagnostic> errors = problems.Where(x => x.Severity == ZSeverity.Error).ToList();
                if (errors.Count > 0 && !Application.isBatchMode && !EditorUtility.DisplayDialog(
                    ZText.Pick("The logic has mistakes", "Mantıkta hatalar var"),
                    Listed(errors) + ZText.Pick("\n\nEvents with a mistake stay off on the server, everything else works.", "\n\nHatalı olaylar sunucuda kapalı kalır, geri kalan her şey çalışır."),
                    ZText.Pick("Export anyway", "Yine de aktar"), ZText.Pick("Let me fix it", "Düzelteyim")))
                {
                    Show(errors[0]);
                    return;
                }

                List<string> done = Export(projects, mod, out string headline);
                foreach (ZDiagnostic problem in problems)
                {
                    if (problem.Severity == ZSeverity.Error)
                        Debug.LogError("ZAMERT: " + problem);
                    else
                        Debug.LogWarning("ZAMERT: " + problem);
                }

                Debug.Log("<b>ZAMERT</b>: " + headline + (done.Count == 0 ? string.Empty : "\n" + string.Join("\n", done)));
                Announce(headline);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("ZAMERT", ZText.Pick("The export stopped: ", "Aktarma durdu: ") + error.Message, "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static string Listed(List<ZDiagnostic> problems)
        {
            return string.Join("\n\n", problems.Take(6).Select(x => "• " + x)) + (problems.Count > 6 ? "\n\n… +" + (problems.Count - 6) : string.Empty);
        }

        private static void Refuse(List<ZDiagnostic> blocking)
        {
            foreach (ZDiagnostic problem in blocking)
                Debug.LogError("ZAMERT: " + problem);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(ZText.Pick("Nothing was exported", "Hiçbir şey aktarılmadı"),
                    Listed(blocking) + ZText.Pick("\n\nFix this first. Nothing on the server has changed.", "\n\nÖnce bunu düzelt. Sunucuda hiçbir şey değişmedi."), "OK");
            }

            Show(blocking[0]);
        }

        private static void Show(ZDiagnostic problem)
        {
            if (EditorApplication.isPlaying)
                SessionState.SetString(Remembered, ZJson.Write(problem.Place ?? new ZPlace(), false));
            else
                ZStudioWindow.ShowProblem(problem);
        }

        private static void ShowRemembered()
        {
            string json = SessionState.GetString(Remembered, string.Empty);
            if (json.Length == 0)
                return;
            SessionState.EraseString(Remembered);
            ZDiagnostic problem = new ZDiagnostic { Severity = ZSeverity.Error, Place = ZJson.Read<ZPlace>(json) };
            EditorApplication.delayCall += () => ZStudioWindow.ShowProblem(problem);
        }

        private static List<ZDiagnostic> Clashes(List<ZBuiltProject> projects)
        {
            List<ZDiagnostic> clashes = new List<ZDiagnostic>();
            void Clash(string name, string en, string tr)
            {
                clashes.Add(new ZDiagnostic { Severity = ZSeverity.Error, Message = new ZText(en, tr), Place = new ZPlace { Label = name } });
            }

            HashSet<string> schematics = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Schematic schematic in UnityEngine.Object.FindObjectsOfType<Schematic>())
            {
                if (ZNames.Same(schematic.name, PackagesFolder))
                    Clash(schematic.name, ZText.F("A schematic cannot be called {0}. Rename it.", PackagesFolder),
                        ZText.FTr("Bir schematic'in adı {0} olamaz. Adını değiştir.", PackagesFolder));
                else if (!schematics.Add(schematic.name))
                    Clash(schematic.name, ZText.F("Two schematics are called '{0}'. One would overwrite the other. Rename one of them.", schematic.name),
                        ZText.FTr("İki schematic'in adı '{0}'. Biri diğerinin üzerine yazar. Birinin adını değiştir.", schematic.name));
            }

            HashSet<string> packages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ZBuiltProject project in projects.Where(x => x.Bundle.IsPackage))
            {
                if (!packages.Add(SafeName(project.Bundle.Name)))
                {
                    Clash(project.Bundle.Name, ZText.F("Two packages are called '{0}' or nearly so. Rename one of them.", project.Bundle.Name),
                        ZText.FTr("İki paketin adı '{0}' (ya da neredeyse aynı). Birinin adını değiştir.", project.Bundle.Name));
                }
            }

            foreach (ZBuiltProject project in projects.Where(x => !x.Bundle.IsPackage && Stores(x.Bundle)))
            {
                ZBuiltProject twin = projects.FirstOrDefault(x => x.Bundle.IsPackage && ZNames.Same(SafeName(x.Bundle.Name), SafeName(project.Bundle.Name)) && Stores(x.Bundle));
                if (twin != null)
                {
                    Clash(project.Bundle.Name, ZText.F("The schematic and the package '{0}' would keep their saved values in the same file. Rename one of them.", twin.Bundle.Name),
                        ZText.FTr("Schematic ile '{0}' paketi kayıtlı değerleri aynı dosyada tutar. Birinin adını değiştir.", twin.Bundle.Name));
                }
            }

            return clashes;
        }

        private static bool Stores(ZBundle bundle)
        {
            return bundle.Settings.Count > 0 || bundle.Variables.Any(x => x.Saved) || bundle.Scripts.Any(x => x.Variables.Any(v => v.Saved));
        }

        internal static string SafeName(string name)
        {
            string safe = new string((name ?? string.Empty).Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == ' ' ? c : '_').ToArray()).Trim();
            return safe.Length == 0 ? "unnamed" : safe;
        }

        private static void Announce(string text)
        {
            if (Application.isBatchMode)
                return;
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<ZStudioWindow>().Cast<EditorWindow>().Concat(new EditorWindow[] { SceneView.lastActiveSceneView }).Where(x => x != null))
                window.ShowNotification(new GUIContent(text), 4d);
        }

        private static List<string> Export(List<ZBuiltProject> projects, ZamertMod mod, out string headline)
        {
            List<string> done = new List<string>();
            Config config = SchematicManager.Config;
            bool zip = !ReferenceEquals(config, null) && config.ZipCompiledSchematics;
            string root = ExportRoot();
            Directory.CreateDirectory(root);
            bool wanted = ZStudioSettings.SendAfterExport;
            bool server = wanted && ZStudioSettings.IsServerConfigs(ZStudioSettings.ServerConfigs);
            bool loose = server && mod == null;

            Schematic[] schematics = UnityEngine.Object.FindObjectsOfType<Schematic>();
            HashSet<Schematic> failed = Compile(schematics, config, zip, done);
            if (schematics.Length > failed.Count)
            {
                try
                {
                    ZAMERT.ZamertCompileAll.CompileEverything();
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    done.Add(ZText.Pick("The classic ZAMERT files could not all be written: ", "Klasik ZAMERT dosyalarının hepsi yazılamadı: ") + error.Message);
                }
            }

            int exported = 0;
            int broken = failed.Count;
            foreach (Schematic schematic in schematics.Where(x => !failed.Contains(x)))
            {
                try
                {
                    done.Add(ExportSchematic(schematic, projects.FirstOrDefault(x => x.Root == schematic.transform), root, loose, zip && mod == null));
                    exported++;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    done.Add(Failed(schematic.name, error));
                    broken++;
                }
            }

            ExportPackages(projects, root, loose, done, out int packages, out int failedPackages);
            broken += failedPackages;

            if (mod != null && broken == 0)
            {
                string configs = ZStudioSettings.IsServerConfigs(ZStudioSettings.ServerConfigs) ? ZStudioSettings.ServerConfigs : null;
                string file = ZModExporter.Build(mod, root, schematics.Select(x => x.name),
                    projects.Where(x => x.Bundle.IsPackage).Select(x => Path.Combine(root, PackagesFolder, SafeName(x.Bundle.Name) + ".json")), configs, done);
                done.Add(ZText.Pick("Mod file: ", "Mod dosyası: ") + file);
                if (server)
                {
                    string sent = ZModExporter.Send(file, ZStudioSettings.ServerConfigs);
                    done.Add(ZText.Pick("Sent the mod to ", "Mod gönderildi: ") + sent);
                    foreach (string other in ZModExporter.Namesakes(sent))
                        done.Add(ZText.Pick(ZText.F("Your server also has {0}, a mod with the same name and another id. If it is an older version of this one, delete it, or both run.", other),
                            ZText.FTr("Sunucunda aynı adda ama başka kimlikli bir mod daha var: {0}. Bu modun eski hali ise sil, yoksa ikisi birden çalışır.", other)));
                    RemoveStale(Path.Combine(ZStudioSettings.ServerConfigs, "ZAMERT", "Packages"), new Dictionary<string, string>(), done);
                }
            }

            if (mod == null && schematics.Any(x => x.GetComponentInParent<ZamertRoomGuide>() != null))
                done.Add(ZText.Pick("A schematic stands under a room guide. It appears in that room by itself only when the scene is a mod (GameObject > ZAMERT Nextgen > Mod).",
                    "Bir schematic oda rehberinin altında duruyor. O odada kendiliğinden belirmesi için sahnenin mod olması gerekir (GameObject > ZAMERT Nextgen > Mod)."));
            string count = (mod == null ? string.Empty : ZText.Pick(ZText.F("mod '{0}' with ", mod.Data.Name), ZText.FTr("'{0}' modu: ", mod.Data.Name)))
                + exported + ZText.Pick(exported == 1 ? " schematic" : " schematics", " schematic") + ", " + packages + ZText.Pick(packages == 1 ? " package" : " packages", " paket");
            headline = broken > 0 ? "✖ " + broken + ZText.Pick(" could not be exported, see the Console.", " tanesi aktarılamadı, Console'a bak.")
                : mod == null && exported + packages == 0 ? ZText.Pick("There is nothing to export in the open scene.", "Açık sahnede aktarılacak bir şey yok.")
                : "✔ " + ZText.Pick("Exported: ", "Aktarıldı: ") + count + (!wanted ? ZText.Pick("\nNot sent: sending is off. Files: ", "\nGönderilmedi: gönderme kapalı. Dosyalar: ") + root
                    : server ? ZText.Pick("\nSent to the server.", "\nSunucuya gönderildi.") : ZText.Pick("\nNot sent to the server.", "\nSunucuya gönderilmedi."));

            if (wanted && !server && (mod != null || exported + packages > 0))
            {
                string configs = ZStudioSettings.ServerConfigs;
                string why = Directory.Exists(configs) ? ZText.Pick("this is not a LabAPI/configs folder: ", "burası bir LabAPI/configs klasörü değil: ") : ZText.Pick("this folder does not exist: ", "bu klasör yok: ");
                string notSent = ZText.Pick("Nothing was sent to the server, because ", "Sunucuya hiçbir şey gönderilmedi, çünkü ") + why + configs
                    + ZText.Pick("\n\nThe exported files are here: ", "\n\nAktarılan dosyalar burada: ") + root;
                done.Add(notSent);
                Debug.LogWarning("ZAMERT: " + notSent);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("ZAMERT", notSent + ZText.Pick("\n\nChoose the folder in the settings (ZAMERT Nextgen > Settings).", "\n\nKlasörü ayarlardan seç (ZAMERT Nextgen > Settings)."), "OK");
            }

            if (!ReferenceEquals(config, null) && config.OpenDirectoryAfterCompiling && !Application.isBatchMode)
                EditorUtility.RevealInFinder(root);
            return done;
        }

        private static string Failed(string name, Exception error) => name + ZText.Pick(": FAILED, ", ": BAŞARISIZ, ") + error.Message;

        private static HashSet<Schematic> Compile(Schematic[] schematics, Config config, bool zip, List<string> done)
        {
            HashSet<Schematic> failed = new HashSet<Schematic>();
            try
            {
                if (zip)
                    config.ZipCompiledSchematics = false;

                for (int i = 0; i < schematics.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("ZAMERT", schematics[i].name, (float)i / Math.Max(1, schematics.Length));
                    try
                    {
                        schematics[i].CompileSchematic();
                    }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                        failed.Add(schematics[i]);
                        done.Add(Failed(schematics[i].name, error));
                    }
                }
            }
            finally
            {
                if (zip)
                    config.ZipCompiledSchematics = true;
            }

            return failed;
        }

        private static string ExportSchematic(Schematic schematic, ZBuiltProject project, string root, bool server, bool zip)
        {
            string folder = Path.Combine(root, schematic.name);
            if (project != null)
                File.WriteAllText(Path.Combine(folder, schematic.name + ZBundle.SchematicSuffix), project.Bundle.ToJson());

            string target = Path.Combine(ZStudioSettings.ServerConfigs, "ProjectMER", "Schematics", schematic.name);
            string sent = server ? Send(folder, target) : string.Empty;

            if (zip && !(server && SamePath(folder, target)))
            {
                string archive = folder + ".zip";
                if (File.Exists(archive))
                    File.Delete(archive);
                ZipFile.CreateFromDirectory(folder, archive, System.IO.Compression.CompressionLevel.Optimal, true);
                Directory.Delete(folder, true);
            }

            return schematic.name + (project == null ? string.Empty : ZText.Pick(" with logic (", " mantığıyla (") + project.Bundle.Scripts.Sum(x => x.Triggers.Count) + ZText.Pick(" events)", " olay)")) + sent;
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
        }

        private static string Send(string source, string target)
        {
            if (SamePath(source, target))
                return " > " + target;

            Directory.CreateDirectory(target);
            string name = Path.GetFileName(target);
            File.WriteAllText(Path.Combine(target, ZModDef.SentMarker), ProjectMark);
            foreach (string file in Directory.GetFiles(source).OrderBy(x => x.EndsWith(ZBundle.SchematicSuffix, StringComparison.OrdinalIgnoreCase) ? 1 : 0))
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);

            foreach (string suffix in new[] { ZBundle.SchematicSuffix, "-Rigidbodies.json", "-Teleports.json" })
                if (File.Exists(Path.Combine(target, name + suffix)) && !File.Exists(Path.Combine(source, name + suffix)))
                    File.Delete(Path.Combine(target, name + suffix));
            return " > " + target;
        }

        private static void ExportPackages(List<ZBuiltProject> projects, string root, bool server, List<string> done, out int exported, out int failed)
        {
            exported = 0;
            failed = 0;
            string folder = Path.Combine(root, PackagesFolder);
            string target = Path.Combine(ZStudioSettings.ServerConfigs, "ZAMERT", "Packages");
            Dictionary<string, string> current = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ZBuiltProject package in projects.Where(x => x.Bundle.IsPackage))
            {
                try
                {
                    package.Bundle.Source = SourceOf(package.Root);
                    string name = SafeName(package.Bundle.Name) + ".json";
                    current[UidOf(package.Root)] = name;
                    Directory.CreateDirectory(folder);
                    string file = Path.Combine(folder, name);
                    File.WriteAllText(file, package.Bundle.ToJson());
                    string sent = string.Empty;
                    if (server)
                    {
                        Directory.CreateDirectory(target);
                        if (!SamePath(folder, target))
                            File.Copy(file, Path.Combine(target, name), true);
                        sent = " > " + target;
                    }

                    done.Add(ZText.Pick("Package ", "Paket ") + package.Bundle.Name + sent);
                    exported++;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    done.Add(Failed(package.Bundle.Name, error));
                    failed++;
                }
            }

            RemoveStale(folder, current, done);
            if (server && !SamePath(folder, target))
                RemoveStale(target, current, done);
        }

        private static void RemoveStale(string folder, Dictionary<string, string> current, List<string> done)
        {
            if (!Directory.Exists(folder))
                return;

            HashSet<string> open = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && !string.IsNullOrEmpty(scene.path))
                    open.Add(AssetDatabase.AssetPathToGUID(scene.path));
            }

            foreach (string file in Directory.GetFiles(folder, "*.json"))
            {
                try
                {
                    string[] parts = (ZBundle.FromJson(File.ReadAllText(file)).Source ?? string.Empty).Split('|');
                    if (parts.Length != 3 || parts[0] != ProjectMark)
                        continue;
                    bool renamed = current.TryGetValue(parts[2], out string name) && !ZNames.Same(name, Path.GetFileName(file));
                    bool gone = !current.ContainsKey(parts[2]) && open.Contains(parts[1]);
                    if (!renamed && !gone)
                        continue;
                    File.Delete(file);
                    done.Add(ZText.Pick("Removed the old package file ", "Eski paket dosyası silindi: ") + file);
                }
                catch (Exception error)
                {
                    Debug.LogWarning("ZAMERT: " + file + ": " + error.Message);
                }
            }
        }

        private static string ProjectMark
        {
            get
            {
                ulong hash = 14695981039346656037UL;
                foreach (char c in Application.dataPath.ToLowerInvariant())
                    hash = (hash ^ c) * 1099511628211UL;
                return hash.ToString("x16");
            }
        }

        private static string UidOf(Transform root) => root.GetComponent<ZamertPackage>().Uid;

        private static string SourceOf(Transform root)
        {
            string path = root.gameObject.scene.path;
            return ProjectMark + "|" + (string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path)) + "|" + UidOf(root);
        }

        private static void GiveIds()
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (ZamertPackage package in Resources.FindObjectsOfTypeAll<ZamertPackage>().Where(x => x.gameObject.scene.IsValid()).OrderBy(x => x.transform.GetSiblingIndex()))
            {
                if (!string.IsNullOrEmpty(package.Uid) && seen.Add(package.Uid))
                    continue;
                Undo.RecordObject(package, "ZAMERT");
                package.Uid = Guid.NewGuid().ToString("N");
                seen.Add(package.Uid);
                EditorUtility.SetDirty(package);
                if (!EditorApplication.isPlaying)
                    EditorSceneManager.MarkSceneDirty(package.gameObject.scene);
            }
        }

        public static string ExportRoot()
        {
            Config config = SchematicManager.Config;
            string path = ReferenceEquals(config, null) ? null : config.ExportPath;
            return !string.IsNullOrEmpty(path) && Directory.Exists(path) ? path : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "MapEditorReborn_CompiledSchematics");
        }

        [MenuItem("ZAMERT Nextgen/Update blocks from my server", priority = 40)]
        private static void ImportCatalog()
        {
            bool worked = ZCatalogStore.ImportFromServer(out string message);
            EditorUtility.DisplayDialog(worked ? "ZAMERT" : ZText.Pick("Nothing changed", "Bir şey değişmedi"), message, "OK");
        }
    }
}
