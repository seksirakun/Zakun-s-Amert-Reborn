using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LabApi.Features.Wrappers;
using MapGeneration.Spawnables;
using PlayerRoles.Voice.LandlinePhones;
using UnityEngine;

namespace ZamertNext
{
    [ZHelp("A landline phone of the facility.", "Tesisteki sabit telefonlardan biri.")]
    public sealed class ZPhone : IEquatable<ZPhone>
    {
        private static readonly MethodInfo StateSetter = AccessTools.PropertySetter(typeof(LandlinePhone), nameof(LandlinePhone.CurState));

        private ZPhone(LandlinePhone phone)
        {
            Base = phone;
        }

        public LandlinePhone Base { get; }

        public bool Exists => Base != null;

        [ZHelp("The name on the phone. You can change it.", "Telefonun üstündeki ad. Değiştirebilirsin.")]
        public string Name
        {
            get => Exists ? Base.PhoneName ?? string.Empty : string.Empty;
            set
            {
                if (Exists)
                    Base.PhoneName = HudName(value);
            }
        }

        [ZHelp("What the phone is doing now.", "Telefonun şu an ne yaptığı.")]
        public LandlinePhone.PhoneState State => Exists ? Base.CurState : LandlinePhone.PhoneState.Idle;

        [ZHelp("Where the phone is.", "Telefonun yeri.")]
        public Vector3 Position => Exists ? Base.transform.position : Vector3.zero;

        [ZHelp("The room the phone is in.", "Telefonun bulunduğu oda.")]
        public Room Room => Exists ? Room.GetRoomAtPosition(Base.transform.position) : null;

        public static ZPhone Of(LandlinePhone phone) => phone == null ? null : new ZPhone(phone);

        internal void SetState(LandlinePhone.PhoneState state)
        {
            if (Exists)
                StateSetter.Invoke(Base, new object[] { state });
        }

        private static string HudName(string name) => Features.HudLayout.Clean(name, 60);

        public bool Equals(ZPhone other) => !(other is null) && ReferenceEquals(Base, other.Base);

        public override bool Equals(object other) => Equals(other as ZPhone);

        public override int GetHashCode() => Base is null ? 0 : Base.GetHashCode();

        public override string ToString() => Name;
    }
}

namespace ZamertNext.Features
{
    public sealed class PhoneUsingEvent : ZSimpleEvent
    {
        public static PhoneUsingEvent Instance { get; private set; }

