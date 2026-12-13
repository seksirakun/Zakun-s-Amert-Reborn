using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;

namespace ZamertNext
{
    public static class ZLog
    {
        private const float RepeatSeconds = 60f;
        private const int MaxProblems = 200;

        public sealed class Entry
        {
            public string Project;
            public string Place;
            public string Message;
            public string Details;
            public int Count;
            public float ShownAt;
            public DateTime Time;

            public override string ToString()
            {
                return "[" + Time.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "] " + Project
                    + (string.IsNullOrEmpty(Place) ? string.Empty : " › " + Place) + ": " + Message + (Count > 1 ? " (x" + Count + ")" : string.Empty);
            }
        }

        private static readonly Dictionary<string, Entry> Problems = new Dictionary<string, Entry>(StringComparer.Ordinal);

        public static void Info(string message) => Logger.Info(message);

        public static void Warn(string message) => Logger.Warn(message);

        public static void Error(string message) => Logger.Error(message);

        public static IReadOnlyList<Entry> Recent => Problems.Values.OrderByDescending(x => x.Time).ToList();

        public static void ClearProblems() => Problems.Clear();

        internal static void Forget(string project)
        {
            foreach (string key in Problems.Where(x => x.Value.Project == project).Select(x => x.Key).ToList())
                Problems.Remove(key);
        }

        internal static void Problem(ZProject project, ZPlace place, string message)
        {
            Add(project?.Name ?? "ZAMERT", place?.Label, message, null);
        }

        internal static void Problem(ZProject project, ZPlace place, Exception error)
        {
            Add(project?.Name ?? "ZAMERT", place?.Label, error.GetType().Name + ": " + error.Message, error.StackTrace);
        }

        private static void Add(string project, string place, string message, string details)
        {
            string key = project + "\n" + place + "\n" + message;
            float now = UnityEngine.Time.unscaledTime;
            if (!Problems.TryGetValue(key, out Entry entry))
            {
                if (Problems.Count >= MaxProblems)
                    Problems.Remove(Problems.OrderBy(x => x.Value.Time).First().Key);
                entry = new Entry { Project = project, Place = place, Message = message, Details = details, ShownAt = -1000f };
                Problems[key] = entry;
            }

            entry.Count++;
            entry.Time = DateTime.Now;
            if (now - entry.ShownAt < RepeatSeconds)
                return;

            entry.ShownAt = now;
            StringBuilder text = new StringBuilder(entry.ToString());
            if (!string.IsNullOrEmpty(details) && ZNextgen.Settings.ShowDetails)
                text.Append('\n').Append(details);
            Logger.Warn(text.ToString());
        }

        internal static void Compile(ZProgram program, string file)
        {
            ZDiagnostics diagnostics = program.Diagnostics;
            if (diagnostics.Items.Count == 0)
                return;

            int broken = program.Scripts.Sum(x => x.Triggers.Count(t => t.Broken));
            StringBuilder text = new StringBuilder();
            text.Append('\'').Append(program.Bundle.Name).Append("': ")
                .Append(ZText.Pick(ZText.F("{0} errors, {1} warnings", diagnostics.Errors, diagnostics.Warnings),
                    ZText.FTr("{0} hata, {1} uyarı", diagnostics.Errors, diagnostics.Warnings)));
            if (broken > 0)
                text.Append(ZText.Pick(ZText.F(". {0} events are switched off until they are fixed.", broken), ZText.FTr(". {0} olay düzeltilene kadar kapalı.", broken)));
            foreach (ZDiagnostic item in diagnostics.Items.OrderByDescending(x => x.Severity).Take(25))
                text.Append("\n  ").Append(item.Severity == ZSeverity.Error ? ZText.Pick("ERROR ", "HATA ") : ZText.Pick("warning ", "uyarı ")).Append(item);
            if (diagnostics.Items.Count > 25)
                text.Append("\n  … ").Append(diagnostics.Items.Count - 25);

            if (diagnostics.HasErrors)
                Logger.Error(text.ToString());
            else
                Logger.Warn(text.ToString());
        }

        internal static void Trace(ZContext context, ZBlockCode block)
        {
            StringBuilder text = new StringBuilder("[trace] ").Append(context.Project.Name).Append(" › ").Append(block.Place?.Label);
            for (int i = 0; i < block.Args.Length && i < block.Action.Params.Count; i++)
            {
                if (block.Args[i] == null || block.Action.Params[i].Type == ZParamKind.Target || block.Action.Params[i].Type == ZParamKind.LocalName)
                    continue;

                string value;
                try { value = ZValues.ToText(ZEvaluator.Evaluate(block.Args[i], context)); }
                catch (Exception error) { value = error.Message; }
                if (value.Length > 60)
                    value = value.Substring(0, 60) + "…";
                text.Append(i == 0 ? " | " : ", ").Append(block.Action.Params[i].Name).Append('=').Append(value.Replace('\n', ' '));
            }

            Logger.Info(text.ToString());
        }
    }
}
