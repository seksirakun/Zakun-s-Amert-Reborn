using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Audio)]
    public static class AudioActions
    {
        private const string VolumeHelp = "100 is the normal volume, 50 is half as loud.";
        private const string VolumeHelpTr = "100 normal ses, 50 yarı ses demektir.";

        [ZAction("audio.play", "Play a sound at a place", "Bir yerde ses çal",
            Sentence = "Play {clip} at {position}", SentenceTr = "{position} konumunda {clip} sesini çal",
            Help = "Everyone within the reach hears it. Give it a name to stop it later or change its volume. Only .ogg files from the audio folder work.",
            HelpTr = "Menzildeki herkes duyar. Sonra durdurmak ya da sesini değiştirmek için bir ad ver. Yalnızca ses klasöründeki .ogg dosyaları çalışır.",
            Keywords = "sound music play speaker ses müzik çal")]
        public static void Play(
            ZContext context,
            [ZParam("Place", "Konum", Default = "player")] Vector3 position,
            [ZParam("Sound", "Ses", Picker = "audio")] string clip,
            [ZParam("Volume (%)", "Ses (%)", Min = 0, Max = 500, Help = VolumeHelp, HelpTr = VolumeHelpTr)] float volume = 100f,
            [ZParam("Reach (metres)", "Menzil (metre)", Min = 1, Max = 500, Help = "Further away than this nobody hears it.", HelpTr = "Bundan uzakta kimse duymaz.")] float reach = 20f,
            [ZParam("Repeat", "Tekrarla")] bool loop = false,
            [ZParam("Name", "Ad", Optional = true, Help = "Use it to stop the sound or change its volume.", HelpTr = "Sesi durdurmak ya da sesini değiştirmek için kullan.")] string name = null)
        {
            Sounds.Instance?.Play(context, name, clip, volume, loop, reach, position, null, null);
        }

        [ZAction("audio.playon", "Play a sound on an object", "Bir objede ses çal",
            Sentence = "Play {clip} on {target}", SentenceTr = "{target} üzerinde {clip} sesini çal",
            Help = "The sound moves with the object and stops when the object is removed.",
            HelpTr = "Ses objeyle birlikte hareket eder ve obje silinince durur.",
            Keywords = "sound music play speaker ses müzik çal")]
        public static void PlayOn(
            ZContext context,
            [ZParam("Object", "Obje", Default = "this")] ZObject target,
            [ZParam("Sound", "Ses", Picker = "audio")] string clip,
            [ZParam("Volume (%)", "Ses (%)", Min = 0, Max = 500, Help = VolumeHelp, HelpTr = VolumeHelpTr)] float volume = 100f,
            [ZParam("Reach (metres)", "Menzil (metre)", Min = 1, Max = 500, Help = "Further away than this nobody hears it.", HelpTr = "Bundan uzakta kimse duymaz.")] float reach = 20f,
            [ZParam("Repeat", "Tekrarla")] bool loop = false,
            [ZParam("Name", "Ad", Optional = true, Help = "Use it to stop the sound or change its volume.", HelpTr = "Sesi durdurmak ya da sesini değiştirmek için kullan.")] string name = null)
        {
            if (target == null || !target.Exists)
                return;
            Sounds.Instance?.Play(context, name, clip, volume, loop, reach, target.Position, target, null);
        }

        [ZAction("audio.playfor", "Play a sound for players only", "Yalnızca oyunculara ses çal",
            Sentence = "Play {clip} for {players} only", SentenceTr = "{clip} sesini yalnızca {players} için çal",
            Help = "Only these players hear it, wherever they are. Nobody in the room hears it.",
            HelpTr = "Yalnızca bu oyuncular nerede olursa olsun duyar. Odadaki başkası duymaz.",
            Keywords = "sound music play private ses müzik çal özel")]
        public static void PlayFor(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Sound", "Ses", Picker = "audio")] string clip,
            [ZParam("Volume (%)", "Ses (%)", Min = 0, Max = 500, Help = VolumeHelp, HelpTr = VolumeHelpTr)] float volume = 100f,
            [ZParam("Repeat", "Tekrarla")] bool loop = false,
            [ZParam("Name", "Ad", Optional = true, Help = "Use it to stop the sound or change its volume.", HelpTr = "Sesi durdurmak ya da sesini değiştirmek için kullan.")] string name = null)
        {
            List<Player> listeners = players?.Where(x => x != null && !x.IsDestroyed).ToList();
            if (listeners == null || listeners.Count == 0)
                return;
            Sounds.Instance?.Play(context, name, clip, volume, loop, 0f, Vector3.zero, null, listeners);
        }

        [ZAction("audio.stop", "Stop a sound", "Sesi durdur",
            Sentence = "Stop the sound {name}", SentenceTr = "{name} sesini durdur",
            Help = "Stops the sound that was started with this name. Leave the name empty to stop every sound of this project.",
            HelpTr = "Bu adla başlatılan sesi durdurur. Adı boş bırakırsan bu projenin bütün seslerini durdurur.",
            Keywords = "sound music stop ses müzik durdur")]
        public static void Stop(ZContext context, [ZParam("Name", "Ad", Optional = true)] string name = null)
        {
            Sounds.Instance?.Stop(context.Project, name);
        }

        [ZAction("audio.volume", "Change the volume of a sound", "Sesin seviyesini değiştir",
            Sentence = "Set the volume of the sound {name} to {volume} percent", SentenceTr = "{name} sesinin seviyesini yüzde {volume} yap",
            Help = "Works while the sound plays. 0 makes it silent without stopping it.",
            HelpTr = "Ses çalarken işe yarar. 0 sesi durdurmadan susturur.",
            Keywords = "sound music volume ses müzik seviye")]
        public static void SetVolume(
            ZContext context,
            [ZParam("Name", "Ad")] string name,
            [ZParam("Volume (%)", "Ses (%)", Min = 0, Max = 500, Help = VolumeHelp, HelpTr = VolumeHelpTr)] float volume = 100f)
        {
            Sounds.Instance?.SetVolume(context.Project, name, volume);
        }
    }
}
