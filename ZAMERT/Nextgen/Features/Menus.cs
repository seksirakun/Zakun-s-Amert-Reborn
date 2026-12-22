using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using Mirror;
using UnityEngine;
using UserSettings.ServerSpecific;

namespace ZamertNext.Features
{
    public sealed class ZMenuPressedEvent : ZSimpleEvent
    {
        public static ZMenuPressedEvent Instance { get; private set; }

        public ZMenuPressedEvent() : base(new ZEventDef
        {
            Id = "Menu.Pressed", Category = ZCategories.Menu, Owner = "menu",
            Title = new ZText("When a menu button is pressed", "Menü butonuna basılınca"),
            Sentence = new ZText("When the button {Entry} is pressed", "{Entry} butonuna basılınca"),
            Help = new ZText("Buttons are in the settings menu of the game (Server-specific settings). Leave the button empty to listen to all buttons of the menu.",
                "Butonlar oyunun ayar menüsündedir (Sunucuya özel ayarlar). Butonu boş bırakırsan menünün bütün butonlarını dinler."),
            Keywords = "button press click menu settings buton bas ayar",
            Params = { new ZParamDef { Name = "Entry", Type = "text", Picker = "menuentry", Optional = true, Label = new ZText("Button", "Buton") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("Who pressed it.", "Basan oyuncu.") },
                new ZValueDef { Name = "entry", Type = "text", Help = new ZText("Id of the entry in the menu.", "Menüdeki öğenin kimliği.") },
            },
        })
        {
            Instance = this;
        }
    }

    public sealed class ZMenuChangedEvent : ZSimpleEvent
    {
        public static ZMenuChangedEvent Instance { get; private set; }

        public ZMenuChangedEvent() : base(new ZEventDef
        {
            Id = "Menu.Changed", Category = ZCategories.Menu, Owner = "menu",
            Title = new ZText("When a menu setting is changed", "Menü ayarı değişince"),
            Sentence = new ZText("When {Entry} is changed", "{Entry} değişince"),
            Help = new ZText("Runs when a player changes a toggle, slider, dropdown or text. The value a player already had when joining does not count. Leave the entry empty to listen to the whole menu.",
                "Oyuncu bir anahtarı, kaydırıcıyı, listeyi ya da yazıyı değiştirince çalışır. Oyuncunun girerken zaten sahip olduğu değer sayılmaz. Öğeyi boş bırakırsan bütün menüyü dinler."),
            Keywords = "toggle slider dropdown text setting menu change anahtar kaydırıcı liste ayar değiş",
            Params = { new ZParamDef { Name = "Entry", Type = "text", Picker = "menuentry", Optional = true, Label = new ZText("Menu entry", "Menü öğesi") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("Who changed it.", "Değiştiren oyuncu.") },
                new ZValueDef { Name = "entry", Type = "text", Help = new ZText("Id of the entry in the menu.", "Menüdeki öğenin kimliği.") },
                new ZValueDef { Name = "number", Type = "number", Help = new ZText("Slider: the value. Dropdown: the position of the choice, starting at 0. Toggle: 1 for the first choice, 0 for the second. Text: the text read as a number, or 0.",
                    "Kaydırıcı: değer. Liste: seçimin sırası, 0'dan başlar. Anahtar: ilk seçenek için 1, ikinci için 0. Yazı: sayı olarak okunan yazı, değilse 0.") },
                new ZValueDef { Name = "text", Type = "text", Help = new ZText("Toggle and dropdown: the chosen words. Text: what was typed. Slider: the value as text.", "Anahtar ve liste: seçilen yazı. Yazı: yazılan. Kaydırıcı: değer yazı olarak.") },
                new ZValueDef { Name = "isOn", Type = "bool", Help = new ZText("Toggle: the first choice is chosen. Slider: not zero. Dropdown: not the first choice. Text: not empty.",
                    "Anahtar: ilk seçenek seçili. Kaydırıcı: sıfır değil. Liste: ilk seçenek değil. Yazı: boş değil.") },
            },
        })
        {
            Instance = this;
        }
    }

