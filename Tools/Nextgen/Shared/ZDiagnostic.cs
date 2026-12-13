using System.Collections.Generic;

namespace ZamertNext
{
    public enum ZSeverity
    {
        Info,
        Warning,
        Error,
    }

    public sealed class ZPlace
    {
        public string Script { get; set; }
        public string Trigger { get; set; }
        public string Block { get; set; }
        public string Field { get; set; }

        public string Definition { get; set; }

        public string Label { get; set; }

        public ZPlace With(string field, string fieldLabel)
        {
            return new ZPlace
            {
                Script = Script,
                Trigger = Trigger,
                Block = Block,
                Field = field,
                Definition = Definition,
                Label = string.IsNullOrEmpty(fieldLabel) ? Label : string.IsNullOrEmpty(Label) ? fieldLabel : Label + " › " + fieldLabel,
            };
        }

        public override string ToString() => Label ?? string.Empty;
    }

    public sealed class ZDiagnostic
    {
        public ZSeverity Severity { get; set; }
        public ZText Message { get; set; }
        public ZPlace Place { get; set; }

        public int Start { get; set; }

        public int Length { get; set; }

        public string Suggestion { get; set; }

        public override string ToString()
        {
            string where = Place != null && !string.IsNullOrEmpty(Place.Label) ? Place.Label + ": " : string.Empty;
            return where + Message;
        }
    }

    public sealed class ZDiagnostics
    {
        public List<ZDiagnostic> Items { get; } = new List<ZDiagnostic>();

        public int Errors { get; private set; }
        public int Warnings { get; private set; }
        public bool HasErrors => Errors > 0;

        public ZDiagnostic Add(ZSeverity severity, ZPlace place, string en, string tr, int start = 0, int length = 0, string suggestion = null)
        {
            ZDiagnostic item = new ZDiagnostic
            {
                Severity = severity,
                Message = new ZText(en, tr),
                Place = place,
                Start = start,
                Length = length,
                Suggestion = suggestion,
            };
            Items.Add(item);
            if (severity == ZSeverity.Error)
                Errors++;
            else if (severity == ZSeverity.Warning)
                Warnings++;
            return item;
        }

        public ZDiagnostic Error(ZPlace place, string en, string tr, int start = 0, int length = 0, string suggestion = null)
            => Add(ZSeverity.Error, place, en, tr, start, length, suggestion);

        public ZDiagnostic Warn(ZPlace place, string en, string tr, int start = 0, int length = 0, string suggestion = null)
            => Add(ZSeverity.Warning, place, en, tr, start, length, suggestion);
    }
}
