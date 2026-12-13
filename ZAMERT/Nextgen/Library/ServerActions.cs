using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using LabApi.Features.Wrappers;
using Mirror;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using VoiceChat;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Server)]
    public static class ServerActions
    {
        private const int MaxPending = 8;
        private const int MaxBodyBytes = 64 * 1024;
        private const int MaxAnswerBytes = 64 * 1024;
        private const int TimeoutMilliseconds = 10000;

        internal static bool AllowPlainHttp = false;

        private static int _pending;

        private static readonly HashSet<ZProject> FriendlyFireProjects = new HashSet<ZProject>();

        private static bool _friendlyFireBefore;
        private static bool _friendlyFireSet;

        [ZAction("server.command", "Run a server command", "Sunucu komutu çalıştır", Guard = "command",
            Sentence = "Run the command {command}", SentenceTr = "{command} komutunu çalıştır",
            Help = "Runs a command as if the server owner typed it, for example 'bc 5 Hello'. The answer of the command can be stored. Needs AllowServerCommands in the config.",
            HelpTr = "Sunucu sahibi yazmış gibi bir komut çalıştırır, örneğin 'bc 5 Merhaba'. Komutun cevabı bir değişkene kaydedilebilir. Ayarlarda AllowServerCommands açık olmalı.",
            Keywords = "console remote admin command run komut konsol yönetim")]
        public static string RunCommand(ZContext context,
            [ZParam("Command", "Komut", Help = "Without the slash. You can use {…} to put values in.", HelpTr = "Eğik çizgi olmadan. Değer koymak için {…} kullanabilirsin.")] string command,
            [ZParam("Typed in", "Yazıldığı yer", Default = "admin", Choices = "admin=Remote admin=Uzaktan yönetim|console=Server console=Sunucu konsolu",
                Help = "Some commands exist only in one of the two.", HelpTr = "Bazı komutlar ikisinden sadece birinde vardır.")] string typedIn = "admin")
        {
            string text = (command ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim().TrimStart('/').Trim();
            if (text.Length == 0)
                return string.Empty;

            if ("!.@$".IndexOf(text[0]) >= 0)
            {
                context.Report(ZText.Pick(ZText.F("Commands that start with '{0}' are not allowed here. They go to the central servers, the player console or the admin chat.", text[0]),
                    ZText.FTr("'{0}' ile başlayan komutlara burada izin yok. Bunlar merkez sunuculara, oyuncu konsoluna ya da yönetici sohbetine gider.", text[0])));
                return string.Empty;
            }

            string answer = ServerConsole.EnterCommand(ZNames.Same(typedIn, "console") ? text : "/" + text, ServerConsole.Scs);
            return answer ?? string.Empty;
        }

        [ZAction("server.adminchat", "Write in the admin chat", "Yönetici sohbetine yaz",
            Sentence = "Write {text} in the admin chat", SentenceTr = "Yönetici sohbetine {text} yaz",
            Help = "Only players who can use the admin chat see it.", HelpTr = "Sadece yönetici sohbetini kullanabilen oyuncular görür.",
            Keywords = "staff message chat admin yönetici sohbet mesaj")]
        public static void AdminChat([ZParam("Text", "Yazı", Picker = "multiline")] string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
                Server.SendAdminChatMessage(text.Trim());
        }

        [ZAction("server.friendlyfire", "Friendly fire", "Dost ateşi",
            Sentence = "Turn friendly fire {enabled}", SentenceTr = "Dost ateşini {enabled} yap",
            Help = "On lets players hurt their own team. It goes back to how it was when the round ends or the schematic or package is removed.",
            HelpTr = "Açıkken oyuncular kendi takımına zarar verebilir. Raunt bitince ya da schematic veya paket kaldırılınca eski haline döner.",
            Keywords = "ff team damage dost ateş takım hasar")]
        public static void FriendlyFire(ZContext context, [ZParam("On", "Açık", Default = "true")] bool enabled = true)
        {
            ZProject project = context.Project;
            if (!FriendlyFireProjects.Contains(project))
            {
                if (FriendlyFireProjects.Count == 0)
                    _friendlyFireBefore = Server.FriendlyFire;
                FriendlyFireProjects.Add(project);
                project.OnStop(() => ForgetFriendlyFire(project));
            }

            _friendlyFireSet = enabled;
            Server.FriendlyFire = enabled;
        }

        private static void ForgetFriendlyFire(ZProject project)
        {
            if (FriendlyFireProjects.Remove(project) && FriendlyFireProjects.Count == 0 && Server.FriendlyFire == _friendlyFireSet)
                Server.FriendlyFire = _friendlyFireBefore;
        }

        [ZAction("moderation.kick", "Kick players", "Oyuncuları at", Guard = "moderation",
            Sentence = "Kick {players} with the reason {reason}", SentenceTr = "{players}: şu sebeple at: {reason}",
            Help = "Sends the players out of the server. They can join again. Needs AllowModeration in the config.",
            HelpTr = "Oyuncuları sunucudan çıkarır. Tekrar girebilirler. Ayarlarda AllowModeration açık olmalı.",
            Keywords = "remove disconnect punish at çıkar cezalandır")]
        public static void Kick(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Reason", "Sebep", Help = "The players read this. Left empty, a short standard message.", HelpTr = "Oyuncular bunu okur. Boş bırakırsan kısa, hazır bir mesaj gider.")] string reason = null)
        {
            string why = Reason(reason, "You were removed from the server.", "Sunucudan çıkarıldın.");
            foreach (Player player in Targets(players))
            {
                if (player.IsDummy)
                    NetworkServer.Destroy(player.GameObject);
                else
                    Server.KickPlayer(player, why);
            }
        }

        [ZAction("moderation.ban", "Ban players", "Oyuncuları banla", Guard = "moderation",
            Sentence = "Ban {players} for {minutes} minutes with the reason {reason}", SentenceTr = "{players}: {minutes} dakika şu sebeple banla: {reason}",
            Help = "Keeps the players out for the given minutes. Players who are not real (dummies) are only removed. Needs AllowModeration in the config.",
            HelpTr = "Oyuncuları verilen dakika kadar içeri almaz. Gerçek olmayan oyuncular (dummy) sadece çıkarılır. Ayarlarda AllowModeration açık olmalı.",
            Keywords = "punish block temporary ceza yasakla süre")]
        public static void Ban(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Minutes", "Dakika", Default = "60", Min = 1, Max = 5256000, Help = "1440 is one day.", HelpTr = "1440 bir gündür.")] float minutes = 60f,
            [ZParam("Reason", "Sebep", Help = "The players read this. Left empty, a short standard message.", HelpTr = "Oyuncular bunu okur. Boş bırakırsan kısa, hazır bir mesaj gider.")] string reason = null)
        {
            string why = Reason(reason, "You were banned from the server.", "Sunucudan banlandın.");
            long seconds = (long)Math.Round(Math.Max(1d, Math.Min(5256000d, float.IsNaN(minutes) ? 1d : minutes)) * 60d);
            foreach (Player player in Targets(players))
            {
                if (player.IsDummy)
                    NetworkServer.Destroy(player.GameObject);
                else
                    Server.BanPlayer(player, why, seconds);
            }
        }

        [ZAction("moderation.mute", "Mute players", "Oyuncuları sustur", Guard = "moderation",
            Sentence = "Mute {players}", SentenceTr = "{players}: sustur",
            Help = "Nobody hears them in voice chat until they are unmuted or leave the server. Needs AllowModeration in the config.",
            HelpTr = "Susturulan oyuncuyu sesli sohbette kimse duymaz; susturma kalkana ya da oyuncu çıkana kadar. Ayarlarda AllowModeration açık olmalı.",
            Keywords = "voice chat silence ses sohbet sessiz")]
        public static void Mute([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in Targets(players))
                player.Mute(true);
        }

        [ZAction("moderation.unmute", "Unmute players", "Susturmayı kaldır", Guard = "moderation",
            Sentence = "Unmute {players}", SentenceTr = "{players}: susturmasını kaldır",
            Help = "Lets players speak again after 'Mute players'. Mutes given by the server's admins stay. Needs AllowModeration in the config.",
            HelpTr = "'Oyuncuları sustur' ile susturulanlar tekrar konuşabilir. Yöneticilerin verdiği susturmalar kalır. Ayarlarda AllowModeration açık olmalı.",
            Keywords = "voice chat speak ses sohbet konuş")]
        public static void Unmute([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in Targets(players))
                if (!VoiceChatMutes.QueryLocalMute(player.UserId))
                    player.Unmute(false);
        }

        private static IEnumerable<Player> Targets(List<Player> players)
        {
            return (players ?? new List<Player>()).Where(x => x != null && !x.IsDestroyed && !x.IsHost && !ZPlayers.IsNpc(x)).ToList();
        }

        private static string Reason(string reason, string en, string tr) => string.IsNullOrWhiteSpace(reason) ? ZText.Pick(en, tr) : reason.Trim();

        [ZAction("web.request", "Send a web request", "Web isteği gönder", Guard = "web",
            Sentence = "Send {body} to {url}", SentenceTr = "{url} adresine {body} gönder",
            Help = "Talks to a web address in the background; the game does not wait. Only https works. The text must be JSON. The answer can start a signal, with the answer text as its value. Needs AllowWebRequests in the config.",
            HelpTr = "Bir web adresiyle arka planda konuşur; oyun beklemez. Sadece https çalışır. Yazı JSON olmalı. Cevap bir sinyali başlatabilir, sinyalin değeri cevap yazısıdır. Ayarlarda AllowWebRequests açık olmalı.",
            Keywords = "http https post json api internet webhook istek")]
        public static void SendRequest(ZContext context,
            [ZParam("Address", "Adres", Help = "Starts with https://", HelpTr = "https:// ile başlar")] string url,
            [ZParam("JSON", "JSON", Optional = true, Picker = "multiline",
                Help = "Write {{ and }} for the braces of JSON, and jsonText(…) around values: {{\"name\": \"{jsonText(player.Nickname)}\"}}. Left empty, nothing is sent along.",
                HelpTr = "JSON'un süslü parantezlerini {{ ve }} diye yaz, değerleri de jsonText(…) içine al: {{\"name\": \"{jsonText(player.Nickname)}\"}}. Boş bırakırsan yanında bir şey gönderilmez.")] string body = null,
            [ZParam("How", "Nasıl", Default = "post", Choices = "post=Send (POST)=Gönder (POST)|put=Replace (PUT)=Değiştir (PUT)|get=Ask (GET)=Sor (GET)")] string method = "post",
            [ZParam("Signal for the answer", "Cevap sinyali", Optional = true, Picker = "signal", Help = "Started when the answer arrives. Not started when the request fails.", HelpTr = "Cevap gelince başlar. İstek başarısız olursa başlamaz.")] string answerSignal = null,
            [ZParam("Player to send along", "Birlikte gönderilecek oyuncu", Optional = true)] Player player = null)
        {
            string verb = ZNames.Same(method, "put") ? "PUT" : ZNames.Same(method, "get") ? "GET" : "POST";
            if (verb != "GET" && !string.IsNullOrWhiteSpace(body) && !IsJson(body))
            {
                context.Report(ZText.Pick("The text is not valid JSON, so nothing was sent.", "Yazı geçerli bir JSON değil, bu yüzden bir şey gönderilmedi."));
                return;
            }

            Start(context, url, verb, verb == "GET" ? null : body, answerSignal, player);
        }

        [ZAction("web.discord", "Send a Discord message", "Discord mesajı gönder", Guard = "web",
            Sentence = "Send {message} to the Discord webhook {webhook}", SentenceTr = "{webhook} Discord webhook'una {message} gönder",
            Help = "Posts a message into a Discord channel through its webhook address. Mentions such as @everyone do not ping anybody. Messages are cut at 2000 characters. Needs AllowWebRequests in the config.",
            HelpTr = "Discord kanalına webhook adresiyle mesaj yollar. @everyone gibi etiketler kimseyi çağırmaz. Mesajlar 2000 karakterde kesilir. Ayarlarda AllowWebRequests açık olmalı.",
            Keywords = "webhook discord chat message log mesaj kanal")]
        public static void DiscordMessage(ZContext context,
            [ZParam("Webhook address", "Webhook adresi", Help = "Copy it from the channel settings in Discord, under Integrations.", HelpTr = "Discord'da kanal ayarlarından, Entegrasyonlar altından kopyala.")] string webhook,
            [ZParam("Message", "Mesaj", Picker = "multiline")] string message,
            [ZParam("Name shown", "Görünen ad", Optional = true, Help = "Left empty, the name of the webhook is used.", HelpTr = "Boş bırakırsan webhook'un adı kullanılır.")] string username = null)
        {
            if (!TryUri(context, webhook, out Uri uri))
                return;

            if (!AllowPlainHttp && !IsDiscordWebhook(uri))
            {
                context.Report(ZText.Pick("This is not a Discord webhook address. It looks like https://discord.com/api/webhooks/…", "Bu bir Discord webhook adresi değil. https://discord.com/api/webhooks/… gibi görünmeli."));
                return;
            }

            string content = message ?? string.Empty;
            if (string.IsNullOrWhiteSpace(content))
                return;
            if (content.Length > 2000)
                content = content.Substring(0, 1999) + "…";
            JObject json = new JObject { ["content"] = content, ["allowed_mentions"] = new JObject { ["parse"] = new JArray() } };
            if (!string.IsNullOrWhiteSpace(username))
                json["username"] = username.Trim().Length > 80 ? username.Trim().Substring(0, 80) : username.Trim();
            Start(context, webhook, "POST", json.ToString(Newtonsoft.Json.Formatting.None), null, null);
        }

        internal static bool IsDiscordWebhook(Uri uri)
        {
            string host = uri.Host.ToLowerInvariant();
            bool discord = host == "discord.com" || host.EndsWith(".discord.com", StringComparison.Ordinal) || host == "discordapp.com" || host.EndsWith(".discordapp.com", StringComparison.Ordinal);
            return discord && Regex.IsMatch(uri.AbsolutePath, "^/api(/v[0-9]+)?/webhooks/");
        }

        [ZFunction("The text made safe to put between quotes in JSON for a web request: \"{jsonText(player.Nickname)}\".",
            "Yazıyı web isteğindeki JSON'da tırnak içine konabilecek hale getirir: \"{jsonText(player.Nickname)}\".")]
        public static string JsonText(string text)
        {
            string quoted = JsonConvert.ToString(text ?? string.Empty);
            return quoted.Substring(1, quoted.Length - 2);
        }

        private static bool IsJson(string text)
        {
            try
            {
                JToken.Parse(text);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool TryUri(ZContext context, string url, out Uri uri)
        {
            uri = null;
            if (!Uri.TryCreate((url ?? string.Empty).Trim(), UriKind.Absolute, out uri) || string.IsNullOrEmpty(uri.Host))
            {
                context.Report(ZText.Pick("This is not a web address.", "Bu bir web adresi değil."));
                return false;
            }

            if (uri.Scheme != Uri.UriSchemeHttps && !(AllowPlainHttp && uri.Scheme == Uri.UriSchemeHttp))
            {
                context.Report(ZText.Pick("Only https addresses are allowed.", "Sadece https adreslerine izin var."));
                return false;
            }

            if (!AllowPlainHttp && IsPrivateHost(uri.Host))
            {
                context.Report(ZText.Pick("Addresses inside the server's own network are not allowed.", "Sunucunun kendi ağındaki adreslere izin yok."));
                return false;
            }

            return true;
        }

        private static bool IsPrivateHost(string host)
        {
            string name = host.Trim('[', ']').ToLowerInvariant();
            if (name == "localhost" || name.EndsWith(".localhost", StringComparison.Ordinal) || name.EndsWith(".local", StringComparison.Ordinal) || name.EndsWith(".internal", StringComparison.Ordinal) || name.IndexOf('.') < 0 && !IPAddress.TryParse(name, out _))
                return true;
            if (!IPAddress.TryParse(name, out IPAddress address))
                return false;
            if (IPAddress.IsLoopback(address))
                return true;

            byte[] bytes = address.GetAddressBytes();
            if (address.AddressFamily == AddressFamily.InterNetworkV6)
                return address.Equals(IPAddress.IPv6Any) || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || (bytes[0] & 0xFE) == 0xFC || address.IsIPv4MappedToIPv6 && IsPrivateHost(address.MapToIPv4().ToString());
            return bytes[0] == 0 || bytes[0] == 10 || bytes[0] == 127 || bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127 || bytes[0] == 169 && bytes[1] == 254
                || bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31 || bytes[0] == 192 && bytes[1] == 168;
        }

        private static void Start(ZContext context, string url, string verb, string body, string answerSignal, Player player)
        {
            if (!TryUri(context, url, out Uri uri))
                return;

            byte[] data = string.IsNullOrEmpty(body) ? null : Encoding.UTF8.GetBytes(body);
            if (data != null && data.Length > MaxBodyBytes)
            {
                context.Report(ZText.Pick("The text is too long to send (more than 64 KB).", "Gönderilecek yazı çok uzun (64 KB'tan fazla)."));
                return;
            }

            if (Interlocked.Increment(ref _pending) > MaxPending)
            {
                Interlocked.Decrement(ref _pending);
                context.Report(ZText.Pick("Too many web requests are waiting for an answer. This one was dropped.", "Cevap bekleyen çok fazla web isteği var. Bu istek bırakıldı."));
                return;
            }

            ZWebAnswers.Answer answer = new ZWebAnswers.Answer { Project = context.Project, Place = context.Place, Host = uri.Host, Signal = answerSignal, Player = player };
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    answer.Text = Send(uri, verb, data);
                }
                catch (Exception error)
                {
                    Exception cause = error.GetBaseException();
                    answer.Error = error is WebException web && web.Response is HttpWebResponse response ? (int)response.StatusCode + " " + response.StatusDescription
                        : cause.Message == error.Message ? error.Message : error.Message + " (" + cause.Message + ")";
                }
                finally
                {
                    Interlocked.Decrement(ref _pending);
                    ZWebAnswers.Queue.Enqueue(answer);
                }
            });
        }

        private static string Send(Uri uri, string verb, byte[] data)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = verb;
            request.Timeout = TimeoutMilliseconds;
            request.ReadWriteTimeout = TimeoutMilliseconds;
            request.AllowAutoRedirect = false;
            request.UserAgent = "ZAMERT";
            request.Accept = "*/*";
            request.ServicePoint.Expect100Continue = false;
            request.ServicePoint.ConnectionLimit = MaxPending;
            Stopwatch clock = Stopwatch.StartNew();
            if (data != null)
            {
                request.ContentType = "application/json";
                request.ContentLength = data.Length;
                using (Stream stream = request.GetRequestStream())
                    stream.Write(data, 0, data.Length);
            }
            else if (verb != "GET")
            {
                request.ContentLength = 0;
            }

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            {
                if ((int)response.StatusCode < 200 || (int)response.StatusCode > 299)
                    throw new WebException((int)response.StatusCode + " " + response.StatusDescription);

                byte[] buffer = new byte[MaxAnswerBytes];
                int length = 0;
                int read;
                while (length < buffer.Length && (read = stream.Read(buffer, length, buffer.Length - length)) > 0)
                {
                    length += read;
                    if (clock.ElapsedMilliseconds > TimeoutMilliseconds)
                        throw new WebException("The answer took too long.");
                }

                return Encoding.UTF8.GetString(buffer, 0, length).TrimStart('\uFEFF');
            }
        }
    }

    public sealed class ZWebAnswers : ZFeature
    {
        internal sealed class Answer
        {
            public ZProject Project;
            public ZPlace Place;
            public string Host;
            public string Signal;
            public Player Player;
            public string Text;
            public string Error;
        }

        internal static readonly ConcurrentQueue<Answer> Queue = new ConcurrentQueue<Answer>();

        public override void Tick()
        {
            while (Queue.TryDequeue(out Answer answer))
            {
                if (!answer.Project.Running)
                    continue;

                if (answer.Error != null)
                {
                    ZLog.Problem(answer.Project, answer.Place, ZText.Pick(ZText.F("The web request to {0} failed: {1}", answer.Host, answer.Error),
                        ZText.FTr("{0} adresine giden web isteği başarısız oldu: {1}", answer.Host, answer.Error)));
                    continue;
                }

                if (!string.IsNullOrEmpty(answer.Signal))
                    ZSignalEvent.Instance?.Fire(x => ZNames.Same(x.ArgText("Name"), answer.Signal), "signal", answer.Signal, "player", answer.Player, "value", answer.Text);
            }
        }

        public override void Disable()
        {
            while (Queue.TryDequeue(out _))
            {
            }
        }
    }
}
