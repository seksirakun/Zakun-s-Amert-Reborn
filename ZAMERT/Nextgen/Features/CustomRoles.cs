using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using PlayerRoles.PlayableScps.HumeShield;
using PlayerStatsSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext.Features
{
    public static class RoleEvents
    {
        private static ZParamDef RoleParam() => new ZParamDef
        {
            Name = "Role", Type = "text", Picker = "customrole", Optional = true,
            Label = new ZText("Custom role", "Özel rol"),
            Help = new ZText("Leave empty for every custom role, or when the script sits next to a role.", "Boş bırakırsan bütün özel roller; script bir rolün yanındaysa o rol."),
        };

        private static ZValueDef Value(string name, string type, string en, string tr, bool writable = false)
            => new ZValueDef { Name = name, Type = type, Writable = writable, Help = new ZText(en, tr) };

        public static ZEventDef Define(string id, string title, string titleTr, string sentence, string sentenceTr, string help, string helpTr, string keywords, bool cancellable, params ZValueDef[] values)
        {
            ZEventDef definition = new ZEventDef
            {
                Id = id, Category = ZCategories.Role, Owner = "role", Cancellable = cancellable,
                Title = new ZText(title, titleTr), Sentence = new ZText(sentence, sentenceTr), Help = new ZText(help, helpTr), Keywords = keywords,
            };
            definition.Params.Add(RoleParam());
            definition.Values.Add(Value("player", "Player", "The player who has the role.", "Role sahip olan oyuncu."));
            definition.Values.Add(Value("customRole", "text", "Id of the custom role.", "Özel rolün kimliği."));
            definition.Values.AddRange(values);
            return definition;
        }

        public static ZValueDef Attacker() => Value("attacker", "Player", "Who did it. Empty when nobody did.", "Yapan kişi. Kimse yapmadıysa boş.");

        public static ZValueDef Target() => Value("target", "Player", "The player who is hit.", "Vurulan oyuncu.");

        public static ZValueDef Damage(string en, string tr) => Value("damage", "number", en, tr, true);

        public static ZValueDef Reason() => Value("reason", "text", "Why it ended: died, changed (another role), left or removed.", "Neden bitti: died (öldü), changed (başka rol), left (çıktı) ya da removed (alındı).");

        internal static bool Listens(ZTriggerInstance trigger, string role)
        {
            string subject = trigger.Subject("role", "Role");
            return string.IsNullOrEmpty(subject) || ZNames.Same(subject, role);
        }

        internal static ZEventInstance Fire(ZSimpleEvent source, string role, params object[] values)
        {
            object[] all = new object[values.Length + 2];
            all[0] = "customRole";
            all[1] = role;
            Array.Copy(values, 0, all, 2, values.Length);
            return source.Fire(x => Listens(x, role), all);
        }
    }

    public sealed class RoleSpawnedEvent : ZSimpleEvent
    {
        public static RoleSpawnedEvent Instance { get; private set; }

        public RoleSpawnedEvent() : base(RoleEvents.Define("Role.Spawned", "When a custom role starts", "Özel rol başlayınca", "When someone becomes {Role}", "Biri {Role} olunca",
            "Runs after the player has the role with its items, effects and spawn.", "Oyuncu rolü eşyaları, etkileri ve doğduğu yerle aldıktan sonra çalışır.",
            "custom role start spawn özel rol başla", false))
        {
            Instance = this;
        }
    }

    public sealed class RoleDiedEvent : ZSimpleEvent
    {
        public static RoleDiedEvent Instance { get; private set; }

        public RoleDiedEvent() : base(RoleEvents.Define("Role.Died", "When a custom role dies", "Özel rol ölünce", "When someone who is {Role} dies", "{Role} olan biri ölünce",
            "Runs when the player dies while having the role. After it the role ends.", "Oyuncu role sahipken ölünce çalışır. Ardından rol biter.",
            "custom role death die özel rol öl", false, RoleEvents.Attacker()))
        {
            Instance = this;
        }
    }

    public sealed class RoleEndedEvent : ZSimpleEvent
    {
        public static RoleEndedEvent Instance { get; private set; }

        public RoleEndedEvent() : base(RoleEvents.Define("Role.Ended", "When a custom role ends", "Özel rol bitince", "When someone stops being {Role}", "Biri {Role} olmaktan çıkınca",
            "Runs for every reason: death, another role, leaving the server or taking the role away.", "Her sebepte çalışır: ölüm, başka rol, sunucudan çıkma ya da rolün alınması.",
            "custom role end stop özel rol bit", false, RoleEvents.Reason()))
        {
            Instance = this;
        }
    }

    public sealed class RoleHurtEvent : ZSimpleEvent
    {
        public static RoleHurtEvent Instance { get; private set; }

        public RoleHurtEvent() : base(RoleEvents.Define("Role.Hurt", "When a custom role is hurt", "Özel rol hasar alınca", "When someone who is {Role} is about to take damage", "{Role} olan biri hasar almak üzereyken",
            "Runs before the damage lands. Change the damage, or cancel the event for no damage.", "Hasar vurmadan önce çalışır. Hasarı değiştir ya da olayı iptal ederek hasarı engelle.",
            "custom role hurt damage özel rol hasar", true, RoleEvents.Attacker(), RoleEvents.Damage("How much damage. Can be changed.", "Hasar miktarı. Değiştirilebilir.")))
        {
            Instance = this;
        }
    }

    public sealed class RoleAttackingEvent : ZSimpleEvent
    {
        public static RoleAttackingEvent Instance { get; private set; }

        public RoleAttackingEvent() : base(RoleEvents.Define("Role.Attacking", "When a custom role hits someone", "Özel rol birine vurunca", "When someone who is {Role} is about to hurt another player", "{Role} olan biri başkasına zarar vermek üzereyken",
            "Runs before the damage lands. 'player' is the one who hits, 'target' the one who is hit.", "Hasar vurmadan önce çalışır. 'player' vuran, 'target' vurulan kişidir.",
            "custom role attack hit damage özel rol vur hasar", true, RoleEvents.Target(), RoleEvents.Damage("How much damage. Can be changed.", "Hasar miktarı. Değiştirilebilir.")))
        {
            Instance = this;
        }
    }

    internal static class ZBody
    {
        private const int MaxLength = 393;

        private static readonly Regex Refused = new Regex("[^\\p{L}\\p{P}\\p{Sc}\\p{N} ^=+|~`<>\\n]|[\\[\\]]", RegexOptions.Compiled);
        private static readonly Regex Tags = new Regex("<[^<>]*>", RegexOptions.Compiled);

        public static string Info(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            if (Accepted(text, out string shown))
                return shown;

            text = Refused.Replace(text.Replace("<br>", "\n"), string.Empty);
            text = Tags.Replace(text, tag => Kept(tag.Value) ? tag.Value : string.Empty);
            if (text.Length > MaxLength)
            {
                text = text.Substring(0, MaxLength);
                int open = text.LastIndexOf('<');
                if (open > text.LastIndexOf('>'))
                    text = text.Substring(0, open);
            }

            return Accepted(text, out shown) ? shown : Tags.Replace(text, string.Empty).Replace('<', '‹').Replace('>', '›');
        }

        private static bool Kept(string tag)
        {
            if (tag.StartsWith("</", StringComparison.Ordinal))
            {
                string name = tag.Substring(2, tag.Length - 3).Trim();
                return name == "b" || name == "i" || name == "size" || name == "color";
            }

            return Player.ValidateCustomInfo(tag, out _);
        }

        private static bool Accepted(string text, out string shown)
        {
            shown = text;
            if (Player.ValidateCustomInfo(text, out _))
                return true;
            shown = "<i></i>" + text;
            return text.Length <= MaxLength && Player.ValidateCustomInfo(shown, out _);
        }

        public static Vector3 StandingAt(Player player, Vector3 spot)
        {
            if (!(player.RoleBase is IFpcRole fpc))
                return spot;

            float half = fpc.FpcModule.CharacterControllerSettings.Height * 0.5f * Mathf.Abs(player.Scale.y);
            int floors = FpcStateProcessor.Mask & ~LayerMask.GetMask("Player", "Hitbox");
            return Physics.Raycast(spot + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, half + 0.75f, floors, QueryTriggerInteraction.Ignore)
                ? floor.point + Vector3.up * (half + 0.05f)
                : spot;
        }
    }

    public sealed class CustomRolesFeature : ZFeature, ZRoles.ICustomRoles
    {
        private const float InfoSeconds = 2f;

        private sealed class Entry
        {
            public ZProject Project;
            public ZRoleDef Def;
        }

        private sealed class Holder
        {
            public Entry Entry;
            public Vector3 ScaleBefore;
            public string InfoBefore;
            public PlayerInfoArea AreaBefore;
            public float MaxHealthBefore;
            public float MaxShieldBefore;
            public readonly List<StatusEffectBase> Effects = new List<StatusEffectBase>();
            public string LastInfo;
            public float NextInfoAt;
            public bool Dead;
        }

        private struct Candidate
        {
            public Player Player;
            public RoleTypeId Role;
            public string When;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Dictionary<Player, Holder> _holders = new Dictionary<Player, Holder>();

        private readonly HashSet<Player> _busy = new HashSet<Player>();

        private readonly Dictionary<Player, Vector3> _sizes = new Dictionary<Player, Vector3>();
        private readonly List<Candidate> _pending = new List<Candidate>();
        private readonly List<Player> _due = new List<Player>();

        public static CustomRolesFeature Instance { get; private set; }

        public override int Order => 40;

        public IEnumerable<string> Ids
        {
            get
            {
                foreach (Entry entry in _entries)
                    yield return entry.Def.Id;
            }
        }

        public override void Enable()
        {
            Instance = this;
            ZRoles.Custom = this;
            PlayerEvents.Hurting += OnHurting;
            PlayerEvents.Death += OnDeath;
            PlayerEvents.ChangedRole += OnChangedRole;
            PlayerEvents.Left += OnLeft;
            PlayerEvents.SearchingPickup += OnSearchingPickup;
            PlayerEvents.DroppingItem += OnDroppingItem;
            PlayerEvents.DroppingAmmo += OnDroppingAmmo;
            PlayerEvents.InteractingDoor += OnInteractingDoor;
            PlayerEvents.TriggeringTesla += OnTriggeringTesla;
            PlayerEvents.Escaping += OnEscaping;
        }

        public override void Disable()
        {
            PlayerEvents.Hurting -= OnHurting;
            PlayerEvents.Death -= OnDeath;
            PlayerEvents.ChangedRole -= OnChangedRole;
            PlayerEvents.Left -= OnLeft;
            PlayerEvents.SearchingPickup -= OnSearchingPickup;
            PlayerEvents.DroppingItem -= OnDroppingItem;
            PlayerEvents.DroppingAmmo -= OnDroppingAmmo;
            PlayerEvents.InteractingDoor -= OnInteractingDoor;
            PlayerEvents.TriggeringTesla -= OnTriggeringTesla;
            PlayerEvents.Escaping -= OnEscaping;
            _entries.Clear();
            RoundOver();
            if (ReferenceEquals(ZRoles.Custom, this))
                ZRoles.Custom = null;
            if (ReferenceEquals(Instance, this))
                Instance = null;
        }

        public override void Start(ZProject project)
        {
            foreach (ZRoleDef def in project.Bundle.Roles)
            {
                if (string.IsNullOrEmpty(def.Id))
                    continue;

                Entry entry = new Entry { Project = project, Def = def };
                if (Find(def.Id) is Entry first && !ZNames.Same(first.Project.Name, project.Name))
                    ZLog.Problem(project, Place(entry), ZText.Pick(ZText.F("Another project already defines the custom role '{0}' ('{1}'). That one is used.", def.Id, first.Project.Name),
                        ZText.FTr("'{0}' özel rolünü başka bir proje ('{1}') zaten tanımlıyor. Onunki kullanılıyor.", def.Id, first.Project.Name)));
                _entries.Add(entry);
            }
        }

        public override void Stop(ZProject project)
        {
            _entries.RemoveAll(x => ReferenceEquals(x.Project, project));
            foreach (Player player in new List<Player>(_holders.Keys))
                if (_holders.TryGetValue(player, out Holder holder) && ReferenceEquals(holder.Entry.Project, project))
                    End(player, "removed", true);
        }

        public override void RoundOver()
        {
            _holders.Clear();
            _busy.Clear();
            _sizes.Clear();
            _pending.Clear();
        }

        public override void Tick()
        {
            if (_holders.Count == 0)
                return;

            _due.Clear();
            foreach (KeyValuePair<Player, Holder> pair in _holders)
                if (Time.time >= pair.Value.NextInfoAt)
                    _due.Add(pair.Key);
            foreach (Player player in _due)
                if (_holders.TryGetValue(player, out Holder holder))
                    Guard(() => RefreshInfo(player, holder), holder.Entry);
        }

        public bool Knows(string id) => Find(id) != null;

        public string IdOf(Player player) => player != null && _holders.TryGetValue(player, out Holder holder) ? holder.Entry.Def.Id : null;

        public List<Player> PlayersWith(string id)
        {
            List<Player> players = new List<Player>();
            foreach (KeyValuePair<Player, Holder> pair in _holders)
                if (!pair.Key.IsDestroyed && !ZPlayers.IsNpc(pair.Key) && (string.IsNullOrEmpty(id) || ZNames.Same(pair.Value.Entry.Def.Id, id.Trim())))
                    players.Add(pair.Key);
            return players;
        }

        private Entry Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            foreach (Entry entry in _entries)
                if (ZNames.Same(entry.Def.Id, id.Trim()))
                    return entry;
            return null;
        }

        public bool Assign(Player player, string id)
        {
            Entry entry = Find(id);
            if (entry == null)
                return false;
            if (player != null && !player.IsDestroyed && !player.IsHost)
                Give(player, entry);
            return true;
        }

        public void Remove(Player player) => End(player, "removed", true);

        private void Give(Player player, Entry entry)
        {
            try
            {
                Become(player, entry);
            }
            catch (Exception error)
            {
                ZLog.Problem(entry.Project, Place(entry), error);
            }
        }

        private void Become(Player player, Entry entry)
        {
            ZRoleDef def = entry.Def;
            if (!ZValues.TryEnum(def.BaseRole ?? string.Empty, typeof(RoleTypeId), out object baseObject))
            {
                ZLog.Problem(entry.Project, Place(entry), ZText.Pick(ZText.F("The base role '{0}' does not exist.", def.BaseRole),
                    ZText.FTr("'{0}' temel rolü yok.", def.BaseRole)));
                return;
            }

            if (!_busy.Add(player))
                return;

            RoleTypeId baseRole = (RoleTypeId)baseObject;
            bool alive = player.IsAlive;
            bool keepPlace = def.KeepPosition && alive;
            bool keepItems = def.KeepInventory && alive;
            Vector3 before = alive ? player.Position : Vector3.zero;
            Vector2 look = alive ? player.LookRotation : Vector2.zero;
            Holder holder;
            try
            {
                End(player, "changed", true);

                Vector3 spawn = Vector3.zero;
                Quaternion rotation = Quaternion.identity;
                bool fromPoint = false;
                bool placed = !keepPlace && TryPickSpawn(entry, out spawn, out rotation, out fromPoint);

                RoleSpawnFlags flags = RoleSpawnFlags.None;
                if (!keepItems && def.Items.Count == 0)
                    flags |= RoleSpawnFlags.AssignInventory;
                if (!keepPlace && !placed)
                    flags |= RoleSpawnFlags.UseSpawnpoint;
                player.SetRole(baseRole, RoleChangeReason.RemoteAdmin, flags);

                if (player.IsDestroyed || player.Role != baseRole)
                    return;

                holder = new Holder
                {
                    Entry = entry, ScaleBefore = player.Scale, InfoBefore = player.CustomInfo ?? string.Empty, AreaBefore = player.InfoArea,
                    MaxHealthBefore = player.MaxHealth, MaxShieldBefore = player.MaxArtificialHealth, NextInfoAt = Time.time,
                };
                _holders[player] = holder;

                if (player.IsAlive)
                {
                    ApplyStats(player, def);
                    if (keepPlace)
                    {
                        player.Position = before;
                        player.LookRotation = look;
                    }
                    else if (placed)
                    {
                        player.Position = ZBody.StandingAt(player, spawn);
                        if (fromPoint)
                            player.LookRotation = new Vector2(0f, rotation.eulerAngles.y);
                    }

                    ApplyEffects(player, holder);
                    GiveItems(player, entry, keepItems);
                }
            }
            finally
            {
                _busy.Remove(player);
            }

            if (HolderOf(player) != holder)
                return;

            RefreshInfo(player, holder);
            Announce(player, entry);
            RoleEvents.Fire(RoleSpawnedEvent.Instance, def.Id, "player", player);
        }

        private bool TryPickSpawn(Entry entry, out Vector3 position, out Quaternion rotation, out bool fromPoint)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            fromPoint = false;
            List<ZSpawnDef> spawns = entry.Def.Spawns;
            if (spawns.Count == 0)
                return false;

            int start = Random.Range(0, spawns.Count);
            for (int i = 0; i < spawns.Count; i++)
            {
                ZSpawnDef spawn = spawns[(start + i) % spawns.Count];
                if (!Rolls(spawn.Chance))
                    continue;
                if (ZPlaces.TryFind(entry.Project, spawn, out position, out rotation))
                {
                    fromPoint = ZNames.Same(spawn.Where, "point");
                    return true;
                }
            }

            return false;
        }

        private static bool Rolls(float chance) => chance >= 100f || Random.value * 100f < chance;

        private static void ApplyStats(Player player, ZRoleDef def)
        {
            if (def.Health > 0f)
            {
                player.MaxHealth = def.Health;
                player.Health = def.Health;
            }

            if (def.HumeShield > 0f)
            {
                player.MaxHumeShield = def.HumeShield;
                player.HumeShield = def.HumeShield;
            }

            if (def.ArtificialHealth > 0f)
            {
                if (player.MaxArtificialHealth < def.ArtificialHealth)
                    player.MaxArtificialHealth = def.ArtificialHealth;
                player.ArtificialHealth = def.ArtificialHealth;
            }

            if (Resizes(def))
                player.Scale = new Vector3(def.Scale.X, def.Scale.Y, def.Scale.Z);
        }

        private static bool Resizes(ZRoleDef def) => def.Scale != null && def.Scale.X > 0f && def.Scale.Y > 0f && def.Scale.Z > 0f;

        private void ApplyEffects(Player player, Holder holder)
        {
            foreach (ZEffectDef effect in holder.Entry.Def.Effects)
            {
                if (string.IsNullOrEmpty(effect.Effect) || !player.TryGetEffect(effect.Effect, out StatusEffectBase found))
                {
                    ZLog.Problem(holder.Entry.Project, Place(holder.Entry), ZText.Pick(ZText.F("There is no effect called '{0}'.", effect.Effect),
                        ZText.FTr("'{0}' adında bir etki yok.", effect.Effect)));
                    continue;
                }

                found.ServerSetState((byte)Mathf.Clamp(effect.Intensity, 1, 255), Mathf.Max(0f, effect.Duration));
                holder.Effects.Add(found);
            }
        }

        private static void GiveItems(Player player, Entry entry, bool keepItems)
        {
            ZRoleDef def = entry.Def;
            if (!keepItems && def.Items.Count > 0)
            {
                player.ClearInventory();
                foreach (string item in def.Items)
                {
                    if (string.IsNullOrWhiteSpace(item))
                        continue;
                    if (ZItems.Exists(item))
                        ZItems.Give(player, item);
                    else
                        ZLog.Problem(entry.Project, Place(entry), ZText.Pick(ZText.F("There is no item called '{0}'.", item), ZText.FTr("'{0}' adında bir eşya yok.", item)));
                }
            }

            foreach (ZAmmoDef ammo in def.Ammo)
            {
                if (ZItems.TryType(ammo.Ammo, out ItemType type) && ZItems.IsAmmo(type))
                    player.AddAmmo(type, (ushort)Mathf.Clamp(ammo.Amount, 0, ushort.MaxValue));
                else
                    ZLog.Problem(entry.Project, Place(entry), ZText.Pick(ZText.F("'{0}' is not a kind of ammo.", ammo.Ammo), ZText.FTr("'{0}' bir mermi türü değil.", ammo.Ammo)));
            }
        }

        private static void Announce(Player player, Entry entry)
        {
            if (ZPlayers.IsNpc(player))
                return;

            ZRoleDef def = entry.Def;
            string hint = entry.Project.Text(def, nameof(def.SpawnHint), player);
            if (!string.IsNullOrWhiteSpace(hint))
                ZScreen.Hint(player, hint, Mathf.Max(0.5f, def.MessageSeconds));

            string broadcast = entry.Project.Text(def, nameof(def.SpawnBroadcast), player);
            if (!string.IsNullOrWhiteSpace(broadcast))
                player.SendBroadcast(broadcast, (ushort)Mathf.Clamp(Mathf.RoundToInt(def.MessageSeconds), 1, 300));

            Cassie(entry, nameof(def.SpawnCassie), player);
        }

        private static void Cassie(Entry entry, string field, Player player)
        {
            string text = entry.Project.Text(entry.Def, field, player);
            if (!string.IsNullOrWhiteSpace(text))
                Announcer.Message(text, string.Empty);
        }

        private void End(Player player, string reason, bool undo)
        {
            if (player == null || !_holders.TryGetValue(player, out Holder holder))
                return;

            _holders.Remove(player);
            if (holder.Dead)
            {
                reason = "died";
                undo = false;
            }

            if (!player.IsDestroyed)
            {
                try
                {
                    player.CustomInfo = holder.InfoBefore;
                    player.InfoArea = holder.AreaBefore;
                    RestoreSize(player, holder);
                    if (undo && player.IsAlive)
                        Undo(player, holder);
                    else if (holder.Entry.Def.HumeShield > 0f)
                        ReleaseHumeShield(player);
                }
                catch (Exception error)
                {
                    ZLog.Problem(holder.Entry.Project, Place(holder.Entry), error);
                }
            }

            RoleEvents.Fire(RoleEndedEvent.Instance, holder.Entry.Def.Id, "player", player, "reason", reason);
        }

        private void RestoreSize(Player player, Holder holder)
        {
            if (!Resizes(holder.Entry.Def) || holder.ScaleBefore == Vector3.zero)
                return;
            if (player.RoleBase is IFpcRole)
                player.Scale = holder.ScaleBefore;
            else
                _sizes[player] = holder.ScaleBefore;
        }

        private static void Undo(Player player, Holder holder)
        {
            ZRoleDef def = holder.Entry.Def;
            foreach (StatusEffectBase effect in holder.Effects)
                if (effect != null && effect.IsEnabled)
                    effect.ServerDisable();
            if (def.Health > 0f)
            {
                player.MaxHealth = holder.MaxHealthBefore;
                player.Health = Mathf.Min(player.Health, holder.MaxHealthBefore);
            }

            if (def.ArtificialHealth > 0f)
            {
                player.ArtificialHealth = 0f;
                player.MaxArtificialHealth = holder.MaxShieldBefore;
            }

            if (def.HumeShield > 0f)
                ReleaseHumeShield(player);
        }

        private static void ReleaseHumeShield(Player player)
        {
            float natural = player.RoleBase is IHumeShieldedRole shielded ? shielded.HumeShieldModule.HsMax : 0f;
            player.MaxHumeShield = -1f;
            player.HumeShield = Mathf.Min(player.HumeShield, natural);
        }

        private void RefreshInfo(Player player, Holder holder)
        {
            holder.NextInfoAt = Time.time + InfoSeconds;
            ZRoleDef def = holder.Entry.Def;
            if (player.IsDestroyed || string.IsNullOrEmpty(def.Info))
                return;

            string text = ZBody.Info(holder.Entry.Project.Text(def, nameof(def.Info), player));
            if (text == holder.LastInfo)
                return;

            holder.LastInfo = text;
            if (!Player.ValidateCustomInfo(text, out string reason))
            {
                ZLog.Problem(holder.Entry.Project, Place(holder.Entry), ZText.Pick(ZText.F("The game does not accept this info text: {0}", reason),
                    ZText.FTr("Oyun bu bilgi yazısını kabul etmiyor: {0}", reason)));
                return;
            }

            player.CustomInfo = text;
            PlayerInfoArea area = player.InfoArea | PlayerInfoArea.CustomInfo;
            if (def.HideRoleName)
                area &= ~PlayerInfoArea.Role;
            player.InfoArea = area;
        }

        private static void Guard(Action action, Entry entry)
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                ZLog.Problem(entry?.Project, entry == null ? null : Place(entry), error);
            }
        }

        private static ZPlace Place(Entry entry) => new ZPlace { Label = ZText.Pick("Role ", "Rol ") + entry.Def.Id };

        private Holder HolderOf(Player player) => player != null && _holders.Count > 0 && _holders.TryGetValue(player, out Holder holder) ? holder : null;

        private static bool IsFriendly(Holder holder, Player other)
        {
            if (holder == null || other == null || holder.Entry.Def.FriendlyTeams.Count == 0)
                return false;
            foreach (string name in holder.Entry.Def.FriendlyTeams)
                if (ZValues.TryEnum(name, typeof(Team), out object team) && (Team)team == other.Team)
                    return true;
            return false;
        }

        private void OnHurting(PlayerHurtingEventArgs e)
        {
            if (!e.IsAllowed || _holders.Count == 0)
                return;

            try
            {
                Player victim = e.Player;
                Player attacker = e.Attacker;
                Holder victimRole = HolderOf(victim);
                Holder attackerRole = attacker == victim ? null : HolderOf(attacker);
                if (victimRole == null && attackerRole == null)
                    return;

                if (attacker != null && attacker != victim && (IsFriendly(victimRole, attacker) || IsFriendly(attackerRole, victim)))
                {
                    e.IsAllowed = false;
                    return;
                }

                StandardDamageHandler handler = e.DamageHandler as StandardDamageHandler;
                float damage = handler?.Damage ?? 0f;
                float start = damage;
                if (damage > 0f)
                {
                    if (attackerRole != null)
                        damage *= Mathf.Max(0f, attackerRole.Entry.Def.DamageMultiplier);
                    if (victimRole != null)
                        damage *= Mathf.Max(0f, victimRole.Entry.Def.DamageTakenMultiplier);
                }

                if (attackerRole != null)
                {
                    ZEventInstance attacking = RoleEvents.Fire(RoleAttackingEvent.Instance, attackerRole.Entry.Def.Id, "player", attacker, "target", victim, "damage", damage);
                    if (!attacking.IsAllowed)
                    {
                        e.IsAllowed = false;
                        return;
                    }

                    damage = ZValues.ToSingle(attacking.Get("damage"));
                }

                if (victimRole != null)
                {
                    ZEventInstance hurt = RoleEvents.Fire(RoleHurtEvent.Instance, victimRole.Entry.Def.Id, "player", victim, "attacker", attacker, "damage", damage);
                    if (!hurt.IsAllowed)
                    {
                        e.IsAllowed = false;
                        return;
                    }

                    damage = ZValues.ToSingle(hurt.Get("damage"));
                }

                if (handler != null && !Mathf.Approximately(damage, start))
                    handler.Damage = Mathf.Max(0f, damage);
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = ZText.Pick("Role damage", "Rol hasarı") }, error);
            }
        }

        private void OnDeath(PlayerDeathEventArgs e)
        {
            Holder holder = HolderOf(e.Player);
            if (holder == null)
                return;

            holder.Dead = true;
            try
            {
                RoleEvents.Fire(RoleDiedEvent.Instance, holder.Entry.Def.Id, "player", e.Player, "attacker", e.Attacker);
                if (!ZPlayers.IsNpc(e.Player))
                    Cassie(holder.Entry, nameof(ZRoleDef.DeathCassie), e.Player);
            }
            catch (Exception error)
            {
                ZLog.Problem(holder.Entry.Project, Place(holder.Entry), error);
            }

            if (HolderOf(e.Player) == holder)
                End(e.Player, "died", false);
        }

        private void OnChangedRole(PlayerChangedRoleEventArgs e)
        {
            Player player = e.Player;
            if (_sizes.TryGetValue(player, out Vector3 size) && player.RoleBase is IFpcRole)
            {
                _sizes.Remove(player);
                player.Scale = size;
            }

            RoleChangeReason reason = e.ChangeReason;
            if (!_busy.Contains(player) && HolderOf(player) is Holder holder)
            {
                if (reason == RoleChangeReason.Died || reason == RoleChangeReason.Destroyed)
                {
                    ZNextgen.Later(0f, () =>
                    {
                        if (HolderOf(player) == holder)
                            End(player, reason == RoleChangeReason.Died ? "died" : "left", false);
                    });
                }
                else
                {
                    End(player, "changed", false);
                }
            }

            string when = reason == RoleChangeReason.RoundStart ? "roundStart"
                : reason == RoleChangeReason.Respawn || reason == RoleChangeReason.RespawnMiniwave ? "wave" : null;
            if (when == null || _entries.Count == 0 || ZPlayers.IsNpc(player) || !player.IsAlive)
                return;

            if (_pending.Count == 0)
                ZNextgen.Later(0.1f, AssignPending);
            _pending.RemoveAll(x => x.Player == player);
            _pending.Add(new Candidate { Player = player, Role = e.NewRole.RoleTypeId, When = when });
        }

        private void AssignPending()
        {
            List<Candidate> candidates = new List<Candidate>(_pending);
            _pending.Clear();
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Candidate swap = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = swap;
            }

            foreach (Candidate candidate in candidates)
            {
                Player player = candidate.Player;
                if (player.IsDestroyed || !player.IsAlive || player.Role != candidate.Role || _holders.ContainsKey(player))
                    continue;

                foreach (Entry entry in _entries.ToArray())
                    if (Wants(entry, candidate))
                    {
                        Give(player, entry);
                        break;
                    }
            }
        }

        private bool Wants(Entry entry, Candidate candidate)
        {
            ZRoleDef def = entry.Def;
            if (!ZNames.Same(def.AutoAssign, candidate.When))
                return false;
            if (def.MinPlayers > 0 && ZPlayers.All().Count < def.MinPlayers)
                return false;
            if (def.MaxAlive > 0 && PlayersWith(def.Id).FindAll(x => x.IsAlive).Count >= def.MaxAlive)
                return false;
            if (!Rolls(def.Chance))
                return false;

            if (def.Replaces.Count == 0)
                return ZValues.TryEnum(def.BaseRole ?? string.Empty, typeof(RoleTypeId), out object same) && (RoleTypeId)same == candidate.Role;
            foreach (string name in def.Replaces)
                if (ZValues.TryEnum(name, typeof(RoleTypeId), out object replaced) && (RoleTypeId)replaced == candidate.Role)
                    return true;
            return false;
        }

        private void OnLeft(PlayerLeftEventArgs e)
        {
            Player player = e.Player;
            _busy.Add(player);
            End(player, "left", false);
            _busy.Remove(player);
            _sizes.Remove(player);
        }

        private void OnSearchingPickup(PlayerSearchingPickupEventArgs e)
        {
            if (e.IsAllowed && HolderOf(e.Player) is Holder holder && !holder.Entry.Def.CanPickUpItems)
                e.IsAllowed = false;
        }

        private void OnDroppingItem(PlayerDroppingItemEventArgs e)
        {
            if (e.IsAllowed && HolderOf(e.Player) is Holder holder && !holder.Entry.Def.CanDropItems)
                e.IsAllowed = false;
        }

        private void OnDroppingAmmo(PlayerDroppingAmmoEventArgs e)
        {
            if (e.IsAllowed && HolderOf(e.Player) is Holder holder && !holder.Entry.Def.CanDropItems)
                e.IsAllowed = false;
        }

        private void OnInteractingDoor(PlayerInteractingDoorEventArgs e)
        {
            if (e.IsAllowed && HolderOf(e.Player) is Holder holder && !holder.Entry.Def.CanUseDoors)
            {
                e.CanOpen = false;
                e.IsAllowed = false;
            }
        }

        private void OnTriggeringTesla(PlayerTriggeringTeslaEventArgs e)
        {
            if (e.IsAllowed && HolderOf(e.Player) is Holder holder && !holder.Entry.Def.CanTriggerTesla)
                e.IsAllowed = false;
        }

        private void OnEscaping(PlayerEscapingEventArgs e)
        {
            if (e.IsAllowed && HolderOf(e.Player) is Holder holder && !holder.Entry.Def.CanEscape)
                e.IsAllowed = false;
        }
    }

    [ZLibrary(ZCategories.Role)]
    public static class RoleLibrary
    {
        [ZFunction("The id of the custom role the player has right now, or empty when there is none: customRole(player).", "Oyuncunun şu an sahip olduğu özel rolün kimliği, yoksa boş: customRole(player).")]
        public static string CustomRole(Player player) => CustomRolesFeature.Instance?.IdOf(player) ?? string.Empty;

        [ZFunction("Everyone who has this custom role right now: playersWithCustomRole(\"medic\").", "Şu an bu özel role sahip herkes: playersWithCustomRole(\"medic\").")]
        public static List<Player> PlayersWithCustomRole(string id) => CustomRolesFeature.Instance?.PlayersWith(id) ?? new List<Player>();

        [ZAction("customrole.give", "Give a custom role", "Özel rol ver",
            Sentence = "Make {players} become {role}", SentenceTr = "{players}: {role} yap",
            Help = "The player gets the base role with its items, size, effects and spawn from the role.", HelpTr = "Oyuncu rolün temel rolünü, eşyalarını, boyutunu, etkilerini ve doğuş yerini alır.",
            Keywords = "role class change rol sınıf")]
        public static void Give(ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Custom role", "Özel rol", Picker = "customrole")] string role)
        {
            foreach (Player player in players)
                if (!player.IsHost && !ZRoles.Assign(player, role))
                {
                    context.Report(ZText.Pick(ZText.F("There is no custom role called '{0}'.", role), ZText.FTr("'{0}' adında bir özel rol yok.", role)));
                    return;
                }
        }

        [ZAction("customrole.remove", "Take a custom role away", "Özel rolü al",
            Sentence = "Take the custom role away from {players}", SentenceTr = "{players}: özel rolünü al",
            Help = "They keep the base role but lose the special size, info text and effects. Players without a custom role are not touched.", HelpTr = "Temel rolleri kalır ama özel boyut, bilgi yazısı ve etkileri gider. Özel rolü olmayanlara dokunulmaz.",
            Keywords = "role class reset rol sıfırla")]
        public static void Take([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in players)
                CustomRolesFeature.Instance?.Remove(player);
        }
    }
}
