using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ZamertNext
{
    public sealed class ZModDef
    {
        public const int CurrentFormat = 1;
        public const string ManifestFile = "mod.json";

        public const string SentMarker = ".zamert-sent";
        public const string Extension = ".zmod";
        public const string PackagesFolder = "packages";
        public const string SchematicsFolder = "schematics";
        public const string MapsFolder = "maps";
        public const string AudioFolder = "audio";

        public const long MaxFileBytes = 64L * 1024 * 1024;

        public const long MaxTotalBytes = 256L * 1024 * 1024;
        public const int MaxFiles = 2000;

        public int Format { get; set; }

        public string Id { get; set; }

        public string Name { get; set; }
        public string Version { get; set; } = "1.0.0";
        public string Author { get; set; }
        public string Description { get; set; }

        public string ZamertVersion { get; set; }

        public List<ZModMapDef> Maps { get; set; } = new List<ZModMapDef>();

        public List<ZModSpawnDef> Spawns { get; set; } = new List<ZModSpawnDef>();

        public string ToJson()
        {
            Format = CurrentFormat;
            return ZJson.Write(this);
        }

        public static ZModDef FromJson(string json)
        {
            ZModDef mod;
            try
            {
                mod = ZJson.Read<ZModDef>(json ?? string.Empty);
            }
            catch (Exception error)
            {
                throw new FormatException(ZText.Pick("mod.json is damaged: ", "mod.json bozuk: ") + error.Message, error);
            }

            if (mod == null)
                throw new FormatException(ZText.Pick("mod.json is empty.", "mod.json boş."));
            if (mod.Format > CurrentFormat)
            {
                throw new FormatException(ZText.Pick(ZText.F("The mod was made by a newer ZAMERT (format {0}, this one reads up to {1}). Update the plugin.", mod.Format, CurrentFormat),
                    ZText.FTr("Mod daha yeni bir ZAMERT ile yapılmış (biçim {0}, bu sürüm en fazla {1} okur). Eklentiyi güncelle.", mod.Format, CurrentFormat)));
            }

            if (!IsValidId(mod.Id))
                throw new FormatException(ZText.Pick("The Id in mod.json must be letters, digits, - and _: '", "mod.json içindeki Id sadece harf, rakam, - ve _ olabilir: '") + mod.Id + "'.");

            mod.Name = string.IsNullOrWhiteSpace(mod.Name) ? mod.Id : mod.Name.Trim();
            mod.Maps = (mod.Maps ?? new List<ZModMapDef>()).Where(x => x != null).ToList();
            mod.Spawns = (mod.Spawns ?? new List<ZModSpawnDef>()).Where(x => x != null).ToList();
            return mod;
        }

        public static bool IsValidId(string id)
        {
            return !string.IsNullOrEmpty(id) && id.Length <= 64 && id.All(x => x < 128 && (char.IsLetterOrDigit(x) || x == '-' || x == '_')) && !IsDeviceName(id);
        }

        public static string IdFromName(string name)
        {
            string plain = ZNames.Fold(name ?? string.Empty);
            string id = new string(plain.Select(x => x < 128 && char.IsLetterOrDigit(x) ? x : '-').ToArray());
            while (id.Contains("--"))
                id = id.Replace("--", "-");
            id = id.Trim('-');
            if (id.Length > 48)
                id = id.Substring(0, 48).Trim('-');
            return id.Length == 0 ? "mod" : IsDeviceName(id) ? id + "-mod" : id;
        }

        private static bool IsDeviceName(string name)
        {
            string stem = name.Split('.')[0].ToUpperInvariant();
            return stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL"
                || stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) && char.IsDigit(stem[3]);
        }

        public static bool IsSafeName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name.Length <= 128 && name != "." && name != ".." && name.Trim() == name && !name.EndsWith(".", StringComparison.Ordinal)
                && name.IndexOfAny(Forbidden) < 0 && !name.Any(x => x < 32) && !IsDeviceName(name);
        }

        private static readonly char[] Forbidden = { '/', '\\', ':', '*', '?', '"', '<', '>', '|', '\0' };

        public static bool IsAllowedEntry(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length > 260)
                return false;

            string[] parts = path.Replace('\\', '/').Split('/');
            if (parts.Any(x => !IsSafeName(x)))
                return false;

            string file = parts[parts.Length - 1];
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (parts.Length == 1)
                return file == ManifestFile || extension == ".md" || extension == ".txt" || file == "icon.png";

            switch (parts[0])
            {
                case PackagesFolder:
                    return parts.Length == 2 && extension == ".json";
                case SchematicsFolder:
                    return parts.Length == 3 && (extension == ".json" || extension == string.Empty || extension == ".manifest");
                case MapsFolder:
                    return parts.Length == 2 && (extension == ".yml" || extension == ".json");
                case AudioFolder:
                    return parts.Length == 2 && extension == ".ogg";
                default:
                    return false;
            }
        }
    }

    public sealed class ZModMapDef
    {
        public string Name { get; set; }

        public float Chance { get; set; } = 100f;
    }

    public sealed class ZModSpawnDef
    {
        public string Schematic { get; set; }

        public string Room { get; set; }

        public ZVec Position { get; set; } = new ZVec();

        public ZVec Rotation { get; set; } = new ZVec();

        public ZVec Scale { get; set; }

        public float Chance { get; set; } = 100f;
    }
}
