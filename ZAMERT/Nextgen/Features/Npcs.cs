using CentralAuth;
using CustomPlayerEffects;
using HarmonyLib;
using Interactables.Interobjects.DoorUtils;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp096Events;
using LabApi.Events.Arguments.Scp173Events;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mirror;
using NetworkManagerUtils.Dummies;
using PlayerRoles.FirstPersonControl;
using PlayerRoles;
using PlayerStatsSystem;
using RelativePositioning;
using System.Collections.Generic;
using System;
using UnityEngine;

namespace ZamertNext.Features
{
    public static class NpcEvents
    {
        private static ZValueDef Value(string name, string type, string en, string tr, bool writable = false)
            => new ZValueDef { Name = name, Type = type, Writable = writable, Help = new ZText(en, tr) };

        public static ZEventDef Define(string id, string title, string titleTr, string sentence, string sentenceTr, string help, string helpTr, string keywords, bool cancellable, params ZValueDef[] values)
        {
            ZEventDef definition = new ZEventDef
            {
                Id = id, Category = ZCategories.Npc, Owner = "npc", Cancellable = cancellable,
                Title = new ZText(title, titleTr), Sentence = new ZText(sentence, sentenceTr), Help = new ZText(help, helpTr), Keywords = keywords,
            };
            definition.Params.Add(new ZParamDef
            {
                Name = "Npc", Type = "text", Picker = "npc", Optional = true,
                Label = new ZText("NPC", "NPC"),
                Help = new ZText("Leave empty for every NPC, or when the script sits next to one.", "Boş bırakırsan bütün NPC'ler; script bir NPC'nin yanındaysa o NPC."),
            });
            definition.Values.Add(Value("npc", "Player", "The NPC itself, as a player.", "NPC'nin kendisi, oyuncu olarak."));
            definition.Values.AddRange(values);
            return definition;
        }

        public static ZValueDef Who(string en, string tr) => Value("player", "Player", en, tr);

        public static ZValueDef Damage() => Value("damage", "number", "How much damage. Can be changed before it lands.", "Hasar miktarı. Vurmadan önce değiştirilebilir.", true);

        public static ZValueDef Point() => Value("point", "text", "Id of the point it reached. Empty when it was not a patrol point.", "Ulaştığı noktanın kimliği. Devriye noktası değilse boş.");

        internal static ZEventInstance Fire(ZSimpleEvent source, Npc npc, params object[] values)
        {
            object[] all = new object[values.Length + 2];
            all[0] = "npc";
            all[1] = npc.Player;
            Array.Copy(values, 0, all, 2, values.Length);
            return source.Fire(x => Listens(x, npc), all);
        }

        private static bool Listens(ZTriggerInstance trigger, Npc npc)
        {
            string subject = trigger.Subject("npc", "Npc");
            if (string.IsNullOrEmpty(subject))
                return true;
            if (!ZNames.Same(subject, npc.Id))
                return false;
            return ReferenceEquals(trigger.Project, npc.Project) || !trigger.Project.Bundle.Npcs.Exists(x => ZNames.Same(x.Id, subject));
        }
    }

    public sealed class NpcTalkedEvent : ZSimpleEvent
    {
        public static NpcTalkedEvent Instance { get; private set; }

        public NpcTalkedEvent() : base(NpcEvents.Define("Npc.Talked", "When someone talks to an NPC", "Biri NPC ile konuşunca", "When someone talks to {Npc}", "Biri {Npc} ile konuşunca",
            "Runs when a player looks at the NPC and presses E. Needs a talk range above 0.", "Oyuncu NPC'ye bakıp E'ye basınca çalışır. Konuşma mesafesi 0'dan büyük olmalı.",
            "npc talk interact konuş etkileşim", false, NpcEvents.Who("The player who talks.", "Konuşan oyuncu.")))
        {
            Instance = this;
        }
    }

    public sealed class NpcHurtEvent : ZSimpleEvent
    {
        public static NpcHurtEvent Instance { get; private set; }

        public NpcHurtEvent() : base(NpcEvents.Define("Npc.Hurt", "When an NPC is hurt", "NPC hasar alınca", "When {Npc} is about to take damage", "{Npc} hasar almak üzereyken",
            "Runs before the damage lands. Change the damage, or cancel the event for no damage. NPCs that cannot be hurt never get here.",
            "Hasar vurmadan önce çalışır. Hasarı değiştir ya da olayı iptal ederek hasarı engelle. Ölümsüz NPC'lerde çalışmaz.",
            "npc hurt damage hasar", true, NpcEvents.Who("Who did it. Empty when nobody did.", "Yapan kişi. Kimse yapmadıysa boş."), NpcEvents.Damage()))
        {
            Instance = this;
        }
    }

    public sealed class NpcDiedEvent : ZSimpleEvent
    {
        public static NpcDiedEvent Instance { get; private set; }

        public NpcDiedEvent() : base(NpcEvents.Define("Npc.Died", "When an NPC dies", "NPC ölünce", "When {Npc} dies", "{Npc} ölünce",
            "Runs once when the NPC dies. The NPC is removed a moment later and comes back after its respawn time.", "NPC ölünce bir kez çalışır. NPC biraz sonra kaldırılır ve yeniden doğma süresi dolunca geri gelir.",
            "npc death die öl", false, NpcEvents.Who("Who killed it. Empty when nobody did.", "Öldüren kişi. Kimse öldürmediyse boş.")))
        {
            Instance = this;
        }
    }

    public sealed class NpcArrivedEvent : ZSimpleEvent
    {
        public static NpcArrivedEvent Instance { get; private set; }

