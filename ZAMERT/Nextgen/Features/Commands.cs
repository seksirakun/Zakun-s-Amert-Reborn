using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using CommandSystem;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using PlayerRoles;
using RemoteAdmin;

namespace ZamertNext.Features
{
    public sealed class ZCommandUsedEvent : ZSimpleEvent
    {
        public static ZCommandUsedEvent Instance { get; private set; }

        public ZCommandUsedEvent() : base(new ZEventDef
        {
            Id = "Command.Used", Category = ZCategories.Command, Owner = "command",
            Title = new ZText("When a command is used", "Komut kullanılınca"),
            Sentence = new ZText("When the command {Command} is used", "{Command} komutu kullanılınca"),
            Help = new ZText("Runs after the words typed were checked. Every input of the command is a value with its own name. Leave the command empty to listen to all commands of this project.",
                "Yazılanlar kontrol edildikten sonra çalışır. Komutun her girdisi kendi adıyla bir değerdir. Komutu boş bırakırsan bu projenin bütün komutlarını dinler."),
            Keywords = "command chat console admin komut yaz konsol",
            Params = { new ZParamDef { Name = "Command", Type = "text", Picker = "command", Optional = true, Label = new ZText("Command", "Komut") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("Who typed the command. Empty in the server console.", "Komutu yazan kişi. Sunucu konsolunda boştur.") },
                new ZValueDef { Name = "arguments", Type = "text", Help = new ZText("Everything typed after the command name.", "Komut adından sonra yazılan her şey.") },
            },
        })
        {
            Instance = this;
        }
    }