    public sealed class ZKeyPressedEvent : ZSimpleEvent
    {
        public static ZKeyPressedEvent Instance { get; private set; }

        public ZKeyPressedEvent() : base(new ZEventDef
        {
            Id = "Key.Pressed", Category = ZCategories.Menu, Owner = "menu",
            Title = new ZText("When a key is pressed", "Tuşa basılınca"),
            Sentence = new ZText("When the key {Entry} is pressed", "{Entry} tuşuna basılınca"),
            Help = new ZText("Players choose the real key in the settings menu of the game. Leave the key empty to listen to all keys of the menu.",
                "Oyuncular gerçek tuşu oyunun ayar menüsünden seçer. Tuşu boş bırakırsan menünün bütün tuşlarını dinler."),
            Keywords = "key keybind press button tuş bas",
            Params = { new ZParamDef { Name = "Entry", Type = "text", Picker = "menuentry", Optional = true, Label = new ZText("Key", "Tuş") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("Who pressed it.", "Basan oyuncu.") },
                new ZValueDef { Name = "entry", Type = "text", Help = new ZText("Id of the entry in the menu.", "Menüdeki öğenin kimliği.") },
            },
        })
        {
            Instance = this;
        }
    }

    public sealed class ZKeyReleasedEvent : ZSimpleEvent
    {
        public static ZKeyReleasedEvent Instance { get; private set; }

        public ZKeyReleasedEvent() : base(new ZEventDef
        {
            Id = "Key.Released", Category = ZCategories.Menu, Owner = "menu",
            Title = new ZText("When a key is released", "Tuş bırakılınca"),
            Sentence = new ZText("When the key {Entry} is released", "{Entry} tuşu bırakılınca"),
            Help = new ZText("Runs when the player lets go of the key again. Leave the key empty to listen to all keys of the menu.",
                "Oyuncu tuşu bırakınca çalışır. Tuşu boş bırakırsan menünün bütün tuşlarını dinler."),
            Keywords = "key keybind release let go tuş bırak",
            Params = { new ZParamDef { Name = "Entry", Type = "text", Picker = "menuentry", Optional = true, Label = new ZText("Key", "Tuş") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("Who let go.", "Bırakan oyuncu.") },
                new ZValueDef { Name = "entry", Type = "text", Help = new ZText("Id of the entry in the menu.", "Menüdeki öğenin kimliği.") },
            },
        })
        {
            Instance = this;
        }
    }

    [ZLibrary(ZCategories.Menu)]
    public static class MenuFunctions
    {
        [ZFunction("The number a player has in a menu entry: the value of a slider, the position of a dropdown choice (starting at 0), 1 for the first choice of a toggle and 0 for the second. The starting value counts until the player changes it.",
            "Oyuncunun menü öğesindeki sayı: kaydırıcının değeri, listede seçimin sırası (0'dan başlar), anahtarda ilk seçenek için 1, ikincisi için 0. Oyuncu değiştirene kadar başlangıç değeri geçerlidir.")]
        public static double MenuNumber(ZContext context, Player player,
            [ZParam("Entry", "Öğe", Picker = "menuentry")] string entry)
            => ZMenus.Read(context, player, entry)?.Number ?? 0d;

        [ZFunction("The words a player has in a menu entry: the typed text, or the chosen words of a toggle or dropdown.",
            "Oyuncunun menü öğesindeki yazı: yazılan metin ya da anahtar veya listede seçilen yazı.")]
        public static string MenuText(ZContext context, Player player,
            [ZParam("Entry", "Öğe", Picker = "menuentry")] string entry)
            => ZMenus.Read(context, player, entry)?.Text ?? string.Empty;

        [ZFunction("Yes when a toggle shows its first choice, a slider is not zero, a dropdown is not on its first choice, a text is not empty or a key is held down.",
            "Anahtar ilk seçenekteyse, kaydırıcı sıfır değilse, liste ilk seçenekte değilse, yazı boş değilse ya da tuşa basılıysa evet.")]
        public static bool MenuYes(ZContext context, Player player,
            [ZParam("Entry", "Öğe", Picker = "menuentry")] string entry)
            => ZMenus.Read(context, player, entry)?.Yes ?? false;
    }

