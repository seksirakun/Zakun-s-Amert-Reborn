using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;

namespace ZamertNext
{
    public static class ZTranslations
    {
        private sealed class Origin
        {
            public string Template;
            public object[] Values;
        }

        private static readonly ConditionalWeakTable<string, Origin> Origins = new ConditionalWeakTable<string, Origin>();
        private static readonly Dictionary<ZLanguage, Dictionary<string, string>> Tables = new Dictionary<ZLanguage, Dictionary<string, string>>();

        public static void Load(ZLanguage language, string json)
        {
            Dictionary<string, string> table = JsonConvert.DeserializeObject<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
            Tables[language] = new Dictionary<string, string>(table, StringComparer.Ordinal);
        }

        public static string Find(ZLanguage language, string english)
        {
            return english != null && Tables.TryGetValue(language, out Dictionary<string, string> table) && table.TryGetValue(english, out string found) && !string.IsNullOrEmpty(found) ? found : null;
        }

        internal static string Compose(string template, object[] values)
        {
            object[] english = values.Select(x => x is ZText text ? text.En ?? text.Tr : x).ToArray();
            string result = string.Format(CultureInfo.InvariantCulture, template, english);
            Origins.GetValue(result, _ => new Origin { Template = template, Values = values });
            return result;
        }

        internal static string Show(string english)
        {
            string exact = Find(ZText.Language, english);
            if (exact != null || !Origins.TryGetValue(english, out Origin origin))
                return exact ?? english;

            object[] values = origin.Values.Select(x => x is ZText text ? text.ToString() : x is string part ? Show(part) : x).ToArray();
            string template = Find(ZText.Language, origin.Template) ?? origin.Template;
            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, values);
            }
            catch (FormatException)
            {
                return english;
            }
        }
    }
}
