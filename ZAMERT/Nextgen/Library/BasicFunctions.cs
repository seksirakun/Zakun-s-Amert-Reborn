using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Math)]
    public static class NumberFunctions
    {
        [ZFunction("A random number between the two. Whole numbers in give a whole number out, both ends included.", "İkisinin arasında rastgele bir sayı. Tam sayı verirsen tam sayı gelir, iki uç da dahildir.", Name = "random")]
        public static double RandomBetween(double from, double to)
        {
            if (to < from)
                (from, to) = (to, from);
            bool whole = Math.Abs(from - Math.Round(from)) < 1e-9 && Math.Abs(to - Math.Round(to)) < 1e-9;
            if (!whole || Math.Abs(from) > 1e9 || Math.Abs(to) > 1e9)
                return from + (to - from) * Random.value;
            return Random.Range((int)Math.Round(from), (int)Math.Round(to) + 1);
        }

        [ZFunction("Yes with the given chance in percent: chance(25).", "Verilen yüzdelik ihtimalle evet: chance(25).")]
        public static bool Chance(double percent) => Random.Range(0f, 100f) < percent;

        [ZFunction("Nearest whole number, or to a number of decimals: round(1.26, 1).", "En yakın tam sayı ya da verilen basamağa yuvarlar: round(1.26, 1).")]
        public static double Round(double value, int decimals = 0) => Math.Round(value, Mathf.Clamp(decimals, 0, 10), MidpointRounding.AwayFromZero);

        [ZFunction("Rounds down.", "Aşağı yuvarlar.")]
        public static double Floor(double value) => Math.Floor(value);

        [ZFunction("Rounds up.", "Yukarı yuvarlar.")]
        public static double Ceil(double value) => Math.Ceiling(value);

        [ZFunction("Without the minus sign.", "Eksi işaretini atar.")]
        public static double Abs(double value) => Math.Abs(value);

        [ZFunction("The smallest of the numbers.", "Sayıların en küçüğü.")]
        public static double Min(params double[] values) => values.Length == 0 ? 0d : values.Min();

        [ZFunction("The biggest of the numbers.", "Sayıların en büyüğü.")]
        public static double Max(params double[] values) => values.Length == 0 ? 0d : values.Max();

        [ZFunction("Keeps a number between two limits: clamp(value, 0, 100).", "Sayıyı iki sınır arasında tutar: clamp(değer, 0, 100).")]
        public static double Clamp(double value, double min, double max) => Math.Max(Math.Min(min, max), Math.Min(Math.Max(min, max), value));

        [ZFunction("A point between two numbers. 0 is the first, 1 the second, 0.5 the middle.", "İki sayı arasında bir nokta. 0 ilki, 1 ikincisi, 0.5 ortası.")]
        public static double Lerp(double from, double to, double part) => from + (to - from) * Clamp(part, 0d, 1d);

        [ZFunction("Square root.", "Karekök.")]
        public static double Sqrt(double value) => value <= 0d ? 0d : Math.Sqrt(value);

        [ZFunction("Sine of an angle in degrees.", "Derece cinsinden açının sinüsü.")]
        public static double Sin(double degrees) => Math.Sin(degrees * Math.PI / 180d);

        [ZFunction("Cosine of an angle in degrees.", "Derece cinsinden açının kosinüsü.")]
        public static double Cos(double degrees) => Math.Cos(degrees * Math.PI / 180d);

        [ZFunction("Turns something into a number. Text that is not a number gives 0.", "Bir şeyi sayıya çevirir. Sayı olmayan yazı 0 verir.")]
        public static double Number(object value) => ZValues.ToNumber(value);
    }

    [ZLibrary(ZCategories.Object)]
    public static class SpaceFunctions
    {
        [ZFunction("A position or direction from three numbers.", "Üç sayıdan konum ya da yön.")]
        public static Vector3 Vec(float x, float y, float z) => new Vector3(x, y, z);

        [ZFunction("Metres between two things: players, objects, doors, rooms or positions.", "İki şey arasındaki metre: oyuncu, obje, kapı, oda ya da konum.")]
        public static float Distance(Vector3 a, Vector3 b) => Vector3.Distance(a, b);

        [ZFunction("Metres between two things, ignoring height.", "Yükseklik sayılmadan iki şey arasındaki metre.")]
        public static float FlatDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [ZFunction("The direction from one thing to another, one metre long.", "Bir şeyden diğerine yön, bir metre uzunlukta.")]
        public static Vector3 Direction(Vector3 from, Vector3 to) => (to - from).normalized;

        [ZFunction("The rotation that looks from one thing to another.", "Bir şeyden diğerine bakan dönüş.")]
        public static Vector3 LookAt(Vector3 from, Vector3 to) => (to - from).sqrMagnitude < 1e-6f ? Vector3.zero : Quaternion.LookRotation(to - from).eulerAngles;

        [ZFunction("A point between two positions. 0 is the first, 1 the second.", "İki konum arasında bir nokta. 0 ilki, 1 ikincisi.")]
        public static Vector3 Between(Vector3 from, Vector3 to, float part) => Vector3.Lerp(from, to, part);

        [ZFunction("A random spot on the ground plane around a position.", "Bir konumun çevresinde, aynı yükseklikte rastgele nokta.")]
        public static Vector3 RandomAround(Vector3 center, float radius)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            return center + new Vector3(offset.x, 0f, offset.y);
        }

        [ZFunction("A colour from red, green and blue, 0 to 255 each.", "Kırmızı, yeşil ve maviden renk, her biri 0-255.")]
        public static Color Rgb(float red, float green, float blue, float alpha = 255f)
            => new Color(red / 255f, green / 255f, blue / 255f, Mathf.Clamp01(alpha / 255f));

        [ZFunction("A colour of the rainbow: 0 to 360. Changing the number over time makes colours cycle.", "Gökkuşağından renk: 0-360. Sayı zamanla değişirse renkler döner.")]
        public static Color Hue(float degrees) => Color.HSVToRGB(Mathf.Repeat(degrees, 360f) / 360f, 1f, 1f);

        [ZMember("Length of the arrow, or distance from the centre of the world.", "Okun uzunluğu ya da dünyanın merkezine uzaklık.", Name = "Length")]
        public static float VectorLength(Vector3 vector) => vector.magnitude;

        [ZMember("Left and right.", "Sağ-sol.", Name = "x")]
        public static float X(Vector3 vector) => vector.x;

        [ZMember("Height.", "Yükseklik.", Name = "y")]
        public static float Y(Vector3 vector) => vector.y;

        [ZMember("Forwards and backwards.", "İleri-geri.", Name = "z")]
        public static float Z(Vector3 vector) => vector.z;

        [ZMember("Same direction, one metre long.", "Aynı yön, bir metre uzunlukta.")]
        public static Vector3 Normalized(Vector3 vector) => vector.normalized;

        [ZMember("Red, 0 to 1.", "Kırmızı, 0-1.", Name = "r")]
        public static float Red(Color color) => color.r;

        [ZMember("Green, 0 to 1.", "Yeşil, 0-1.", Name = "g")]
        public static float Green(Color color) => color.g;

        [ZMember("Blue, 0 to 1.", "Mavi, 0-1.", Name = "b")]
        public static float Blue(Color color) => color.b;
    }

    [ZLibrary(ZCategories.Text)]
    public static class TextFunctions
    {
        [ZFunction("Turns anything into text.", "Her şeyi yazıya çevirir.")]
        public static string Text(object value) => ZValues.ToText(value);

        [ZFunction("Puts several things together into one text.", "Birkaç şeyi tek yazıda birleştirir.")]
        public static string Concat(params object[] values) => string.Concat(values.Select(x => ZValues.ToText(x)));

        [ZFunction("Seconds as a clock: clock(75) gives 1:15.", "Saniyeyi saat gibi yazar: clock(75) 1:15 verir.")]
        public static string Clock(double seconds) => ZValues.FormatNumber(seconds, seconds >= 3600 ? "h:mm:ss" : "m:ss");

        [ZFunction("A bar for a HUD: bar(30, 100, 10) gives ███░░░░░░░.", "HUD için çubuk: bar(30, 100, 10) ███░░░░░░░ verir.")]
        public static string Bar(double value, double max, int length = 10, string full = "█", string empty = "░")
        {
            length = Mathf.Clamp(length, 1, 100);
            int filled = max <= 0d ? 0 : Mathf.Clamp((int)Math.Round(value / max * length), 0, length);
            return string.Concat(Enumerable.Repeat(full, filled)) + string.Concat(Enumerable.Repeat(empty, length - filled));
        }

        [ZMember("Number of characters.", "Karakter sayısı.", Name = "Length")]
        public static int TextLength(string text) => text.Length;

        [ZMember("In capital letters.", "Büyük harflerle.")]
        public static string Upper(string text) => text.ToUpper(ZText.Turkish ? CultureInfo.GetCultureInfo("tr-TR") : CultureInfo.InvariantCulture);

        [ZMember("In small letters.", "Küçük harflerle.")]
        public static string Lower(string text) => text.ToLower(ZText.Turkish ? CultureInfo.GetCultureInfo("tr-TR") : CultureInfo.InvariantCulture);

        [ZMember("Without spaces at both ends.", "Baştaki ve sondaki boşluklar olmadan.")]
        public static string Trimmed(string text) => text.Trim();

        [ZMember("The words, split at spaces.", "Boşluklardan ayrılmış kelimeler.")]
        public static List<string> Words(string text) => text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).ToList();

        [ZMember("Yes when it starts with the other text.", "Diğer yazıyla başlıyorsa evet.")]
        public static bool StartsWith(string text, string start) => text.StartsWith(start, StringComparison.OrdinalIgnoreCase);

        [ZMember("Yes when it ends with the other text.", "Diğer yazıyla bitiyorsa evet.")]
        public static bool EndsWith(string text, string end) => text.EndsWith(end, StringComparison.OrdinalIgnoreCase);

        [ZMember("Replaces one text with another.", "Bir yazıyı diğeriyle değiştirir.")]
        public static string Replace(string text, string old, string fresh) => string.IsNullOrEmpty(old) ? text : text.Replace(old, fresh);

        [ZMember("A part of it: Part(0, 3) gives the first three characters.", "Bir bölümü: Part(0, 3) ilk üç karakteri verir.")]
        public static string Part(string text, int start, int length = int.MaxValue)
        {
            start = Mathf.Clamp(start, 0, text.Length);
            return text.Substring(start, Mathf.Clamp(length, 0, text.Length - start));
        }

        [ZMember("Splits it at a separator into a list.", "Bir ayraçtan bölüp liste yapar.")]
        public static List<string> Split(string text, string separator)
            => string.IsNullOrEmpty(separator) ? new List<string> { text } : text.Split(new[] { separator }, StringSplitOptions.None).ToList();
    }

    [ZLibrary(ZCategories.List)]
    public static class ListFunctions
    {
        [ZFunction("How many are in a list.", "Listede kaç tane var.")]
        public static int Count(List<object> list) => list.Count;

        [ZFunction("One at random from a list.", "Listeden rastgele biri.", Returns = "element")]
        public static object Pick(List<object> list) => list.Count == 0 ? null : list[Random.Range(0, list.Count)];

        [ZFunction("Several different ones at random.", "Rastgele, birbirinden farklı birkaçı.", Returns = "same")]
        public static List<object> PickMany(List<object> list, int count) => Shuffle(list).Take(Math.Max(0, count)).ToList();

        [ZFunction("The same list in random order.", "Aynı liste, karışık sırada.", Returns = "same")]
        public static List<object> Shuffle(List<object> list)
        {
            List<object> copy = new List<object>(list);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (copy[i], copy[other]) = (copy[other], copy[i]);
            }

            return copy;
        }

        [ZFunction("Only those that fit a rule: where(everyone, x => x.Health < 50).", "Sadece kurala uyanlar: where(everyone, x => x.Health < 50).", Returns = "same")]
        public static List<object> Where(List<object> list, [ZParam("Rule", "Kural", Type = ZParamKind.LambdaBool)] ZLambdaValue rule) => list.Where(rule.Test).ToList();

        [ZFunction("Yes when at least one fits the rule.", "En az biri kurala uyuyorsa evet.")]
        public static bool Any(List<object> list, [ZParam("Rule", "Kural", Type = ZParamKind.LambdaBool)] ZLambdaValue rule) => list.Any(rule.Test);

        [ZFunction("Yes when every one fits the rule.", "Hepsi kurala uyuyorsa evet.")]
        public static bool All(List<object> list, [ZParam("Rule", "Kural", Type = ZParamKind.LambdaBool)] ZLambdaValue rule) => list.All(rule.Test);

        [ZFunction("Takes one thing from each: map(everyone, x => x.Nickname).", "Her birinden bir şey alır: map(everyone, x => x.Nickname).", Returns = "list:lambda")]
        public static List<object> Map(List<object> list, [ZParam("What to take", "Alınacak şey", Type = ZParamKind.LambdaAny)] ZLambdaValue rule) => list.Select(rule.Invoke).Where(x => x != null).ToList();

        [ZFunction("Adds up one number from each.", "Her birinden bir sayı alıp toplar.")]
        public static double Sum(List<object> list, [ZParam("Number", "Sayı", Type = ZParamKind.LambdaNumber)] ZLambdaValue rule) => list.Sum(rule.Number);

        [ZFunction("Sorted by a number, smallest first.", "Bir sayıya göre sıralı, en küçük önce.", Returns = "same")]
        public static List<object> SortBy(List<object> list, [ZParam("Number", "Sayı", Type = ZParamKind.LambdaNumber)] ZLambdaValue rule) => list.OrderBy(rule.Number).ToList();

        [ZFunction("The one with the biggest number.", "Sayısı en büyük olan.", Returns = "element")]
        public static object Best(List<object> list, [ZParam("Number", "Sayı", Type = ZParamKind.LambdaNumber)] ZLambdaValue rule) => list.Count == 0 ? null : list.OrderByDescending(rule.Number).First();

        [ZFunction("The one with the smallest number: least(everyone, x => distance(x, player)).", "Sayısı en küçük olan: least(everyone, x => distance(x, player)).", Returns = "element")]
        public static object Least(List<object> list, [ZParam("Number", "Sayı", Type = ZParamKind.LambdaNumber)] ZLambdaValue rule) => list.Count == 0 ? null : list.OrderBy(rule.Number).First();

        [ZFunction("The list without some elements: without(everyone, [player]).", "Bazı elemanlar olmadan liste: without(everyone, [player]).", Returns = "same")]
        public static List<object> Without(List<object> list, List<object> removed) => list.Where(x => !removed.Any(r => ZValues.Same(x, r))).ToList();

        [ZFunction("The whole numbers from one to another.", "Bir sayıdan diğerine tam sayılar.")]
        public static List<double> Range(int from, int to)
        {
            int count = Math.Min(10000, Math.Abs(to - from) + 1);
            int step = to >= from ? 1 : -1;
            return Enumerable.Range(0, count).Select(x => (double)(from + x * step)).ToList();
        }

        [ZFunction("Puts the elements together into one text: join(names, \", \").", "Elemanları tek yazıda birleştirir: join(isimler, \", \").")]
        public static string Join(List<object> list, string separator = ", ") => string.Join(separator, list.Select(x => ZValues.ToText(x)));

        [ZMember("How many elements it has.", "Kaç elemanı var.", On = "list", Name = "Count")]
        public static int ListCount(List<object> list) => list.Count;

        [ZMember("Yes when nothing is in it.", "İçinde hiçbir şey yoksa evet.", On = "list")]
        public static bool IsEmpty(List<object> list) => list.Count == 0;

        [ZMember("The first element.", "İlk eleman.", On = "list", Returns = "element")]
        public static object First(List<object> list) => list.Count == 0 ? null : list[0];

        [ZMember("The last element.", "Son eleman.", On = "list", Returns = "element")]
        public static object Last(List<object> list) => list.Count == 0 ? null : list[list.Count - 1];

        [ZMember("A random element.", "Rastgele bir eleman.", On = "list", Name = "Random", Returns = "element")]
        public static object RandomElement(List<object> list) => Pick(list);

        [ZMember("The same in reverse order.", "Aynısı, tersten.", On = "list", Returns = "same")]
        public static List<object> Reversed(List<object> list) => Enumerable.Reverse(list).ToList();

        [ZMember("Without repeated elements.", "Tekrar edenler olmadan.", On = "list", Returns = "same")]
        public static List<object> Distinct(List<object> list)
        {
            List<object> seen = new List<object>();
            foreach (object item in list)
                if (!seen.Any(x => ZValues.Same(x, item)))
                    seen.Add(item);
            return seen;
        }
    }

    [ZLibrary(ZCategories.Data)]
    public static class TimeValues
    {
        [ZGlobal("time", "Seconds since the server started. Good for measuring how long something took.", "Sunucu açıldığından beri geçen saniye. Süre ölçmek için.")]
        public static float SecondsRunning() => Time.time;

        [ZGlobal("hour", "Hour of the day on the server, 0 to 23.", "Sunucudaki saat, 0-23.")]
        public static int Hour() => DateTime.Now.Hour;

        [ZGlobal("minute", "Minute of the hour on the server, 0 to 59.", "Sunucudaki dakika, 0-59.")]
        public static int Minute() => DateTime.Now.Minute;

        [ZGlobal("today", "Date on the server, for example 2026-12-31.", "Sunucudaki tarih, örneğin 2026-12-31.")]
        public static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        [ZGlobal("weekday", "Day of the week, 1 is Monday and 7 is Sunday.", "Haftanın günü, 1 Pazartesi, 7 Pazar.")]
        public static int Weekday() => DateTime.Now.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)DateTime.Now.DayOfWeek;
    }
}
