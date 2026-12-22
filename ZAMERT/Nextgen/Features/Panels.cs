using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext.Features
{
    public sealed class Panels : ZFeature
    {
        public const int MaxText = 1500;
        public const int MaxRows = 24;

        private const int MaxNotices = 5;
        private const float MaxSeconds = 36000f;
        private const float AnimationStep = 0.05f;

        private static readonly string[] Places = { "topleft", "top", "topright", "left", "center", "right", "bottomleft", "bottom", "bottomright" };
        private static readonly Regex TimeSlot = new Regex(@"\[time\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private sealed class Progress
        {
            public ZProject Project;
            public string Signal;
            public float StartAt;
            public float EndAt;
            public float From;
            public float To;
            public Player Single;
            public bool Alive = true;

            public float At(float now) => Mathf.Lerp(From, To, Mathf.InverseLerp(StartAt, EndAt, now));
        }

        private sealed class Panel
        {
            public ZProject Project;
            public string Name;
            public PanelLook Look;
            public float Until;
            public float ShownAt;
            public float FadeIn;
            public float FadeOut;
            public float SlideFrom;
            public float SlideTo;
            public bool Slides;
            public string Template;
            public Progress Progress;
            public Action<PanelLook> Refresh;
            public bool Notice;
            public bool Hud;

            public bool Moves(float now)
            {
                return Progress != null || FadeIn > 0f && now < ShownAt + FadeIn + 0.2f || FadeOut > 0f && Until > 0f && now >= Until - FadeOut
                    || Slides && now < ShownAt + FadeIn + 0.2f;
            }
        }

        private sealed class Screen
        {
            public Player Player;
            public readonly List<Panel> Panels = new List<Panel>();
            public readonly Dictionary<string, PanelSheet> Sheets = new Dictionary<string, PanelSheet>(StringComparer.Ordinal);
            public bool Dirty;
        }

        private readonly Dictionary<uint, Screen> _screens = new Dictionary<uint, Screen>();
        private readonly List<Progress> _progress = new List<Progress>();
        private float _nextRefresh;
        private float _nextStep;
        private long _noticeNumber;

        public static Panels Instance { get; private set; }

        public override int Order => 55;

        public override void Enable() => Instance = this;

        public override void Disable()
        {
            Clear();
            PanelSheet.Sweep(float.MaxValue);
            if (ReferenceEquals(Instance, this))
                Instance = null;
        }

        public override void RoundOver() => Clear();

        public override void Stop(ZProject project)
        {
            _progress.RemoveAll(x => x.Project == project);
            foreach (Screen screen in _screens.Values)
                if (screen.Panels.RemoveAll(x => x.Project == project) > 0)
                    Draw(screen, Time.time);
        }

        private void Clear()
        {
            foreach (Screen screen in _screens.Values)
                foreach (PanelSheet sheet in screen.Sheets.Values)
                    sheet.Close();
            _screens.Clear();
            _progress.Clear();
        }

        public static string PlaceOf(string text, string fallback)
        {
            string wanted = (text ?? string.Empty).Trim().Replace(" ", string.Empty).ToLowerInvariant();
            return Places.Contains(wanted) ? wanted : fallback;
        }

        public void Show(ZProject project, string name, IEnumerable<Player> players, Func<PanelLook> look, float seconds, float fadeIn = 0f, float fadeOut = 0f, Action<Player, PanelLook> refresh = null)
        {
            if (project == null || !project.Running)
                return;

            float now = Time.time;
            foreach (Player player in Present(players))
            {
                PanelLook made = look();
                Panel panel = new Panel
                {
                    Project = project, Name = Key(name), Look = made, ShownAt = now, FadeIn = fadeIn, FadeOut = fadeOut,
                    Until = Until(now, seconds),
                };
                if (refresh != null)
                {
                    Player viewer = player;
                    panel.Refresh = x => refresh(viewer, x);
                    panel.Refresh(made);
                }

                Put(ScreenOf(player), panel);
            }

            CancelUnwatched();
        }

        public void StartProgress(ZProject project, string name, IEnumerable<Player> players, Func<PanelLook> look, float seconds, float from, float to, string signal)
        {
            if (project == null || !project.Running)
                return;

            float now = Time.time;
            List<Player> targets = Present(players);
            Progress progress = new Progress
            {
                Project = project, Signal = signal, StartAt = now, EndAt = now + Mathf.Clamp(Finite(seconds, 5f), 0.1f, MaxSeconds),
                From = Finite(from, 0f), To = Finite(to, 100f), Single = targets.Count == 1 ? targets[0] : null,
            };
            foreach (Player player in targets)
            {
                PanelLook made = look();
                Put(ScreenOf(player), new Panel { Project = project, Name = Key(name), Look = made, ShownAt = now, Until = progress.EndAt, Progress = progress, Template = made.Title });
            }

            CancelUnwatched();
            _progress.Add(progress);
        }

        public void Notify(ZProject project, IEnumerable<Player> players, Func<PanelLook> look, float seconds)
        {
            if (project == null || !project.Running)
                return;

            float now = Time.time;
            foreach (Player player in Present(players))
            {
                Screen screen = ScreenOf(player);
                PanelLook made = look();
                screen.Panels.Add(new Panel
                {
                    Project = project, Name = "\nnotice" + (++_noticeNumber).ToString(CultureInfo.InvariantCulture), Look = made, ShownAt = now,
                    Until = now + Mathf.Clamp(Finite(seconds, 5f), 0.5f, 600f), FadeIn = 0.2f, FadeOut = 0.4f, Notice = true,
                });
                List<Panel> notices = screen.Panels.Where(x => x.Notice && x.Look.Place == made.Place).ToList();
                foreach (Panel extra in notices.Take(notices.Count - MaxNotices))
                    screen.Panels.Remove(extra);
                screen.Dirty = true;
            }
        }

        public void Cinema(ZProject project, IEnumerable<Player> players, bool on, Color color, float seconds)
        {
            if (project == null || !project.Running)
                return;

            float now = Time.time;
            seconds = Mathf.Clamp(Finite(seconds, 0.6f), 0.05f, 30f);
            foreach (Player player in Present(players))
            {
                Screen screen = ScreenOf(player);
                Panel old = screen.Panels.FirstOrDefault(x => x.Project == project && x.Look.Kind == PanelKind.Cinema);
                if (old == null && !on)
                    continue;
                Put(screen, new Panel
                {
                    Project = project, Name = "\ncinema", ShownAt = now, FadeIn = seconds, Until = on ? 0f : now + seconds,
                    Look = new PanelLook { Kind = PanelKind.Cinema, Place = "cinema", Accent = on || old == null ? color : old.Look.Accent, Value = old?.Look.Value ?? 0f },
                    Slides = true, SlideFrom = old?.Look.Value ?? 0f, SlideTo = on ? 100f : 0f,
                });
            }
        }

        public int Change(ZProject project, string name, IEnumerable<Player> players, Action<PanelLook> change)
        {
            int changed = 0;
            string key = Key(name);
            foreach (Player player in Present(players))
            {
                if (!_screens.TryGetValue(player.NetworkId, out Screen screen))
                    continue;
                Panel panel = screen.Panels.FirstOrDefault(x => x.Project == project && x.Name == key);
                if (panel == null)
                    continue;
                change(panel.Look);
                if (panel.Progress != null)
                    panel.Template = panel.Look.Title;
                screen.Dirty = true;
                changed++;
            }

            return changed;
        }

        public int Remove(ZProject project, string name, IEnumerable<Player> players)
        {
            int removed = 0;
            string key = Key(name);
            bool every = key.Length == 0;
            foreach (Player player in Present(players))
            {
                if (!_screens.TryGetValue(player.NetworkId, out Screen screen))
                    continue;
                int count = screen.Panels.RemoveAll(x => x.Project == project && !x.Hud && (every || x.Name == key));
                screen.Dirty |= count > 0;
                removed += count;
            }

            CancelUnwatched();
            return removed;
        }

        public void FadeBack(ZProject project, IEnumerable<Player> players, float seconds)
        {
            float now = Time.time;
            seconds = Mathf.Clamp(Finite(seconds, 1f), 0.05f, 60f);
            foreach (Player player in Present(players))
            {
                if (!_screens.TryGetValue(player.NetworkId, out Screen screen))
                    continue;
                foreach (Panel panel in screen.Panels.Where(x => x.Project == project && x.Look.Kind == PanelKind.Fade))
                {
                    panel.FadeOut = seconds / Mathf.Max(0.05f, Mathf.Clamp01(panel.Look.Opacity));
                    panel.Until = now + seconds;
                    panel.FadeIn = 0f;
                }
            }
        }

        public bool Has(ZProject project, string name, Player player)
        {
            string key = Key(name);
            return player != null && _screens.TryGetValue(player.NetworkId, out Screen screen) && screen.Panels.Any(x => x.Project == project && x.Name == key);
        }

        public List<PanelLook> LooksOf(Player player)
        {
            return player != null && _screens.TryGetValue(player.NetworkId, out Screen screen) ? screen.Panels.Select(x => x.Look).ToList() : new List<PanelLook>();
        }

        public IReadOnlyDictionary<string, PanelSheet> SheetsOf(Player player)
        {
            return player != null && _screens.TryGetValue(player.NetworkId, out Screen screen) ? screen.Sheets : new Dictionary<string, PanelSheet>();
        }

        public override void Tick()
        {
            float now = Time.time;
            PanelSheet.Sweep(now);
            Finish(now);

            bool refresh = now >= _nextRefresh;
            if (refresh)
            {
                _nextRefresh = now + Math.Max(0.1f, ZNextgen.Settings.HudRefreshSeconds);
                RefreshHud();
                Forget();
            }

            bool step = now >= _nextStep;
            if (step)
                _nextStep = now + AnimationStep;

            foreach (Screen screen in _screens.Values.ToList())
            {
                bool dirty = screen.Panels.RemoveAll(x => x.Until > 0f && x.Until <= now) > 0;
                dirty |= screen.Dirty;
                foreach (Panel panel in screen.Panels.ToList())
                {
                    if (refresh && panel.Refresh != null)
                    {
                        Update(panel);
                        dirty = true;
                    }

                    dirty |= step && panel.Moves(now);
                }

                if (dirty)
                    Draw(screen, now);
            }
        }

        private static void Update(Panel panel)
        {
            try
            {
                panel.Refresh(panel.Look);
            }
            catch (Exception error)
            {
                panel.Refresh = null;
                ZLog.Problem(panel.Project, new ZPlace { Label = panel.Name.Trim() }, error);
            }
        }

        private void Finish(float now)
        {
            foreach (Progress progress in _progress.Where(x => !x.Alive || x.EndAt <= now).ToList())
            {
                _progress.Remove(progress);
                if (progress.Alive && progress.Project.Running && !string.IsNullOrEmpty(progress.Signal))
                    Library.DataActions.SendSignal(progress.Signal, progress.Single != null && !progress.Single.IsDestroyed ? progress.Single : null);
            }
        }

        private void RefreshHud()
        {
            Hud hud = Hud.Instance;
            if (hud == null)
                return;

            foreach (Player player in ZPlayers.All())
            {
                List<Panel> wanted = new List<Panel>();
                foreach (HudShown shown in hud.Visible(player, true))
                    wanted.Add(new Panel { Project = shown.Project, Name = "\nhud" + shown.Def.Id, Hud = true, Look = LookOf(shown) });

                _screens.TryGetValue(player.NetworkId, out Screen screen);
                if (screen == null)
                {
                    if (wanted.Count == 0)
                        continue;
                    screen = ScreenOf(player);
                }

                if (screen.Panels.RemoveAll(x => x.Hud) == 0 && wanted.Count == 0)
                    continue;
                screen.Panels.InsertRange(0, wanted);
                screen.Dirty = true;
            }
        }

        private static PanelLook LookOf(HudShown shown)
        {
            ZHudDef def = shown.Def;
            bool table = ZNames.Same(def.Look, "table");
            bool bar = ZNames.Same(def.Look, "bar");
            PanelLook look = new PanelLook
            {
                Kind = table ? PanelKind.Table : bar ? PanelKind.Bar : PanelKind.Box,
                Place = PlaceOf(def.Place, "topleft"), Size = Mathf.Clamp(def.Size, 6f, 200f), Width = Mathf.Clamp(def.Width, 60f, 1800f), Value = shown.Value,
                Title = bar ? shown.Text : shown.Title, Text = bar ? string.Empty : shown.Text,
            };
            if (table)
            {
                look.Rows = PanelLook.ReadRows(shown.Text, MaxRows);
                look.Text = string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(def.Color))
                look.Accent = ZValues.ToColor(def.Color);
            if (!string.IsNullOrWhiteSpace(def.Background))
                look.Back = ZValues.ToColor(def.Background);
            return look;
        }

        private void Draw(Screen screen, float now)
        {
            screen.Dirty = false;
            foreach (Panel panel in screen.Panels)
                Animate(panel, now);

            Dictionary<string, List<PanelLook>> places = new Dictionary<string, List<PanelLook>>(StringComparer.Ordinal);
            foreach (Panel panel in screen.Panels)
            {
                string place = panel.Look.Kind == PanelKind.Title ? "title" : panel.Look.Kind == PanelKind.Fade ? "fade" : panel.Look.Kind == PanelKind.Cinema ? "cinema" : panel.Look.Place;
                if (!places.TryGetValue(place, out List<PanelLook> looks))
                    places[place] = looks = new List<PanelLook>();
                looks.Add(panel.Look);
            }

            foreach (string gone in screen.Sheets.Keys.Where(x => !places.ContainsKey(x)).ToList())
            {
                screen.Sheets[gone].Close();
                screen.Sheets.Remove(gone);
            }

            foreach (KeyValuePair<string, List<PanelLook>> pair in places)
            {
                if (!screen.Sheets.TryGetValue(pair.Key, out PanelSheet sheet))
                    screen.Sheets[pair.Key] = sheet = new PanelSheet(screen.Player, pair.Key);
                sheet.Show(pair.Value);
            }
        }

        private static void Animate(Panel panel, float now)
        {
            if (panel.Progress != null)
            {
                panel.Look.Value = panel.Progress.At(now);
                panel.Look.Title = TimeSlot.Replace(panel.Template ?? string.Empty, Hud.Clock(panel.Progress.EndAt - now));
            }

            if (panel.Slides)
            {
                float part = panel.FadeIn <= 0f ? 1f : Mathf.Clamp01((now - panel.ShownAt) / panel.FadeIn);
                panel.Look.Value = Mathf.Lerp(panel.SlideFrom, panel.SlideTo, part * part * (3f - 2f * part));
                return;
            }

            if (panel.FadeIn <= 0f && panel.FadeOut <= 0f)
                return;
            float opacity = panel.FadeIn > 0f ? Mathf.Clamp01((now - panel.ShownAt) / panel.FadeIn) : 1f;
            if (panel.FadeOut > 0f && panel.Until > 0f)
                opacity = Mathf.Min(opacity, Mathf.Clamp01((panel.Until - now) / panel.FadeOut));
            panel.Look.Opacity = opacity;
        }

        private static void Put(Screen screen, Panel panel)
        {
            int index = screen.Panels.FindIndex(x => x.Project == panel.Project && x.Name == panel.Name);
            if (index >= 0)
                screen.Panels[index] = panel;
            else
                screen.Panels.Add(panel);
            screen.Dirty = true;
        }

        private void CancelUnwatched()
        {
            foreach (Progress progress in _progress)
                if (!_screens.Values.Any(x => !x.Player.IsDestroyed && x.Panels.Any(p => p.Progress == progress)))
                    progress.Alive = false;
        }

        private void Forget()
        {
            foreach (KeyValuePair<uint, Screen> pair in _screens.Where(x => x.Value.Player.IsDestroyed || x.Value.Panels.Count == 0 && x.Value.Sheets.Count == 0).ToList())
            {
                foreach (PanelSheet sheet in pair.Value.Sheets.Values)
                    sheet.Close();
                _screens.Remove(pair.Key);
            }
        }

        private Screen ScreenOf(Player player)
        {
            if (!_screens.TryGetValue(player.NetworkId, out Screen screen))
                _screens[player.NetworkId] = screen = new Screen { Player = player };
            return screen;
        }

        private static float Until(float now, float seconds)
        {
            float length = Mathf.Clamp(Finite(seconds, 5f), 0f, MaxSeconds);
            return length > 0f ? now + length : 0f;
        }

        private static float Finite(float value, float fallback) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;

        private static string Key(string name) => (name ?? string.Empty).Trim().ToLowerInvariant();

        private static List<Player> Present(IEnumerable<Player> players)
        {
            return players == null ? new List<Player>() : players.Where(x => x != null && !x.IsDestroyed && !x.IsHost && !ZPlayers.IsNpc(x)).Distinct().ToList();
        }
    }
}