        public NpcArrivedEvent() : base(NpcEvents.Define("Npc.Arrived", "When an NPC arrives", "NPC varınca", "When {Npc} arrives", "{Npc} varınca",
            "Runs when the NPC has walked to its goal or to a patrol point.", "NPC hedefine ya da bir devriye noktasına yürüyüp varınca çalışır.",
            "npc arrive walk reach var yürü", false, NpcEvents.Point()))
        {
            Instance = this;
        }
    }

    public sealed class NpcStuckEvent : ZSimpleEvent
    {
        public static NpcStuckEvent Instance { get; private set; }

        public NpcStuckEvent() : base(NpcEvents.Define("Npc.Stuck", "When an NPC cannot get through", "NPC takılınca", "When {Npc} cannot get through", "{Npc} takılınca",
            "Runs when a wall, a closed door or a height difference has stopped the NPC for a few seconds. It then gives up on that goal; an NPC that follows a player waits until the player moves.",
            "Duvar, kapalı kapı ya da yükseklik farkı NPC'yi birkaç saniye durdurunca çalışır. NPC o hedeften vazgeçer; oyuncu takip eden NPC oyuncu yer değiştirene kadar bekler.",
            "npc stuck blocked walk takıl", false, NpcEvents.Point()))
        {
            Instance = this;
        }
    }

    public sealed class Npc
    {
        public sealed class Walk
        {
            public bool Done { get; internal set; }
            public bool Arrived { get; internal set; }
        }

        private const float ArriveDistance = 0.4f;
        private const float StuckSeconds = 3f;
        private const float ShotGap = 0.1f;

        private readonly NpcFeature _owner;
        private readonly int _born = Time.frameCount;
        private bool _ready;
        private bool _gone;
        private Walk _walk;
        private Vector3 _goal;
        private string _goalPoint = string.Empty;
        private float _bestDistance;
        private float _progressAt;
        private bool _following;
        private Player _followTarget;
        private float _followDistance;
        private Vector3 _anchor;
        private Vector3? _blockedAt;
        private bool _patrolOn;
        private int _patrolIndex;
        private float _patrolWaitUntil;
        private Vector3? _lookAt;
        private Player _lookPlayer;
        private float _lookCheckAt;
        private float _groundCheckAt;
        private float _climb;
        private float _toyAt;
        private Vector3 _toyPosition;

        private readonly List<Vector3> _path = new List<Vector3>();
        private int _corner;
        private bool _planned;
        private float _planSince;
        private bool _replanned;
        private float _doorAt;
        private float _followPlanAt;
        private bool _wandering;
        private Walk _wanderWalk;
        private bool _followPending;
        private float _wanderRadius;
        private float _wanderAt;
        private Vector3? _home;

        internal Npc(NpcFeature owner, string id, ZProject project, ZNpcDef def)
        {
            _owner = owner;
            Id = id;
            Project = project;
            Def = def;
            _patrolOn = def.Patrol.Count > 0;
            _wandering = def.Wander;
            _wanderRadius = def.WanderRadius;
        }

        public string Id { get; }
        public ZProject Project { get; }
        public ZNpcDef Def { get; }
        public ReferenceHub Hub { get; internal set; }
        public Player Player { get; internal set; }
        public InteractableToy Toy { get; private set; }

        public bool Exists => !_gone && Hub != null && Player != null && !Player.IsDestroyed;

        public bool IsWalking => _walk != null || _following;

        internal bool Ready => _ready;

        internal ZPlace Place => new ZPlace { Label = "NPC " + Id };

        private FirstPersonMovementModule Module => Exists && Player.IsAlive && Player.RoleBase is IFpcRole fpc ? fpc.FpcModule : null;

        public Walk WalkTo(Vector3 position, string point = "")
        {
            Cancel(false);
            _goal = position;
            _goalPoint = point;
            _walk = new Walk();
            Plan();
            CheckReachable(position);
            return _walk;
        }

        public void Follow(Player target, float distance)
        {
            Cancel(false);
            _following = true;
            _followTarget = target;
            _followDistance = Mathf.Max(0.5f, distance);
            _anchor = Exists ? Player.Position : Vector3.zero;
            _progressAt = Time.time;
            _blockedAt = null;
            _followPlanAt = 0f;
            _followPending = false;
        }

        private void Plan()
        {
            _path.Clear();
            _corner = 0;
            _planned = false;
            _replanned = false;
            _planSince = Time.time;
            _bestDistance = float.MaxValue;
            _progressAt = Time.time;
        }

        public void Stop(bool alsoPatrol)
        {
            Cancel(false);
            if (alsoPatrol)
            {
                _patrolOn = false;
                _wandering = false;
            }
        }

        public void Wander(bool on, float radius)
        {
            _wandering = on;
            _wanderRadius = Mathf.Max(0f, radius);
            _wanderAt = 0f;
            _home = null;
            if (on)
            {
                _patrolOn = false;
                if (_following || _walk != null && _goalPoint.Length > 0)
                    Cancel(false);
            }
            else if (_walk != null && _walk == _wanderWalk)
                Cancel(false);
        }

        public void SetPatrol(bool on)
        {
            if (on && Def.Patrol.Count > 0)
            {
                _patrolOn = true;
                _patrolWaitUntil = 0f;
            }
            else
            {
                _patrolOn = false;
                if (_walk != null && _goalPoint.Length > 0)
                    Cancel(false);
            }
        }

        public void LookAt(Vector3? position) => _lookAt = position;

