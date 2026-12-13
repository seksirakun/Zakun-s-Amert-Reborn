using System.Collections.Generic;

namespace ZamertNext
{
    public static class ZFlow
    {
        public const string If = "flow.if";
        public const string Switch = "flow.switch";
        public const string Case = "flow.case";
        public const string Repeat = "flow.repeat";
        public const string While = "flow.while";
        public const string ForEach = "flow.foreach";
        public const string ForEachPlayer = "flow.foreachplayer";
        public const string Break = "flow.break";
        public const string Continue = "flow.continue";
        public const string Stop = "flow.stop";
        public const string StopOthers = "flow.stopothers";
        public const string Return = "flow.return";
        public const string Wait = "flow.wait";
        public const string WaitUntil = "flow.waituntil";
        public const string Background = "flow.background";
        public const string After = "flow.after";
        public const string Every = "flow.every";
        public const string Chance = "flow.chance";
        public const string Random = "flow.random";
        public const string RandomCase = "flow.randomcase";
        public const string Cooldown = "flow.cooldown";
        public const string Once = "flow.once";
        public const string Group = "flow.group";
        public const string Comment = "flow.comment";
        public const string Call = "flow.call";
        public const string Set = "var.set";
        public const string Add = "var.add";
        public const string ListAdd = "list.add";
        public const string ListRemove = "list.remove";
        public const string ListClear = "list.clear";

        public const string ApiCall = "api.call";

        public const string Cancel = "event.cancel";
        public const string Allow = "event.allow";

        public const string InputPrefix = "$";

        public const string Category = "flow";
        public const string VariableCategory = "data";

