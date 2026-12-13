using LabApi.Features.Wrappers;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Data)]
    public static class DataActions
    {
        [ZAction("signal.send", "Send a signal", "Sinyal gönder", Category = ZCategories.Flow,
            Sentence = "Send the signal {name}", SentenceTr = "{name} sinyalini gönder",
            Help = "Starts every 'When a signal arrives' with this name, in this project and in all others.",
            HelpTr = "Bu isimdeki bütün 'Sinyal gelince' olaylarını başlatır; bu projede ve diğerlerinde.",
            Keywords = "message event broadcast trigger mesaj haber tetikle")]
        public static void SendSignal(
            [ZParam("Signal", "Sinyal", Picker = "signal")] string name,
            [ZParam("Player to send along", "Birlikte gönderilecek oyuncu", Optional = true)] Player player = null,
            [ZParam("Value to send along", "Birlikte gönderilecek değer", Optional = true)] object value = null)
        {
            ZSignalEvent.Instance.Fire(x => ZNames.Same(x.ArgText("Name"), name), "signal", name, "player", player, "value", value);
        }

        [ZAction("log.write", "Write to the server console", "Sunucu konsoluna yaz", Category = ZCategories.Server,
            Sentence = "Write {text} to the console", SentenceTr = "Konsola {text} yaz",
            Help = "Useful to see what a script is doing.", HelpTr = "Scriptin ne yaptığını görmek için.",
            Keywords = "log print debug")]
        public static void WriteLog(ZContext context, [ZParam("Text", "Yazı", Picker = "multiline")] string text)
        {
            ZLog.Info("[" + context.Project.Name + "] " + text);
        }
    }
}