    internal sealed class ZMenuValue
    {
        public double Number;
        public string Text = string.Empty;
        public bool Yes;
    }

    public sealed class ZMenus : ZFeature
    {
        public static float InitialSeconds = 20f;

        private const float CheckSeconds = 5f;

        private const int MaxOptions = 255;

        private sealed class Entry
        {
            public ZProject Project;
            public ZMenuDef Menu;
            public ZMenuEntryDef Def;
            public ServerSpecificSettingBase Setting;
            public string[] Options = new string[0];
        }

        private sealed class State
        {
            public bool Seen;
            public bool Pressed;
            public ZMenuValue Current;
            public ZMenuValue Told;
        }

        private static readonly Dictionary<int, Entry> ById = new Dictionary<int, Entry>();
        private static readonly Dictionary<ZProject, List<Entry>> Entries = new Dictionary<ZProject, List<Entry>>();
        private static readonly Dictionary<ReferenceHub, Dictionary<int, State>> States = new Dictionary<ReferenceHub, Dictionary<int, State>>();
        private static readonly Dictionary<ReferenceHub, float> FirstContact = new Dictionary<ReferenceHub, float>();
        private static bool _send;
        private static float _nextCheck;

        public static int? SettingIdOf(ZProject project, string id)
        {
            return project != null && Entries.TryGetValue(project, out List<Entry> entries) ? entries.FirstOrDefault(x => ZNames.Same(x.Def.Id, id))?.Setting?.SettingId : null;
        }

        private static bool Disabled => global::ZAMERT.ZAMERTPlugin.Singleton?.Config?.DisableSSS == true;

        public override void Enable()
        {
            ServerSpecificSettingsSync.ServerOnSettingValueReceived += OnReceived;
            ReferenceHub.OnPlayerRemoved += OnRemoved;
            LabApi.Events.Handlers.PlayerEvents.ChangedRole += OnChangedRole;
        }

        public override void Disable()
        {
            ServerSpecificSettingsSync.ServerOnSettingValueReceived -= OnReceived;
            ReferenceHub.OnPlayerRemoved -= OnRemoved;
            LabApi.Events.Handlers.PlayerEvents.ChangedRole -= OnChangedRole;
            foreach (ZProject project in Entries.Keys.ToArray())
                Stop(project);
            States.Clear();
            FirstContact.Clear();

            if (_send && NetworkServer.active)
                ServerSpecificSettingsSync.SendToAll();
            _send = false;
        }

        public override void Start(ZProject project)
        {
            Stop(project);
            if (project.Bundle.Menus.Count == 0)
                return;
            if (Disabled)
            {
                ZLog.Warn(ZText.Pick(ZText.F("'{0}' has a settings menu, but DisableSSS is on in the ZAMERT config, so the menu is not shown.", project.Name),
                    ZText.FTr("'{0}' projesinde ayar menüsü var ama ZAMERT ayarında DisableSSS açık, menü gösterilmiyor.", project.Name)));
                return;
            }

            HashSet<int> taken = new HashSet<int>((ServerSpecificSettingsSync.DefinedSettings ?? new ServerSpecificSettingBase[0]).Select(x => x.SettingId));
            List<Entry> list = new List<Entry>();
            foreach (ZMenuDef menu in project.Bundle.Menus)
            {
                if (menu == null)
                    continue;
                string title = string.IsNullOrWhiteSpace(menu.Title) ? menu.Id ?? project.Name : menu.Title;
                string about = string.IsNullOrEmpty(menu.Description) ? null : menu.Description;
                list.Add(Add(project, menu, new ZMenuEntryDef { Id = "#header", Kind = "header" }, new SSGroupHeader(NewId(taken, project, menu, "#header"), title, false, about)));
                for (int i = 0; i < menu.Entries.Count; i++)
                {
                    ZMenuEntryDef def = menu.Entries[i];
                    string key = string.IsNullOrEmpty(def?.Id) ? "#" + i : def.Id;
                    if (def != null && Build(project, menu, def, NewId(taken, project, menu, key)) is Entry built)
                        list.Add(built);
                }
            }

            Entries[project] = list;
            AddToGame(list.Select(x => x.Setting));
        }

