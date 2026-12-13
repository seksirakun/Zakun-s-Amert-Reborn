using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using CentralAuth;
using LabApi.Features.Wrappers;
using UnityEngine;
using ZAMERT;

namespace ZamertNext.Library
{
    public sealed class Sounds : ZFeature
    {
        private const int MaxSounds = 64;
        private const int FullVolume = 10;

        private sealed class Sound
        {
            public ZProject Project;
            public string Name;
            public string File;
            public bool Loop;
            public ZObject Follow;
            public Vector3 Position;
            public float Near;
            public float Far;
            public float Volume;
            public HashSet<uint> Listeners;

            public readonly Dictionary<int, Voice> Voices = new Dictionary<int, Voice>();
        }

        private sealed class Voice
        {
            public object Player;
            public object Clip;
        }

        private static int _counter;
        private static bool? _available;
        private readonly List<Sound> _sounds = new List<Sound>();
        private float _nextSync;

        public static Sounds Instance { get; private set; }

        public override int Order => 60;

        public override void Enable() => Instance = this;

        public override void Disable()
        {
            if (Instance == this)
                Instance = null;
            Stop(null, null);
        }

        public override void Stop(ZProject project) => Stop(project, null);

        public override void RoundOver() => Stop(null, null);

        public override void Tick()
        {
            if (_sounds.Count == 0)
                return;

            bool sync = Time.time >= _nextSync;
            if (sync)
                _nextSync = Time.time + 1f;

            for (int i = _sounds.Count - 1; i >= 0; i--)
            {
                Sound sound = _sounds[i];
                if (!Living(sound) || sound.Follow != null && !sound.Follow.Exists)
                {
                    Remove(sound);
                    continue;
                }

                try
                {
                    if (sync && sound.Loop)
                        Sync(sound);
                    if (sound.Follow == null)
                        continue;
                    sound.Position = sound.Follow.Position;
                    foreach (Voice voice in sound.Voices.Values)
                        Backend.Move(voice.Player, sound.Position);
                }
                catch (Exception)
                {
                }
            }
        }

        public int Count(ZProject project)
        {
            Prune();
            return _sounds.Count(x => x.Project == project);
        }

        public bool IsPlaying(ZProject project, string name)
        {
            Prune();
            return _sounds.Any(x => x.Project == project && ZNames.Same(x.Name, name));
        }

        public float VolumeOf(ZProject project, string name)
        {
            Sound sound = _sounds.FirstOrDefault(x => x.Project == project && ZNames.Same(x.Name, name));
            return sound == null || sound.Voices.Count == 0 ? -1f : Backend.VolumeOf(sound.Voices[sound.Voices.Keys.Max()].Clip);
        }

        public void Play(ZContext context, string name, string clip, float volume, bool loop, float reach, Vector3 position, ZObject follow, List<Player> listeners)
        {
            if (context?.Project == null || !context.Project.Running || string.IsNullOrWhiteSpace(clip))
                return;
            if (!Available())
            {
                ReportMissingPlugin(context);
                return;
            }

            string file = Resolve(context, clip);
            if (file == null)
                return;

            Prune();
            if (!string.IsNullOrEmpty(name))
                Stop(context.Project, name);
            if (_sounds.Count >= MaxSounds)
            {
                context.Report(ZText.Pick("Too many sounds are playing at once.", "Aynı anda çok fazla ses çalıyor."));
                return;
            }

            float far = Mathf.Clamp(float.IsNaN(reach) ? 20f : reach, 1f, 500f);
            Sound sound = new Sound
            {
                Project = context.Project, Name = name, File = file, Loop = loop, Follow = follow, Position = position,
                Near = Mathf.Min(far * 0.25f, 5f), Far = far, Volume = Percent(volume),
                Listeners = listeners == null ? null : new HashSet<uint>(listeners.Select(x => x.NetworkId)),
            };

            try
            {
                if (!ZamertAudio.EnsureLoaded(file))
                {
                    context.Report(ZText.Pick(ZText.F("The sound file '{0}' could not be read. Only .ogg files work.", Short(clip)),
                        ZText.FTr("'{0}' ses dosyası okunamadı. Yalnızca .ogg dosyaları çalışır.", Short(clip))));
                    return;
                }

                Sync(sound);
                if (sound.Voices.Count == 0)
                {
                    context.Report(ZText.Pick("The sound could not be started. There may be too many speakers.", "Ses başlatılamadı. Çok fazla hoparlör olabilir."));
                    return;
                }
            }
            catch (Exception error) when (error is FileNotFoundException || error is TypeLoadException || error is MissingMethodException || error is MissingFieldException)
            {
                _available = false;
                ReportMissingPlugin(context);
                return;
            }
            catch (Exception error)
            {
                Remove(sound);
                context.Report(error);
                return;
            }

            _sounds.Add(sound);
        }