        internal void Rest(bool patrolWalk)
        {
            _patrolWaitUntil = Time.time + Mathf.Max(0f, Def.PatrolWait);
            if (patrolWalk && Def.Patrol.Count < 2)
                _patrolOn = false;
        }

        internal void CheckReachable(Vector3 position)
        {
            if (new RelativePosition(position).OutOfRange)
                ZLog.Problem(Project, Place, ZText.Pick("This place is too far from the facility to show or walk a character there. Add a Waypoint (ProjectMER) to that area.",
                    "Bu yer, bir karakteri orada gösterebilmek ya da yürütebilmek için tesise çok uzak. O bölgeye bir Waypoint (ProjectMER) ekle."));
        }

        private void Cancel(bool arrived)
        {
            if (_walk != null)
            {
                _walk.Done = true;
                _walk.Arrived = arrived;
                _walk = null;
            }

            _following = false;
            _followTarget = null;
            _goalPoint = string.Empty;
        }

        internal void Finish()
        {
            Cancel(false);
            _gone = true;
            if (Toy != null && !Toy.IsDestroyed)
                Toy.Destroy();
            Toy = null;
        }

        public bool Hold(string item)
        {
            if (!Exists || !Player.IsAlive || string.IsNullOrEmpty(item))
                return false;

            Item found = null;
            foreach (Item candidate in Player.Items)
                if (ZItems.Matches(candidate, item))
                {
                    found = candidate;
                    break;
                }

            if (found == null)
                found = ZItems.Give(Player, item);
            if (found == null)
                return false;
            Player.CurrentItem = found;
            return true;
        }

        public void Say(string text, float seconds, float range)
        {
            if (!Exists || string.IsNullOrWhiteSpace(text))
                return;

            string line = "<b>" + Player.DisplayName + "</b>: " + text;
            Vector3 here = Player.Position;
            foreach (Player other in ZPlayers.All())
                if (other.IsAlive && (other.Position - here).sqrMagnitude <= range * range)
                    ZScreen.Hint(other, line, seconds);
        }

        public void Attack(int shots, float gap)
        {
            shots = Mathf.Clamp(shots, 1, 100);
            for (int i = 0; i < shots; i++)
                ZNextgen.Later(Mathf.Max(ShotGap, gap) * i, () => Click(Time.time + 1.5f));
        }

        private void Click(float giveUpAt)
        {
            if (!Exists || !Player.IsAlive)
                return;

            if (Player.CurrentItem is FirearmItem gun && gun.StoredAmmo < gun.MaxAmmo)
                gun.StoredAmmo = gun.MaxAmmo;

            if (Hub.IsDummy)
                foreach (DummyAction action in DummyActionCollector.ServerGetActions(Hub))
                    if (action.Action != null && action.Name.EndsWith("Shoot->Click", StringComparison.Ordinal))
                    {
                        action.Action();
                        return;
                    }

            if (Time.time < giveUpAt)
                ZNextgen.Later(0.05f, () => Click(giveUpAt));
        }

        internal void Update()
        {
            if (!_ready && Time.frameCount > _born + 1)
            {
                _ready = true;
                Player.IsGodModeEnabled = Def.GodMode;
            }

            FirstPersonMovementModule module = Module;
            if (module == null)
            {
                if (IsWalking)
                    Cancel(false);
                return;
            }

            Vector3 position = module.Position;
            UpdateToy(position);
            if (_following)
                UpdateFollow(module, position);
            else if (_walk != null)
                UpdateWalk(module, position);
            else
            {
                UpdatePatrol();
                if (_walk == null)
                    UpdateWander(position);
                UpdateLook(module, position);
            }
        }

        private void UpdateWander(Vector3 position)
        {
            if (!_wandering || _patrolOn || Time.time < _wanderAt || Time.time < _patrolWaitUntil)
                return;

            _home = _home ?? position;
            ZPathResult result = ZNavigation.TryRandomPoint(position, _home.Value, _wanderRadius, out Vector3 point);
            if (result == ZPathResult.Found)
                _wanderWalk = WalkTo(point);
            else
                _wanderAt = Time.time + (result == ZPathResult.Pending ? 0.5f : 3f);
        }

        private void UpdateWalk(FirstPersonMovementModule module, Vector3 position)
        {
            if (!_planned && !FollowPlan(position, _goal))
                return;

            bool last = _corner >= _path.Count - 1;
            Vector3 next = _path.Count == 0 ? _goal : _path[Mathf.Min(_corner, _path.Count - 1)];
            Vector3 flat = new Vector3(next.x - position.x, 0f, next.z - position.z);
            float distance = flat.magnitude;
            if (distance <= ArriveDistance && Mathf.Abs(next.y - position.y) <= 2.2f)
            {
                if (!last)
                {
                    _corner++;
                    _bestDistance = float.MaxValue;
                    _progressAt = Time.time;
                    return;
                }

                bool there = Close(position, _goal);
                string point = _goalPoint;
                Cancel(there);
                if (there)
                    _owner.Arrived(this, point);
                else
                    _owner.Stuck(this, point);
                return;
            }

            if (distance < _bestDistance - 0.1f)
            {
                _bestDistance = distance;
                _progressAt = Time.time;
            }
            else if (Time.time - _progressAt > StuckSeconds)
            {
                if (!_replanned)
                {
                    Plan();
                    _replanned = true;
                    ZNavigation.Invalidate();
                    return;
                }

                bool there = last && Close(position, _goal);
                string point = _goalPoint;
                Cancel(there);
                if (there)
                    _owner.Arrived(this, point);
                else
                    _owner.Stuck(this, point);
                return;
            }

            OpenDoors(position, flat);
            MoveTowards(module, position, flat, distance);
        }

