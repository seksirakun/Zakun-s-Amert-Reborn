using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ZamertNext.Editor
{
    [InitializeOnLoad]
    internal static class ZChecker
    {
        public sealed class Result
        {
            public ZBuiltProject Project;
            public ZKnownNames Known = new ZKnownNames();
            public List<ZDiagnostic> Problems = new List<ZDiagnostic>();

            public string IdOf(ZamertLogic logic) => Project?.Scripts.FirstOrDefault(x => x.Value == logic).Key;

            public IEnumerable<ZDiagnostic> About(ZamertComponent component)
            {
                if (Project == null)
                    return Enumerable.Empty<ZDiagnostic>();
                if (component is ZamertLogic logic)
                {
                    string script = IdOf(logic);
                    return Problems.Where(x => x.Place?.Script != null && x.Place.Script == script);
                }

                object definition = Project.Definitions.FirstOrDefault(x => x.Value == component).Key;
                string key = definition == null ? null : ZProjectBuilder.KindOf(component) + ":" + ZProjectBuilder.DefinitionId(definition);
                return Problems.Where(x => x.Place?.Definition != null && x.Place.Definition == key);
            }
        }

        private const double Delay = 0.35d;
        private static readonly Dictionary<Transform, Result> Results = new Dictionary<Transform, Result>();
        private static double _renewAt;

        static ZChecker()
        {
            EditorApplication.hierarchyChanged += Touch;
            EditorApplication.update += Update;
            Undo.undoRedoPerformed += Touch;
            ZCatalogStore.Changed += Touch;
        }

        public static event Action Renewed;

        public static void Touch() => _renewAt = EditorApplication.timeSinceStartup + Delay;

        private static void Update()
        {
            if (_renewAt <= 0d || EditorApplication.timeSinceStartup < _renewAt)
                return;
            _renewAt = 0d;
            Results.Clear();
            Renewed?.Invoke();
        }

        public static Result Of(Transform root, bool fresh = false)
        {
            if (root == null)
                return new Result();
            if (fresh && _renewAt > 0d)
                Results.Clear();
            if (!Results.TryGetValue(root, out Result result))
                Results[root] = result = Check(root);
            return result;
        }

        private static Result Check(Transform root)
        {
            Result result = new Result();
            try
            {
                result.Project = ZProjectBuilder.Build(root);
                result.Known = ZKnownNames.From(ZProjectBuilder.Roots().Where(x => x != root).Select(x => ZProjectBuilder.Build(x).Bundle));
                List<ZDiagnostic> compiled = ZCompiler.Compile(ZCatalogStore.Catalog, ZJson.Copy(result.Project.Bundle), result.Known).Diagnostics.Items;
                result.Problems = ZProjectBuilder.Locate(root, compiled).Concat(result.Project.Notes).OrderByDescending(x => x.Severity).ToList();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                result.Problems.Add(new ZDiagnostic { Severity = ZSeverity.Error, Message = new ZText(error.Message, error.Message), Place = new ZPlace { Label = "ZAMERT" } });
            }

            return result;
        }
    }
}
