using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using LabApi.Loader.Features.Paths;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ZamertNext
{
    public static class ZPaths
    {
        public static string Root => Path.Combine(PathManager.Configs.FullName, "ZAMERT");
        public static string Packages => Path.Combine(Root, "Packages");
        public static string Data => Path.Combine(Root, "Data");
        public static string Settings => Path.Combine(Root, "Settings");
        public static string Catalog => Path.Combine(Root, "zamert-catalog.json");

        public static string Mods => Path.Combine(Root, "Mods");

        public static string ModData => Path.Combine(Root, "ModData");

        internal static void Create()
        {
            Directory.CreateDirectory(Packages);
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(Settings);
            Directory.CreateDirectory(Mods);
            Directory.CreateDirectory(ModData);
        }

        public static string SafeName(string name)
        {
            StringBuilder builder = new StringBuilder();
            foreach (char c in name ?? string.Empty)
                builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == ' ' ? c : '_');
            string safe = builder.ToString().Trim();
            return safe.Length == 0 ? "unnamed" : safe;
        }

        public static void WriteSafely(string path, string content)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, content, new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(temporary, path, path + ".bak");
            else
                File.Move(temporary, path);
        }
    }

    public static class ZStorage
    {
        internal const string ServerFile = "_server";
        private const float FlushInterval = 5f;

        private sealed class DataFile
        {
            public Dictionary<string, JToken> Values = new Dictionary<string, JToken>(ZNames.Comparer);
            public bool Dirty;

            public bool Locked;
        }

        private static readonly Dictionary<string, DataFile> Files = new Dictionary<string, DataFile>(ZNames.Comparer);
        private static float _nextFlush;

        private static string PathOf(string file) => Path.Combine(ZPaths.Data, ZPaths.SafeName(file) + ".json");

        private static DataFile Open(string file)
        {
            if (Files.TryGetValue(file, out DataFile data))
                return data;

            data = new DataFile();
            Files[file] = data;
            string path = PathOf(file);
            foreach (string candidate in new[] { path, path + ".bak" })
            {
                if (!File.Exists(candidate))
                    continue;

                try
                {
                    Dictionary<string, JToken> read = JsonConvert.DeserializeObject<Dictionary<string, JToken>>(File.ReadAllText(candidate));
                    if (read != null)
                        data.Values = new Dictionary<string, JToken>(read, ZNames.Comparer);
                    if (candidate != path)
                        ZLog.Warn(ZText.Pick(ZText.F("Saved data of '{0}' was damaged. The previous copy is used.", file),
                            ZText.FTr("'{0}' kayıtları bozuktu. Önceki kopya kullanılıyor.", file)));
                    return data;
                }
                catch (Exception error)
                {
                    ZLog.Error(ZText.Pick("Saved data cannot be read: ", "Kayıtlar okunamıyor: ") + candidate + ": " + error.Message);
                    data.Locked |= !KeepDamaged(candidate);
                }
            }

            return data;
        }

        private static bool KeepDamaged(string path)
        {
            try
            {
                File.Copy(path, path + ".damaged", true);
                return true;
            }
            catch (Exception error)
            {
                ZLog.Error(error.Message);
                return false;
            }
        }

        internal static bool TryRead(string file, string key, ZType type, out object value)
        {
            value = null;
            return Open(file).Values.TryGetValue(key, out JToken token) && TryFromJson(token, type, out value);
        }

        internal static void Write(string file, string key, object value)
        {
            DataFile data = Open(file);
            JToken token = ToJson(value);
            if (token == null)
                data.Values.Remove(key);
            else
                data.Values[key] = token;
            data.Dirty = true;
        }

        internal static IEnumerable<KeyValuePair<string, object>> ReadAll(string file, string prefix, ZType type)
        {
            foreach (KeyValuePair<string, JToken> pair in Open(file).Values.ToArray())
                if (pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && TryFromJson(pair.Value, type, out object value))
                    yield return new KeyValuePair<string, object>(pair.Key, value);
        }

        public static int Delete(string file, string userId = null)
        {
            DataFile data = Open(file);
            List<string> keys = data.Values.Keys.Where(x => userId == null || x.EndsWith("@" + userId, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (string key in keys)
                data.Values.Remove(key);
            data.Dirty |= keys.Count > 0;
            return keys.Count;
        }

        internal static void Tick()
        {
            if (Time.unscaledTime < _nextFlush)
                return;
            _nextFlush = Time.unscaledTime + FlushInterval;
            Flush();
        }

        internal static void Flush()
        {
            foreach (KeyValuePair<string, DataFile> pair in Files)
            {
                if (!pair.Value.Dirty || pair.Value.Locked)
                    continue;
                try
                {
                    ZPaths.WriteSafely(PathOf(pair.Key), JsonConvert.SerializeObject(pair.Value.Values, Formatting.Indented));
                    pair.Value.Dirty = false;
                }
                catch (Exception error)
                {
                    ZLog.Error(ZText.Pick(ZText.F("Could not save '{0}': ", pair.Key), ZText.FTr("'{0}' kaydedilemedi: ", pair.Key)) + error.Message);
                }
            }
        }

        internal static void Close()
        {
            Flush();
            Files.Clear();
        }

        private static JToken ToJson(object value)
        {
            switch (value)
            {
                case null: return null;
                case double number: return new JValue(number);
                case bool flag: return new JValue(flag);
                case string text: return new JValue(text);
                case Enum constant: return new JValue(constant.ToString());
                case Vector3 vector: return new JArray(ZValues.Widen(vector.x), ZValues.Widen(vector.y), ZValues.Widen(vector.z));
                case Color color: return new JValue("#" + ColorUtility.ToHtmlStringRGBA(color));
                case List<object> list: return new JArray(list.Select(ToJson).Where(x => x != null));
                default: return null;
            }
        }

        private static bool TryFromJson(JToken token, ZType type, out object value)
        {
            value = null;
            if (token == null || token.Type == JTokenType.Null)
                return false;

            switch (type.Kind)
            {
                case ZKind.Vector:
                    if (!(token is JArray parts) || parts.Count < 3)
                        return false;
                    value = new Vector3((float)parts[0], (float)parts[1], (float)parts[2]);
                    return true;
                case ZKind.List:
                    if (!(token is JArray items))
                        return false;
                    List<object> list = new List<object>();
                    foreach (JToken item in items)
                        if (TryFromJson(item, type.Element, out object element))
                            list.Add(element);
                    value = list;
                    return true;
                default:
                    object raw = token.Type == JTokenType.Boolean ? (bool)token
                        : token.Type == JTokenType.Integer || token.Type == JTokenType.Float ? (object)(double)token
                        : token.Type == JTokenType.String ? (string)token : null;
                    return raw != null && ZVariables.TryFit(type, raw, out value);
            }
        }

        internal static Dictionary<string, object> ReadSettings(ZProject project)
        {
            Dictionary<string, object> chosen = new Dictionary<string, object>(ZNames.Comparer);
            if (project.Bundle.Settings.Count == 0)
                return chosen;

            string path = Path.Combine(ZPaths.Settings, ZPaths.SafeName(project.Name) + ".json");
            JObject file = new JObject();
            try
            {
                if (File.Exists(path))
                    file = JObject.Parse(File.ReadAllText(path));
            }
            catch (Exception error)
            {
                ZLog.Error(ZText.Pick("The settings file has a mistake, the defaults are used: ", "Ayar dosyasında hata var, varsayılanlar kullanılıyor: ") + path + ": " + error.Message);
                return chosen;
            }

            bool changed = false;
            foreach (ZSettingDef setting in project.Bundle.Settings)
            {
                if (string.IsNullOrEmpty(setting.Name))
                    continue;

                ZType type = ZType.Parse(setting.Type);
                JProperty property = file.Properties().FirstOrDefault(x => ZNames.Same(x.Name, setting.Name));
                if (property != null)
                {
                    if (TryFromJson(property.Value, type, out object value))
                        chosen[setting.Name] = value;
                    else
                        ZLog.Warn(ZText.Pick(ZText.F("Setting '{0}' in {1} does not fit, the default is used.", setting.Name, path),
                            ZText.FTr("{0} içindeki '{1}' ayarı uymuyor, varsayılan kullanılıyor.", path, setting.Name)));
                    continue;
                }

                file[setting.Name] = ToJson(project.DefaultSetting(setting, type)) ?? JValue.CreateString(string.Empty);
                changed = true;
            }

            if (changed)
            {
                try
                {
                    ZPaths.WriteSafely(path, file.ToString(Formatting.Indented));
                    ZNextgen.Wrote(path);
                }
                catch (Exception error)
                {
                    ZLog.Error(error.Message);
                }
            }

            return chosen;
        }

        internal static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