        public override void Stop(ZProject project)
        {
            if (!Entries.TryGetValue(project, out List<Entry> list))
                return;

            Entries.Remove(project);
            HashSet<ServerSpecificSettingBase> mine = new HashSet<ServerSpecificSettingBase>(list.Select(x => x.Setting));
            foreach (Entry entry in list)
                ById.Remove(entry.Setting.SettingId);
            foreach (Dictionary<int, State> states in States.Values)
                foreach (Entry entry in list)
                    states.Remove(entry.Setting.SettingId);

            ServerSpecificSettingBase[] defined = ServerSpecificSettingsSync.DefinedSettings;
            if (defined != null)
                ServerSpecificSettingsSync.DefinedSettings = defined.Where(x => !mine.Contains(x)).ToArray();
            _send = true;
        }

        public override void Tick()
        {
            if (Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + CheckSeconds;
                Restore();
            }

            if (!_send)
                return;
            _send = false;
            ServerSpecificSettingsSync.SendToAll();
            foreach (ReferenceHub hub in ReferenceHub.AllHubs)
                FirstContact[hub] = Time.unscaledTime;
            foreach (Dictionary<int, State> states in States.Values)
                foreach (State state in states.Values)
                    state.Seen = false;
        }

        private static int NewId(HashSet<int> taken, ZProject project, ZMenuDef menu, string entry)
        {
            uint hash = 2166136261u;
            foreach (byte b in Encoding.UTF8.GetBytes((project.Name + "/" + menu.Id + "/" + entry).ToLowerInvariant()))
            {
                hash ^= b;
                hash *= 16777619u;
            }

            int id = (int)(hash & 0x7FFFFFFF);
            while (!taken.Add(id))
                id++;
            return id;
        }

        private static Entry Add(ZProject project, ZMenuDef menu, ZMenuEntryDef def, ServerSpecificSettingBase setting)
        {
            Entry entry = new Entry { Project = project, Menu = menu, Def = def, Setting = setting };
            ById[setting.SettingId] = entry;
            return entry;
        }

