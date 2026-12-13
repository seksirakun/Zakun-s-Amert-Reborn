using System.Collections.Generic;
using LabApi.Features.Wrappers;
using PlayerRoles;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Npc)]
    public static class NpcActions
    {
        private const string WhoEn = "'thisNpc' is the NPC this script is about.";
        private const string WhoTr = "'thisNpc' bu scriptin ilgili olduğu NPC'dir.";

        [ZGlobal("thisNpc", "The NPC this script is about: the one of the event, or the one the script sits next to. Empty anywhere else.",
            "Bu scriptin ilgili olduğu NPC: olaydaki ya da scriptin yanında durduğu NPC. Başka yerde boştur.")]
        public static Player ThisNpc(ZContext context)
        {
            NpcFeature feature = NpcFeature.Instance;
            if (feature == null)
                return null;
            if (context.Event?.Get("npc") is Player fromEvent && feature.Of(fromEvent) != null)
                return fromEvent;
            return context.Script?.OwnerId("npc") is string owner ? feature.FindIn(context.Project, owner)?.Player : null;
        }

        private static Npc Resolve(Player given) => NpcFeature.Instance?.Of(given);

        [ZFunction("An NPC as a player, by its id: npc(\"guide\"). Empty when it is not there.", "Bir NPC'yi kimliğiyle oyuncu olarak verir: npc(\"guide\"). Yoksa boş.", Name = "npc")]
        public static Player GetNpc(ZContext context, string id) => NpcFeature.Instance?.Find(id, context.Project)?.Player;

        [ZFunction("Every NPC that is there right now, as a list of players.", "Şu an olan bütün NPC'ler, oyuncu listesi olarak.", Name = "npcs")]
        public static List<Player> GetNpcs()
        {
            List<Player> players = new List<Player>();
            if (NpcFeature.Instance != null)
                foreach (Npc npc in NpcFeature.Instance.All)
                    if (npc.Exists)
                        players.Add(npc.Player);
            return players;
        }

        [ZAction("npc.spawn", "Bring in an NPC", "NPC getir", Returns = "Player",
            Sentence = "Bring in {npc}", SentenceTr = "{npc}: getir",
            Help = "Puts an NPC of this project on the map. If it is already there nothing happens. The NPC is given back as a player. Before the round has started it waits for the start.",
            HelpTr = "Projedeki bir NPC'yi haritaya koyar. Zaten varsa bir şey olmaz. NPC oyuncu olarak geri verilir. Raunt başlamadıysa başlamasını bekler.",
            Keywords = "npc spawn create character karakter oluştur")]
        public static IEnumerator<ZWait> Spawn(ZContext context, [ZParam("NPC", "NPC", Picker = "npc")] string npc)
        {
            if (!Round.IsRoundStarted)
                yield return ZWait.Until(() => Round.IsRoundStarted);
            context.Result = Bring(context, npc);
        }

        private static Player Bring(ZContext context, string id)
        {
            NpcFeature feature = NpcFeature.Instance;
            if (feature == null)
                return null;

            ZNpcDef def = feature.FindDefinition(id, context.Project, out ZProject owner);
            if (def != null)
            {
                Npc there = feature.FindIn(owner, def.Id);
                return there != null && there.Player.IsAlive ? there.Player : feature.Spawn(owner, def)?.Player;
            }

            Npc made = feature.Find(id, context.Project);
            if (made == null)
                context.Report(ZText.Pick(ZText.F("There is no NPC called '{0}'.", id), ZText.FTr("'{0}' adında bir NPC yok.", id)));
            return made?.Player;
        }

        [ZAction("npc.create", "Create an NPC", "NPC oluştur", Returns = "Player",
            Sentence = "Create the NPC {name} at {position}", SentenceTr = "{position} konumunda {name} adlı NPC oluştur",
            Help = "Makes a new character. It is given back as a player, so you can store it and give it orders. It goes away with the project. Before the round has started it waits for the start.",
            HelpTr = "Yeni bir karakter yapar. Oyuncu olarak geri verilir, saklayıp ona emir verebilirsin. Proje bitince gider. Raunt başlamadıysa başlamasını bekler.",
            Keywords = "npc spawn create character karakter oluştur")]
        public static IEnumerator<ZWait> Create(ZContext context,
            [ZParam("Name", "Ad", Default = "Guide")] string name,
            [ZParam("Position", "Konum", Default = "player")] Vector3? position,
            [ZParam("Role", "Rol")] RoleTypeId role = RoleTypeId.Tutorial,
            [ZParam("Custom role", "Özel rol", Picker = "customrole", Optional = true, Help = "When set, it is used instead of the role above.", HelpTr = "Doluysa yukarıdaki rolün yerine bu kullanılır.")] string customRole = null,
            [ZParam("Id", "Kimlik", Optional = true, Help = "Lets other blocks find it with npc(\"id\") and lets 'When an NPC…' events name it. Empty gives it an id of its own.",
                HelpTr = "Diğer bloklar npc(\"kimlik\") ile bulabilsin, 'NPC …' olayları adıyla seçebilsin diye. Boşsa kendi kimliği olur.")] string id = null,
            [ZParam("Cannot be hurt", "Ölümsüz", Help = "An NPC that can be hurt dies like a player.", HelpTr = "Hasar alabilen NPC oyuncu gibi ölür.")] bool godMode = true,
            [ZParam("Turn towards players within", "Şu mesafedeki oyunculara dön", Min = 0, Help = "Metres. 0 turns it off.", HelpTr = "Metre. 0 kapatır.")] float lookRange = 6f,
            [ZParam("Players can talk within", "Şu mesafeden konuşulabilsin", Min = 0, Help = "Metres. 0 turns it off. The game allows about 3 metres at most for pressing E.", HelpTr = "Metre. 0 kapatır. Oyun E tuşu için en fazla 3 metre kadar izin verir.")] float talkRange = 0f)
        {
            if (position == null)
            {
                context.Report(ZText.Pick("The NPC needs a position.", "NPC'nin bir konuma ihtiyacı var."));
                yield break;
            }

            if (!Round.IsRoundStarted)
                yield return ZWait.Until(() => Round.IsRoundStarted);
            NpcFeature feature = NpcFeature.Instance;
            if (feature == null)
                yield break;

            ZNpcDef def = new ZNpcDef
            {
                Id = string.IsNullOrWhiteSpace(id) ? feature.NewId() : id.Trim(),
                Name = string.IsNullOrWhiteSpace(name) ? "NPC" : name,
                Role = role.ToString(),
                CustomRole = customRole,
                GodMode = godMode,
                LookRange = Mathf.Max(0f, lookRange),
                TalkRange = Mathf.Max(0f, talkRange),
                SpawnOnStart = false,
            };
            context.Result = feature.Spawn(context.Project, def, position.Value)?.Player;
        }

        [ZAction("npc.remove", "Remove an NPC", "NPC'yi kaldır",
            Sentence = "Remove {npc}", SentenceTr = "{npc}: kaldır",
            Help = "Takes the NPC off the map. It can be brought in again later. " + WhoEn, HelpTr = "NPC'yi haritadan alır. Sonra yeniden getirilebilir. " + WhoTr,
            Keywords = "npc delete destroy sil")]
        public static void Remove([ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc = null)
        {
            Npc target = Resolve(npc);
            if (target != null)
                NpcFeature.Instance.Remove(target);
        }

        [ZAction("npc.walk", "Make an NPC walk", "NPC'yi yürüt", Waits = true, Returns = "bool",
            Sentence = "Make {npc} walk to {position}", SentenceTr = "{npc}: {position} konumuna yürüt",
            Help = "Finds its own way around walls, up stairs and through doors, and opens the doors it may open. When there is no way, it goes as far as it can and 'When an NPC cannot get through' runs. The result is yes when it got there (only when waiting). " + WhoEn,
            HelpTr = "Duvarların etrafından kendi yolunu bulur, merdiven çıkar ve açabildiği kapıları açar. Yol yoksa gidebildiği kadar gider ve 'NPC takılınca' çalışır. Sonuç, vardıysa evettir (sadece beklerken). " + WhoTr,
            Keywords = "npc move go walk yürü git")]
        public static IEnumerator<ZWait> Walk(ZContext context,
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc,
            [ZParam("To", "Nereye", Default = "player")] Vector3? position,
            [ZParam("Wait until it is there", "Varana kadar bekle")] bool wait = false)
        {
            Npc target = Resolve(npc);
            context.Result = false;
            if (target == null || position == null)
                yield break;

            Npc.Walk walk = target.WalkTo(position.Value);
            if (!wait)
                yield break;

            yield return ZWait.Until(() => walk.Done, 600f);
            context.Result = walk.Arrived;
        }

        [ZAction("npc.follow", "Make an NPC follow a player", "NPC oyuncuyu takip etsin",
            Sentence = "Make {npc} follow {player} at {distance} metres", SentenceTr = "{npc}: {player} peşinden {distance} metre arayla gitsin",
            Help = "Keeps walking after the player and stays that far away. It stops when the player dies or leaves, or with 'Stop an NPC'. " + WhoEn,
            HelpTr = "Oyuncunun peşinden yürür ve o kadar uzakta durur. Oyuncu ölünce ya da çıkınca, ya da 'NPC'yi durdur' ile durur. " + WhoTr,
            Keywords = "npc follow chase takip")]
        public static void Follow(
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc,
            [ZParam("Player", "Oyuncu", Default = "player", Optional = true)] Player player = null,
            [ZParam("Distance", "Mesafe", Min = 0.5, Help = "Metres.", HelpTr = "Metre.")] float distance = 2f)
        {
            Npc target = Resolve(npc);
            if (target != null && player != null && player != target.Player && player.IsAlive)
                target.Follow(player, distance);
        }

        [ZAction("npc.stop", "Stop an NPC", "NPC'yi durdur",
            Sentence = "Stop {npc}", SentenceTr = "{npc}: durdur",
            Help = "It stops walking or following where it stands. With 'Also stop patrolling' it stays until you start the patrol again. " + WhoEn,
            HelpTr = "Yürümeyi ya da takibi bırakıp olduğu yerde durur. 'Devriyeyi de durdur' açıksa devriyeyi yeniden başlatana kadar durur. " + WhoTr,
            Keywords = "npc halt cancel dur")]
        public static void Stop(
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc = null,
            [ZParam("Also stop patrolling", "Devriyeyi de durdur")] bool alsoPatrol = true)
        {
            Resolve(npc)?.Stop(alsoPatrol);
        }

        [ZAction("npc.patrol", "Start or stop an NPC's patrol", "NPC'nin devriyesini başlat ya da durdur",
            Sentence = "Let {npc} patrol: {on}", SentenceTr = "{npc}: devriye gezsin: {on}",
            Help = "Only NPCs with patrol points can patrol. " + WhoEn, HelpTr = "Sadece devriye noktası olan NPC'ler devriye gezebilir. " + WhoTr,
            Keywords = "npc patrol route devriye")]
        public static void Patrol(
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc = null,
            [ZParam("Patrol", "Devriye")] bool on = true)
        {
            Resolve(npc)?.SetPatrol(on);
        }

        [ZAction("npc.wander", "Let an NPC wander around", "NPC kendi başına gezsin",
            Sentence = "Let {npc} wander around: {on}", SentenceTr = "{npc}: kendi başına gezsin: {on}",
            Help = "It picks places of its own, finds the way there, waits a moment and goes on. Near where it started when a distance is given, otherwise anywhere in its zone. " + WhoEn,
            HelpTr = "Kendine yer seçer, yolunu bulup oraya gider, biraz bekler ve devam eder. Mesafe verirsen başladığı yerin yakınında, vermezsen bulunduğu bölümün her yerinde gezer. " + WhoTr,
            Keywords = "npc wander roam walk robot gez dolaş")]
        public static void Wander(
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc = null,
            [ZParam("Wander", "Gezsin")] bool on = true,
            [ZParam("How far", "Ne kadar uzağa", Min = 0, Help = "Metres from where it started. 0 means the whole zone.", HelpTr = "Başladığı yerden metre. 0 ise bütün bölüm.")] float distance = 0f)
        {
            Resolve(npc)?.Wander(on, distance);
        }

        [ZAction("npc.look", "Make an NPC look somewhere", "NPC'yi bir yere baktır",
            Sentence = "Make {npc} look at {position}", SentenceTr = "{npc}: {position} konumuna baktır",
            Help = "It keeps looking there while it stands still. Leave the position empty to let it turn towards players again. " + WhoEn,
            HelpTr = "Dururken oraya bakmaya devam eder. Konumu boş bırakırsan yine oyunculara döner. " + WhoTr,
            Keywords = "npc look aim face bak")]
        public static void Look(
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc,
            [ZParam("At", "Nereye", Optional = true)] Vector3? position = null)
        {
            Resolve(npc)?.LookAt(position);
        }

        [ZAction("npc.hold", "Make an NPC hold an item", "NPC'nin eline eşya ver",
            Sentence = "Make {npc} hold {item}", SentenceTr = "{npc}: eline {item} ver",
            Help = "The NPC takes the item in its hand. If it does not have it, it is given one. " + WhoEn,
            HelpTr = "NPC eşyayı eline alır. Yoksa ona bir tane verilir. " + WhoTr,
            Keywords = "npc item equip hold eşya tut")]
        public static void Hold(ZContext context,
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc,
            [ZParam("Item", "Eşya", Picker = "anyitem")] string item)
        {
            Npc target = Resolve(npc);
            if (target != null && !ZItems.Exists(item))
                context.Report(ZText.Pick(ZText.F("There is no item called '{0}'.", item), ZText.FTr("'{0}' adında bir eşya yok.", item)));
            else
                target?.Hold(item);
        }

        [ZAction("npc.attack", "Make an NPC shoot or attack", "NPC'yi ateş ettir ya da saldırt",
            Sentence = "Make {npc} shoot {shots} times", SentenceTr = "{npc}: {shots} kez ateş ettir",
            Help = "The NPC fires or swings what it holds, towards where it looks, and never runs out of ammo. Combine it with 'Make an NPC look somewhere'. " + WhoEn,
            HelpTr = "NPC elindeki silahı baktığı yöne doğru ateşler ya da savurur, mermisi hiç bitmez. 'NPC'yi bir yere baktır' ile birlikte kullan. " + WhoTr,
            Keywords = "npc shoot fire attack hit saldır ateş vur")]
        public static void Attack(
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc,
            [ZParam("Times", "Kez", Min = 1, Max = 100)] int shots = 1,
            [ZParam("Seconds between", "Aradaki saniye", Min = 0.1, Help = "Time between two shots.", HelpTr = "İki atış arasındaki süre.")] float gap = 0.4f)
        {
            Resolve(npc)?.Attack(shots, gap);
        }

        [ZAction("npc.say", "Make an NPC say something", "NPC bir şey söylesin",
            Sentence = "Make {npc} say {text}", SentenceTr = "{npc}: {text} desin",
            Help = "Players near the NPC see the text as a hint with its name. " + WhoEn,
            HelpTr = "NPC'nin yakınındaki oyuncular yazıyı adıyla birlikte ipucu olarak görür. " + WhoTr,
            Keywords = "npc say talk speak hint söyle konuş")]
        public static void Say(
            [ZParam("NPC", "NPC", Default = "thisNpc", Optional = true)] Player npc,
            [ZParam("Text", "Yazı", Picker = "multiline")] string text,
            [ZParam("Seconds", "Saniye", Min = 0.5, Help = "How long the text stays.", HelpTr = "Yazının ne kadar kalacağı.")] float seconds = 4f,
            [ZParam("Heard within", "Duyulma mesafesi", Min = 1, Help = "Metres around the NPC.", HelpTr = "NPC'nin çevresindeki metre.")] float range = 12f)
        {
            Resolve(npc)?.Say(text, seconds, range);
        }
    }
}
