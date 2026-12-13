using System.Collections.Generic;
using System.Globalization;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using Respawning.Waves;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Waves)]
    public static class WaveActions
    {
        private const string Choices = "mtf=MTF wave=MTF dalgası|chaos=Chaos wave=Chaos dalgası|miniMtf=Small MTF wave=Küçük MTF dalgası|miniChaos=Small Chaos wave=Küçük Chaos dalgası";
        private const string AllChoices = "all=All waves=Bütün dalgalar|" + Choices;
        private const string ModeChoices = "set=Set to=Şuna ayarla|add=Add=Ekle";
        private const float StopSeconds = 1000000000f;

        private static readonly Dictionary<RespawnWave, HashSet<ZProject>> Stoppers = new Dictionary<RespawnWave, HashSet<ZProject>>();

        private static readonly HashSet<RespawnWave> Asked = new HashSet<RespawnWave>();
        private static bool _guarding;

        private static void Guard()
        {
            bool wanted = Stoppers.Count > 0;
            if (wanted == _guarding)
                return;

            _guarding = wanted;
            if (wanted)
            {
                ServerEvents.WaveRespawning += Refuse;
                return;
            }

            ServerEvents.WaveRespawning -= Refuse;
            Asked.Clear();
        }

        private static void Refuse(WaveRespawningEventArgs e)
        {
            if (e.Wave != null && !Asked.Remove(e.Wave) && Stoppers.ContainsKey(e.Wave))
                e.IsAllowed = false;
        }

        private static string Normal(string name)
        {
            string plain = (name ?? string.Empty).Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty);
            return plain.ToLower(CultureInfo.InvariantCulture);
        }

        public static RespawnWave Find(string name)
        {
            switch (Normal(name))
            {
                case "mtf":
                case "ntf":
                case "mtfwave":
                    return RespawnWaves.PrimaryMtfWave;
                case "chaos":
                case "chaoswave":
                    return RespawnWaves.PrimaryChaosWave;
                case "minimtf":
                case "smallmtf":
                case "minimtfwave":
                    return RespawnWaves.MiniMtfWave;
                case "minichaos":
                case "smallchaos":
                case "minichaoswave":
                    return RespawnWaves.MiniChaosWave;
                default:
                    return null;
            }
        }

        private static List<RespawnWave> Pick(string name)
        {
            List<RespawnWave> waves = new List<RespawnWave>();
            if (Normal(name) == "all")
            {
                foreach (RespawnWave wave in new[] { RespawnWaves.PrimaryMtfWave, (RespawnWave)RespawnWaves.PrimaryChaosWave, RespawnWaves.MiniMtfWave, RespawnWaves.MiniChaosWave })
                    if (wave != null)
                        waves.Add(wave);
            }
            else if (Find(name) is RespawnWave one)
                waves.Add(one);
            return waves;
        }

        private static int Waiting()
        {
            int count = 0;
            foreach (Player player in ZPlayers.All())
                if (!player.IsDestroyed && Respawning.Waves.WaveSpawner.CanBeSpawned(player.ReferenceHub))
                    count++;
            return count;
        }

        [ZFunction("Seconds until the next wave of this kind: nextWaveSeconds(\"mtf\"), \"chaos\", \"miniMtf\" or \"miniChaos\". -1 when there is no such wave.",
            "Bu türden bir sonraki dalgaya kalan saniye: nextWaveSeconds(\"mtf\"), \"chaos\", \"miniMtf\" ya da \"miniChaos\". Böyle bir dalga yoksa -1.")]
        public static float NextWaveSeconds(string wave) => Find(wave) is RespawnWave found ? Mathf.Max(0f, found.TimeLeft) : -1f;

        [ZAction("waves.spawn", "Bring in a wave now", "Dalgayı şimdi getir", Returns = "number",
            Sentence = "Bring in {wave} now", SentenceTr = "{wave} dalgasını şimdi getir",
            Help = "Players who wait as spectators become the wave. Nothing happens when nobody is waiting. The result is how many came in (0 with the animation, as they arrive later).",
            HelpTr = "Seyirci olarak bekleyen oyuncular dalga olarak gelir. Bekleyen yoksa bir şey olmaz. Sonuç kaç kişinin geldiğidir (animasyonla 0, çünkü sonra gelirler).",
            Keywords = "wave respawn mtf chaos spawn dalga takviye")]
        public static int Spawn(ZContext context,
            [ZParam("Wave", "Dalga", Choices = Choices)] string wave = "mtf",
            [ZParam("With the arrival animation", "Geliş animasyonuyla", Help = "Shows the helicopter or the car. It takes a few seconds before the players arrive.", HelpTr = "Helikopter ya da arabayı gösterir. Oyuncular birkaç saniye sonra gelir.")] bool animation = false)
        {
            RespawnWave found = Find(wave);
            int before = found == null ? 0 : Waiting();
            if (before == 0)
                return 0;

            if (Stoppers.ContainsKey(found))
                Asked.Add(found);
            if (animation)
                found.InitiateRespawn();
            else
                found.InstantRespawn();
            return animation ? 0 : Mathf.Max(0, before - Waiting());
        }

        [ZAction("waves.spawnrole", "Bring waiting spectators in as a role", "Bekleyen seyircileri rol olarak getir", Returns = "number",
            Sentence = "Bring {count} waiting spectators in as {role} at {position}", SentenceTr = "Bekleyen {count} seyirciyi {position} konumunda {role} olarak getir",
            Help = "Only spectators who may respawn are taken, in random order. Without a position they appear at the normal spawn of the role. The result is how many came in.",
            HelpTr = "Sadece yeniden doğabilen seyirciler alınır, rastgele sırayla. Konum yoksa rolün normal doğuş yerinde çıkarlar. Sonuç kaç kişinin geldiğidir.",
            Keywords = "wave respawn role spectator custom dalga takviye rol seyirci")]
        public static int SpawnRole(ZContext context,
            [ZParam("Role", "Rol")] RoleTypeId role = RoleTypeId.NtfPrivate,
            [ZParam("Custom role", "Özel rol", Picker = "customrole", Optional = true, Help = "When set, it is used instead of the role above.", HelpTr = "Doluysa yukarıdaki rolün yerine bu kullanılır.")] string customRole = null,
            [ZParam("Position", "Konum", Optional = true)] Vector3? position = null,
            [ZParam("How many", "Kaç kişi", Min = 0, Help = "0 takes everyone who waits.", HelpTr = "0 bekleyen herkesi alır.")] int count = 0)
        {
            List<Player> waiting = new List<Player>();
            foreach (Player player in ZPlayers.All())
                if (!player.IsDestroyed && Respawning.Waves.WaveSpawner.CanBeSpawned(player.ReferenceHub))
                    waiting.Add(player);

            for (int i = waiting.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Player swap = waiting[i];
                waiting[i] = waiting[j];
                waiting[j] = swap;
            }

            int limit = count > 0 ? Mathf.Min(count, waiting.Count) : waiting.Count;
            string name = string.IsNullOrWhiteSpace(customRole) ? role.ToString() : customRole;
            float spread = Mathf.Min(3f, 0.4f * Mathf.Sqrt(limit));
            int made = 0;
            for (int i = 0; i < limit; i++)
            {
                Player player = waiting[i];
                if (!ZRoles.Assign(player, name, position == null))
                {
                    context.Report(ZText.Pick(ZText.F("There is no custom role called '{0}'.", name), ZText.FTr("'{0}' adında bir özel rol yok.", name)));
                    break;
                }

                if (position != null && !player.IsDestroyed && player.IsAlive)
                {
                    Vector2 offset = Random.insideUnitCircle * spread;
                    player.Position = position.Value + new Vector3(offset.x, 0f, offset.y);
                }

                made++;
            }

            return made;
        }

        [ZAction("waves.time", "Change the time until a wave", "Dalgaya kalan süreyi değiştir",
            Sentence = "{mode} the time until {wave}: {seconds} seconds", SentenceTr = "{wave} dalgasına kalan süreyi değiştir: {mode} {seconds} saniye",
            Help = "'Set to' makes this the time that is left. 'Add' makes it longer, a negative number makes it shorter. The wave comes when it reaches 0.",
            HelpTr = "'Şuna ayarla' kalan süreyi bu yapar. 'Ekle' uzatır, eksi sayı kısaltır. Süre 0'a gelince dalga gelir.",
            Keywords = "wave timer countdown dalga süre sayaç")]
        public static void ChangeTime(ZContext context,
            [ZParam("Wave", "Dalga", Choices = AllChoices)] string wave = "mtf",
            [ZParam("Seconds", "Saniye", Min = -36000, Max = 36000)] float seconds = 60f,
            [ZParam("How", "Nasıl", Choices = ModeChoices)] string mode = "set")
        {
            float value = Mathf.Clamp(seconds, -36000f, 36000f);
            foreach (RespawnWave found in Pick(wave))
                found.TimeLeft = Mathf.Max(0f, Normal(mode) == "add" ? found.TimeLeft + value : value);
        }

        [ZAction("waves.tokens", "Change the tokens of a wave", "Dalganın hakkını değiştir",
            Sentence = "{mode} the tokens of {wave}: {amount}", SentenceTr = "{wave} dalgasının hakkını değiştir: {mode} {amount}",
            Help = "A wave needs at least one token to come. Every wave that comes uses one.",
            HelpTr = "Bir dalganın gelmesi için en az bir hakkı olmalı. Gelen her dalga bir hak harcar.",
            Keywords = "wave tokens respawn dalga hak")]
        public static void Tokens(ZContext context,
            [ZParam("Wave", "Dalga", Choices = AllChoices)] string wave = "mtf",
            [ZParam("Amount", "Miktar", Min = -100, Max = 100)] int amount = 1,
            [ZParam("How", "Nasıl", Choices = ModeChoices)] string mode = "add")
        {
            foreach (RespawnWave found in Pick(wave))
                found.RespawnTokens = Mathf.Clamp(Normal(mode) == "set" ? amount : found.RespawnTokens + amount, 0, 1000);
        }

        [ZAction("waves.influence", "Change the influence of a team", "Takımın etki puanını değiştir",
            Sentence = "{mode} the influence of {wave}: {amount}", SentenceTr = "{wave} takımının etki puanını değiştir: {mode} {amount}",
            Help = "Influence grows when a team does well and gives its waves more tokens. A wave and its small wave share the same influence.",
            HelpTr = "Etki puanı, takım iyi gidince artar ve dalgalarına hak kazandırır. Bir dalga ile küçük dalgası aynı puanı paylaşır.",
            Keywords = "wave influence respawn dalga etki")]
        public static void Influence(ZContext context,
            [ZParam("Team", "Takım", Choices = Choices)] string wave = "mtf",
            [ZParam("Amount", "Miktar", Min = -1000, Max = 1000)] float amount = 10f,
            [ZParam("How", "Nasıl", Choices = ModeChoices)] string mode = "add")
        {
            if (Find(wave) is RespawnWave found)
                found.Influence = Mathf.Max(0f, Normal(mode) == "set" ? amount : found.Influence + amount);
        }

        [ZAction("waves.allow", "Stop or allow waves", "Dalgaları durdur ya da serbest bırak",
            Sentence = "Allow {wave} to come: {allow}", SentenceTr = "{wave} dalgası gelebilsin: {allow}",
            Help = "A stopped wave does not count down and does not come. Waves are allowed again when the round ends or this project stops.",
            HelpTr = "Durdurulan dalga geri saymaz ve gelmez. Raunt bitince ya da bu proje durunca dalgalar yine serbest olur.",
            Keywords = "wave stop pause block allow dalga durdur engelle")]
        public static void Allow(ZContext context,
            [ZParam("Wave", "Dalga", Choices = AllChoices)] string wave = "all",
            [ZParam("Allowed", "Serbest")] bool allow = true)
        {
            foreach (RespawnWave found in Pick(wave))
            {
                if (allow)
                {
                    Stoppers.Remove(found);
                    Set(found, true);
                    continue;
                }

                if (!Stoppers.TryGetValue(found, out HashSet<ZProject> projects))
                    Stoppers[found] = projects = new HashSet<ZProject>();
                if (projects.Add(context.Project))
                {
                    RespawnWave stopped = found;
                    context.Project.OnStop(() => Release(stopped, context.Project));
                }

                Set(found, false);
            }

            Guard();
        }

        private static void Release(RespawnWave wave, ZProject project)
        {
            if (Stoppers.TryGetValue(wave, out HashSet<ZProject> projects) && projects.Remove(project) && projects.Count == 0)
            {
                Stoppers.Remove(wave);
                Set(wave, true);
                Guard();
            }
        }

        private static void Set(RespawnWave wave, bool allow)
        {
            wave.IsForcefullyPaused = !allow;
            wave.PausedTime = allow ? 0f : StopSeconds;
        }
    }
}