        public void Stop(ZProject project, string name)
        {
            foreach (Sound sound in _sounds.ToArray())
                if ((project == null || sound.Project == project) && (string.IsNullOrEmpty(name) || ZNames.Same(sound.Name, name)))
                    Remove(sound);
        }

        public void SetVolume(ZProject project, string name, float percent)
        {
            if (string.IsNullOrEmpty(name))
                return;

            foreach (Sound sound in _sounds.Where(x => x.Project == project && ZNames.Same(x.Name, name)).ToList())
            {
                sound.Volume = Percent(percent);
                foreach (KeyValuePair<int, Voice> voice in sound.Voices)
                    Safely(() => Backend.SetVolume(voice.Value.Clip, Loudness(sound, voice.Key)));
            }
        }

        private static float Percent(float volume) => Mathf.Clamp(float.IsNaN(volume) ? 100f : volume, 0f, 500f) / 100f;

        private static float Loudness(Sound sound, int level) => ZamertAudio.Scale(sound.Volume) * level / FullVolume;

        private static bool OwnVolumes => ZAMERTPlugin.Singleton?.Config?.EnablePerClientAudioVolume ?? false;

        private static int Level(ReferenceHub hub) => OwnVolumes ? Mathf.Clamp(Mathf.RoundToInt(ServerSettings.GetPlayerVolume(hub) * FullVolume), 0, FullVolume) : FullVolume;

        private void Sync(Sound sound)
        {
            HashSet<int> levels = new HashSet<int>();
            if (OwnVolumes)
                foreach (Player player in Player.ReadyList)
                    if (player != null && !player.IsDestroyed && !player.IsHost && (sound.Listeners == null || sound.Listeners.Contains(player.NetworkId)))
                        levels.Add(Level(player.ReferenceHub));

            levels.Remove(0);
            if (levels.Count == 0)
                levels.Add(FullVolume);

            int at = sound.Voices.Values.Select(x => Backend.PositionOf(x.Clip)).FirstOrDefault();
            foreach (int level in sound.Voices.Keys.Where(x => !levels.Contains(x)).ToList())
            {
                Safely(() => Backend.Destroy(sound.Voices[level].Player));
                sound.Voices.Remove(level);
            }

            foreach (int level in levels.Where(x => !sound.Voices.ContainsKey(x)))
            {
                HashSet<uint> listeners = sound.Listeners;
                int own = level;
                Func<ReferenceHub, bool> hears = listeners == null && !OwnVolumes ? null
                    : (Func<ReferenceHub, bool>)(hub => hub != null && !hub.isLocalPlayer && hub.Mode != ClientInstanceMode.Unverified
                        && Level(hub) == own && (listeners == null || listeners.Contains(hub.netId)));
                Voice voice = Backend.Start(sound, "ZAMERT-Sound-" + ++_counter, Loudness(sound, level), hears, at);
                if (voice != null)
                    sound.Voices[level] = voice;
            }
        }

        private static bool Living(Sound sound)
        {
            List<int> over = null;
            foreach (KeyValuePair<int, Voice> voice in sound.Voices)
                if (!Backend.Alive(voice.Value.Player))
                    (over ?? (over = new List<int>())).Add(voice.Key);
            if (over != null)
                foreach (int level in over)
                    sound.Voices.Remove(level);
            return sound.Voices.Count > 0;
        }

        private void Prune() => _sounds.RemoveAll(x => !Living(x));

        private void Remove(Sound sound)
        {
            _sounds.Remove(sound);
            foreach (Voice voice in sound.Voices.Values)
                Safely(() => Backend.Destroy(voice.Player));
        }

