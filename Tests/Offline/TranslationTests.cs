using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ZamertNext.Tests
{
    internal static class TranslationTests
    {
        private static readonly string[] Codes = { "ru", "zh", "ko" };
        private static readonly Regex[] Kept = { new Regex(@"\{[^{}]*\}"), new Regex("<[^<>]+>"), new Regex("%[A-Za-z]+%") };

        private static string Repository()
        {
            string folder = AppDomain.CurrentDomain.BaseDirectory;
            while (folder != null && !Directory.Exists(Path.Combine(folder, "Tools", "Nextgen")))
                folder = Path.GetDirectoryName(folder);
            return folder;
        }

        private static Dictionary<string, string> Table(string code) =>
            JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Repository(), "ZAMERT", "Nextgen", "Lang", code + ".json")));

        private static void Collect(JToken token, HashSet<string> english)
        {
            if (token is JObject found && found["En"] is JValue en && en.Type == JTokenType.String)
            {
                string text = (string)en;
                if (text.Any(char.IsLetter))
                    english.Add(text);
            }

            foreach (JToken child in token.Children())
                Collect(child, english);
        }

        public static void EveryBlockTextIsTranslated()
        {
            HashSet<string> english = new HashSet<string>(StringComparer.Ordinal);
            string nextgen = Path.Combine(Repository(), "Tools", "Nextgen");
            Collect(JToken.Parse(File.ReadAllText(Path.Combine(nextgen, "Catalog", "zamert-catalog.json"))), english);
            foreach (string template in Directory.GetFiles(Path.Combine(nextgen, "Templates"), "*.json"))
                Collect(JToken.Parse(File.ReadAllText(template)), english);
            Check.True(english.Count > 3000, "the block list has texts: " + english.Count);

            foreach (string code in Codes)
            {
                Dictionary<string, string> table = Table(code);
                List<string> missing = english.Where(x => !table.TryGetValue(x, out string translated) || string.IsNullOrWhiteSpace(translated)).ToList();
                Check.True(missing.Count == 0, code + ".json misses " + missing.Count + " texts, for example: " + string.Join(" | ", missing.Take(3)));
            }
        }

        public static void TranslationsKeepPlaceholders()
        {
            foreach (string code in Codes)
            {
                List<string> wrong = Table(code).Where(x => Braces(x.Key) != Braces(x.Value) || Kept.Any(pattern => !Matches(pattern, x.Key).SequenceEqual(Matches(pattern, x.Value))))
                    .Select(x => x.Key).ToList();
                Check.True(wrong.Count == 0, code + ".json changes the placeholders of " + wrong.Count + " texts, for example: " + string.Join(" | ", wrong.Take(3)));
            }
        }

        private static IEnumerable<string> Matches(Regex pattern, string text) => pattern.Matches(text.Replace("{{", string.Empty).Replace("}}", string.Empty))
            .Cast<Match>().Select(x => x.Value).OrderBy(x => x, StringComparer.Ordinal);

        private static (int, int) Braces(string text) => (Regex.Matches(text, @"\{\{").Count, Regex.Matches(text, @"\}\}").Count);

        public static void TextsWithValuesAreTranslatedByTheirTemplate()
        {
            ZLanguage before = ZText.Language;
            try
            {
                ZTranslations.Load(ZLanguage.Ko, "{\"Hello {0}, you have {1}.\":\"{1}! {0}\",\"coins\":\"코인\"}");
                ZText.Language = ZLanguage.Ko;
                string shown = ZText.Pick(ZText.F("Hello {0}, you have {1}.", "Bob", new ZText("coins", "jeton")), "-");
                Check.Equal("코인! Bob", shown, "the template is translated and its values put in again");
                Check.Equal("Not translated", ZText.Pick("Not translated", "Çevrilmemiş"), "English when there is no translation");
                ZText.Language = ZLanguage.Tr;
                Check.Equal("Çevrilmemiş", ZText.Pick("Not translated", "Çevrilmemiş"), "Turkish comes from the code");
            }
            finally
            {
                ZText.Language = before;
            }
        }
    }
}