        private static Entry Build(ZProject project, ZMenuDef menu, ZMenuEntryDef def, int id)
        {
            string label = def.Label ?? string.Empty;
            string hint = string.IsNullOrEmpty(def.Hint) ? null : def.Hint;
            ZPlace place = new ZPlace { Label = ZText.Pick("Menu ", "Menü ") + menu.Id + " › " + def.Id };
            ServerSpecificSettingBase setting;
            string[] options = new string[0];
            switch (KindOf(def))
            {
                case "label":
                    setting = Make(typeof(SSTextArea), id, label);
                    break;
                case "button":
                    setting = new SSButton(id, label, string.IsNullOrEmpty(def.ButtonText) ? "OK" : def.ButtonText, def.HoldSeconds > 0f ? def.HoldSeconds : (float?)null, hint);
                    break;
                case "toggle":
                    setting = new SSTwoButtonsSetting(id, label, def.OptionA ?? string.Empty, def.OptionB ?? string.Empty, def.DefaultB, hint);
                    break;
                case "slider":
                    setting = new SSSliderSetting(id, label, def.Min, MaxOf(def), def.Default, def.WholeNumbers, def.WholeNumbers ? "0" : "0.##", "{0}", hint);
                    break;
                case "dropdown":
                    options = OptionsOf(def);
                    if (options.Length == 0)
                    {
                        ZLog.Problem(project, place, ZText.Pick("The list has no options, so it is left out of the menu.", "Listede seçenek yok, menüye eklenmedi."));
                        return null;
                    }

                    if (def.Options.Count > MaxOptions)
                        ZLog.Problem(project, place, ZText.Pick(ZText.F("A list can hold {0} options; the rest is left out.", MaxOptions),
                            ZText.FTr("Bir listede en fazla {0} seçenek olabilir; gerisi eklenmedi.", MaxOptions)));
                    setting = new SSDropdownSetting(id, label, options, Mathf.Clamp(def.DefaultOption, 0, options.Length - 1), SSDropdownSetting.DropdownEntryType.Regular, hint);
                    break;
                case "text":
                    setting = Make(typeof(SSPlaintextSetting), id, label, string.IsNullOrEmpty(def.Placeholder) ? "..." : def.Placeholder, Mathf.Clamp(def.CharacterLimit, 1, 1000), Type.Missing, hint);
                    break;
                case "key":
                    KeyCode key = KeyCode.None;
                    if (!string.IsNullOrWhiteSpace(def.Key) && (!Enum.TryParse(def.Key.Trim(), true, out key) || !Enum.IsDefined(typeof(KeyCode), key)))
                    {
                        ZLog.Problem(project, place, ZText.Pick(ZText.F("'{0}' is not a key. Use the name of a Unity key such as F, Alpha1 or LeftShift.", def.Key),
                            ZText.FTr("'{0}' diye bir tuş yok. F, Alpha1 ya da LeftShift gibi bir Unity tuş adı kullan.", def.Key)));
                        key = KeyCode.None;
                    }

                    setting = new SSKeybindSetting(id, label, key, true, def.AllowSpectators, hint);
                    break;
                default:
                    ZLog.Problem(project, place, ZText.Pick(ZText.F("'{0}' is not a kind of menu entry.", def.Kind), ZText.FTr("'{0}' diye bir menü öğesi türü yok.", def.Kind)));
                    return null;
            }

            Entry entry = Add(project, menu, def, setting);
            entry.Options = options;
            return entry;
        }

        private static string KindOf(ZMenuEntryDef def) => (def.Kind ?? string.Empty).Trim().ToLowerInvariant();

        private static float MaxOf(ZMenuEntryDef def) => def.Max <= def.Min ? def.Min + 1f : def.Max;

        private static string[] OptionsOf(ZMenuEntryDef def) => (def.Options ?? new List<string>()).Take(MaxOptions).Select(x => x ?? string.Empty).ToArray();

        private static ServerSpecificSettingBase Make(Type type, params object[] values)
        {
            ConstructorInfo constructor = type.GetConstructors().First();
            ParameterInfo[] parameters = constructor.GetParameters();
            object[] arguments = new object[parameters.Length];
            for (int i = 0; i < arguments.Length; i++)
                arguments[i] = i < values.Length && values[i] != Type.Missing ? values[i] : parameters[i].DefaultValue;
            return (ServerSpecificSettingBase)constructor.Invoke(arguments);
        }

        private static void AddToGame(IEnumerable<ServerSpecificSettingBase> settings)
        {
            List<ServerSpecificSettingBase> all = (ServerSpecificSettingsSync.DefinedSettings ?? new ServerSpecificSettingBase[0]).ToList();
            all.AddRange(settings);
            ServerSpecificSettingsSync.DefinedSettings = all.ToArray();
            _send = true;
        }

        private static void Restore()
        {
            if (Entries.Count == 0)
                return;

            HashSet<ServerSpecificSettingBase> present = new HashSet<ServerSpecificSettingBase>(ServerSpecificSettingsSync.DefinedSettings ?? new ServerSpecificSettingBase[0]);
            List<ServerSpecificSettingBase> missing = Entries.Values.SelectMany(x => x).Select(x => x.Setting).Where(x => !present.Contains(x)).ToList();
            if (missing.Count > 0)
                AddToGame(missing);
        }

        private static ZMenuValue DefaultOf(ZMenuEntryDef def)
        {
            switch (KindOf(def))
            {
                case "toggle":
                    return Toggle(def, def.DefaultB);
                case "slider":
                    return Slider(def.Default, def.Min, MaxOf(def), def.WholeNumbers);
                case "dropdown":
                    return Dropdown(OptionsOf(def), def.DefaultOption);
                case "text":
                    return Plain(string.Empty);
                default:
                    return new ZMenuValue();
            }
        }

