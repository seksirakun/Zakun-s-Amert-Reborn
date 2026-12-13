using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ZamertNext.Editor
{
    [InitializeOnLoad]
    public static class ZCatalogStore
    {
        private const string FileName = "zamert-catalog";
        private static ZCatalog _catalog;

        static ZCatalogStore()
        {
            ZText.Language = ZStudioSettings.Language;
            EditorApplication.delayCall += LoadTranslations;
        }

        private static void LoadTranslations()
        {
            string catalog = AssetPath;
            if (catalog == null)
                return;
            string folder = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(catalog)), "Lang");
            foreach (ZLanguage language in new[] { ZLanguage.Ru, ZLanguage.Zh, ZLanguage.Ko })
            {
                string file = Path.Combine(folder, language.ToString().ToLowerInvariant() + ".json");
                if (!File.Exists(file))
                    continue;
                try
                {
                    ZTranslations.Load(language, File.ReadAllText(file));
                }
                catch (Exception error)
                {
                    Debug.LogError("ZAMERT: " + file + ": " + error.Message);
                }
            }
        }

        public static event Action Changed;

        public static ZCatalog Catalog => _catalog ?? (_catalog = Load());

        public static string AssetPath
        {
            get
            {
                string guid = AssetDatabase.FindAssets(FileName + " t:TextAsset").FirstOrDefault();
                return guid == null ? null : AssetDatabase.GUIDToAssetPath(guid);
            }
        }

        private static ZCatalog Load()
        {
            string path = AssetPath;
            if (path == null)
            {
                Debug.LogError("ZAMERT: zamert-catalog.json is missing. Copy the whole Nextgen folder into Assets/ZAMERT again.");
                return Empty();
            }

            try
            {
                return ZCatalog.FromJson(File.ReadAllText(path));
            }
            catch (Exception error)
            {
                Debug.LogError("ZAMERT: the catalog cannot be read: " + error.Message);
                return Empty();
            }
        }

        private static ZCatalog Empty()
        {
            ZCatalog catalog = new ZCatalog { ZamertVersion = "?" };
            catalog.Actions.AddRange(ZFlow.Definitions());
            return catalog;
        }

        public static void Reload()
        {
            _catalog = null;
            Changed?.Invoke();
        }

        public static bool ImportFromServer(out string message)
        {
            string source = Path.Combine(ZStudioSettings.ServerConfigs, "ZAMERT", FileName + ".json");
            if (!File.Exists(source))
            {
                message = ZText.Pick("Start the server once with ZAMERT 3 installed, then try again. Looked for: ", "ZAMERT 3 kurulu sunucuyu bir kez başlat, sonra tekrar dene. Aranan dosya: ") + source;
                return false;
            }

            try
            {
                string json = File.ReadAllText(source);
                ZCatalog fresh = ZCatalog.FromJson(json);
                string target = AssetPath ?? "Assets/ZAMERT/Nextgen/Catalog/" + FileName + ".json";
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllText(target, json);
                AssetDatabase.ImportAsset(target);
                Reload();
                message = ZText.Pick(ZText.F("Updated: {0} blocks, {1} events (game {2}).", fresh.Actions.Count, fresh.Events.Count, fresh.GameVersion),
                    ZText.FTr("Güncellendi: {0} blok, {1} olay (oyun {2}).", fresh.Actions.Count, fresh.Events.Count, fresh.GameVersion));
                return true;
            }
            catch (Exception error)
            {
                message = error.Message;
                return false;
            }
        }
    }

    public static class ZStudioSettings
    {
        private const string Prefix = "ZamertNext.";

        public static readonly string[] LanguageNames = { "English", "Türkçe", "Русский", "简体中文", "한국어" };

        public static ZLanguage Language
        {
            get => Enum.TryParse(EditorPrefs.GetString(Prefix + "Language", "En"), out ZLanguage language) ? language : ZLanguage.En;
            set
            {
                EditorPrefs.SetString(Prefix + "Language", value.ToString());
                ZText.Language = value;
            }
        }

        public static bool ShowAdvanced
        {
            get => EditorPrefs.GetBool(Prefix + "Advanced", false);
            set => EditorPrefs.SetBool(Prefix + "Advanced", value);
        }

        public static string ServerConfigs
        {
            get
            {
                string saved = EditorPrefs.GetString(Prefix + "ServerConfigs", string.Empty);
                return string.IsNullOrEmpty(saved)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SCP Secret Laboratory", "LabAPI", "configs")
                    : saved;
            }
            set => EditorPrefs.SetString(Prefix + "ServerConfigs", value ?? string.Empty);
        }

        public static bool IsServerConfigs(string path)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
                return false;
            string full = Path.GetFullPath(path).TrimEnd('/', '\\');
            return Directory.Exists(Path.Combine(full, "ProjectMER"))
                || string.Equals(Path.GetFileName(full), "configs", StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetFileName(Path.GetDirectoryName(full)), "LabAPI", StringComparison.OrdinalIgnoreCase);
        }

        public static bool SendAfterExport
        {
            get => EditorPrefs.GetBool(Prefix + "Send", true);
            set => EditorPrefs.SetBool(Prefix + "Send", value);
        }
    }
}
