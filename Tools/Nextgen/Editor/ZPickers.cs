using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext.Editor
{
    internal static class ZPickers
    {
        private static bool Shown(bool advanced) => !advanced || ZStudioSettings.ShowAdvanced;

        private static string CategoryName(string id) => Step(ZCatalogStore.Catalog.FindCategory(id)?.Title?.ToString() ?? id ?? "?");

        private static int CategoryOrder(string id) => ZCatalogStore.Catalog.FindCategory(id)?.Order ?? 999;

        private static string Step(string text) => text.Replace('/', '∕');

        private static string Both(ZText text) => text == null ? string.Empty : text.En + " " + text.Tr;

        public static void Blocks(Rect button, ZBlockDef owner, List<ZBlockDef> list, Action<ZActionDef> chosen)
        {
            ZCatalog catalog = ZCatalogStore.Catalog;
            List<ZActionDef> actions = catalog.Actions
                .Where(x => Shown(x.Advanced) && ZScriptEdit.Allowed(x.Id, owner, list, catalog))
                .OrderBy(x => CategoryOrder(x.Category)).ToList();
            if (actions.Count == 1)
            {
                chosen(actions[0]);
                return;
            }

            ZChooser.Open(button, ZText.Pick("Add a block", "Blok ekle"), actions.Select(x => new ZChooser.Line
            {
                Path = CategoryName(x.Category) + "/" + Step(x.Title.ToString()), Help = x.Help?.ToString(), Keywords = Both(x.Title) + " " + x.Keywords + " " + x.Id,
                Color = ZStyles.CategoryColor(x.Category), Chosen = () => chosen(x),
            }));
        }

        public static void Events(Rect button, ZamertLogic logic, bool package, Action<ZEventDef> chosen)
        {
            HashSet<string> beside = new HashSet<string>(logic.GetComponents<ZamertComponent>().Where(x => x.OwnerKind != null).Select(x => x.OwnerKind));
            if (!package)
                beside.Add("object");
            bool Here(ZEventDef definition) => definition.Owner != null && beside.Contains(definition.Owner);

            string here = ZText.Pick("★ About this object", "★ Bu objeyle ilgili");
            ZChooser.Open(button, ZText.Pick("When…", "Ne zaman…"), ZCatalogStore.Catalog.Events
                .Where(x => Shown(x.Advanced) && !(package && x.Owner == "object"))
                .OrderBy(x => Here(x) ? 0 : 1).ThenBy(x => CategoryOrder(x.Category))
                .Select(x => new ZChooser.Line
                {
                    Path = (Here(x) ? here : CategoryName(x.Category)) + "/" + Step(x.Title.ToString()), Help = x.Help?.ToString(), Keywords = Both(x.Title) + " " + x.Keywords + " " + x.Id,
                    Color = ZStyles.CategoryColor(x.Category), Chosen = () => chosen(x),
                }), 380f);
        }

        public static void Values(Rect button, ZScope scope, ZType expected, Func<string, List<ZChoice>> names, Action<ZValueChoice> chosen)
        {
            Rect screen = Event.current == null ? button : GUIUtility.GUIToScreenRect(button);
            EditorWindow asker = EditorWindow.focusedWindow;
            Show(button, ZText.Pick("Choose a value", "Değer seç"), ZValueMenu.Build(ZCatalogStore.Catalog, scope, expected).OrderBy(x => x.Fits ? 0 : 1), choice =>
            {
                if (choice.Ask == null)
                {
                    chosen(choice);
                    return;
                }

                List<ZChoice> list = names(choice.Ask);
                if (list.Count == 0)
                {
                    Tell(asker, ZFieldModel.WhyEmpty(choice.Ask).ToString());
                    return;
                }

                EditorApplication.delayCall += () => Names(screen, choice.Path.Substring(choice.Path.LastIndexOf('/') + 1), list, picked =>
                {
                    choice.Insert = choice.Complete(picked);
                    chosen(choice);
                });
            });
        }

        public static void Targets(Rect button, ZScope scope, bool listsOnly, Action<ZValueChoice> chosen)
        {
            Show(button, ZText.Pick("What to change", "Ne değişecek"), ZValueMenu.Targets(ZCatalogStore.Catalog, scope, listsOnly), chosen);
        }

        public static void Tell(EditorWindow window, string text)
        {
            if (window != null)
                window.ShowNotification(new GUIContent(text));
        }

        private static void Show(Rect button, string title, IEnumerable<ZValueChoice> choices, Action<ZValueChoice> chosen)
        {
            ZChooser.Open(button, title, choices.Select(x => new ZChooser.Line { Path = x.Path, Detail = x.Type?.Label(), Help = x.Help, Keywords = x.Insert, Chosen = () => chosen(x) }), 440f);
        }

        public static void Names(Rect button, string title, List<ZChoice> names, Action<string> chosen)
        {
            ZChooser.Open(button, title, names.Select(x =>
            {
                string label = x.Label == null ? x.Value : x.Label.ToString();
                int dot = x.Value.IndexOf('.');
                bool grouped = dot > 0 && names.Count > 60;
                return new ZChooser.Line
                {
                    Path = grouped ? x.Value.Substring(0, dot) + "/" + x.Value.Substring(dot + 1) : Step(label),
                    Detail = grouped || label == x.Value ? null : x.Value, Keywords = Both(x.Label), Chosen = () => chosen(x.Value),
                };
            }));
        }

        public static void Enum(Rect button, ZEnumDef enumeration, Action<string> chosen)
        {
            Names(button, enumeration.Name, enumeration.Values.Select(x => new ZChoice(x, enumeration.LabelOf(x), enumeration.LabelOf(x))).ToList(), chosen);
        }
    }
}