        private static ZMenuValue Toggle(ZMenuEntryDef def, bool second)
        {
            return new ZMenuValue { Number = second ? 0d : 1d, Text = (second ? def.OptionB : def.OptionA) ?? string.Empty, Yes = !second };
        }

        private static ZMenuValue Slider(float raw, float min, float max, bool whole)
        {
            float value = Mathf.Clamp(raw, min, max);
            if (whole)
                value = Mathf.Round(value);
            double number = ZValues.Widen(value);
            return new ZMenuValue { Number = number, Text = ZNames.Number(number), Yes = number != 0d };
        }

        private static ZMenuValue Dropdown(string[] options, int raw)
        {
            int index = Mathf.Clamp(raw, 0, Math.Max(0, options.Length - 1));
            return new ZMenuValue { Number = index, Text = options.Length == 0 ? string.Empty : options[index], Yes = index > 0 };
        }

        private static ZMenuValue Plain(string text)
        {
            text = text ?? string.Empty;
            return new ZMenuValue { Number = ZNames.TryNumber(text, out double number) ? number : 0d, Text = text, Yes = text.Length > 0 };
        }

        private static bool Same(ZMenuValue a, ZMenuValue b) => a.Number == b.Number && a.Yes == b.Yes && string.Equals(a.Text, b.Text, StringComparison.Ordinal);

        internal static ZMenuValue Read(ZContext context, Player player, string entryId)
        {
            ZProject project = context.Project;

            string own = context.Script?.OwnerId("menu");
            Entry entry = Entries.TryGetValue(project, out List<Entry> list)
                ? list.Where(x => x.Def.Kind != "header" && ZNames.Same(x.Def.Id, entryId)).OrderByDescending(x => ZNames.Same(x.Menu.Id, own)).FirstOrDefault()
                : null;
            if (entry != null && player != null && !player.IsDestroyed && States.TryGetValue(player.ReferenceHub, out Dictionary<int, State> states)
                && states.TryGetValue(entry.Setting.SettingId, out State state) && state.Current != null)
                return state.Current;

            ZMenuEntryDef def = entry?.Def ?? project.Bundle.Menus.Where(x => x != null).OrderByDescending(x => ZNames.Same(x.Id, own))
                .SelectMany(x => x.Entries).FirstOrDefault(x => x != null && ZNames.Same(x.Id, entryId));
            if (def != null)
                return DefaultOf(def);

            context.Report(ZText.Pick(ZText.F("There is no menu entry called '{0}'.", entryId), ZText.FTr("'{0}' adında menü öğesi yok.", entryId)));
            return null;
        }

        private static void OnRemoved(ReferenceHub hub)
        {
            States.Remove(hub);
            FirstContact.Remove(hub);
        }

        private static void OnChangedRole(PlayerChangedRoleEventArgs ev)
        {
            Player player = ev.Player;
            if (player == null || player.IsAlive || !States.TryGetValue(player.ReferenceHub, out Dictionary<int, State> states))
                return;

            foreach (KeyValuePair<int, State> pair in states.ToArray())
                if (pair.Value.Pressed && ById.TryGetValue(pair.Key, out Entry entry) && !entry.Def.AllowSpectators && entry.Project.Running)
                    OnKey(entry, pair.Value, player, false);
        }

