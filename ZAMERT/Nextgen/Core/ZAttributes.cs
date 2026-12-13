using System;

namespace ZamertNext
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ZLibraryAttribute : Attribute
    {
        public ZLibraryAttribute(string category)
        {
            Category = category;
        }

        public string Category { get; }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZActionAttribute : Attribute
    {
        public ZActionAttribute(string id, string title, string titleTr)
        {
            Id = id;
            Title = title;
            TitleTr = titleTr;
        }

        public string Id { get; }
        public string Title { get; }
        public string TitleTr { get; }

        public string Sentence { get; set; }

        public string SentenceTr { get; set; }
        public string Help { get; set; }
        public string HelpTr { get; set; }

        public string Keywords { get; set; }

        public string Category { get; set; }

        public string Returns { get; set; }

        public bool Waits { get; set; }

        public bool Advanced { get; set; }

        public string Guard { get; set; }
    }

    [AttributeUsage(AttributeTargets.Parameter)]
    public sealed class ZParamAttribute : Attribute
    {
        public ZParamAttribute(string label, string labelTr)
        {
            Label = label;
            LabelTr = labelTr;
        }

        public string Label { get; }
        public string LabelTr { get; }
        public string Help { get; set; }
        public string HelpTr { get; set; }

        public string Default { get; set; }

        public bool Optional { get; set; }

        public string Picker { get; set; }

        public string Choices { get; set; }

        public string Type { get; set; }

        public double Min { get; set; } = double.NaN;
        public double Max { get; set; } = double.NaN;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZFunctionAttribute : Attribute
    {
        public ZFunctionAttribute(string help, string helpTr)
        {
            Help = help;
            HelpTr = helpTr;
        }

        public string Help { get; }
        public string HelpTr { get; }

        public string Name { get; set; }

        public string Returns { get; set; }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZMemberAttribute : Attribute
    {
        public ZMemberAttribute(string help, string helpTr)
        {
            Help = help;
            HelpTr = helpTr;
        }

        public string Help { get; }
        public string HelpTr { get; }
        public string Name { get; set; }

        public string Setter { get; set; }

        public string Returns { get; set; }

        public string On { get; set; }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZGlobalAttribute : Attribute
    {
        public ZGlobalAttribute(string name, string help, string helpTr)
        {
            Name = name;
            Help = help;
            HelpTr = helpTr;
        }

        public string Name { get; }
        public string Help { get; }
        public string HelpTr { get; }
    }
}
