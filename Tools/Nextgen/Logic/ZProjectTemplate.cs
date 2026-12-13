using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace ZamertNext.Studio
{
    public sealed class ZProjectTemplate
    {
        public const string OnObject = "object";

        public const string OnProject = "project";

        public ZText Title { get; set; } = new ZText();
        public ZText Help { get; set; } = new ZText();
        public ZText Category { get; set; } = new ZText();
        public int Order { get; set; }
        public string On { get; set; } = OnProject;
        public Dictionary<string, ZText> Texts { get; set; } = new Dictionary<string, ZText>();
        public JObject Bundle { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public bool IsPackage => ZNames.Same((string)Bundle?["Kind"], ZBundle.PackageKind);

        public static ZProjectTemplate FromJson(string json)
        {
            ZProjectTemplate template = ZJson.Read<ZProjectTemplate>(json);
            if (template?.Bundle == null)
                throw new FormatException("This file is not a template.");
            return template;
        }

        public ZBundle Open()
        {
            JObject copy = (JObject)Bundle.DeepClone();
            Translate(copy);
            return ZBundle.FromJson(copy.ToString());
        }

        private void Translate(JToken token)
        {
            if (token is JValue value && value.Type == JTokenType.String)
            {
                string text = (string)value;
                if (text.IndexOf('%') < 0)
                    return;
                foreach (KeyValuePair<string, ZText> pair in Texts)
                    text = text.Replace("%" + pair.Key + "%", pair.Value.ToString());
                value.Value = text;
                return;
            }

            foreach (JToken child in new List<JToken>(token.Children()))
                Translate(child);
        }
    }
}