        private static void OnReceived(ReferenceHub hub, ServerSpecificSettingBase setting)
        {
            Entry entry = null;
            try
            {
                if (hub == null || setting == null || !ById.TryGetValue(setting.SettingId, out entry) || setting.GetType() != entry.Setting.GetType() || !entry.Project.Running)
                    return;

                Player player = Player.Get(hub);
                if (player == null || player.IsDestroyed)
                    return;

                if (!States.TryGetValue(hub, out Dictionary<int, State> states))
                    States[hub] = states = new Dictionary<int, State>();
                if (!states.TryGetValue(setting.SettingId, out State state))
                    states[setting.SettingId] = state = new State();
                if (!FirstContact.ContainsKey(hub))
                    FirstContact[hub] = Time.unscaledTime;

                switch (setting)
                {
                    case SSButton _:
                        Fire(ZMenuPressedEvent.Instance, entry, "player", player, "entry", entry.Def.Id);
                        break;
                    case SSKeybindSetting key:
                        OnKey(entry, state, player, key.SyncIsPressed);
                        break;
                    default:
                        OnValue(entry, state, hub, player, Read(entry, setting, out bool dragging), dragging);
                        break;
                }
            }
            catch (Exception error)
            {
                ZLog.Problem(entry?.Project, new ZPlace { Label = ZText.Pick("Menu ", "Menü ") + entry?.Menu?.Id + " › " + entry?.Def?.Id }, error);
            }
        }

        private static ZMenuValue Read(Entry entry, ServerSpecificSettingBase setting, out bool dragging)
        {
            dragging = false;
            switch (setting)
            {
                case SSTwoButtonsSetting toggle:
                    return Toggle(entry.Def, toggle.SyncIsB);
                case SSSliderSetting slider:
                    dragging = slider.SyncDragging;
                    SSSliderSetting defined = (SSSliderSetting)entry.Setting;
                    float raw = float.IsNaN(slider.SyncFloatValue) ? defined.DefaultValue : slider.SyncFloatValue;
                    return Slider(raw, defined.MinValue, defined.MaxValue, defined.Integer);
                case SSDropdownSetting dropdown:
                    return Dropdown(entry.Options, dropdown.SyncSelectionIndexRaw);
                case SSPlaintextSetting text:
                    return Plain(text.SyncInputText);
                default:
                    return new ZMenuValue();
            }
        }

        private static void OnKey(Entry entry, State state, Player player, bool pressed)
        {
            bool before = state.Pressed;
            state.Seen = true;
            state.Pressed = pressed && (entry.Def.AllowSpectators || player.IsAlive);
            state.Current = new ZMenuValue { Number = state.Pressed ? 1d : 0d, Yes = state.Pressed };
            if (state.Pressed && !before)
                Fire(ZKeyPressedEvent.Instance, entry, "player", player, "entry", entry.Def.Id);
            else if (!state.Pressed && before)
                Fire(ZKeyReleasedEvent.Instance, entry, "player", player, "entry", entry.Def.Id);
        }

        private static void OnValue(Entry entry, State state, ReferenceHub hub, Player player, ZMenuValue value, bool dragging)
        {
            bool first = !state.Seen;
            state.Seen = true;
            state.Current = value;
            if (state.Told == null)
                state.Told = DefaultOf(entry.Def);

            if (first && !dragging && Time.unscaledTime - FirstContact[hub] < InitialSeconds)
            {
                state.Told = value;
                return;
            }

            if (dragging || Same(state.Told, value))
                return;

            state.Told = value;
            Fire(ZMenuChangedEvent.Instance, entry, "player", player, "entry", entry.Def.Id, "number", value.Number, "text", value.Text, "isOn", value.Yes);
        }

        private static void Fire(ZSimpleEvent source, Entry entry, params object[] values)
        {
            source?.Fire(trigger => Matches(trigger, entry), values);
        }

        private static bool Matches(ZTriggerInstance trigger, Entry entry)
        {
            if (trigger.Project != entry.Project)
                return false;

            string named = trigger.ArgText("Entry");
            string menu = trigger.Script.OwnerId("menu");
            if (string.IsNullOrEmpty(named))
                return menu == null || ZNames.Same(menu, entry.Menu.Id);

            bool inOwnMenu = menu != null && entry.Project.Bundle.Menus.Any(m => m != null && ZNames.Same(m.Id, menu) && m.Entries.Any(e => e != null && ZNames.Same(e.Id, named)));
            return ZNames.Same(named, entry.Def.Id) && (!inOwnMenu || ZNames.Same(menu, entry.Menu.Id));
        }
    }
}
