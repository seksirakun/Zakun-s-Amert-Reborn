using System;
using System.Collections.Generic;
using CentralAuth;
using GameCore;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using UnityEngine;
using ZamertNext.Library;

namespace ZamertNext.Features
{
    public sealed class RoundControl : ZFeature
    {
        private static bool _forceEnd;
        private static RoundSummary.LeadingTeam? _winner;
        private static bool _manualEnd;
        private static bool _lobbyHeld;
        private static bool _lobbyLockBefore;
        private static float _lobbyLeft;
        private static short _lobbyShown;

        internal static readonly ZSwitch RoundLock = new ZSwitch(() => Round.IsLocked, value => Round.IsLocked = value);

        internal static readonly ZSwitch LobbyLock = new ZSwitch(() => _lobbyHeld ? _lobbyLockBefore : RoundStart.LobbyLock, value =>
        {
            if (_lobbyHeld)
                _lobbyLockBefore = value;
            else
                RoundStart.LobbyLock = value;
        });

        internal static readonly ZSwitch ManualEnd = new ZSwitch(() => _manualEnd, value => _manualEnd = value);

        internal static bool RequestEnd(RoundSummary.LeadingTeam? winner)
        {
            if (!Round.IsRoundInProgress || RoundSummary.singleton == null)
                return false;

            _forceEnd = true;
            _winner = winner;

            Round.End(true);
            return true;
        }

        internal static void SetLobbyTime(float seconds)
        {
            if (RoundStart.RoundStarted || RoundStart.singleton == null)
                return;

            if (!_lobbyHeld)
            {
                _lobbyLockBefore = RoundStart.LobbyLock;
                _lobbyHeld = true;
            }

            RoundStart.LobbyLock = true;
            _lobbyLeft = Mathf.Max(0f, seconds);
            _lobbyShown = RoundStart.singleton.Timer;
        }

        public override void Enable()
        {
            ServerEvents.RoundEndingConditionsCheck += OnConditions;
            ServerEvents.RoundEnding += OnEnding;
            ServerEvents.RoundEnded += OnEnded;
            StaticUnityMethods.OnLateUpdate += ShowCountdown;
        }

        public override void Disable()
        {
            ServerEvents.RoundEndingConditionsCheck -= OnConditions;
            ServerEvents.RoundEnding -= OnEnding;
            ServerEvents.RoundEnded -= OnEnded;
            StaticUnityMethods.OnLateUpdate -= ShowCountdown;
            Reset();
        }

        public override void Stop(ZProject project)
        {
            RoundLock.Release(project);
            LobbyLock.Release(project);
            ManualEnd.Release(project);
        }

        public override void RoundOver() => Reset();

        public override void Tick()
        {
            if (!_lobbyHeld)
                return;

            if (RoundStart.RoundStarted || RoundStart.singleton == null)
            {
                FinishLobby(false);
                return;
            }

            if (!RoundStart.LobbyLock)
            {
                _lobbyLockBefore = false;
                RoundStart.LobbyLock = true;
            }

            if (_lobbyLockBefore || ReferenceHub.GetPlayerCount(ClientInstanceMode.ReadyClient, ClientInstanceMode.Host, ClientInstanceMode.Dummy) < 2)
            {
                _lobbyShown = -2;
            }
            else
            {
                _lobbyLeft -= Time.deltaTime;
                if (_lobbyLeft <= 0f)
                {
                    FinishLobby(true);
                    return;
                }

                _lobbyShown = (short)Mathf.Min(short.MaxValue, Mathf.CeilToInt(_lobbyLeft));
            }

            ShowCountdown();
        }

        private static void ShowCountdown()
        {
            if (_lobbyHeld && RoundStart.singleton != null && !RoundStart.RoundStarted)
                RoundStart.singleton.NetworkTimer = _lobbyShown;
        }

        private static void FinishLobby(bool start)
        {
            _lobbyHeld = false;
            RoundStart.LobbyLock = _lobbyLockBefore;
            if (start)
                Round.Start();
        }

        private static void Reset()
        {
            if (_lobbyHeld)
                FinishLobby(false);
            RoundLock.Clear();
            LobbyLock.Clear();
            ManualEnd.Clear();
            _forceEnd = false;
            _winner = null;
            FacilityTools.Forget();
        }

        private static void OnConditions(RoundEndingConditionsCheckEventArgs args)
        {
            if (_forceEnd)
                args.CanEnd = true;
            else if (_manualEnd)
                args.CanEnd = false;
        }

        private static void OnEnding(RoundEndingEventArgs args)
        {
            if (_forceEnd && _winner.HasValue)
                args.LeadingTeam = _winner.Value;
        }

        private static void OnEnded(RoundEndedEventArgs args)
        {
            _forceEnd = false;
            _winner = null;
        }
    }

    internal sealed class ZSwitch
    {
        private readonly Func<bool> _get;
        private readonly Action<bool> _set;
        private readonly HashSet<ZProject> _users = new HashSet<ZProject>();
        private bool _before;

        public ZSwitch(Func<bool> get, Action<bool> set)
        {
            _get = get;
            _set = set;
        }

        public void Set(ZProject project, bool value)
        {
            if (_users.Count == 0)
            {
                if (_get() == value)
                    return;
                _before = _get();
            }

            _users.Add(project);
            _set(value);
        }

        public void Release(ZProject project)
        {
            if (_users.Remove(project) && _users.Count == 0)
                _set(_before);
        }

        public void Clear()
        {
            if (_users.Count == 0)
                return;
            _users.Clear();
            _set(_before);
        }
    }
}
