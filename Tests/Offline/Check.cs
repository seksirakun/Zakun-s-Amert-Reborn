using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace ZamertNext.Tests
{
    internal static class Check
    {
        private static int _checks;
        private static int _failures;
        private static string _current;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            foreach (string culture in new[] { "tr-TR", "en-US", "de-DE" })
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
                Thread.CurrentThread.CurrentUICulture = new CultureInfo(culture);
                foreach (Type type in Assembly.GetExecutingAssembly().GetTypes().Where(x => x.Name.EndsWith("Tests", StringComparison.Ordinal)).OrderBy(x => x.Name, StringComparer.Ordinal))
                {
                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(x => x.GetParameters().Length == 0))
                    {
                        _current = culture + " " + type.Name + "." + method.Name;
                        ZText.Turkish = false;
                        try
                        {
                            method.Invoke(null, null);
                        }
                        catch (TargetInvocationException error)
                        {
                            Fail("threw " + error.InnerException);
                        }
                    }
                }
            }

            Console.WriteLine(_checks + " checks, " + _failures + " failed");
            return _failures == 0 ? 0 : 1;
        }

        public static void True(bool condition, string what)
        {
            _checks++;
            if (!condition)
                Fail(what);
        }

        public static void Equal(object expected, object actual, string what = null)
        {
            _checks++;
            if (!Equals(expected, actual))
                Fail((what ?? "value") + ": expected <" + expected + "> but got <" + actual + ">");
        }

        private static void Fail(string message)
        {
            _failures++;
            if (_failures <= 60)
                Console.WriteLine("FAIL " + _current + ": " + message);
        }
    }
}