        private static bool Close(Vector3 position, Vector3 goal)
        {
            Vector3 rest = goal - position;
            return new Vector2(rest.x, rest.z).magnitude <= 1.5f && Mathf.Abs(rest.y) <= 2.2f;
        }

        private bool FollowPlan(Vector3 position, Vector3 goal)
        {
            ZPathResult result = ZNavigation.TryFindPath(position, goal, _path);
            if (result == ZPathResult.Pending && Time.time - _planSince < 10f)
            {
                _progressAt = Time.time;
                return false;
            }

            if (result != ZPathResult.Found)
                _path.Clear();
            if (_path.Count == 0 || Close(_path[_path.Count - 1], goal))
                _path.Add(goal);

            _corner = 0;
            _planned = true;
            return true;
        }

        private void OpenDoors(Vector3 position, Vector3 direction)
        {
            if (Time.time < _doorAt || ZNames.Same(Def.OpensDoors, "none"))
                return;

            _doorAt = Time.time + 0.25f;
            bool all = ZNames.Same(Def.OpensDoors, "all");
            Vector3 heading = direction.normalized;
            foreach (Door door in Door.List)
            {
                if (door == null || door.IsDestroyed || door.IsOpened || door.IsLocked || door is ElevatorDoor)
                    continue;
                Vector3 toward = door.Position - position;
                if (toward.sqrMagnitude > 6.25f || Mathf.Abs(toward.y) > 2.5f || Vector3.Dot(new Vector3(toward.x, 0f, toward.z).normalized, heading) < 0.2f)
                    continue;
                if (all || door.Permissions == DoorPermissionFlags.None)
                    door.IsOpened = true;
            }
        }

        private void UpdateFollow(FirstPersonMovementModule module, Vector3 position)
        {
            if (_followTarget == null || _followTarget.IsDestroyed || !_followTarget.IsAlive)
            {
                Cancel(false);
                return;
            }

            Vector3 target = _followTarget.Position;
            Vector3 flat = new Vector3(target.x - position.x, 0f, target.z - position.z);
            float distance = flat.magnitude;
            if (_blockedAt.HasValue && (target - _blockedAt.Value).sqrMagnitude > 4f)
                _blockedAt = null;

            if (_blockedAt.HasValue || distance <= _followDistance)
            {
                _anchor = position;
                _progressAt = Time.time;
                _followPlanAt = 0f;
                if (flat.sqrMagnitude > 0.01f)
                    module.MouseLook.LookAtDirection(flat.normalized, 0.2f);
                return;
            }

            if ((position - _anchor).sqrMagnitude > 0.09f)
            {
                _anchor = position;
                _progressAt = Time.time;
                _replanned = false;
            }
            else if (Time.time - _progressAt > StuckSeconds)
            {
                if (!_replanned)
                {
                    _replanned = true;
                    ZNavigation.Invalidate();
                    _progressAt = Time.time;
                    _followPlanAt = 0f;
                    return;
                }

                _blockedAt = target;
                _owner.Stuck(this, string.Empty);
                return;
            }

            if (Time.time >= _followPlanAt)
            {
                _followPlanAt = Time.time + 0.8f;
                ZPathResult result = ZNavigation.TryFindPath(position, target, _path);
                _followPending = result == ZPathResult.Pending;
                if (result != ZPathResult.Found)
                    _path.Clear();
                if (_followPending)
                    _followPlanAt = Time.time + 0.2f;
                _corner = 0;
            }

            if (_followPending)
            {
                _progressAt = Time.time;
                return;
            }

            while (_corner < _path.Count - 1 && new Vector2(_path[_corner].x - position.x, _path[_corner].z - position.z).magnitude <= ArriveDistance)
                _corner++;
            if (_path.Count > 0)
            {
                Vector3 next = _path[Mathf.Min(_corner, _path.Count - 1)];
                Vector3 step = new Vector3(next.x - position.x, 0f, next.z - position.z);
                OpenDoors(position, step);
                MoveTowards(module, position, step, _corner < _path.Count - 1 ? step.magnitude : Mathf.Min(step.magnitude, distance - _followDistance * 0.5f));
                return;
            }

            OpenDoors(position, flat);
            MoveTowards(module, position, flat, distance - _followDistance * 0.5f);
        }

        private void MoveTowards(FirstPersonMovementModule module, Vector3 position, Vector3 flat, float distance)
        {
            if (distance < 0.02f)
                return;

            Vector3 direction = flat.normalized;
            float speed = Mathf.Abs(module.MaxMovementSpeed);
            Vector3 ahead = position + direction * Mathf.Min(distance, Mathf.Clamp(speed * 0.3f, 0.12f, 1f));
            if (Time.time >= _groundCheckAt)
            {
                _groundCheckAt = Time.time + 0.1f;
                _climb = Climb(position, ahead);
            }

            module.Motor.ReceivedPosition = new RelativePosition(new Vector3(ahead.x, position.y + _climb, ahead.z));
            module.MouseLook.LookAtDirection(direction, 0.35f);
        }

        private static float Climb(Vector3 position, Vector3 ahead)
        {
            const float range = 3f;
            LayerMask mask = FpcStateProcessor.Mask;
            if (!Physics.Raycast(new Vector3(position.x, position.y + 0.3f, position.z), Vector3.down, out RaycastHit here, range, mask, QueryTriggerInteraction.Ignore)
                || !Physics.Raycast(new Vector3(ahead.x, position.y + 0.3f, ahead.z), Vector3.down, out RaycastHit next, range, mask, QueryTriggerInteraction.Ignore))
                return 0f;
            return Mathf.Clamp(next.point.y - here.point.y, -0.6f, 0.8f);
        }

