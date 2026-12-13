using System.Collections.Generic;

namespace ZamertNext
{
    internal static partial class ZCatalogTexts
    {
        private sealed class EventText
        {
            public string En;
            public string Tr;
            public string HelpEn;
            public string HelpTr;
            public string Category;
            public string Keywords;
            public bool Advanced;
            public bool Frequent;
        }

        private static readonly Dictionary<string, EventText> Events = new Dictionary<string, EventText>(ZNames.Comparer);
        private static readonly Dictionary<string, ZText> Members = new Dictionary<string, ZText>(ZNames.Comparer);
        private static readonly Dictionary<string, ZText> EventValues = new Dictionary<string, ZText>(ZNames.Comparer);
        private static readonly Dictionary<string, Dictionary<string, ZText>> EnumLabels = new Dictionary<string, Dictionary<string, ZText>>(ZNames.Comparer);

        static partial void FillEvents();

        static partial void FillMembers();

        static partial void FillEnums();

        private static void Event(string id, string en, string tr, string helpEn = null, string helpTr = null, string category = null, string keywords = null, bool advanced = false, bool frequent = false)
        {
            Events[id] = new EventText { En = en, Tr = tr, HelpEn = helpEn, HelpTr = helpTr, Category = category, Keywords = keywords, Advanced = advanced, Frequent = frequent };
        }

        private static void Member(string path, string en, string tr) => Members[path] = new ZText(en, tr);

        private static void EventValue(string name, string en, string tr) => EventValues[name] = new ZText(en, tr);

        private static void EnumLabel(string enumName, string value, string en, string tr)
        {
            if (!EnumLabels.TryGetValue(enumName, out Dictionary<string, ZText> labels))
                EnumLabels[enumName] = labels = new Dictionary<string, ZText>(ZNames.Comparer);
            labels[value] = new ZText(en, tr);
        }

        internal static void Apply(ZCatalog catalog)
        {
            if (Events.Count == 0)
            {
                FillEvents();
                FillMembers();
                FillEnums();
            }

            foreach (ZEventDef definition in catalog.Events)
            {
                foreach (ZValueDef value in definition.Values)
                    if (value.Help == null && EventValues.TryGetValue(value.Name, out ZText valueHelp))
                        value.Help = valueHelp;

                if (!Events.TryGetValue(definition.Id, out EventText text))
                    continue;
                definition.Title = new ZText(text.En, text.Tr);
                if (text.HelpEn != null || text.HelpTr != null)
                    definition.Help = new ZText(text.HelpEn, text.HelpTr);
                definition.Category = text.Category ?? definition.Category;
                definition.Keywords = text.Keywords ?? definition.Keywords;
                definition.Advanced |= text.Advanced;
                definition.Frequent |= text.Frequent;
            }

            foreach (ZTypeDef type in catalog.Types)
                foreach (ZValueDef member in type.Members)
                    if (member.Help == null && Members.TryGetValue(type.Name + "." + member.Name, out ZText memberHelp))
                        member.Help = memberHelp;

            foreach (ZEnumDef enumeration in catalog.Enums)
            {
                if (!EnumLabels.TryGetValue(enumeration.Name, out Dictionary<string, ZText> labels))
                    continue;
                foreach (string value in enumeration.Values)
                {
                    if (!labels.TryGetValue(value, out ZText label))
                        continue;
                    enumeration.Labels = enumeration.Labels ?? new Dictionary<string, ZText>();
                    enumeration.Labels[value] = label;
                }
            }
        }
    }
}
