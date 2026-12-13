using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ZamertNext
{
    public enum ZLanguage
    {
        En,
        Tr,
        Ru,
        Zh,
        Ko,
    }

    public sealed class ZText
    {
        public string En { get; set; }
        public string Tr { get; set; }

        public ZText()
        {
        }

        public ZText(string en, string tr = null)
        {
            En = en;
            Tr = tr;
        }

        public static ZLanguage Language { get; set; }

        public static bool Turkish
        {
            get => Language == ZLanguage.Tr;
            set => Language = value ? ZLanguage.Tr : ZLanguage.En;
        }

        public static string Pick(string en, string tr)
        {
            switch (Language)
            {
                case ZLanguage.En: return en ?? tr ?? string.Empty;
                case ZLanguage.Tr: return !string.IsNullOrEmpty(tr) ? tr : en ?? string.Empty;
                default: return en == null ? tr ?? string.Empty : ZTranslations.Show(en);
            }
        }

        public static string F(string template, params object[] values) => ZTranslations.Compose(template, values);

        public static string FTr(string template, params object[] values)
        {
            return string.Format(CultureInfo.InvariantCulture, template, values.Select(x => x is ZText text ? text.Tr ?? text.En : x).ToArray());
        }

        public bool IsEmpty => string.IsNullOrEmpty(En) && string.IsNullOrEmpty(Tr);

        public override string ToString() => Pick(En, Tr);
    }

    public static class ZNames
    {
        public static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

        public static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        public static string Number(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return "0";
            double rounded = Math.Round(value, 3);
            if (rounded == 0d)
                rounded = 0d;
            return rounded.ToString("0.###", CultureInfo.InvariantCulture);
        }

        public static bool TryNumber(string text, out double value)
        {
            value = 0d;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string trimmed = text.Trim();
            if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return !double.IsNaN(value) && !double.IsInfinity(value);

            int comma = trimmed.IndexOf(',');
            if (comma > 0 && comma == trimmed.LastIndexOf(',') && trimmed.IndexOf('.') < 0)
                return double.TryParse(trimmed.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

            return false;
        }

        public static string Humanize(string name)
        {
            if (string.IsNullOrEmpty(name))
                return string.Empty;

            StringBuilder builder = new StringBuilder(name.Length + 8);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool upper = c >= 'A' && c <= 'Z';
                bool digit = c >= '0' && c <= '9';
                if (i > 0 && upper)
                {
                    char before = name[i - 1];
                    bool beforeUpper = before >= 'A' && before <= 'Z';
                    bool nextLower = i + 1 < name.Length && name[i + 1] >= 'a' && name[i + 1] <= 'z';
                    if (!beforeUpper || nextLower)
                    {
                        builder.Append(' ');
                        builder.Append(nextLower ? char.ToLowerInvariant(c) : c);
                        continue;
                    }
                }
                else if (i > 0 && digit && !(name[i - 1] >= '0' && name[i - 1] <= '9') && name[i - 1] != ' ')
                {
                    builder.Append(' ');
                }

                builder.Append(i == 0 ? char.ToUpperInvariant(c) : c);
            }

            return builder.ToString();
        }

        public static string Camel(string name)
        {
            if (string.IsNullOrEmpty(name) || name[0] < 'A' || name[0] > 'Z')
                return name;
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        public static bool IsIdentifier(string name)
        {
            if (string.IsNullOrEmpty(name) || !(char.IsLetter(name[0]) || name[0] == '_'))
                return false;
            for (int i = 1; i < name.Length; i++)
                if (!char.IsLetterOrDigit(name[i]) && name[i] != '_')
                    return false;
            return true;
        }

        public static string Short(string text)
        {
            if (text == null || text.Length <= 40)
                return text;
            return text.Substring(0, char.IsHighSurrogate(text[36]) ? 36 : 37) + "…";
        }

        public static string Closest(string name, IEnumerable<string> known)
        {
            if (string.IsNullOrEmpty(name) || known == null)
                return null;

            string best = null;
            int bestScore = int.MaxValue;
            string wanted = Fold(name);
            foreach (string candidate in known)
            {
                if (string.IsNullOrEmpty(candidate))
                    continue;

                string folded = Fold(candidate);
                int score = wanted == folded ? 0 : Distance(wanted, folded, 4);
                if (score > 2 && wanted.Length >= 3 && folded.StartsWith(wanted, StringComparison.Ordinal))
                    score = 2;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            int allowed = wanted.Length <= 3 ? 1 : wanted.Length <= 6 ? 2 : 3;
            return bestScore <= allowed ? best : null;
        }

        public static string LikelyTypo(string name, IEnumerable<string> known)
        {
            string wanted = Fold(name);
            foreach (string candidate in known)
            {
                string folded = Fold(candidate);
                if (wanted == folded)
                    return candidate;
                if (wanted.Length < 4 || folded.Length < 4 || Distance(wanted, folded, 1) != 1 || wanted.TrimEnd(Digits) == folded.TrimEnd(Digits))
                    continue;
                return candidate;
            }

            return null;
        }

        private static readonly char[] Digits = { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' };

        public static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            StringBuilder builder = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                switch (c)
                {
                    case 'ı': case 'İ': case 'I': builder.Append('i'); break;
                    case 'ş': case 'Ş': builder.Append('s'); break;
                    case 'ğ': case 'Ğ': builder.Append('g'); break;
                    case 'ç': case 'Ç': builder.Append('c'); break;
                    case 'ö': case 'Ö': builder.Append('o'); break;
                    case 'ü': case 'Ü': builder.Append('u'); break;
                    default: builder.Append(char.ToLowerInvariant(c)); break;
                }
            }

            return builder.ToString();
        }

        private static int Distance(string a, string b, int limit)
        {
            if (Math.Abs(a.Length - b.Length) > limit)
                return limit + 1;

            int[] previous = new int[b.Length + 1];
            int[] current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++)
                previous[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
                }

                int[] swap = previous;
                previous = current;
                current = swap;
            }

            return previous[b.Length];
        }
    }
}
