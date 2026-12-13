using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using UnityEngine;

namespace ZamertNext.Features
{
    public sealed class LobbyFeature : ZFeature
    {
        private sealed class Guest
        {
            public ZProject Project;
            public bool GodBefore;
        }

        private readonly Dictionary<Player, Guest> _guests = new Dictionary<Player, Guest>();
        private readonly HashSet<ZProject> _hiding = new HashSet<ZProject>();
        private GameObject _screen;
        private Vector3 _screenScale = Vector3.one;

        public static LobbyFeature Instance { get; private set; }

        public override int Order => 40;

        public List<Player> Guests => _guests.Keys.Where(x => x != null && !x.IsDestroyed).ToList();

        public bool IsGuest(Player player) => player != null && _guests.ContainsKey(player);

        public override void Enable()
        {
            Instance = this;
            ServerEvents.RoundStarted += OnRoundStarted;
            PlayerEvents.Left += OnLeft;
        }

        public override void Disable()
        {
            ServerEvents.RoundStarted -= OnRoundStarted;
            PlayerEvents.Left -= OnLeft;
            foreach (Player player in Guests)
                Release(player);
            _guests.Clear();
            _hiding.Clear();
            ApplyScreen();
            if (ReferenceEquals(Instance, this))
                Instance = null;
        }

        public override void Stop(ZProject project)
        {
            foreach (Player player in _guests.Where(x => ReferenceEquals(x.Value.Project, project)).Select(x => x.Key).ToList())
                Release(player);
            if (_hiding.Remove(project))
                ApplyScreen();
        }

        public override void RoundOver()
        {
            _guests.Clear();
            _hiding.Clear();
            _screen = null;
        }

        public bool Join(ZProject project, Player player, RoleTypeId role, Vector3 position, float? yaw, bool godMode)
        {
            if (Round.IsRoundStarted || player == null || player.IsDestroyed || player.IsHost || ZPlayers.IsNpc(player)
                || player.IsOverwatchEnabled || player.Role == RoleTypeId.Overwatch || player.Role == RoleTypeId.Filmmaker)
                return false;

            if (!_guests.TryGetValue(player, out Guest guest))
                _guests[player] = guest = new Guest { GodBefore = player.IsGodModeEnabled };
            guest.Project = project;

            if (player.Role != role)
                player.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            player.IsGodModeEnabled = godMode;

            Place(player, position, yaw);
            ZNextgen.Later(0.15f, () =>
            {
                if (_guests.ContainsKey(player) && !player.IsDestroyed && player.IsAlive)
                    Place(player, position, yaw);
            });
            return true;
        }

        private static void Place(Player player, Vector3 position, float? yaw)
        {
            if (!player.IsAlive)
                return;
            player.Position = ZBody.StandingAt(player, position);
            if (yaw.HasValue)
                player.LookRotation = new Vector2(0f, yaw.Value);
        }

        public void Release(Player player)
        {
            if (player == null || !_guests.TryGetValue(player, out Guest guest))
                return;

            _guests.Remove(player);
            if (player.IsDestroyed)
                return;
            player.IsGodModeEnabled = guest.GodBefore;
            if (!player.IsOverwatchEnabled && player.Role != RoleTypeId.Overwatch && player.Role != RoleTypeId.Filmmaker)
                player.SetRole(RoleTypeId.None, RoleChangeReason.RoundStart, RoleSpawnFlags.None);
        }

        public void SetScreenHidden(ZProject project, bool hidden)
        {
            if (hidden)
                _hiding.Add(project);
            else
                _hiding.Remove(project);
            ApplyScreen();
        }

        private void ApplyScreen()
        {
            if (_screen == null)
            {
                _screen = GameObject.Find("StartRound");
                if (_screen == null)
                    return;
                if (_screen.transform.localScale != Vector3.zero)
                    _screenScale = _screen.transform.localScale;
            }

            Vector3 wanted = _hiding.Count > 0 ? Vector3.zero : _screenScale;
            if (_screen.transform.localScale == wanted)
                return;

            _screen.transform.localScale = wanted;
            NetworkIdentity identity = _screen.GetComponent<NetworkIdentity>();
            if (identity == null || !NetworkServer.active)
                return;

            var send = AccessTools.Method(typeof(NetworkServer), "SendSpawnMessage", new[] { typeof(NetworkIdentity), typeof(NetworkConnection) });
            if (send == null)
                return;
            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values.ToList())
                if (connection != null && connection.isReady && connection != NetworkServer.localConnection)
                    send.Invoke(null, new object[] { identity, connection });
        }

        private void OnRoundStarted()
        {
            foreach (Player player in Guests)
                Release(player);
            _guests.Clear();
        }

        private void OnLeft(PlayerLeftEventArgs args)
        {
            if (args.Player != null)
                _guests.Remove(args.Player);
        }
    }
}