        private void UpdatePatrol()
        {
            if (!_patrolOn || Def.Patrol.Count == 0 || Time.time < _patrolWaitUntil)
                return;

            for (int tries = 0; tries < Def.Patrol.Count; tries++)
            {
                string point = Def.Patrol[_patrolIndex % Def.Patrol.Count];
                _patrolIndex = (_patrolIndex + 1) % Def.Patrol.Count;
                if (ZPlaces.TryPoint(Project, point, out Vector3 position, out _))
                {
                    WalkTo(position, point);
                    return;
                }
            }

            _patrolOn = false;
        }

        private void UpdateLook(FirstPersonMovementModule module, Vector3 position)
        {
            Transform eye = Hub.PlayerCameraReference;
            if (_lookAt.HasValue)
            {
                Vector3 toward = _lookAt.Value - eye.position;
                if (toward.sqrMagnitude > 0.01f)
                    module.MouseLook.LookAtDirection(toward.normalized, 0.3f);
                return;
            }

            float range = Def.LookRange;
            if (range <= 0f)
                return;

            if (Time.time >= _lookCheckAt)
            {
                _lookCheckAt = Time.time + 0.25f;
                _lookPlayer = Nearest(position, range);
            }

            if (_lookPlayer == null || _lookPlayer.IsDestroyed || !_lookPlayer.IsAlive)
            {
                _lookPlayer = null;
                return;
            }

            Vector3 direction = _lookPlayer.Camera.position - eye.position;
            if (direction.sqrMagnitude > 0.01f)
                module.MouseLook.LookAtDirection(direction.normalized, 0.25f);
        }

        private static Player Nearest(Vector3 position, float range)
        {
            Player best = null;
            float bestSqr = range * range;
            foreach (Player other in Player.List)
            {
                if (other == null || other.IsDestroyed || other.IsHost || !other.IsAlive || ZPlayers.IsNpc(other) || other.HasEffect<Invisible>())
                    continue;
                float sqr = (other.Position - position).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = other;
                }
            }

            return best;
        }

        private void UpdateToy(Vector3 position)
        {
            if (Toy == null || Toy.IsDestroyed || Time.time < _toyAt)
                return;

            _toyAt = Time.time + 0.2f;
            if ((position - _toyPosition).sqrMagnitude > 0.01f)
            {
                _toyPosition = position;
                Toy.Position = position;
            }
        }

