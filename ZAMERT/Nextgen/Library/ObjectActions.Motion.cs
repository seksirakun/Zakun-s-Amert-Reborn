using System;
using System.Collections.Generic;
using System.Linq;
using AdminToys;
using InventorySystem.Items.Pickups;
using LabApi.Features.Wrappers;
using Mirror;
using UnityEngine;
using ZamertNext.Features;
using LightSourceToy = AdminToys.LightSourceToy;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace ZamertNext.Library
{
    internal abstract class Motion
    {
        private float _last;
        private float _lastSent;
        private GameObject[] _parts = Array.Empty<GameObject>();

        public ZProject Project;
        public ZObject Target;

        public string Kind;

        public bool Done;

        public bool Completed;

        public bool Dead;
        public bool Ended;

        public bool Announce;

        public virtual bool AtOnce => false;

        protected virtual bool Resizes => false;

        internal void Begin()
        {
            _last = Time.time;

            _parts = Target.GameObject.GetComponentsInChildren<NetworkIdentity>(true)
                .Where(x => !x.TryGetComponent(out AdminToyBase _))
                .Select(x => x.gameObject)
                .ToArray();
            Capture();
        }

        protected virtual void Capture()
        {
        }

        internal bool Advance()
        {
            float dt = Time.time - _last;
            _last = Time.time;
            return Step(dt);
        }

        protected abstract bool Step(float dt);

        public virtual void End()
        {
        }

        protected void Push(bool final)
        {
            if (_parts.Length == 0)
                return;

            bool due = final || Time.time - _lastSent >= 0.25f;
            if (due)
                _lastSent = Time.time;
            foreach (GameObject part in _parts)
            {
                if (part == null)
                    continue;

                bool pickup = part.TryGetComponent(out ItemPickupBase _);
                if (final && pickup && Resizes)
                    Respawn(part);
                else if (pickup || ReferenceHub.TryGetHub(part, out ReferenceHub _))
                    ZObject.Of(part).Moved();
                else if (due)
                    Respawn(part);
            }
        }

        private static void Respawn(GameObject part)
        {
            if (!NetworkServer.active || !part.TryGetComponent(out NetworkIdentity identity) || identity.netId == 0)
                return;

            Transform transform = part.transform;
            Transform parent = transform.parent;
            Vector3 position = transform.localPosition;
            Quaternion rotation = transform.localRotation;
            Vector3 scale = transform.localScale;
            transform.SetParent(null, true);
            NetworkServer.UnSpawn(part);
            part.SetActive(true);
            NetworkServer.Spawn(part);
            transform.SetParent(parent, false);
            transform.localPosition = position;
            transform.localRotation = rotation;
            transform.localScale = scale;
        }
    }

    internal abstract class Tween : Motion
    {
        private float _elapsed;

        public float Seconds;
        public string Easing = "smooth";

        public override bool AtOnce => Seconds <= 0f;

        protected override bool Step(float dt)
        {
            _elapsed += dt;
            float raw = Seconds <= 0f ? 1f : Mathf.Min(1f, _elapsed / Seconds);
            Apply(raw >= 1f ? 1f : ZEasing.Apply(Easing, raw));
            Push(raw >= 1f);
            if (raw < 1f)
                return true;
            Completed = true;
            return false;
        }

        protected abstract void Apply(float eased);
    }

    internal sealed class MoveMotion : Tween
    {
        public Vector3 From;
        public Vector3 To;
        public bool Local;

        protected override void Apply(float eased)
        {
            Vector3 position = Vector3.LerpUnclamped(From, To, eased);
            if (Local)
                Target.Transform.localPosition = position;
            else
                Target.Transform.position = position;
        }
    }

    internal sealed class TurnByMotion : Tween
    {
        public Quaternion From;
        public Vector3 Degrees;
        public bool Self;

        protected override void Apply(float eased)
        {
            Quaternion turn = Quaternion.Euler(Degrees * eased);
            Target.Transform.rotation = Self ? From * turn : turn * From;
        }
    }

    internal sealed class TurnToMotion : Tween
    {
        public Quaternion From;
        public Quaternion To;
        public bool Local;

        protected override void Apply(float eased)
        {
            Quaternion rotation = Quaternion.SlerpUnclamped(From, To, eased);
            if (Local)
                Target.Transform.localRotation = rotation;
            else
                Target.Transform.rotation = rotation;
        }
    }

    internal sealed class ResizeMotion : Tween
    {
        public Vector3 From;
        public Vector3 To;

        protected override bool Resizes => true;

        protected override void Apply(float eased) => Target.Transform.localScale = Vector3.LerpUnclamped(From, To, eased);
    }

    internal sealed class PaintMotion : Tween
    {
        private Color[] _shapeColors;
        private Color[] _lightColors;

        public PrimitiveObjectToy[] Shapes;
        public LightSourceToy[] Lights;
        public Color To;

        protected override void Capture()
        {
            _shapeColors = Shapes.Select(x => x.MaterialColor).ToArray();
            _lightColors = Lights.Select(x => x.LightColor).ToArray();
        }

        protected override void Apply(float eased)
        {
            float part = Mathf.Clamp01(eased);
            for (int i = 0; i < Shapes.Length; i++)
                if (Shapes[i] != null)
                    Shapes[i].NetworkMaterialColor = Color.Lerp(_shapeColors[i], To, part);
            for (int i = 0; i < Lights.Length; i++)
                if (Lights[i] != null)
                    Lights[i].NetworkLightColor = Color.Lerp(_lightColors[i], To, part);
        }
    }

    internal sealed class LightMotion : Tween
    {
        private float[] _brightness;
        private float[] _reach;
        private Color[] _colors;

        public LightSourceToy[] Lights;
        public float? ToBrightness;
        public float? ToRange;
        public Color? ToColor;

        protected override void Capture()
        {
            _brightness = Lights.Select(ZParked.Intensity).ToArray();
            _reach = Lights.Select(x => x.LightRange).ToArray();
            _colors = Lights.Select(x => x.LightColor).ToArray();
        }

        protected override void Apply(float eased)
        {
            float part = Mathf.Clamp01(eased);
            for (int i = 0; i < Lights.Length; i++)
            {
                if (Lights[i] == null)
                    continue;
                if (ToBrightness.HasValue)
                    ZParked.SetIntensity(Lights[i], Mathf.Max(0f, Mathf.LerpUnclamped(_brightness[i], ToBrightness.Value, eased)));
                if (ToRange.HasValue)
                    Lights[i].NetworkLightRange = Mathf.Max(0f, Mathf.LerpUnclamped(_reach[i], ToRange.Value, eased));
                if (ToColor.HasValue)
                    Lights[i].NetworkLightColor = Color.Lerp(_colors[i], ToColor.Value, part);
            }
        }
    }

    internal sealed class FlickerMotion : Motion
    {
        private float _next;
        private float _elapsed;
        private float[] _brightness;

        public LightSourceToy[] Lights;
        public float Seconds;

        protected override void Capture() => _brightness = Lights.Select(ZParked.Intensity).ToArray();

        protected override bool Step(float dt)
        {
            _elapsed += dt;
            if (Seconds > 0f && _elapsed >= Seconds)
            {
                Completed = true;
                return false;
            }

            if (Time.time < _next)
                return true;
            _next = Time.time + UnityEngine.Random.Range(0.04f, 0.14f);
            for (int i = 0; i < Lights.Length; i++)
                if (Lights[i] != null)
                    ZParked.SetIntensity(Lights[i], _brightness[i] * (UnityEngine.Random.value < 0.25f ? 0f : UnityEngine.Random.Range(0.3f, 1f)));
            return true;
        }

        public override void End()
        {
            for (int i = 0; i < Lights.Length; i++)
                if (Lights[i] != null)
                    ZParked.SetIntensity(Lights[i], _brightness[i]);
        }
    }

    internal sealed class BlinkMotion : Motion
    {
        private float _next;
        private int _changes;

        public float Interval;

        public int Times;

        protected override bool Step(float dt)
        {
            if (Time.time < _next)
                return true;

            if (Times > 0 && _changes >= Times * 2)
            {
                Completed = true;
                return false;
            }

            ZVisibility.Set(Target.GameObject, _changes % 2 == 1);
            _changes++;
            _next = Time.time + Interval;
            return true;
        }

        public override void End()
        {
            if (Target.Exists)
                ZVisibility.Set(Target.GameObject, true);
        }
    }

    internal sealed class SpinMotion : Motion
    {
        public Vector3 Axis;
        public float DegreesPerSecond;
        public bool Self;

        protected override bool Step(float dt)
        {
            Target.Transform.Rotate(Axis, DegreesPerSecond * dt, Self ? Space.Self : Space.World);
            Push(false);
            return true;
        }

        public override void End()
        {
            if (Target.Exists)
                Push(true);
        }
    }

    internal sealed class TravelMotion : Motion
    {
        private int _next;
        private int _direction = 1;

        public List<object> Points;
        public float Speed;

        public string Mode;

        public bool Face;

        protected override bool Step(float dt)
        {
            Transform transform = Target.Transform;
            float budget = Speed * dt;
            for (int guard = 0; guard <= Points.Count + 1; guard++)
            {
                object point = Points[_next];
                if (!ZValues.Alive(point) || point is Player player && !player.IsAlive)
                {
                    if (!Skip())
                        return false;
                    continue;
                }

                Vector3 goal = ZValues.ToVector(point);
                Vector3 offset = goal - transform.position;
                float distance = offset.magnitude;
                if (distance > budget)
                {
                    transform.position += offset / distance * budget;
                    Turn(offset, dt);
                    Push(false);
                    return true;
                }

                budget -= distance;
                transform.position = goal;
                if (!NextPoint())
                {
                    Push(true);
                    Completed = true;
                    return false;
                }
            }

            Push(false);
            return true;
        }

        private void Turn(Vector3 direction, float dt)
        {
            if (Face && direction.sqrMagnitude > 1e-6f)
                Target.Transform.rotation = Quaternion.RotateTowards(Target.Transform.rotation, Quaternion.LookRotation(direction), 720f * dt);
        }

        private bool NextPoint()
        {
            int following = _next + _direction;
            if (following >= 0 && following < Points.Count)
            {
                _next = following;
                return true;
            }

            if (Mode == "loop")
            {
                _next = _direction > 0 ? 0 : Points.Count - 1;
                return true;
            }

            if (Mode == "pingpong" && Points.Count > 1)
            {
                _direction = -_direction;
                _next += _direction;
                return true;
            }

            return false;
        }

        private bool Skip()
        {
            Points.RemoveAt(_next);
            if (Points.Count == 0)
                return false;
            if (_direction < 0)
                _next--;
            if (_next >= 0 && _next < Points.Count)
                return true;
            if (Mode == "once")
                return false;
            if (Mode == "pingpong")
                _direction = -_direction;
            _next = _direction > 0 ? 0 : Points.Count - 1;
            return true;
        }
    }

    internal sealed class FollowMotion : Motion
    {
        private Quaternion _relative = Quaternion.identity;
        private bool _started;

        public object Leader;
        public Vector3 Offset;
        public bool TurnWith;

        public bool Turns = true;

        protected override bool Step(float dt)
        {
            if (!TryRead(out Vector3 position, out Quaternion rotation))
                return false;

            Transform transform = Target.Transform;
            if (TurnWith && Turns)
            {
                if (!_started)
                    _relative = Quaternion.Inverse(rotation) * transform.rotation;
                transform.rotation = rotation * _relative;
            }

            _started = true;
            transform.position = position + (TurnWith ? rotation * Offset : Offset);
            Push(false);
            return true;
        }

        public bool TryRead(out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            switch (Leader)
            {
                case Player player:
                    if (player.IsDestroyed || !player.IsAlive)
                        return false;
                    position = player.Position;
                    rotation = Quaternion.Euler(0f, player.LookRotation.y, 0f);
                    return true;
                case ZObject scene:
                    if (!scene.Exists)
                        return false;
                    position = scene.Position;
                    rotation = scene.Transform.rotation;
                    return true;
                default:
                    return false;
            }
        }

        public override void End()
        {
            if (Target.Exists)
                Push(true);
        }
    }

    internal sealed class LookMotion : Motion
    {
        public Player Watched;
        public bool Sideways;

        protected override bool Step(float dt)
        {
            if (Watched == null || Watched.IsDestroyed || !Watched.IsAlive)
                return false;

            Vector3 eyes = Watched.Camera != null ? Watched.Camera.position : Watched.Position;
            Vector3 direction = eyes - Target.Position;
            if (Sideways)
                direction.y = 0f;
            if (direction.sqrMagnitude > 1e-4f)
                Target.Transform.rotation = Quaternion.LookRotation(direction);
            Push(false);
            return true;
        }
    }

    public sealed class ObjectMotion : ZFeature
    {
        private static readonly List<Motion> Running = new List<Motion>();
        private static readonly List<Motion> Starting = new List<Motion>();

        internal static void Prepare(AdminToyBase toy)
        {
            if (toy.IsStatic)
                toy.NetworkIsStatic = false;
            if (toy.MovementSmoothing == 0)
                toy.NetworkMovementSmoothing = 60;
        }

        internal static void Start(Motion motion)
        {
            if (motion.Target == null || !motion.Target.Exists)
            {
                motion.Done = true;
                return;
            }

            StopWhere(motion.Target, x => x.Kind == motion.Kind);

            if (motion is FollowMotion { TurnWith: true })
                StopWhere(motion.Target, x => x.Kind == "rotation");
            else if (motion.Kind == "rotation")
                foreach (Motion other in All())
                    if (other is FollowMotion follow && follow.Target.Equals(motion.Target))
                        follow.Turns = false;

            if (motion.Target.GameObject.TryGetComponent(out AdminToyBase toy))
                Prepare(toy);
            motion.Begin();
            if (!motion.AtOnce)
            {
                Starting.Add(motion);
                return;
            }

            try
            {
                motion.Advance();
            }
            catch (Exception error)
            {
                ZLog.Problem(motion.Project, null, error);
            }

            Finish(motion, motion.Completed);
        }

        internal static ZObject LeaderOf(ZObject follower)
        {
            foreach (Motion motion in All())
                if (motion is FollowMotion follow && follow.Leader is ZObject leader && leader.Exists && follow.Target.Exists && follower.Transform.IsChildOf(follow.Target.Transform))
                    return leader;
            return null;
        }

        private static IEnumerable<Motion> All() => Running.Concat(Starting).Where(x => !x.Dead).ToArray();

        internal static void StopWhere(ZObject target, Predicate<Motion> match)
        {
            foreach (Motion motion in All())
                if (!motion.Dead && motion.Target.Equals(target) && match(motion))
                    Finish(motion, false);
        }

        internal static void StopBelow(ZObject target, Predicate<Motion> match)
        {
            foreach (Motion motion in All())
                if (!motion.Dead && motion.Target.Exists && motion.Target.Transform.IsChildOf(target.Transform) && match(motion))
                    Finish(motion, false);
        }

        private static void Finish(Motion motion, bool completed)
        {
            motion.Dead = true;
            motion.Done = true;
            if (!motion.Ended)
            {
                motion.Ended = true;
                try
                {
                    motion.End();
                }
                catch (Exception error)
                {
                    ZLog.Problem(motion.Project, null, error);
                }
            }

            if (completed && motion.Announce && motion.Target.Exists)
                ObjectMovedEvent.Instance?.Raise(motion.Target);
        }

        public override void Tick()
        {
            if (Starting.Count > 0)
            {
                Running.AddRange(Starting);
                Starting.Clear();
            }

            if (Running.Count == 0)
                return;

            for (int i = 0; i < Running.Count; i++)
            {
                Motion motion = Running[i];
                if (motion.Dead)
                    continue;
                if (!motion.Target.Exists || !motion.Project.Running)
                {
                    Finish(motion, false);
                    continue;
                }

                bool going;
                try
                {
                    going = motion.Advance();
                }
                catch (Exception error)
                {
                    ZLog.Problem(motion.Project, null, error);
                    going = false;
                }

                if (!going && !motion.Dead)
                    Finish(motion, motion.Completed);
            }

            Running.RemoveAll(x => x.Dead);
        }

        public override void Stop(ZProject project)
        {
            foreach (Motion motion in All())
                if (!motion.Dead && motion.Project == project)
                    Finish(motion, false);
        }

        public override void RoundOver()
        {
            foreach (Motion motion in All())
                if (!motion.Dead)
                    Finish(motion, false);
            Running.Clear();
            Starting.Clear();
        }
    }
}
