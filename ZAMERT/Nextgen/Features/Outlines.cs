using System;
using System.Collections.Generic;
using System.Linq;
using Effects.Outlines;
using LabApi.Features.Wrappers;
using PlayerRoles.FirstPersonControl;
using UnityEngine;

namespace ZamertNext.Features
{
    public sealed class Outlines : ZFeature
    {
        private sealed class Outline
        {
            public ZProject Project;
            public string Name;
            public Player Player;
            public Pickup Pickup;
            public List<Player> Viewers;
            public Color Color;
            public float Thickness;
            public bool ThroughWalls;
            public bool Fill;
            public float Until;
            public OutlineEffect Effect;
            public OutlineEffectController Controller;

            public bool Gone => Player != null ? Player.IsDestroyed : Pickup == null || Pickup.IsDestroyed;
        }

        private const int FirstPriority = 5000;

        private readonly List<Outline> _outlines = new List<Outline>();
        private int _next;

        public static Outlines Instance { get; private set; }

        public override int Order => 62;

        public override void Enable() => Instance = this;

        public override void Disable()
        {
            RemoveWhere(x => true);
            if (ReferenceEquals(Instance, this))
                Instance = null;
        }

        public override void RoundOver() => RemoveWhere(x => true);

        public override void Stop(ZProject project) => RemoveWhere(x => x.Project == project);

        public override void Tick()
        {
            if (_outlines.Count == 0)
                return;
            float now = Time.time;
            RemoveWhere(x => x.Gone || x.Until > 0f && x.Until <= now);
            foreach (Outline outline in _outlines)
                Attach(outline);
        }

        public void Add(ZProject project, string name, Player player, Pickup pickup, List<Player> viewers, Color color, float seconds, bool throughWalls, float thickness, bool fill)
        {
            if (project == null || !project.Running || (player == null || player.IsDestroyed) && (pickup == null || pickup.IsDestroyed))
                return;

            string key = Key(name);
            RemoveWhere(x => x.Project == project && x.Name == key && (player != null ? x.Player == player : x.Pickup == pickup));
            Outline outline = new Outline
            {
                Project = project, Name = key, Player = player, Pickup = player != null ? null : pickup, Viewers = viewers, Color = color, ThroughWalls = throughWalls, Fill = fill,
                Thickness = float.IsNaN(thickness) ? 3f : Mathf.Clamp(thickness, 0.5f, 20f), Until = seconds > 0f ? Time.time + Mathf.Min(seconds, 36000f) : 0f,
            };
            _outlines.Add(outline);
            Attach(outline);
        }

        public int Remove(ZProject project, string name, Player player, Pickup pickup)
        {
            string key = Key(name);
            return RemoveWhere(x => x.Project == project && (key.Length == 0 || x.Name == key) && (player != null ? x.Player == player : pickup != null && x.Pickup == pickup));
        }

        public bool Has(ZProject project, Player player) => _outlines.Any(x => x.Project == project && x.Player == player);

        public OutlineEffect EffectOf(Player player) => _outlines.LastOrDefault(x => x.Player == player)?.Effect;

        private void Attach(Outline outline)
        {
            OutlineEffectController controller = ControllerOf(outline);
            if (controller == null || controller == outline.Controller || controller.NetId == 0)
                return;

            int priority = FirstPriority + _next++ % 1000000;
            outline.Controller = controller;
            outline.Effect = outline.Viewers == null
                ? new OutlineEffect(priority, outline.Color, outline.Thickness, 0f, outline.ThroughWalls, outline.Fill, null)
                : new SelectionBasedOutlineEffect(priority, outline.Color, outline.Thickness, 0f, outline.ThroughWalls, outline.Fill, null,
                    outline.Viewers.Where(x => x != null && !x.IsDestroyed).Select(x => x.ReferenceHub));
            controller.AddLocalOutlineEffect(outline.Effect);
        }

        private static OutlineEffectController ControllerOf(Outline outline)
        {
            if (outline.Pickup != null)
                return outline.Pickup.Base == null ? null : outline.Pickup.Base.OutlineController;
            return outline.Player.RoleBase is IFpcRole role && role.FpcModule != null && role.FpcModule.ModuleReady && role.FpcModule.CharacterModelInstance != null
                ? role.FpcModule.CharacterModelInstance.OutlineController : null;
        }

        private int RemoveWhere(Predicate<Outline> match)
        {
            int count = 0;
            for (int i = _outlines.Count - 1; i >= 0; i--)
            {
                Outline outline = _outlines[i];
                if (!match(outline))
                    continue;
                _outlines.RemoveAt(i);
                count++;
                if (outline.Controller != null && outline.Effect != null && !outline.Gone)
                    outline.Controller.TryRemoveOutline(outline.Effect);
            }

            return count;
        }

        private static string Key(string name) => (name ?? string.Empty).Trim().ToLowerInvariant();
    }
}