        private static void Safely(Action action)
        {
            try
            {
                action();
            }
            catch (Exception)
            {
            }
        }

        private static void ReportMissingPlugin(ZContext context)
        {
            context.Report(ZText.Pick("Sound needs the AudioPlayerApi plugin, and it is not installed. No sound is played.",
                "Ses için AudioPlayerApi eklentisi gerekiyor ve yüklü değil. Ses çalınmayacak."));
        }

        private static string Resolve(ZContext context, string clip)
        {
            string file = FileName(clip);
            if (file == null)
            {
                context.Report(ZText.Pick(ZText.F("'{0}' cannot be a sound file. Write the name of a .ogg file in the audio folder, without folders.", Short(clip)),
                    ZText.FTr("'{0}' bir ses dosyası adı olamaz. Ses klasöründeki bir .ogg dosyasının adını klasörsüz yaz.", Short(clip))));
                return null;
            }

            string folder = ZAMERTPlugin.Singleton?.Config?.AudioFolderPath;
            if (!string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, file)))
                return file;

            if (!string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, clip.Trim())))
                context.Report(ZText.Pick(ZText.F("'{0}' is not a .ogg file. Only .ogg files work.", Short(clip)),
                    ZText.FTr("'{0}' bir .ogg dosyası değil. Yalnızca .ogg dosyaları çalışır.", Short(clip))));
            else
                context.Report(ZText.Pick(ZText.F("The sound file '{0}' is not in the audio folder{1}", Short(clip), string.IsNullOrEmpty(folder) ? "." : " (" + folder + ")."),
                    ZText.FTr("'{0}' ses dosyası ses klasöründe yok{1}", Short(clip), string.IsNullOrEmpty(folder) ? "." : " (" + folder + ").")));
            return null;
        }

        public static string FileName(string clip)
        {
            string file = (clip ?? string.Empty).Trim();
            if (file.Length == 0 || file.Length > 200 || file.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || file.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 || file.Contains(".."))
                return null;

            return file.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) ? file.Substring(0, file.Length - 4) + ".ogg" : file + ".ogg";
        }

        private static string Short(string clip) => clip.Length > 60 ? clip.Substring(0, 60) + "…" : clip;

        private static bool Available()
        {
            if (_available == null)
            {
                try
                {
                    _available = AppDomain.CurrentDomain.GetAssemblies().Any(x => x.GetName().Name == "AudioPlayerApi") || Assembly.Load("AudioPlayerApi") != null;
                }
                catch (Exception)
                {
                    _available = false;
                }
            }

            return _available.Value;
        }

        private static class Backend
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static Voice Start(Sound sound, string playerName, float volume, Func<ReferenceHub, bool> hears, int at)
            {
                AudioPlayer player = AudioPlayer.Create(playerName, destroyWhenAllClipsPlayed: !sound.Loop, condition: hears);
                if (player == null)
                    return null;

                try
                {
                    Speaker speaker = player.AddSpeaker("Primary", sound.Position, 1f, sound.Listeners == null, sound.Near, sound.Far);
                    if (speaker == null)
                    {
                        player.Destroy();
                        return null;
                    }

                    AudioClipPlayback clip = player.AddClip(sound.File, volume, sound.Loop, !sound.Loop);
                    clip.ReadPosition = at;
                    return new Voice { Player = player, Clip = clip };
                }
                catch (Exception)
                {
                    player.Destroy();
                    throw;
                }
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static bool Alive(object player) => player is AudioPlayer audio && audio != null;

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static void Move(object player, Vector3 position)
            {
                foreach (Speaker speaker in ((AudioPlayer)player).SpeakersByName.Values)
                    if (speaker != null)
                        speaker.Position = position;
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static void SetVolume(object clip, float volume) => ((AudioClipPlayback)clip).Volume = volume;

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static float VolumeOf(object clip) => ((AudioClipPlayback)clip).Volume;

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static int PositionOf(object clip) => ((AudioClipPlayback)clip).ReadPosition;

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static void Destroy(object player)
            {
                if (player is AudioPlayer audio && audio != null)
                    audio.Destroy();
            }
        }
    }
}