    [ZLibrary(ZCategories.Command)]
    public static class CommandActions
    {
        [ZAction("command.reply", "Answer the command", "Komutu cevapla",
            Sentence = "Answer the command with {text}", SentenceTr = "Komutu şu cevapla: {text}",
            Help = "Sets what the player sees after typing the command. Use it before any wait. Without it they only see a short confirmation.",
            HelpTr = "Komutu yazan kişinin göreceği cevabı belirler. Herhangi bir beklemeden önce kullan. Kullanmazsan kısa bir onay görür.",
            Keywords = "reply response answer message cevap yanıt mesaj")]
        public static void Reply(ZContext context,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("It worked", "Başarılı", Default = "true", Help = "Failed answers are shown in red.", HelpTr = "Başarısız cevaplar kırmızı görünür.")] bool success = true)
        {
            if (context.Event == null || !ZNames.Same(context.Event.Definition.Id, "Command.Used"))
            {
                context.Report(ZText.Pick("This block only works under 'When a command is used'.", "Bu blok sadece 'Komut kullanılınca' olayında çalışır."));
                return;
            }

            if (context.Event.Over)
            {
                context.Report(ZText.Pick("The command has already been answered, so the answer comes too late. Put this block before any wait.", "Komut çoktan cevaplandı, bu cevap geç kaldı. Bu bloğu bekleme bloklarından önceye koy."));
                return;
            }

            context.Event.Set(context, ZCommands.ReplyKey, text ?? string.Empty, out _);
            context.Event.Set(context, ZCommands.SuccessKey, success, out _);
        }
    }

    public sealed class ZCommands : ZFeature
    {
        internal const string ReplyKey = "\u0001reply";
        internal const string SuccessKey = "\u0001success";

        private sealed class Registration
        {
            public CommandHandler Handler;
            public ZProjectCommand Command;
        }

        private static readonly Dictionary<ZProject, List<Registration>> Registered = new Dictionary<ZProject, List<Registration>>();
        private static bool _freed;
        private static bool _resend;

        public override void Start(ZProject project)
        {
            Unregister(project);
            Registered[project] = new List<Registration>();
            Register(project, true);
        }

        public override void Stop(ZProject project)
        {
            Unregister(project);
            _freed = true;
        }

        public override void Disable()
        {
            foreach (ZProject project in Registered.Keys.ToArray())
                Unregister(project);
        }

        public override void Tick()
        {
            if (_freed)
            {
                _freed = false;
                foreach (ZProject project in ZNextgen.Projects.ToArray())
                    if (project.Running)
                        Register(project, false);
            }

            if (!_resend)
                return;
            _resend = false;
            ZRemoteAdminList.Resend();
        }

        private static void Register(ZProject project, bool report)
        {
            if (!Registered.TryGetValue(project, out List<Registration> list))
                return;

            foreach (ZCommandDef definition in project.Bundle.Commands)
                if (definition != null)
                    Register(project, definition, list, report);
        }

        private static void Register(ZProject project, ZCommandDef definition, List<Registration> list, bool report)
        {
            ZPlace place = new ZPlace { Label = ZText.Pick("Command ", "Komut ") + definition.Name };
            string name = Word(definition.Name);
            if (name == null)
            {
                if (report)
                    ZLog.Problem(project, place, ZText.Pick("A command name is one word without spaces, and it cannot start with @, ! or $.", "Komut adı boşluksuz tek kelime olmalı; @, ! ya da $ ile başlayamaz."));
                return;
            }

            if (report)
                Check(project, definition, place);

            var targets = new[]
            {
                new { Enabled = definition.InPlayerConsole, Handler = (CommandHandler)Server.ClientCommandHandler, Prefix = ".", Where = ZText.Pick("the player console", "oyuncu konsolu") },
                new { Enabled = definition.InRemoteAdmin, Handler = (CommandHandler)Server.RemoteAdminCommandHandler, Prefix = string.Empty, Where = ZText.Pick("the remote admin", "uzaktan yönetim") },
                new { Enabled = definition.InServerConsole, Handler = (CommandHandler)Server.GameConsoleCommandHandler, Prefix = string.Empty, Where = ZText.Pick("the server console", "sunucu konsolu") },
            };

            foreach (var target in targets)
            {
                if (!target.Enabled || list.Any(x => x.Handler == target.Handler && x.Command.Definition == definition))
                    continue;

                if (target.Handler.TryGetCommand(name, out ICommand existing))
                {
                    if (report && !IsCopy(existing, project))
                        ZLog.Problem(project, place, ZText.Pick(ZText.F("The command '{0}' already exists in {1}. The existing one was left alone. Give yours another name.", name, target.Where),
                            ZText.FTr("'{0}' komutu {1} içinde zaten var. Var olana dokunulmadı. Seninkine başka bir ad ver.", name, target.Where)));
                    continue;
                }

                List<string> aliases = new List<string>();
                foreach (string alias in (definition.Aliases ?? new List<string>()).Select(Word))
                {
                    if (alias == null || ZNames.Same(alias, name) || aliases.Any(x => ZNames.Same(x, alias)))
                        continue;
                    if (!target.Handler.TryGetCommand(alias, out ICommand taken))
                        aliases.Add(alias);
                    else if (report && !IsCopy(taken, project))
                        ZLog.Problem(project, place, ZText.Pick(ZText.F("The command '{0}' (another name of {1}) already exists in {2}. The existing one was left alone.", alias, name, target.Where),
                            ZText.FTr("'{0}' komutu ({1} için ikinci ad) {2} içinde zaten var. Var olana dokunulmadı.", alias, name, target.Where)));
                }

                ZProjectCommand command = new ZProjectCommand(project, definition, name, target.Prefix, aliases.ToArray());
                try
                {
                    target.Handler.RegisterCommand(command);
                }
                catch (Exception error)
                {
                    Remove(target.Handler, command);
                    ZLog.Problem(project, place, error);
                    continue;
                }

                list.Add(new Registration { Handler = target.Handler, Command = command });
                if (ReferenceEquals(target.Handler, Server.RemoteAdminCommandHandler))
                    Changed();
            }
        }

        private static string Word(string text)
        {
            string word = (text ?? string.Empty).Trim().TrimStart('.', '/');
            return word.Length == 0 || word.Any(char.IsWhiteSpace) || "@!$".IndexOf(word[0]) >= 0 ? null : word;
        }

        private static void Check(ZProject project, ZCommandDef definition, ZPlace place)
        {

            foreach (ZFieldDef input in definition.Inputs.Where(x => x != null))
            {
                if (ZNames.Same(input.Name, "arguments"))
                    ZLog.Problem(project, place, ZText.Pick("An input cannot be called 'arguments': that name already holds everything typed. Rename it.", "Bir girdinin adı 'arguments' olamaz: bu ad zaten yazılanların tamamını tutar. Adını değiştir."));
                if (input.Optional && !string.IsNullOrEmpty(input.Default) && !ZCommandInputs.FitsDefault(input))
                    ZLog.Problem(project, place, ZText.Pick(ZText.F("The value used when '{0}' is left out, '{1}', does not fit its kind.", input.Name, input.Default),
                        ZText.FTr("'{0}' yazılmazsa kullanılacak değer ('{1}') girdinin türüne uymuyor.", input.Name, input.Default)));
            }
        }

        private static bool IsCopy(ICommand existing, ZProject project)
        {
            return existing is ZProjectCommand other && other.Project != project
                && (other.Project.Program == project.Program || project.SourceFile != null && string.Equals(other.Project.SourceFile, project.SourceFile, StringComparison.OrdinalIgnoreCase));
        }

        private static void Unregister(ZProject project)
        {
            if (!Registered.TryGetValue(project, out List<Registration> list))
                return;

            Registered.Remove(project);
            foreach (Registration entry in list)
            {
                Remove(entry.Handler, entry.Command);
                if (ReferenceEquals(entry.Handler, Server.RemoteAdminCommandHandler))
                    Changed();
            }
        }

        private static void Remove(CommandHandler handler, ICommand command)
        {
            if (handler.AllCommands.Contains(command))
                handler.UnregisterCommand(command);
        }

        private static void Changed()
        {
            ZRemoteAdminList.Rebuild();
            _resend = true;
        }

        public static IEnumerable<ICommand> CommandsOf(ZProject project)
        {
            return Registered.TryGetValue(project, out List<Registration> list) ? list.Select(x => (ICommand)x.Command).ToList() : new List<ICommand>();
        }
    }

    internal static class ZRemoteAdminList
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        private static readonly FieldInfo Commands = typeof(QueryProcessor).GetField("_commands", Hidden);
        private static readonly FieldInfo Synced = typeof(QueryProcessor).GetField("_commandsSynced", Hidden);
        private static readonly MethodInfo Parse = typeof(QueryProcessor).GetMethod("ParseCommandsToStruct", Hidden);
        private static readonly MethodInfo Sync = typeof(QueryProcessor).GetMethod("SyncCommandsToClient", Hidden);
        private static readonly MethodInfo All = typeof(CommandProcessor).GetMethod("GetAllCommands", Hidden);
        private static bool _reported;

        public static void Rebuild()
        {
            try
            {
                if (Commands == null || Parse == null || All == null)
                    throw new MissingMemberException("The remote admin command list changed in this game version.");
                if (Commands.GetValue(null) != null)
                    Commands.SetValue(null, Parse.Invoke(null, new[] { All.Invoke(null, null) }));
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        public static void Resend()
        {
            try
            {
                if (Synced == null || Sync == null)
                    return;
                foreach (ReferenceHub hub in ReferenceHub.AllHubs.ToArray())
                {
                    if (hub == null || hub.isLocalPlayer || hub.serverRoles == null || !hub.serverRoles.RemoteAdmin || hub.queryProcessor == null)
                        continue;
                    Synced.SetValue(hub.queryProcessor, false);
                    Sync.Invoke(hub.queryProcessor, null);
                }
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }

        private static void Fail(Exception error)
        {
            if (_reported)
                return;
            _reported = true;
            ZLog.Warn(ZText.Pick("Commands work, but the remote admin command list could not be refreshed: ", "Komutlar çalışıyor ama uzaktan yönetim komut listesi yenilenemedi: ") + (error.InnerException ?? error).Message);
        }
    }

    internal sealed class ZProjectCommand : ICommand, IUsageProvider
    {
        private const int MaxAnswer = 1800;

        private readonly ZProject _project;
        private readonly ZCommandDef _definition;
        private readonly string _prefix;

        public ZProjectCommand(ZProject project, ZCommandDef definition, string name, string prefix, string[] aliases)
        {
            _project = project;
            _definition = definition;
            _prefix = prefix;
            Command = name;
            Aliases = aliases;
        }

        public ZProject Project => _project;

        public ZCommandDef Definition => _definition;

        public string Command { get; }

        public string[] Aliases { get; }

        public string Description => _definition.Description ?? string.Empty;

        public string[] Usage => _definition.Inputs.Where(x => x != null && !string.IsNullOrEmpty(x.Name)).Select(x => Label(x)).ToArray();

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            try
            {
                return Run(arguments, sender, out response);
            }
            catch (Exception error)
            {
                ZLog.Problem(_project, new ZPlace { Label = ZText.Pick("Command ", "Komut ") + _definition.Name }, error);
                response = ZText.Pick("Something went wrong while running the command. The server owner can read the details in the console.", "Komut çalışırken bir şey ters gitti. Sunucu sahibi ayrıntıları konsolda görebilir.");
                return false;
            }
        }

        private bool Run(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            ZCommandUsedEvent used = ZCommandUsedEvent.Instance;
            if (!_project.Running || used == null)
            {
                response = ZText.Pick("This command is not available right now.", "Bu komut şu an kullanılamıyor.");
                return false;
            }

            Player player = null;
            if (sender is PlayerCommandSender playerSender)
            {
                player = Player.Get(playerSender.ReferenceHub);
                if (player == null || player.IsDestroyed)
                {
                    response = ZText.Pick("This command is not available right now.", "Bu komut şu an kullanılamıyor.");
                    return false;
                }
            }

            string permission = _definition.Permission?.Trim();
            if (!string.IsNullOrEmpty(permission) && player != null && !player.HasAnyPermission(permission))
            {
                response = ZText.Pick(ZText.F("You do not have the permission for this command ({0}).", permission), ZText.FTr("Bu komut için iznin yok ({0}).", permission));
                return false;
            }

            string typed = arguments.Array == null ? string.Empty : string.Join(" ", arguments.Array, arguments.Offset, arguments.Count);
            if (!ZCommandInputs.TryRead(_definition, UsageLine(), typed, player, out List<object> values, out string problem))
            {
                response = problem;
                return false;
            }

            if (player != null && _definition.Cooldown > 0f)
            {
                float left = _project.Cooldown(_definition, player, _definition.Cooldown);
                if (left > 0f)
                {
                    response = ZText.Pick(ZText.F("Wait {0} more seconds before using this again.", ZNames.Number(Math.Ceiling(left * 10d) / 10d)),
                        ZText.FTr("Bunu tekrar kullanmak için {0} saniye daha bekle.", ZNames.Number(Math.Ceiling(left * 10d) / 10d)));
                    return false;
                }
            }

            values.Add("player");
            values.Add(player);
            values.Add("arguments");
            values.Add(typed);
            ZEventInstance result = used.Fire(trigger =>
            {
                string id = trigger.Subject("command", "Command");
                return trigger.Project == _project && (id == null || ZNames.Same(id, _definition.Id));
            }, values.ToArray());

            string answer = ZValues.ToText(result.Get(ZCommands.ReplyKey));
            if (string.IsNullOrEmpty(answer) && !(result.Get(ZCommands.ReplyKey) is string))
                answer = ZText.Pick("Done.", "Tamam.");
            if (answer.Length > MaxAnswer)
                answer = answer.Substring(0, MaxAnswer) + "…";
            response = answer;
            return !(result.Get(ZCommands.SuccessKey) is bool success) || success;
        }

        private string UsageLine()
        {
            return _prefix + Command + string.Concat(_definition.Inputs.Where(x => x != null && !string.IsNullOrEmpty(x.Name)).Select(x => " " + Label(x)));
        }

        private static string Label(ZFieldDef input)
        {
            string name = ZCommandInputs.IsRest(input) ? input.Name + "..." : input.Name;
            return input.Optional ? "[" + name + "]" : "<" + name + ">";
        }
    }

    internal static class ZCommandInputs
    {
        public static bool IsRest(ZFieldDef input) => ZNames.Same(input.Type, "rest");

        public static bool TryRead(ZCommandDef definition, string usage, string typed, Player sender, out List<object> values, out string problem)
        {
            values = new List<object>();
            problem = null;
            List<KeyValuePair<int, string>> words = Split(typed);
            int next = 0;
            bool asked = false;
            foreach (ZFieldDef input in definition.Inputs)
            {
                if (input == null || string.IsNullOrEmpty(input.Name))
                    continue;

                asked = true;
                string kind = KindOf(input);
                object value;
                if (next >= words.Count)
                {
                    if (!input.Optional)
                    {
                        string about = string.IsNullOrEmpty(input.Description) ? string.Empty : " (" + input.Description + ")";
                        problem = ZText.Pick(ZText.F("Missing: {0}{1}. Use: {2}", input.Name, about, usage), ZText.FTr("Eksik: {0}{1}. Kullanım: {2}", input.Name, about, usage));
                        return false;
                    }

                    if (string.IsNullOrEmpty(input.Default) || !TryConvert(kind, input.Default, input, sender, out value, out _))
                        value = Empty(kind);
                }
                else if (kind == "rest")
                {
                    string rest = typed.Substring(words[next].Key).Trim();
                    if (rest.Length >= 2 && IsQuote(rest[0]) && IsQuote(rest[rest.Length - 1]) && !rest.Substring(1, rest.Length - 2).Any(IsQuote))
                        rest = rest.Substring(1, rest.Length - 2);
                    value = rest;
                    next = words.Count;
                }
                else
                {
                    string word = words[next++].Value;

                    if (kind == "players")
                    {
                        ZFieldDef following = definition.Inputs.SkipWhile(x => x != input).Skip(1).FirstOrDefault(x => x != null && !string.IsNullOrEmpty(x.Name));
                        while (next < words.Count && (word.EndsWith(",", StringComparison.Ordinal) || words[next].Value.StartsWith(",", StringComparison.Ordinal))
                            && !IsPunctuation(words[next].Value, following, sender))
                            word += words[next++].Value;
                    }

                    if (!TryConvert(kind, word, input, sender, out value, out string wrong))
                    {
                        problem = wrong + " " + ZText.Pick("Use: ", "Kullanım: ") + usage;
                        return false;
                    }
                }

                values.Add(input.Name);
                values.Add(value);
            }

            if (asked && next < words.Count)
            {
                problem = ZText.Pick(ZText.F("Too many words. Put quotes around words that belong together. Use: {0}", usage),
                    ZText.FTr("Fazla kelime yazdın. Birlikte olması gerekenleri tırnak içine al. Kullanım: {0}", usage));
                return false;
            }

            return true;
        }

        private static string KindOf(ZFieldDef input) => (input.Type ?? "text").Trim().ToLowerInvariant();

        private static bool IsPunctuation(string word, ZFieldDef following, Player sender)
            => following != null && !NamesPlayers(word) && TryConvert(KindOf(following), word, following, sender, out _, out _);

        internal static bool FitsDefault(ZFieldDef input)
        {
            switch ((input.Type ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "number": return ZNames.TryNumber(input.Default, out _);
                case "bool": return TryYesNo(input.Default, out _);
                default: return true;
            }
        }

        private static object Empty(string kind)
        {
            switch (kind)
            {
                case "number": return 0d;
                case "bool": return false;
                case "players": return new List<object>();
                case "player":
                case "role": return null;
                default: return string.Empty;
            }
        }

        private static bool IsQuote(char c) => c == '"' || c == '“' || c == '”';

        internal static List<KeyValuePair<int, string>> Split(string text)
        {
            List<KeyValuePair<int, string>> words = new List<KeyValuePair<int, string>>();
            int i = 0;
            while (i < text.Length)
            {
                while (i < text.Length && char.IsWhiteSpace(text[i]))
                    i++;
                if (i >= text.Length)
                    break;

                int start = i;
                bool quoted = false;
                StringBuilder word = new StringBuilder();
                while (i < text.Length && (quoted || !char.IsWhiteSpace(text[i])))
                {
                    char c = text[i++];
                    if (IsQuote(c))
                        quoted = !quoted;
                    else
                        word.Append(c);
                }

                words.Add(new KeyValuePair<int, string>(start, word.ToString()));
            }

            return words;
        }

        private static bool TryConvert(string kind, string word, ZFieldDef input, Player sender, out object value, out string problem)
        {
            value = null;
            problem = null;
            switch (kind)
            {
                case "number":
                    if (ZNames.TryNumber(word, out double number))
                    {
                        value = number;
                        return true;
                    }

                    problem = ZText.Pick(ZText.F("'{0}' must be a number, but you typed '{1}'.", input.Name, word),
                        ZText.FTr("'{0}' bir sayı olmalı ama '{1}' yazdın.", input.Name, word));
                    return false;
                case "bool":
                    if (TryYesNo(word, out bool flag))
                    {
                        value = flag;
                        return true;
                    }

                    problem = ZText.Pick(ZText.F("'{0}' must be yes or no, but you typed '{1}'.", input.Name, word),
                        ZText.FTr("'{0}' evet ya da hayır olmalı ama '{1}' yazdın.", input.Name, word));
                    return false;
                case "player":
                    return TryPlayer(word, sender, out value, out problem);
                case "players":
                    return TryPlayers(word, sender, out value, out problem);
                case "item":
                    return TryItem(word, out value, out problem);
                case "role":
                    return TryRole(word, out value, out problem);
                default:
                    value = word;
                    return true;
            }
        }

        private static bool TryYesNo(string word, out bool value)
        {
            value = false;
            switch (ZNames.Fold(word.Trim()))
            {
                case "yes": case "y": case "true": case "on": case "1": case "evet": case "e": case "acik": case "var":
                    value = true;
                    return true;
                case "no": case "n": case "false": case "off": case "0": case "hayir": case "h": case "kapali": case "yok":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsAll(string word)
        {
            switch (ZNames.Fold(word.Trim()))
            {
                case "all": case "everyone": case "*": case "herkes": case "hepsi": return true;
                default: return false;
            }
        }

        private static bool IsMe(string word)
        {
            switch (ZNames.Fold(word.Trim()))
            {
                case "me": case "@me": case "ben": case "bana": return true;
                default: return false;
            }
        }

        private static bool IsNumberList(string word) => word.IndexOf('.') >= 0 && word.Any(char.IsDigit) && word.All(x => x == '.' || char.IsDigit(x));

        private static bool NamesPlayers(string word)
            => word.Split(',').Select(x => x.Trim()).All(x => x.Length == 0 || IsAll(x) || IsMe(x) || IsNumberList(x) || !x.All(char.IsDigit) && ZValues.FindPlayer(x) != null);

        private static bool TryPlayer(string word, Player sender, out object value, out string problem)
        {
            value = null;
            problem = null;

            Player found = Player.ReadyList.FirstOrDefault(x => x != null && !x.IsDestroyed && !x.IsHost && string.Equals(x.Nickname, word, StringComparison.Ordinal));
            if (found == null && IsMe(word))
            {
                if (sender != null)
                {
                    value = sender;
                    return true;
                }

                problem = ZText.Pick("'me' only works for players. Type the name of a player.", "'ben' sadece oyuncular için çalışır. Bir oyuncunun adını yaz.");
                return false;
            }

            found = found ?? ZValues.FindPlayer(IsNumberList(word) ? word.TrimEnd('.') : word);
            if (found != null && !found.IsHost)
            {
                value = found;
                return true;
            }

            problem = NoPlayer(word);
            return false;
        }

        internal static string NoPlayer(string word)
        {
            List<Player> everyone = Player.ReadyList.Where(x => x != null && !x.IsDestroyed && !x.IsHost).ToList();
            string folded = ZNames.Fold(word.Trim());
            List<Player> several = folded.Length == 0 ? new List<Player>() : everyone.Where(x => ZNames.Fold(x.Nickname).StartsWith(folded, StringComparison.Ordinal)).ToList();
            if (several.Count > 1)
            {
                string names = string.Join(", ", several.Take(5).Select(x => x.Nickname));
                return ZText.Pick(ZText.F("Several players start with '{0}': {1}. Type more of the name or the player number.", word, names),
                    ZText.FTr("Birden fazla oyuncunun adı '{0}' ile başlıyor: {1}. Adın devamını ya da oyuncu numarasını yaz.", word, names));
            }

            string close = ZNames.Closest(word, everyone.Select(x => x.Nickname));
            return ZText.Pick(ZText.F("There is no player called '{0}'.{1}", word, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                ZText.FTr("'{0}' adında oyuncu yok.{1}", word, close == null ? string.Empty : ZText.FTr(" '{0}' mı demek istedin?", close)));
        }

        private static bool TryPlayers(string word, Player sender, out object value, out string problem)
        {
            problem = null;
            List<object> players = new List<object>();
            value = players;
            bool everyone = false;
            foreach (string part in word.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                if (IsAll(part))
                {
                    everyone = true;
                    foreach (Player player in ZPlayers.All())
                        if (!players.Contains(player))
                            players.Add(player);
                    continue;
                }

                foreach (string name in IsNumberList(part) ? part.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries) : new[] { part })
                {
                    if (!TryPlayer(name, sender, out object one, out problem))
                        return false;
                    if (!players.Contains(one))
                        players.Add(one);
                }
            }

            if (players.Count > 0 || everyone)
                return true;
            problem = NoPlayer(word);
            return false;
        }

        private static bool TryItem(string word, out object value, out string problem)
        {
            value = null;
            problem = null;
            if (ZItems.Custom != null && ZItems.Custom.Knows(word))
            {
                value = ZItems.Custom.Ids.FirstOrDefault(x => ZNames.Same(x, word.Trim())) ?? word;
                return true;
            }

            if (word.IndexOf(',') < 0 && ZItems.TryType(word, out ItemType type))
            {
                value = type.ToString();
                return true;
            }

            IEnumerable<string> known = Enum.GetNames(typeof(ItemType)).Where(x => x != nameof(ItemType.None)).Concat(ZItems.Custom?.Ids ?? new string[0]);
            string close = ZNames.Closest(word, known);
            problem = ZText.Pick(ZText.F("'{0}' is not an item.{1}", word, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                ZText.FTr("'{0}' diye bir eşya yok.{1}", word, close == null ? string.Empty : ZText.FTr(" '{0}' mı demek istedin?", close)));
            return false;
        }

        private static bool TryRole(string word, out object value, out string problem)
        {
            problem = null;

            if (ZRoles.Custom != null && ZRoles.Custom.Knows(word))
            {
                value = ZRoles.Custom.Ids.FirstOrDefault(x => ZNames.Same(x, word.Trim())) ?? word;
                return true;
            }

            if (word.IndexOf(',') < 0 && ZValues.TryEnum(word, typeof(RoleTypeId), out value) && !RoleTypeId.None.Equals(value))
                return true;

            value = null;
            IEnumerable<string> known = Enum.GetNames(typeof(RoleTypeId)).Where(x => x != nameof(RoleTypeId.None)).Concat(ZRoles.Custom?.Ids ?? new string[0]);
            string close = ZNames.Closest(word, known);
            problem = ZText.Pick(ZText.F("'{0}' is not a role.{1}", word, close == null ? string.Empty : ZText.F(" Did you mean '{0}'?", close)),
                ZText.FTr("'{0}' diye bir rol yok.{1}", word, close == null ? string.Empty : ZText.FTr(" '{0}' mı demek istedin?", close)));
            return false;
        }
    }
}