        public static IEnumerable<ZActionDef> Definitions()
        {
            ZText then = new ZText("Then", "Öyleyse");
            ZText otherwise = new ZText("Otherwise", "Değilse");
            ZText inside = new ZText("Do", "Yap");

            yield return new ZActionDef
            {
                Id = If, Category = Category, Flow = true, HasBody = true, HasElse = true, BodyLabel = then, ElseLabel = otherwise,
                Title = new ZText("If", "Eğer"),
                Sentence = new ZText("If {Condition}", "Eğer {Condition}"),
                Help = new ZText("Runs the first list when the condition holds, the second list when it does not.", "Koşul doğruysa birinci listeyi, değilse ikinci listeyi çalıştırır."),
                Keywords = "condition check koşul şart else",
                Params = { Condition("Condition", "Condition", "Koşul", "true") },
            };
            yield return new ZActionDef
            {
                Id = Switch, Category = Category, Flow = true, HasBody = true, HasElse = true, ChildTypes = new List<string> { Case },
                BodyLabel = new ZText("Cases", "Durumlar"), ElseLabel = new ZText("No case matched", "Hiçbiri değilse"),
                Title = new ZText("Choose by value", "Değere göre seç"),
                Sentence = new ZText("Depending on {Value}", "{Value} değerine göre"),
                Help = new ZText("Runs the first case whose value matches.", "Değeri tutan ilk durumu çalıştırır."),
                Keywords = "switch case select durum seçim",
                Params = { Value("Value", "Value", "Değer", null) },
            };
            yield return new ZActionDef
            {
                Id = Case, Category = Category, Flow = true, HasBody = true, ParentTypes = new List<string> { Switch }, BodyLabel = inside,
                Title = new ZText("Case", "Durum"),
                Sentence = new ZText("When it is {Value}", "{Value} ise"),
                Help = new ZText("Several values at once: [ClassD, Scientist].", "Aynı anda birden çok değer: [ClassD, Scientist]."),
                Params = { Value("Value", "Value", "Değer", null) },
            };
            yield return new ZActionDef
            {
                Id = Repeat, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("Repeat", "Tekrarla"),
                Sentence = new ZText("Repeat {Count} times", "{Count} kez tekrarla"),
                Help = new ZText("Runs the list several times. The counter starts at 1.", "Listeyi birkaç kez çalıştırır. Sayaç 1'den başlar."),
                Keywords = "loop for times döngü kere",
                Params =
                {
                    Number("Count", "How many times", "Kaç kez", "3", 0),
                    Local("Counter", "Counter name", "Sayaç adı", "i"),
                },
                BodyLocals = new List<ZBodyLocalDef> { new ZBodyLocalDef { NameFrom = "Counter", Type = "number" } },
            };
            yield return new ZActionDef
            {
                Id = While, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("Repeat while", "Olduğu sürece tekrarla"),
                Sentence = new ZText("While {Condition}", "{Condition} olduğu sürece"),
                Help = new ZText("Repeats as long as the condition holds. Put a Wait inside, otherwise it runs as fast as it can.", "Koşul doğru kaldıkça tekrarlar. İçine bir Bekle koy, yoksa olabildiğince hızlı döner."),
                Keywords = "loop döngü",
                Params = { Condition("Condition", "Condition", "Koşul", "true") },
            };
            yield return new ZActionDef
            {
                Id = ForEach, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("For each in list", "Listedeki her biri için"),
                Sentence = new ZText("For each {Name} in {List}", "{List} içindeki her {Name} için"),
                Help = new ZText("Runs the blocks once for every element, with the element under the name you choose.", "Blokları her eleman için bir kez çalıştırır. Eleman, seçtiğin isimle kullanılır."),
                Keywords = "loop döngü foreach",
                Params =
                {
                    new ZParamDef { Name = "List", Type = "list:any", Label = new ZText("List", "Liste") },
                    Local("Name", "Name of one", "Birinin adı", "item"),
                },
                BodyLocals = new List<ZBodyLocalDef> { new ZBodyLocalDef { NameFrom = "Name", ElementOf = "List" } },
            };
            yield return new ZActionDef
            {
                Id = ForEachPlayer, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("For each player", "Her oyuncu için"),
                Sentence = new ZText("For each player in {Players}", "{Players} içindeki her oyuncu için"),
                Help = new ZText("Inside, 'player' is the one being handled.", "İçeride 'player', sırası gelen oyuncudur."),
                Keywords = "loop döngü everyone herkes",
                Params = { new ZParamDef { Name = "Players", Type = "list:Player", Default = "everyone", Label = new ZText("Players", "Oyuncular") } },
                BodyLocals = new List<ZBodyLocalDef> { new ZBodyLocalDef { Name = ZBinder.PlayerSymbol, Type = ZType.PlayerName } },
            };
            yield return new ZActionDef
            {
                Id = Break, Category = Category, Flow = true,
                Title = new ZText("Leave the loop", "Döngüden çık"), Sentence = new ZText("Leave the loop", "Döngüden çık"),
                Help = new ZText("Ends the loop it is in and continues after it.", "İçinde olduğu döngüyü bitirir, altından devam eder."),
                Keywords = "break",
            };
            yield return new ZActionDef
            {
                Id = Continue, Category = Category, Flow = true,
                Title = new ZText("Skip to the next repeat", "Sıradaki tekrara geç"), Sentence = new ZText("Skip to the next repeat", "Sıradaki tekrara geç"),
                Help = new ZText("Skips the rest of this repeat.", "Bu tekrarın kalanını atlar."),
                Keywords = "continue atla",
            };
            yield return new ZActionDef
            {
                Id = Stop, Category = Category, Flow = true,
                Title = new ZText("Stop here", "Burada dur"), Sentence = new ZText("Stop here", "Burada dur"),
                Help = new ZText("Ends this run. Other runs go on. Inside a function it only ends the function.", "Bu çalışmayı bitirir, diğerleri sürer. Fonksiyon içinde sadece fonksiyonu bitirir."),
                Keywords = "end exit bitir",
            };
            yield return new ZActionDef
            {
                Id = StopOthers, Category = Category, Flow = true,
                Title = new ZText("Stop waiting runs", "Bekleyen çalışmaları durdur"),
                Sentence = new ZText("Stop waiting runs of {What}", "Bekleyen çalışmaları durdur: {What}"),
                Help = new ZText("Ends runs that are still waiting, for example a countdown that must not finish any more.", "Hâlâ bekleyen çalışmaları bitirir, örneğin artık tamamlanmaması gereken bir geri sayımı."),
                Keywords = "cancel timer iptal sayaç",
                Params =
                {
                    new ZParamDef
                    {
                        Name = "What", Type = "text", Default = "script", Label = new ZText("Which", "Hangileri"),
                        Choices = new List<ZChoice>
                        {
                            new ZChoice("trigger", "this event", "bu olay"),
                            new ZChoice("script", "this script", "bu script"),
                            new ZChoice("project", "everything of this schematic or package", "bu schematic'in ya da paketin hepsi"),
                        },
                    },
                },
            };
            yield return new ZActionDef
            {
                Id = Return, Category = Category, Flow = true,
                Title = new ZText("Give back a result", "Sonuç döndür"), Sentence = new ZText("Give back {Value}", "{Value} döndür"),
                Help = new ZText("Ends the function and hands the value to the block that called it.", "Fonksiyonu bitirir ve değeri onu çağıran bloğa verir."),
                Keywords = "return",
                Params = { Value("Value", "Value", "Değer", null) },
            };
            yield return new ZActionDef
            {
                Id = Wait, Category = Category, Flow = true, Waits = true,
                Title = new ZText("Wait", "Bekle"), Sentence = new ZText("Wait {Seconds} seconds", "{Seconds} saniye bekle"),
                Help = new ZText("Pauses this run. The server goes on.", "Bu çalışmayı duraklatır. Sunucu devam eder."),
                Keywords = "delay sleep süre",
                Params = { Number("Seconds", "Seconds", "Saniye", "1", 0) },
            };
            yield return new ZActionDef
            {
                Id = WaitUntil, Category = Category, Flow = true, Waits = true, HasElse = true, ElseLabel = new ZText("When the time runs out", "Süre dolarsa"),
                Title = new ZText("Wait until", "Olana kadar bekle"), Sentence = new ZText("Wait until {Condition}", "{Condition} olana kadar bekle"),
                Help = new ZText("Continues as soon as the condition holds. The limit stops it from waiting forever.", "Koşul doğru olunca devam eder. Süre sınırı sonsuza kadar beklemesini önler."),
                Params =
                {
                    Condition("Condition", "Condition", "Koşul", "true"),
                    Number("Limit", "Wait at most (seconds, 0 = no limit)", "En fazla bekle (saniye, 0 = sınırsız)", "60", 0),
                },
            };
            yield return new ZActionDef
            {
                Id = Background, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("Do at the same time", "Aynı anda yap"), Sentence = new ZText("At the same time", "Aynı anda"),
                Help = new ZText("Runs the list on the side. The blocks below do not wait for it. It gets its own copy of temporary variables.", "Listeyi yan tarafta çalıştırır. Alttaki bloklar onu beklemez. Geçici değişkenlerin kendi kopyasını alır."),
                Keywords = "parallel async paralel",
            };
            yield return new ZActionDef
            {
                Id = After, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("Do later", "Sonra yap"), Sentence = new ZText("{Seconds} seconds later", "{Seconds} saniye sonra"),
                Help = new ZText("Runs the list after a delay without holding up the blocks below.", "Listeyi bir süre sonra çalıştırır, alttaki blokları bekletmez."),
                Keywords = "delay timer gecikme",
                Params = { Number("Seconds", "Seconds", "Saniye", "5", 0) },
            };
            yield return new ZActionDef
            {
                Id = Every, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("Do again and again", "Belirli aralıkla yap"), Sentence = new ZText("Every {Seconds} seconds, {Times} times", "Her {Seconds} saniyede bir, {Times} kez"),
                Help = new ZText("Repeats on the side. 0 keeps going until stopped with 'Stop here' or 'Stop waiting runs'.", "Yan tarafta tekrarlar. 0 yazarsan 'Burada dur' ya da 'Bekleyen çalışmaları durdur' ile durdurulana kadar sürer."),
                Keywords = "timer interval aralık",
                Params =
                {
                    Number("Seconds", "Seconds", "Saniye", "1", 0.05),
                    Number("Times", "How many times (0 = endless)", "Kaç kez (0 = sonsuz)", "0", 0),
                },
            };
            yield return new ZActionDef
            {
                Id = Chance, Category = Category, Flow = true, HasBody = true, HasElse = true, BodyLabel = new ZText("Lucky", "Tutarsa"), ElseLabel = new ZText("Not lucky", "Tutmazsa"),
                Title = new ZText("By chance", "Şansa bağlı"), Sentence = new ZText("With a {Percent}% chance", "%{Percent} ihtimalle"),
                Help = new ZText("Rolls once and runs one of the two lists.", "Bir kez zar atar ve iki listeden birini çalıştırır."),
                Keywords = "random luck rastgele ihtimal olasılık",
                Params = { new ZParamDef { Name = "Percent", Type = "number", Default = "50", Min = 0, Max = 100, Label = new ZText("Percent", "Yüzde") } },
            };
            yield return new ZActionDef
            {
                Id = Random, Category = Category, Flow = true, HasBody = true, ChildTypes = new List<string> { RandomCase }, BodyLabel = new ZText("Options", "Seçenekler"),
                Title = new ZText("Pick one at random", "Rastgele birini seç"), Sentence = new ZText("Pick one of these at random", "Bunlardan rastgele birini seç"),
                Help = new ZText("Runs exactly one of the options. A bigger weight comes up more often.", "Seçeneklerden tam birini çalıştırır. Ağırlığı büyük olan daha sık çıkar."),
                Keywords = "random rastgele",
            };
            yield return new ZActionDef
            {
                Id = RandomCase, Category = Category, Flow = true, HasBody = true, ParentTypes = new List<string> { Random }, BodyLabel = inside,
                Title = new ZText("Option", "Seçenek"), Sentence = new ZText("Option with weight {Weight}", "Ağırlığı {Weight} olan seçenek"),
                Params = { Number("Weight", "Weight", "Ağırlık", "1", 0) },
            };
            yield return new ZActionDef
            {
                Id = Cooldown, Category = Category, Flow = true, HasBody = true, HasElse = true,
                BodyLabel = new ZText("Ready", "Hazırsa"), ElseLabel = new ZText("Still cooling down ('remaining' holds the seconds)", "Henüz dolmadıysa ('remaining' kalan saniye)"),
                Title = new ZText("Cooldown", "Bekleme süresi"), Sentence = new ZText("At most once every {Seconds} seconds", "En fazla {Seconds} saniyede bir"),
                Help = new ZText("Runs the first list when the time has passed, otherwise the second.", "Süre dolduysa birinci listeyi, dolmadıysa ikincisini çalıştırır."),
                Keywords = "limit süre",
                Params =
                {
                    Number("Seconds", "Seconds", "Saniye", "10", 0),
                    new ZParamDef { Name = "For", Type = ZType.PlayerName, Optional = true, Default = null, Label = new ZText("Separately for (empty = shared)", "Kime özel (boş = ortak)") },
                },
                BodyLocals = new List<ZBodyLocalDef> { new ZBodyLocalDef { Name = "remaining", Type = "number" } },
            };
            yield return new ZActionDef
            {
                Id = Once, Category = Category, Flow = true, HasBody = true, HasElse = true,
                BodyLabel = new ZText("First time", "İlk sefer"), ElseLabel = new ZText("Every time after that", "Sonraki seferler"),
                Title = new ZText("Only once", "Sadece bir kez"), Sentence = new ZText("Only once per round", "Rauntta sadece bir kez"),
                Help = new ZText("Runs the first list one time per round, or one time per round for each player.", "Birinci listeyi rauntta bir kez, ya da oyuncu başına bir kez çalıştırır."),
                Params =
                {
                    new ZParamDef { Name = "For", Type = ZType.PlayerName, Optional = true, Label = new ZText("Separately for (empty = shared)", "Kime özel (boş = ortak)") },
                },
            };
            yield return new ZActionDef
            {
                Id = Group, Category = Category, Flow = true, HasBody = true, BodyLabel = inside,
                Title = new ZText("Group", "Grup"), Sentence = new ZText("{Name}", "{Name}"),
                Help = new ZText("Keeps blocks together under a headline. Changes nothing else.", "Blokları bir başlık altında toplar. Başka bir etkisi yok."),
                Keywords = "folder region klasör",
                Params = { new ZParamDef { Name = "Name", Type = "text", Default = "", Optional = true, Label = new ZText("Headline", "Başlık") } },
            };
            yield return new ZActionDef
            {
                Id = Comment, Category = Category, Flow = true,
                Title = new ZText("Note", "Not"), Sentence = new ZText("{Text}", "{Text}"),
                Help = new ZText("A note to yourself. Does nothing.", "Kendine not. Hiçbir şey yapmaz."),
                Keywords = "comment yorum açıklama",
                Params = { new ZParamDef { Name = "Text", Type = "text", Default = "", Optional = true, Picker = "multiline", Label = new ZText("Text", "Yazı") } },
            };
            yield return new ZActionDef
            {
                Id = Call, Category = Category, Flow = true, Waits = true, Returns = "any",
                Title = new ZText("Run a function", "Fonksiyon çalıştır"), Sentence = new ZText("Run {Function}", "{Function} çalıştır"),
                Help = new ZText("Runs a function of this project and waits until it is done.", "Bu projedeki bir fonksiyonu çalıştırır ve bitmesini bekler."),
                Keywords = "call routine çağır",
                Params = { new ZParamDef { Name = "Function", Type = "text", Picker = "function", Label = new ZText("Function", "Fonksiyon") } },
            };
            yield return new ZActionDef
            {
                Id = Set, Category = VariableCategory, Flow = true,
                Title = new ZText("Set a value", "Değer ata"), Sentence = new ZText("Set {Target} to {Value}", "{Target} = {Value}"),
                Help = new ZText("Changes a variable or a property, for example score or player.Health. A new name creates a temporary variable.", "Bir değişkeni ya da özelliği değiştirir, örneğin puan ya da player.Health. Yeni bir isim geçici değişken açar."),
                Keywords = "variable assign değişken",
                Params =
                {
                    new ZParamDef { Name = "Target", Type = ZParamKind.Target, Label = new ZText("What", "Neyi") },
                    Value("Value", "New value", "Yeni değer", null),
                },
            };
            yield return new ZActionDef
            {
                Id = Add, Category = VariableCategory, Flow = true,
                Title = new ZText("Add to a number", "Sayıya ekle"), Sentence = new ZText("Add {Amount} to {Target}", "{Target} değerine {Amount} ekle"),
                Help = new ZText("A negative amount subtracts.", "Eksi bir miktar çıkarır."),
                Keywords = "increase decrease subtract artır azalt çıkar",
                Params =
                {
                    new ZParamDef { Name = "Target", Type = ZParamKind.Target, Label = new ZText("Number", "Sayı") },
                    new ZParamDef { Name = "Amount", Type = "number", Default = "1", Label = new ZText("Amount", "Miktar") },
                },
            };
            yield return new ZActionDef
            {
                Id = ListAdd, Category = VariableCategory, Flow = true,
                Title = new ZText("Add to a list", "Listeye ekle"), Sentence = new ZText("Add {Value} to {List}", "{List} listesine {Value} ekle"),
                Help = new ZText("Turn on 'only once' to keep the same thing from being in the list twice.", "Aynı şey listeye iki kez girmesin istiyorsan 'bir kez' seçeneğini aç."),
                Keywords = "append insert koy",
                Params =
                {
                    new ZParamDef { Name = "List", Type = ZParamKind.Target, Label = new ZText("List variable", "Liste değişkeni") },
                    Value("Value", "What", "Ne", null),
                    new ZParamDef { Name = "Once", Type = "bool", Default = "false", Label = new ZText("Only once", "Bir kez") },
                },
            };
            yield return new ZActionDef
            {
                Id = ListRemove, Category = VariableCategory, Flow = true,
                Title = new ZText("Remove from a list", "Listeden çıkar"), Sentence = new ZText("Remove {Value} from {List}", "{List} listesinden {Value} çıkar"),
                Help = new ZText("Removes every element equal to the value.", "Değere eşit olan bütün elemanları çıkarır."),
                Keywords = "delete sil",
                Params =
                {
                    new ZParamDef { Name = "List", Type = ZParamKind.Target, Label = new ZText("List variable", "Liste değişkeni") },
                    Value("Value", "What", "Ne", null),
                },
            };
            yield return new ZActionDef
            {
                Id = ListClear, Category = VariableCategory, Flow = true,
                Title = new ZText("Empty a list", "Listeyi boşalt"), Sentence = new ZText("Empty {List}", "{List} listesini boşalt"),
                Help = new ZText("Removes everything from it.", "İçindeki her şeyi çıkarır."),
                Keywords = "clear temizle",
                Params = { new ZParamDef { Name = "List", Type = ZParamKind.Target, Label = new ZText("List variable", "Liste değişkeni") } },
            };
            yield return new ZActionDef
            {
                Id = ApiCall, Category = "server", Flow = true, Advanced = true, Returns = "any",
                Title = new ZText("Call a LabAPI method", "LabAPI metodu çağır"), Sentence = new ZText("{On} > {Method}", "{On} > {Method}"),
                Help = new ZText("For everything that has no block of its own. Choose the method, then fill in what it needs.", "Kendi bloğu olmayan her şey için. Metodu seç, sonra istediklerini doldur."),
                Keywords = "exiled plugin code kod function",
                Params =
                {
                    new ZParamDef { Name = "Method", Type = "text", Picker = "method", Label = new ZText("Method", "Metot") },
                    new ZParamDef { Name = "On", Type = "any", Optional = true, Label = new ZText("On what", "Neyin üzerinde") },
                },
            };
            yield return new ZActionDef
            {
                Id = Cancel, Category = "event", Flow = true, NeedsEvent = true,
                Title = new ZText("Cancel the event", "Olayı iptal et"), Sentence = new ZText("Cancel the event", "Olayı iptal et"),
                Help = new ZText("Stops the game from doing what it was about to do. Must come before any Wait.", "Oyunun yapmak üzere olduğu şeyi durdurur. Her Bekle bloğundan önce gelmeli."),
                Keywords = "deny block prevent engelle önle",
            };
            yield return new ZActionDef
            {
                Id = Allow, Category = "event", Flow = true, NeedsEvent = true, Advanced = true,
                Title = new ZText("Allow the event", "Olaya izin ver"), Sentence = new ZText("Allow the event", "Olaya izin ver"),
                Help = new ZText("Takes back a cancel made by an earlier script.", "Daha önceki bir scriptin iptalini geri alır."),
            };
        }

        private static ZParamDef Condition(string name, string en, string tr, string value)
        {
            return new ZParamDef { Name = name, Type = ZParamKind.Condition, Default = value, Label = new ZText(en, tr) };
        }

        private static ZParamDef Number(string name, string en, string tr, string value, double min)
        {
            return new ZParamDef { Name = name, Type = "number", Default = value, Min = min, Label = new ZText(en, tr) };
        }

        private static ZParamDef Value(string name, string en, string tr, string value)
        {
            return new ZParamDef { Name = name, Type = "any", Default = value, Label = new ZText(en, tr) };
        }

        private static ZParamDef Local(string name, string en, string tr, string value)
        {
            return new ZParamDef { Name = name, Type = ZParamKind.LocalName, Default = value, Label = new ZText(en, tr) };
        }
    }
}
