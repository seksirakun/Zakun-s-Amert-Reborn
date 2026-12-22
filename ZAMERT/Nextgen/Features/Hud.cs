using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext.Features
{
    public sealed class HudShown
    {
        public ZProject Project;
        public ZHudDef Def;
        public string Text;
        public string Title;
        public float Value;
    }

    public sealed class Hud : ZFeature
    {
        public const float MessageSize = 34.7f;

        public const int MaxText = 3000;

        private const int MaxMessages = 3;
        private const float MaxSeconds = 3600f;

        private static readonly Regex TimeSlot = new Regex(@"\[time\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private sealed class Message
        {
            public string Text;
            public float Until;

            public bool Outside;
        }

        private sealed class Countdown
        {
            public string Name;
            public string Signal;
            public float EndAt;
            public Player Single;
            public bool Alive = true;

            public float NextTick(float now)
            {
                int shown = Mathf.CeilToInt(EndAt - now - 0.01f);
                return shown <= 1 ? EndAt : EndAt - shown + 0.995f;
            }
        }

        private sealed class Temp
        {
            public Player Player;
            public string Text;
            public float Height;
            public string Align;
            public int Size;
            public float Until;
            public Countdown Countdown;
        }

        private sealed class Element
        {
            public readonly HashSet<uint> Shown = new HashSet<uint>();
            public readonly HashSet<uint> Hidden = new HashSet<uint>();
            public readonly Dictionary<uint, string> Text = new Dictionary<uint, string>();
        }

        private sealed class ProjectState
        {
            public readonly Dictionary<string, Element> Elements = new Dictionary<string, Element>(ZNames.Comparer);
            public readonly Dictionary<string, Temp> Temps = new Dictionary<string, Temp>(StringComparer.Ordinal);
            public readonly List<Countdown> Countdowns = new List<Countdown>();
        }

        private sealed class PlayerState
        {
            public Player Player;
            public readonly List<Message> Messages = new List<Message>();

            public string Composed = string.Empty;

            public float SentUntil;

            public float HoldUntil;

            public int Sends;
        }

        private readonly Dictionary<uint, PlayerState> _players = new Dictionary<uint, PlayerState>();
        private readonly Dictionary<ZProject, ProjectState> _projects = new Dictionary<ZProject, ProjectState>();
        private readonly List<uint> _gone = new List<uint>();
        private float _nextRefresh;
        private float _nextHintCheck;
        private bool _meowFound;
        private bool _meowTold;

        public static Hud Instance { get; private set; }

        internal static bool Sending { get; private set; }

        public override int Order => 50;

        public override void Enable()
        {
            Instance = this;
            ZScreen.HintHandler = ShowMessage;
        }

        public override void Disable()
        {
            if (Instance == this)
                Instance = null;
            ZScreen.HintHandler = null;
            _players.Clear();
            _projects.Clear();
        }

        public override void Stop(ZProject project)
        {
            _projects.Remove(project);
            _nextRefresh = 0f;
        }

        public override void RoundOver()
        {
            _players.Clear();
            _projects.Clear();
        }

        public override void Tick()
        {
            float now = Time.time;
            if (now < _nextRefresh)
                return;
            _nextRefresh = now + Math.Max(0.1f, ZNextgen.Settings.HudRefreshSeconds);
            Expire(now);
            RefreshAll();
            Wake(NextChange(now));
        }

        public bool ShowElement(ZProject project, string id, IEnumerable<Player> players, bool show)
        {
            if (Find(project, id) == null)
                return false;
            if (!project.Running)
                return true;

            Element element = ElementOf(project, id);
            foreach (Player player in Present(players))
            {
                uint key = player.NetworkId;
                (show ? element.Shown : element.Hidden).Add(key);
                (show ? element.Hidden : element.Shown).Remove(key);
                Touch(player);
            }

            return true;
        }

        public bool SetElementText(ZProject project, string id, IEnumerable<Player> players, string text)
        {
            if (Find(project, id) == null)
                return false;
            if (!project.Running)
                return true;

            Element element = ElementOf(project, id);
            foreach (Player player in Present(players))
            {
                if (string.IsNullOrEmpty(text))
                    element.Text.Remove(player.NetworkId);
                else
                    element.Text[player.NetworkId] = text;
                Touch(player);
            }

            return true;
        }

        public void ShowText(ZProject project, string id, IEnumerable<Player> players, string text, float height, string align, int size, float seconds)
        {
            List<Player> targets = Present(players);
            if (project == null || !project.Running || targets.Count == 0)
                return;

            ProjectState state = Of(project);
            string name = NameKey(id);
            foreach (Player player in targets)
                state.Temps.Remove(TempKey(name, player));
            CancelUnwatched(state, name);

            seconds = Seconds(seconds, 5f);
            float until = seconds > 0f ? Time.time + seconds : 0f;
            foreach (Player player in targets)
            {
                if (!string.IsNullOrWhiteSpace(text))
                    state.Temps[TempKey(name, player)] = new Temp { Player = player, Text = text, Height = height, Align = align, Size = size, Until = until };
                Touch(player);
            }

            if (until > 0f)
                Wake(until);
        }

        public int RemoveText(ZProject project, string id, IEnumerable<Player> players)
        {
            List<Player> targets = Present(players);
            if (project == null || targets.Count == 0 || !_projects.TryGetValue(project, out ProjectState state))
                return 0;

            string name = NameKey(id);
            int removed = 0;
            foreach (Player player in targets)
            {
                if (!state.Temps.Remove(TempKey(name, player)))
                    continue;
                removed++;
                Touch(player);
            }

            CancelUnwatched(state, name);
            return removed;
        }

        public void StartCountdown(ZProject project, string id, IEnumerable<Player> players, string text, float seconds, float height, string align, int size, string signal)
        {
            if (project == null || !project.Running)
                return;

            ProjectState state = Of(project);
            List<Player> targets = Present(players);
            string name = NameKey(id);
            float now = Time.time;
            Countdown countdown = new Countdown { Name = name, Signal = signal, EndAt = now + Seconds(seconds, 10f), Single = targets.Count == 1 ? targets[0] : null };
            if (string.IsNullOrEmpty(text))
                text = "[time]";
            else if (!TimeSlot.IsMatch(text))
                text += " [time]";

            foreach (Player player in targets)
                state.Temps.Remove(TempKey(name, player));
            CancelUnwatched(state, name);

            state.Countdowns.Add(countdown);
            foreach (Player player in targets)
            {
                state.Temps[TempKey(name, player)] = new Temp { Player = player, Text = text, Height = height, Align = align, Size = size, Countdown = countdown };
                Touch(player);
            }

            Wake(countdown.NextTick(now));
        }

        public IReadOnlyList<string> Messages(Player player)
        {
            if (player == null || !_players.TryGetValue(player.NetworkId, out PlayerState state))
                return new string[0];
            float now = Time.time;
            return state.Messages.Where(x => x.Until > now && (!x.Outside || state.Composed.Length > 0)).Select(x => x.Text).ToList();
        }

        public int Sends(Player player) => player != null && _players.TryGetValue(player.NetworkId, out PlayerState state) ? state.Sends : 0;

        public string Compose(Player player)
        {
            if (player == null || player.IsDestroyed)
                return string.Empty;
            _players.TryGetValue(player.NetworkId, out PlayerState state);
            return Compose(player, state, Time.time);
        }

        public static string Clock(float seconds)
        {
            int whole = Mathf.CeilToInt(Math.Max(0f, seconds - 0.01f));
            return whole >= 60 ? (whole / 60).ToString(CultureInfo.InvariantCulture) + ":" + (whole % 60).ToString("00", CultureInfo.InvariantCulture) : whole.ToString(CultureInfo.InvariantCulture);
        }

        private string Compose(Player player, PlayerState state, float now)
        {
            List<HudFrame> frames = Frames(player, now);
            if (frames.Count == 0)
                return string.Empty;
            if (state != null)
                Stack(frames, state.Messages.Where(x => x.Until > now).Select(x => x.Text));
            return HudLayout.Build(frames);
        }

        private static void Stack(List<HudFrame> frames, IEnumerable<string> texts)
        {
            List<HudFrame> messages = texts.Select(x => new HudFrame { Text = x, Size = MessageSize }).ToList();
            List<float> heights = messages.Select(x => HudLayout.Measure(x)).Select(x => x.Bottom - x.Top).ToList();
            float top = HudLayout.ScreenHeight - HudLayout.HintCentre - heights.Sum() / 2f;
            for (int i = 0; i < messages.Count; i++)
            {
                messages[i].Height = 100f - top / HudLayout.ScreenHeight * 100f;
                top += heights[i];
            }

            frames.AddRange(messages);
        }

        public List<HudShown> Visible(Player player, bool panels)
        {
            List<HudShown> shown = new List<HudShown>();
            foreach (ZProject project in ZNextgen.Projects.ToArray())
            {
                if (!project.Running || project.Bundle.Huds.Count == 0)
                    continue;
                _projects.TryGetValue(project, out ProjectState state);
                shown.AddRange(Visible(project, state, player, panels));
            }

            return shown;
        }

        private static List<HudShown> Visible(ZProject project, ProjectState state, Player player, bool panels)
        {
            List<HudShown> list = new List<HudShown>();
            uint key = player.NetworkId;
            foreach (ZHudDef def in project.Bundle.Huds)
            {
                if (def.IsPanel != panels)
                    continue;
                Element element = null;
                state?.Elements.TryGetValue(def.Id ?? string.Empty, out element);
                bool visible = element != null && element.Shown.Contains(key) || def.AlwaysOn && (element == null || !element.Hidden.Contains(key));
                if (!visible)
                    continue;

                try
                {
                    if (!string.IsNullOrWhiteSpace(def.VisibleWhen) && project.Program.Field(def, nameof(def.VisibleWhen)) == null
                        || !project.Test(def, nameof(def.VisibleWhen), player))
                        continue;
                    string text = element != null && element.Text.TryGetValue(key, out string own) ? own : project.Text(def, nameof(def.Text), player);
                    string title = panels ? project.Text(def, nameof(def.Title), player) : string.Empty;
                    if (!string.IsNullOrWhiteSpace(text) || !string.IsNullOrWhiteSpace(title) || def.IsBar)
                        list.Add(new HudShown { Project = project, Def = def, Text = text, Title = title, Value = panels ? ZValues.ToSingle(project.Value(def, nameof(def.Value), player)) : 0f });
                }
                catch (Exception error)
                {
                    ZLog.Problem(project, new ZPlace { Label = "HUD " + def.Id }, error);
                }
            }

            return list;
        }

        private List<HudFrame> Frames(Player player, float now)
        {
            List<HudFrame> frames = new List<HudFrame>();
            foreach (ZProject project in ZNextgen.Projects.ToArray())
            {
                if (!project.Running)
                    continue;

                _projects.TryGetValue(project, out ProjectState state);
                foreach (HudShown shown in Visible(project, state, player, false))
                    frames.Add(new HudFrame { Text = shown.Text, Height = shown.Def.Height, Align = shown.Def.Align, Size = shown.Def.Size });

                if (state == null)
                    continue;
                foreach (Temp temp in state.Temps.Values)
                {
                    if (temp.Player != player || temp.Countdown == null && temp.Until > 0f && temp.Until <= now)
                        continue;
                    string text = temp.Countdown == null ? temp.Text : TimeSlot.Replace(temp.Text, Clock(temp.Countdown.EndAt - now));
                    frames.Add(new HudFrame { Text = text, Height = temp.Height, Align = temp.Align, Size = temp.Size });
                }
            }

            return frames;
        }

        public void ShowMessage(Player player, string text, float seconds)
        {
            if (player == null || player.IsDestroyed || player.IsHost || string.IsNullOrEmpty(text))
                return;

            float now = Time.time;
            PlayerState state = StateOf(player);
            text = HudLayout.Clean(text, MaxText);
            Message message = new Message { Text = text, Until = now + Mathf.Max(0.1f, Seconds(seconds, 3f)) };

            state.Messages.RemoveAll(x => x.Until <= now || (x.Outside ? state.Composed.Length == 0 : x.Text == text));
            Add(state, message);
            state.HoldUntil = 0f;
            Wake(message.Until);
            Refresh(state, now, message);
        }

        private static void Add(PlayerState state, Message message)
        {
            state.Messages.Add(message);
            while (state.Messages.Count > MaxMessages)
                state.Messages.RemoveAt(0);
        }

        private void RefreshAll()
        {
            float now = Time.time;
            bool any = _projects.Count > 0 || ZNextgen.Projects.Any(x => x.Running && x.Bundle.Huds.Count > 0);
            foreach (Player player in ZPlayers.All())
            {
                if (player.IsDestroyed)
                    continue;
                if (!_players.TryGetValue(player.NetworkId, out PlayerState state))
                {
                    if (!any)
                        continue;
                    state = StateOf(player);
                }

                Refresh(state, now, null);
            }

            Forget();
        }

        private void Touch(Player player)
        {
            if (player != null && !player.IsDestroyed)
                Refresh(StateOf(player), Time.time, null);
        }

        private PlayerState StateOf(Player player)
        {
            if (!_players.TryGetValue(player.NetworkId, out PlayerState state))
                _players[player.NetworkId] = state = new PlayerState { Player = player };
            state.Player = player;
            return state;
        }

        private void Refresh(PlayerState state, float now, Message fresh)
        {
            Player player = state.Player;
            if (player == null || player.IsDestroyed)
                return;

            string text = Compose(player, state, now);
            if (text.Length == 0)
            {
                if (state.Composed.Length > 0)
                {
                    state.Composed = string.Empty;
                    Message last = state.Messages.LastOrDefault(x => x.Until > now);
                    if (last != null)
                        Transmit(state, last.Text, last.Until - now);
                    else if (now < state.SentUntil)
                        Transmit(state, " ", 0.1f);
                }
                else if (fresh != null)
                {
                    Transmit(state, fresh.Text, fresh.Until - now);
                }

                return;
            }

            if (now < state.HoldUntil)
                return;

            float refresh = Math.Max(0.1f, ZNextgen.Settings.HudRefreshSeconds);
            bool meow = HintServiceMeowPresent();
            if (text == state.Composed && now < state.SentUntil - (meow ? 2f : refresh * 1.5f))
                return;

            state.Composed = text;
            Transmit(state, text, meow ? 10f : Math.Max(3f, refresh * 4f));
        }

        private void Transmit(PlayerState state, string text, float seconds)
        {
            seconds = Mathf.Clamp(seconds, 0.1f, MaxSeconds);
            state.Sends++;
            state.SentUntil = Time.time + seconds;
            Sending = true;
            try
            {
                state.Player.SendHint(HudLayout.Clean(text, int.MaxValue).Replace("{", "{{").Replace("}", "}}"), seconds);
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = "HUD" }, error);
            }
            finally
            {
                Sending = false;
            }
        }

        private void Wake(float at) => _nextRefresh = Math.Min(_nextRefresh, at);

        private float NextChange(float now)
        {
            float next = float.MaxValue;
            foreach (ProjectState state in _projects.Values)
            {
                foreach (Temp temp in state.Temps.Values)
                    if (temp.Until > now)
                        next = Math.Min(next, temp.Until);
                foreach (Countdown countdown in state.Countdowns)
                    next = Math.Min(next, countdown.NextTick(now));
            }

            foreach (PlayerState state in _players.Values)
                if (state.Composed.Length > 0)
                    foreach (Message message in state.Messages)
                        if (message.Until > now)
                            next = Math.Min(next, message.Until);
            return next;
        }

        private void Expire(float now)
        {
            foreach (KeyValuePair<ZProject, ProjectState> pair in _projects.ToArray())
            {
                ProjectState state = pair.Value;
                foreach (string key in state.Temps.Where(x => x.Value.Countdown == null && x.Value.Until > 0f && x.Value.Until <= now || x.Value.Player.IsDestroyed).Select(x => x.Key).ToList())
                    state.Temps.Remove(key);

                foreach (Countdown countdown in state.Countdowns.Where(x => !x.Alive || x.EndAt <= now).ToList())
                {
                    state.Countdowns.Remove(countdown);
                    foreach (string key in state.Temps.Where(x => x.Value.Countdown == countdown).Select(x => x.Key).ToList())
                        state.Temps.Remove(key);

                    if (countdown.Alive && pair.Key.Running && !string.IsNullOrEmpty(countdown.Signal))
                        Library.DataActions.SendSignal(countdown.Signal, countdown.Single != null && !countdown.Single.IsDestroyed ? countdown.Single : null);
                }
            }
        }

        private static void CancelUnwatched(ProjectState state, string name)
        {
            foreach (Countdown countdown in state.Countdowns)
                if (countdown.Name == name && !state.Temps.Values.Any(x => x.Countdown == countdown && !x.Player.IsDestroyed))
                    countdown.Alive = false;
        }

        private void Forget()
        {
            _gone.Clear();
            foreach (KeyValuePair<uint, PlayerState> pair in _players)
                if (pair.Value.Player == null || pair.Value.Player.IsDestroyed)
                    _gone.Add(pair.Key);
            if (_gone.Count == 0)
                return;

            foreach (uint key in _gone)
                _players.Remove(key);
            foreach (Element element in _projects.Values.SelectMany(x => x.Elements.Values))
            {
                foreach (uint key in _gone)
                {
                    element.Shown.Remove(key);
                    element.Hidden.Remove(key);
                    element.Text.Remove(key);
                }
            }
        }

        private ProjectState Of(ZProject project)
        {
            if (!_projects.TryGetValue(project, out ProjectState state))
                _projects[project] = state = new ProjectState();
            return state;
        }

        private Element ElementOf(ZProject project, string id)
        {
            Dictionary<string, Element> elements = Of(project).Elements;
            if (!elements.TryGetValue(id, out Element element))
                elements[id] = element = new Element();
            return element;
        }

        private static ZHudDef Find(ZProject project, string id) => project?.Bundle.Huds.FirstOrDefault(x => ZNames.Same(x.Id, id));

        private static float Seconds(float value, float fallback) => float.IsNaN(value) ? fallback : Mathf.Clamp(value, 0f, MaxSeconds);

        private static string NameKey(string id) => (id ?? string.Empty).Trim().ToLowerInvariant();

        private static string TempKey(string name, Player player) => name + "\n" + player.NetworkId.ToString(CultureInfo.InvariantCulture);

        private static List<Player> Present(IEnumerable<Player> players)
        {
            return players == null ? new List<Player>() : players.Where(x => x != null && !x.IsDestroyed && !x.IsHost).Distinct().ToList();
        }

        internal bool HintServiceMeowPresent()
        {
            if (_meowFound || Time.time < _nextHintCheck)
                return _meowFound;

            _nextHintCheck = Time.time + 5f;
            _meowFound = AppDomain.CurrentDomain.GetAssemblies().Any(x => x.GetName().Name.StartsWith("HintServiceMeow", StringComparison.OrdinalIgnoreCase));
            if (_meowFound && !_meowTold)
            {
                _meowTold = true;
                ZLog.Info(ZText.Pick("HintServiceMeow is installed. The ZAMERT HUD refreshes slowly and does not take over hints of other plugins.",
                    "HintServiceMeow yüklü. ZAMERT HUD'ı yavaş yeniler ve diğer eklentilerin ipuçlarını üstlenmez."));
            }

            return _meowFound;
        }

        internal bool TakeOver(Player player, string text, float seconds, bool plain)
        {
            if (player == null || player.IsDestroyed || !_players.TryGetValue(player.NetworkId, out PlayerState state) || HintServiceMeowPresent())
                return true;

            float now = Time.time;
            seconds = Mathf.Max(0.1f, Seconds(seconds, 3f));
            bool ours = state.Composed.Length > 0 || now < state.HoldUntil;

            state.Messages.RemoveAll(x => x.Outside || x.Until <= now);
            if (!plain)
            {
                state.HoldUntil = now + seconds;
                state.Composed = string.Empty;
                Wake(state.HoldUntil);
                return true;
            }

            state.HoldUntil = 0f;
            if (!string.IsNullOrWhiteSpace(text))
                Add(state, new Message { Text = HudLayout.Clean(text, MaxText), Until = now + seconds, Outside = true });
            if (!ours)
                return true;

            Wake(now + seconds);
            Refresh(state, now, null);
            return state.Composed.Length == 0;
        }
    }
}