        internal void MakeToy(Action<Player> talked)
        {
            if (Def.TalkRange <= 0f || !Exists)
                return;

            Vector3 scale = Player.Scale == Vector3.zero ? Vector3.one : Player.Scale;
            Toy = InteractableToy.Create(Player.Position, Quaternion.identity, new Vector3(1.2f * scale.x, 1.05f * scale.y, 1.2f * scale.z), null, true);
            Toy.Shape = AdminToys.InvisibleInteractableToy.ColliderShape.Capsule;
            Toy.InteractionDuration = 0f;
            Toy.OnInteracted += talked;
            _toyPosition = Player.Position;
        }
    }

    public sealed class NpcFeature : ZFeature
    {
        private readonly Dictionary<Player, Npc> _byPlayer = new Dictionary<Player, Npc>();
        private readonly List<Npc> _all = new List<Npc>();
        private readonly List<Npc> _tick = new List<Npc>();

        private readonly Dictionary<(ZProject, string), Npc> _dead = new Dictionary<(ZProject, string), Npc>();
        private int _generated;

        public static NpcFeature Instance { get; private set; }

        public override int Order => 60;

        public IReadOnlyList<Npc> All => _all;

        private const string PatchId = "zamert.npcs";
        private Harmony _harmony;

        public override void Enable()
        {
            Instance = this;
            ZPlayers.NpcCheck = IsNpc;
            try
            {
                _harmony = new Harmony(PatchId);
                _harmony.Patch(AccessTools.Method(typeof(ReferenceHub), nameof(ReferenceHub.GetPlayerCount), new[] { typeof(ClientInstanceMode), typeof(ClientInstanceMode), typeof(ClientInstanceMode) }),
                    postfix: new HarmonyMethod(typeof(NpcFeature), nameof(WithoutNpcs)));
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = "NPC" }, error);
            }

            PlayerEvents.Death += OnDeath;
            PlayerEvents.Hurting += OnHurting;
            PlayerEvents.Left += OnLeft;
            PlayerEvents.Escaping += OnEscaping;
            PlayerEvents.Kicking += OnKicking;
            PlayerEvents.TriggeringTesla += OnTriggeringTesla;
            PlayerEvents.IdlingTesla += OnIdlingTesla;
            Scp096Events.AddingTarget += OnAddingTarget;
            Scp173Events.AddingObserver += OnAddingObserver;
            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.RoundEndingConditionsCheck += OnRoundEndingConditions;
            ServerEvents.RoundEnding += OnRoundEnding;
            ServerEvents.WaveRespawning += OnWaveRespawning;
            ServerEvents.CassieQueuingScpTermination += OnScpTermination;
        }

        public override void Disable()
        {
            PlayerEvents.Death -= OnDeath;
            PlayerEvents.Hurting -= OnHurting;
            PlayerEvents.Left -= OnLeft;
            PlayerEvents.Escaping -= OnEscaping;
            PlayerEvents.Kicking -= OnKicking;
            PlayerEvents.TriggeringTesla -= OnTriggeringTesla;
            PlayerEvents.IdlingTesla -= OnIdlingTesla;
            Scp096Events.AddingTarget -= OnAddingTarget;
            Scp173Events.AddingObserver -= OnAddingObserver;
            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.RoundEndingConditionsCheck -= OnRoundEndingConditions;
            ServerEvents.RoundEnding -= OnRoundEnding;
            ServerEvents.WaveRespawning -= OnWaveRespawning;
            ServerEvents.CassieQueuingScpTermination -= OnScpTermination;
            RoundOver();
            _harmony?.UnpatchAll(PatchId);
            _harmony = null;
            if (ReferenceEquals(Instance, this))
                Instance = null;
            ZPlayers.NpcCheck = null;
        }

        private static void WithoutNpcs(ClientInstanceMode allowedState, ClientInstanceMode allowedState2, ClientInstanceMode allowedState3, ref int __result)
        {
            if (Instance == null || allowedState != ClientInstanceMode.Dummy && allowedState2 != ClientInstanceMode.Dummy && allowedState3 != ClientInstanceMode.Dummy)
                return;

            foreach (Npc npc in Instance._all)
                if (npc.Exists && npc.Hub.Mode == ClientInstanceMode.Dummy)
                    __result--;
        }

        public override void Start(ZProject project)
        {
            if (!ZNextgen.MapReady || !Round.IsRoundStarted)
                return;

            ZNextgen.Later(0f, () =>
            {
                if (project.Running)
                    SpawnAtStart(project);
            });
        }

        public override void Stop(ZProject project)
        {
            foreach (Npc npc in _all.ToArray())
                if (ReferenceEquals(npc.Project, project))
                    Remove(npc);
        }

        public override void RoundOver()
        {
            foreach (Npc npc in _all.ToArray())
                Remove(npc);
            _byPlayer.Clear();
            _dead.Clear();
        }

        public override void Tick()
        {
            if (_all.Count == 0)
                return;

            _tick.Clear();
            _tick.AddRange(_all);
            foreach (Npc npc in _tick)
            {
                if (!npc.Exists)
                {
                    Forget(npc);
                    continue;
                }

                try
                {
                    npc.Update();
                }
                catch (Exception error)
                {
                    ZLog.Problem(npc.Project, npc.Place, error);
                }
            }
        }

        private void OnRoundStarted()
        {
            ZNextgen.Later(1f, () =>
            {
                foreach (ZProject project in new List<ZProject>(ZNextgen.Projects))
                    if (project.Running)
                        SpawnAtStart(project);
            });
        }

        private void SpawnAtStart(ZProject project)
        {
            foreach (ZNpcDef def in project.Bundle.Npcs)
                if (def.SpawnOnStart && !string.IsNullOrEmpty(def.Id) && FindIn(project, def.Id) == null)
                    Spawn(project, def);
        }

        public bool IsNpc(Player player) => player != null && _byPlayer.ContainsKey(player);

        public Npc Of(Player player) => player != null && _byPlayer.TryGetValue(player, out Npc npc) && npc.Exists ? npc : null;

        public Npc Find(string id, ZProject first = null)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            Npc other = null;
            foreach (Npc npc in _all)
                if (npc.Exists && ZNames.Same(npc.Id, id.Trim()))
                {
                    if (first == null || ReferenceEquals(npc.Project, first))
                        return npc;
                    other = other ?? npc;
                }

            return other;
        }

        public Npc FindIn(ZProject project, string id)
        {
            foreach (Npc npc in _all)
                if (npc.Exists && ReferenceEquals(npc.Project, project) && ZNames.Same(npc.Id, id?.Trim()))
                    return npc;
            return null;
        }

        public ZNpcDef FindDefinition(string id, ZProject first, out ZProject owner)
        {
            ZNpcDef found = null;
            owner = null;
            foreach (ZProject project in ZNextgen.Projects)
            {
                if (!project.Running)
                    continue;
                foreach (ZNpcDef def in project.Bundle.Npcs)
                    if (ZNames.Same(def.Id, id?.Trim()))
                    {
                        if (ReferenceEquals(project, first))
                        {
                            owner = project;
                            return def;
                        }

                        if (found == null)
                        {
                            found = def;
                            owner = project;
                        }
                    }
            }

            return found;
        }

        public string NewId() => "#npc" + ++_generated;

        private void Forget(Npc npc)
        {
            _all.Remove(npc);
            npc.Finish();
        }

        public void Remove(Npc npc)
        {
            if (npc == null || !_all.Remove(npc))
                return;

            npc.Finish();
            if (npc.Hub == null)
                return;

            GameObject body = npc.Hub.gameObject;
            if (npc.Ready)
                NetworkServer.Destroy(body);
            else
                ZNextgen.Later(0.1f, () =>
                {
                    if (body != null)
                        NetworkServer.Destroy(body);
                });
        }

        public Npc Spawn(ZProject project, ZNpcDef def, Vector3? at = null, Quaternion? facing = null)
        {
            if (def == null || project == null)
                return null;

            Vector3 position = at ?? Vector3.zero;
            Quaternion rotation = facing ?? Quaternion.identity;
            if (at == null && !Where(project, def, out position, out rotation))
                return null;

            string id = string.IsNullOrEmpty(def.Id) ? NewId() : def.Id;
            Remove(FindIn(project, id));

            ReferenceHub hub = DummyUtils.SpawnDummy(string.IsNullOrWhiteSpace(def.Name) ? "NPC" : def.Name);
            if (hub == null)
                return null;

            Player player = Player.Get(hub);
            Npc npc = new Npc(this, id, project, def) { Hub = hub, Player = player };
            _byPlayer[player] = npc;
            _all.Add(npc);

            try
            {
                Dress(npc, position, rotation);
            }
            catch (Exception error)
            {
                ZLog.Problem(project, npc.Place, error);
            }

            return npc;
        }

        private static bool Where(ZProject project, ZNpcDef def, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            ZPlace place = new ZPlace { Label = "NPC " + def.Id };
            if (def.Object != null && !def.Object.IsEmpty)
            {
                ZObject target = project.FindObject(def.Object);
                if (target != null)
                {
                    position = target.Position;
                    rotation = Quaternion.Euler(0f, target.Rotation.y, 0f);
                    return true;
                }

                ZLog.Problem(project, place, ZText.Pick("The object of this NPC is not in the schematic.", "Bu NPC'nin objesi schematic'te yok."));
                return false;
            }

            if (def.Point != null && ZPlaces.TryPoint(project, def.Point, out position, out rotation))
                return true;

            ZLog.Problem(project, place, ZText.Pick("This NPC has no place to appear. Give it an object or a point.", "Bu NPC'nin doğacağı yer yok. Bir obje ya da nokta ver."));
            return false;
        }

        private void Dress(Npc npc, Vector3 spot, Quaternion rotation)
        {
            ZNpcDef def = npc.Def;
            Player player = npc.Player;

            bool custom = !string.IsNullOrEmpty(def.CustomRole);
            if (custom && (ZRoles.Custom == null || !ZRoles.Custom.Knows(def.CustomRole)))
            {
                ZLog.Problem(npc.Project, npc.Place, ZText.Pick(ZText.F("There is no custom role called '{0}'.", def.CustomRole),
                    ZText.FTr("'{0}' adında bir özel rol yok.", def.CustomRole)));
                custom = false;
            }

            RoleTypeId body = !custom && ZValues.TryEnum(def.Role ?? string.Empty, typeof(RoleTypeId), out object role) ? (RoleTypeId)role : RoleTypeId.Tutorial;
            if (body == RoleTypeId.None || body == RoleTypeId.Spectator || body == RoleTypeId.Overwatch || body == RoleTypeId.Filmmaker)
                body = RoleTypeId.Tutorial;
            player.SetRole(body, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);

            if (npc.Hub.authManager.UserId == null)
                npc.Hub.authManager.UserId = "ID_Dummy";

            if (custom)
                ZRoles.Assign(player, def.CustomRole);

            player.DisableEffect<SpawnProtected>();
            if (def.Scale != null && def.Scale.X > 0f && def.Scale.Y > 0f && def.Scale.Z > 0f && player.IsAlive)
                player.Scale = new Vector3(def.Scale.X, def.Scale.Y, def.Scale.Z);
            player.Position = ZBody.StandingAt(player, spot);
            player.LookRotation = new Vector2(0f, rotation.eulerAngles.y);
            player.IsSpectatable = false;
            player.InfoArea &= ~PlayerInfoArea.Badge;
            if (def.Health > 0f)
            {
                player.MaxHealth = def.Health;
                player.Health = def.Health;
            }

            if (!string.IsNullOrWhiteSpace(def.Info))
            {
                player.CustomInfo = ZBody.Info(def.Info);
                player.InfoArea |= PlayerInfoArea.CustomInfo;
            }

            if (player.IsAlive)
            {
                foreach (string item in def.Items)
                    ZItems.Give(player, item);
                if (def.Items.Count > 0)
                    npc.Hold(def.Items[0]);
                npc.CheckReachable(player.Position);
            }

            npc.MakeToy(who => Talked(npc, who));
        }

        internal void Arrived(Npc npc, string point)
        {
            npc.Rest(point.Length > 0);
            NpcEvents.Fire(NpcArrivedEvent.Instance, npc, "point", point);
        }

        internal void Stuck(Npc npc, string point)
        {
            npc.Rest(point.Length > 0);
            NpcEvents.Fire(NpcStuckEvent.Instance, npc, "point", point);
        }

        private void Talked(Npc npc, Player who)
        {
            try
            {
                if (!npc.Exists || who == null || who.IsDestroyed || !who.IsAlive || IsNpc(who))
                    return;
                if ((who.Position - npc.Player.Position).magnitude > npc.Def.TalkRange + 0.6f)
                    return;
                NpcEvents.Fire(NpcTalkedEvent.Instance, npc, "player", who);
            }
            catch (Exception error)
            {
                ZLog.Problem(npc.Project, npc.Place, error);
            }
        }

        private void OnHurting(PlayerHurtingEventArgs e)
        {
            if (!e.IsAllowed || _all.Count == 0)
                return;
            Npc npc = Of(e.Player);
            if (npc == null)
                return;

            if (npc.Def.GodMode && !npc.Ready)
            {
                e.IsAllowed = false;
                return;
            }

            try
            {
                StandardDamageHandler handler = e.DamageHandler as StandardDamageHandler;
                float damage = handler?.Damage ?? 0f;
                ZEventInstance hurt = NpcEvents.Fire(NpcHurtEvent.Instance, npc, "player", e.Attacker, "damage", damage);
                if (!hurt.IsAllowed)
                {
                    e.IsAllowed = false;
                    return;
                }

                float changed = ZValues.ToSingle(hurt.Get("damage"));
                if (handler != null && !Mathf.Approximately(changed, damage))
                    handler.Damage = Mathf.Max(0f, changed);
            }
            catch (Exception error)
            {
                ZLog.Problem(npc.Project, npc.Place, error);
            }
        }

        private void OnDeath(PlayerDeathEventArgs e)
        {
            Npc npc = Of(e.Player);
            if (npc == null)
                return;

            ZProject project = npc.Project;
            ZNpcDef def = npc.Def;
            (ZProject, string) key = (project, npc.Id.ToLowerInvariant());
            _dead[key] = npc;
            try
            {
                NpcEvents.Fire(NpcDiedEvent.Instance, npc, "player", e.Attacker);
            }
            catch (Exception error)
            {
                ZLog.Problem(project, npc.Place, error);
            }

            ZNextgen.Later(0.3f, () => Remove(npc));
            if (def.RespawnSeconds > 0f)
                ZNextgen.Later(0.3f + def.RespawnSeconds, () =>
                {
                    if (project.Running && ZNextgen.MapReady && FindIn(project, def.Id) == null && _dead.TryGetValue(key, out Npc latest) && latest == npc)
                        Spawn(project, def);
                });
        }

        private void OnLeft(PlayerLeftEventArgs e)
        {
            Player player = e.Player;
            if (player == null || !_byPlayer.TryGetValue(player, out Npc npc))
                return;

            Forget(npc);
            ZNextgen.Later(0f, () => _byPlayer.Remove(player));
        }

        private void OnWaveRespawning(WaveRespawningEventArgs e)
        {
            if (_byPlayer.Count == 0)
                return;
            foreach (Player player in new List<Player>(e.Roles.Keys))
                if (IsNpc(player))
                    e.Roles.Remove(player);
        }

        private void OnEscaping(PlayerEscapingEventArgs e)
        {
            if (IsNpc(e.Player))
                e.IsAllowed = false;
        }

        private void OnKicking(PlayerKickingEventArgs e)
        {
            if (IsNpc(e.Player))
                e.IsAllowed = false;
        }

        private void OnTriggeringTesla(PlayerTriggeringTeslaEventArgs e)
        {
            if (IsNpc(e.Player))
                e.IsAllowed = false;
        }

        private void OnIdlingTesla(PlayerIdlingTeslaEventArgs e)
        {
            if (IsNpc(e.Player))
                e.IsAllowed = false;
        }

        private void OnAddingTarget(Scp096AddingTargetEventArgs e)
        {
            if (e.WasLooking && IsNpc(e.Target))
                e.IsAllowed = false;
        }

        private void OnAddingObserver(Scp173AddingObserverEventArgs e)
        {
            if (IsNpc(e.Target))
                e.IsAllowed = false;
        }

        private void OnScpTermination(CassieQueuingScpTerminationEventArgs e)
        {
            if (IsNpc(e.Player))
                e.IsAllowed = false;
        }

        private struct Teams
        {
            public int Facility;
            public int Rebels;
            public int Anomalies;
            public int Flamingos;

            public int Kinds
            {
                get
                {
                    int extra = RoundSummary.singleton != null ? RoundSummary.singleton.ExtraTargets : 0;
                    return (Facility > 0 ? 1 : 0) + (Rebels > 0 ? 1 : 0) + (Anomalies > 0 ? 1 : 0) + (Flamingos > 0 ? 1 : 0) + (extra > 0 ? 1 : 0);
                }
            }

            public RoundSummary.LeadingTeam Leading
            {
                get
                {
                    if (Facility > 0)
                        return RoundSummary.EscapedScientists < RoundSummary.EscapedClassD ? RoundSummary.LeadingTeam.Draw : RoundSummary.LeadingTeam.FacilityForces;
                    if (Anomalies > 0)
                        return RoundSummary.EscapedClassD > RoundSummary.SurvivingSCPs ? RoundSummary.LeadingTeam.ChaosInsurgency
                            : RoundSummary.SurvivingSCPs > RoundSummary.EscapedScientists ? RoundSummary.LeadingTeam.Anomalies : RoundSummary.LeadingTeam.Draw;
                    if (Rebels > 0)
                        return RoundSummary.EscapedClassD >= RoundSummary.EscapedScientists ? RoundSummary.LeadingTeam.ChaosInsurgency : RoundSummary.LeadingTeam.Draw;
                    return Flamingos > 0 ? RoundSummary.LeadingTeam.Flamingos : RoundSummary.LeadingTeam.Draw;
                }
            }
        }

        private Teams Count(bool withNpcs)
        {
            Teams teams = new Teams();
            foreach (Player player in Player.List)
            {
                if (player == null || player.IsDestroyed || !withNpcs && IsNpc(player))
                    continue;
                switch (player.Team)
                {
                    case Team.FoundationForces:
                    case Team.Scientists:
                        teams.Facility++;
                        break;
                    case Team.ChaosInsurgency:
                    case Team.ClassD:
                        teams.Rebels++;
                        break;
                    case Team.SCPs:
                        teams.Anomalies++;
                        break;
                    case Team.Flamingos:
                        teams.Flamingos++;
                        break;
                }
            }

            return teams;
        }

        private void OnRoundEndingConditions(RoundEndingConditionsCheckEventArgs e)
        {
            if (_byPlayer.Count == 0)
                return;

            if (e.CanEnd == (Count(true).Kinds <= 1))
                e.CanEnd = Count(false).Kinds <= 1;
        }

        private void OnRoundEnding(RoundEndingEventArgs e)
        {
            if (_byPlayer.Count == 0 || e.LeadingTeam != Count(true).Leading)
                return;
            e.LeadingTeam = Count(false).Leading;
        }
    }
}