        public PhoneUsingEvent() : base(new ZEventDef
        {
            Id = "Phone.Using", Category = ZCategories.Phone, Cancellable = true,
            Title = new ZText("When a player is about to use a phone", "Oyuncu telefonu kullanmak üzereyken"),
            Sentence = new ZText("When a player is about to use a phone", "Bir oyuncu telefonu kullanmak üzereyken"),
            Help = new ZText("Runs when a player presses the key on a landline phone, before the phone dials, answers or hangs up. You can stop it.",
                "Oyuncu sabit telefonda tuşa bastığında, telefon aramadan, açılmadan ya da kapanmadan önce çalışır. Engelleyebilirsin."),
            Keywords = "phone landline call answer telefon ara aç",
            Params = { new ZParamDef { Name = "PhoneName", Type = "text", Optional = true, Label = new ZText("Name of the phone", "Telefonun adı"), Help = new ZText("Empty means every phone.", "Boşsa bütün telefonlar.") } },
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who uses it.", "Kullanan oyuncu.") },
                new ZValueDef { Name = "phone", Type = "Phone", Help = new ZText("The phone.", "Telefon.") },
            },
        })
        {
            Instance = this;
        }
    }

    public sealed class PhoneChangedEvent : ZSimpleEvent
    {
        public static PhoneChangedEvent Instance { get; private set; }

        public PhoneChangedEvent() : base(new ZEventDef
        {
            Id = "Phone.Changed", Category = ZCategories.Phone,
            Title = new ZText("When a phone rings, connects or hangs up", "Telefon çalınca, bağlanınca ya da kapanınca"),
            Sentence = new ZText("When a phone becomes {State}", "Bir telefon {State} olunca"),
            Help = new ZText("Runs each time a landline phone goes from one state to another. All phones of the facility share one call.",
                "Bir sabit telefon bir durumdan ötekine her geçtiğinde çalışır. Tesisteki bütün telefonlar tek bir görüşmeyi paylaşır."),
            Keywords = "phone landline ring call answer hang up telefon çal ara kapat",
            Params =
            {
                new ZParamDef { Name = "State", Type = ZRegistry.TypeName(typeof(LandlinePhone.PhoneState)), Optional = true, Label = new ZText("New state", "Yeni durum"), Help = new ZText("Empty means every change.", "Boşsa her değişiklik.") },
                new ZParamDef { Name = "PhoneName", Type = "text", Optional = true, Label = new ZText("Name of the phone", "Telefonun adı"), Help = new ZText("Empty means every phone.", "Boşsa bütün telefonlar.") },
            },
            Values =
            {
                new ZValueDef { Name = "phone", Type = "Phone", Help = new ZText("The phone.", "Telefon.") },
                new ZValueDef { Name = "state", Type = ZRegistry.TypeName(typeof(LandlinePhone.PhoneState)), Help = new ZText("What it does now.", "Şimdi ne yaptığı.") },
                new ZValueDef { Name = "before", Type = ZRegistry.TypeName(typeof(LandlinePhone.PhoneState)), Help = new ZText("What it did before.", "Önce ne yaptığı.") },
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who caused it by pressing the key. Nothing when it happened by itself.", "Tuşa basarak buna yol açan oyuncu. Kendiliğinden olduysa boş.") },
            },
        })
        {
            Instance = this;
        }
    }

    public sealed class AudioLogPlayingEvent : ZSimpleEvent
    {
        public static AudioLogPlayingEvent Instance { get; private set; }

        public AudioLogPlayingEvent() : base(new ZEventDef
        {
            Id = "AudioLog.Playing", Category = ZCategories.Phone, Cancellable = true,
            Title = new ZText("When a player is about to play a recording", "Oyuncu ses kaydını çalmak üzereyken"),
            Sentence = new ZText("When a player is about to play a recording", "Bir oyuncu ses kaydını çalmak üzereyken"),
            Help = new ZText("Runs when a player presses the key on one of the audio logs of the facility and it is not playing yet. You can stop it.",
                "Oyuncu tesisteki ses kayıtlarından birinde tuşa bastığında, kayıt henüz çalmıyorsa çalışır. Engelleyebilirsin."),
            Keywords = "audio log tape recording listen kayıt kaset dinle",
            Values =
            {
                new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who plays it.", "Çalan oyuncu.") },
                new ZValueDef { Name = "position", Type = "vector", Help = new ZText("Where the recording is.", "Kaydın yeri.") },
                new ZValueDef { Name = "seconds", Type = "number", Help = new ZText("How long it lasts.", "Ne kadar sürdüğü.") },
            },
        })
        {
            Instance = this;
        }
    }

    public sealed class Phones : ZFeature
    {
        private readonly Dictionary<LandlinePhone, float> _open = new Dictionary<LandlinePhone, float>();
        private static Player _user;

        public static Phones Instance { get; private set; }

        public override int Order => 60;

        public override void Enable()
        {
            Instance = this;
            LandlinePhone.OnAnyStateChanged += OnChanged;
            ZGamePatches.Patch("Phone.Using", () => AccessTools.Method(typeof(LandlinePhone), nameof(LandlinePhone.ServerInteract)), typeof(Phones), nameof(BeforeUse), nameof(AfterUse));
            ZGamePatches.Patch("AudioLog.Playing", () => AccessTools.Method(typeof(AudioLog), nameof(AudioLog.ServerInteract)), typeof(Phones), nameof(BeforeLog), null);
        }

        public override void Disable()
        {
            LandlinePhone.OnAnyStateChanged -= OnChanged;
            _open.Clear();
            _user = null;
            if (ReferenceEquals(Instance, this))
                Instance = null;
        }

        public override void RoundOver() => _open.Clear();

        public override void Tick()
        {
            if (_open.Count == 0)
                return;
            float now = Time.time;
            foreach (KeyValuePair<LandlinePhone, float> pair in _open.ToList())
            {
                if (pair.Key == null || pair.Value <= now || pair.Key.CurState != LandlinePhone.PhoneState.InCall)
                    _open.Remove(pair.Key);
                else
                    pair.Key.ServerConfirmUsage();
            }
        }

        internal void KeepOpen(ZPhone phone, float seconds)
        {
            if (seconds > 0f)
                _open[phone.Base] = Time.time + Mathf.Min(seconds, 36000f);
        }

        private static bool Fits(ZTriggerInstance trigger, LandlinePhone phone)
        {
            string wanted = trigger.ArgText("PhoneName");
            return string.IsNullOrWhiteSpace(wanted) || ZNames.Same(wanted.Trim(), phone.PhoneName);
        }

        private static bool BeforeUse(LandlinePhone __instance, ReferenceHub ply)
        {
            return ZGamePatches.Guarded("Phone.Using", () =>
            {
                Player player = ply == null ? null : Player.Get(ply);
                PhoneUsingEvent ev = PhoneUsingEvent.Instance;
                if (ev != null && ev.HasListeners && !ev.Fire(x => Fits(x, __instance), "player", player, "phone", ZPhone.Of(__instance)).IsAllowed)
                    return false;
                _user = player;
                return true;
            });
        }

        private static void AfterUse() => _user = null;

        private static void OnChanged(LandlinePhone phone, LandlinePhone.PhoneState before, LandlinePhone.PhoneState state)
        {
            ZGamePatches.Guarded("Phone.Changed", () =>
            {
                PhoneChangedEvent ev = PhoneChangedEvent.Instance;
                if (ev == null || !ev.HasListeners || phone == null)
                    return;
                Player user = _user;
                ZNextgen.Later(0f, () =>
                {
                    if (phone != null)
                        ev.Fire(x => Fits(x, phone) && (ZValues.IsNothing(x.Arg("State")) || ZNames.Same(x.ArgText("State"), state.ToString())),
                            "phone", ZPhone.Of(phone), "state", state, "before", before, "player", user);
                });
            });
        }

        private static bool BeforeLog(AudioLog __instance, ReferenceHub ply)
        {
            return ZGamePatches.Guarded("AudioLog.Playing", () =>
            {
                AudioLogPlayingEvent ev = AudioLogPlayingEvent.Instance;
                if (ply == null || ev == null || !ev.HasListeners || __instance.IsPlaying)
                    return true;
                return ev.Fire(null, "player", Player.Get(ply), "position", __instance.transform.position, "seconds", __instance.ClipDuration).IsAllowed;
            });
        }
    }
}
