using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AdvancedMERTools;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items.Pickups;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Enums;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using PlayerRoles;
using ProjectMER.Features.Objects;
using UnityEngine;
using ZAMERT;
using LabBreakable = LabApi.Features.Wrappers.BreakableDoor;
using LabCheckpoint = LabApi.Features.Wrappers.CheckpointDoor;
using LabElevatorDoor = LabApi.Features.Wrappers.ElevatorDoor;
using LabScp914 = LabApi.Features.Wrappers.Scp914;
using Locker = LabApi.Features.Wrappers.Locker;
using LockerChamber = LabApi.Features.Wrappers.LockerChamber;

namespace ZamertNext.ServerTests
{
    public static class FacilityTests
    {
        private const DoorLockReason OwnLock = (DoorLockReason)0x400;

        private static string N(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static string Vec(Vector3 value) => "vec(" + N(value.x) + ", " + N(value.y) + ", " + N(value.z) + ")";

        private static bool HasOwnLock(Door door) => (door.LockReason & OwnLock) != 0;

        private static void Press(Door door, Player player) => door.Base.ServerInteract(player.ReferenceHub, 0);

        private static Room UniqueRoom(Func<Room, bool> filter)
        {
            return Room.List.Where(x => !x.IsDestroyed && filter(x)).GroupBy(x => x.Name).Where(x => x.Count() == 1).Select(x => x.First()).FirstOrDefault();
        }

        private static bool Said(string text) => ZLog.Recent.Any(x => x.Message.Contains(text));

        [ZTest("facility.doors")]
        public static IEnumerator<float> Doors(Test t)
        {
            Player player = t.Dummy("doors");
            yield return Timing.WaitForSeconds(0.5f);

            LabBreakable door = Door.List.OfType<LabBreakable>().FirstOrDefault(x => x.DoorName != DoorName.None && !x.IsDestroyed && !x.Base.IgnoreRemoteAdmin);
            if (door == null)
            {
                t.True(false, "the map has no named breakable door");
                yield break;
            }

            door.Lock(door.LockReason, false);
            door.Base.ServerRepair();

            string pick = "doorNamed(" + door.DoorName + ")";
            DoorPermissionsPolicy policy = door.Base.RequiredPermissions;

            door.IsOpened = false;
            t.Run(player, null, t.B("door.open", "Doors", pick));
            t.True(door.IsOpened, "door.open opens the door");
            t.Run(player, null, t.B("door.close", "Doors", pick));
            t.True(!door.IsOpened, "door.close closes the door");
            t.Run(player, null, t.B("door.toggle", "Doors", pick));
            t.True(door.IsOpened, "door.toggle opens a closed door");
            t.Run(player, null, t.B("door.toggle", "Doors", pick));
            t.True(!door.IsOpened, "door.toggle closes an open door");

            door.Base.RequiredPermissions = new DoorPermissionsPolicy(DoorPermissionFlags.None);
            yield return Timing.WaitForSeconds(2.5f);
            Press(door, player);
            t.True(door.IsOpened, "a player opens an unlocked door");
            yield return Timing.WaitForSeconds(2.5f);
            t.Run(player, null, t.B("door.lock", "Doors", pick));
            Press(door, player);
            t.True(door.IsOpened, "nobody closes a locked door");
            t.True(DoorLockUtils.GetMode(door.Base) == DoorLockMode.FullLock, "the lock counts as a full lock for the game");
            t.Run(player, null, t.B("door.close", "Doors", pick));
            t.True(!door.IsOpened, "but a script still moves it");
            yield return Timing.WaitForSeconds(2.5f);
            Press(door, player);
            t.True(!door.IsOpened, "nobody opens a locked door");
            t.Run(player, null, t.B("door.unlock", "Doors", pick));
            Press(door, player);
            t.True(door.IsOpened, "after unlocking it opens again");
            door.Base.RequiredPermissions = policy;

            t.Run(player, null, t.B("door.lock", "Doors", pick, "Position", "open"));
            t.True(door.IsLocked && HasOwnLock(door) && door.IsOpened, "door.lock locks it and opens it as asked");
            door.Lock(DoorLockReason.AdminCommand, true);
            t.Run(player, null, t.B("door.unlock", "Doors", pick));
            t.True(door.IsLocked && !HasOwnLock(door), "door.unlock only removes the lock of its own, " + door.LockReason);
            t.Run(player, null, t.B("door.unlock", "Doors", pick, "EveryLock", "true"));
            t.True(!door.IsLocked, "door.unlock with every lock frees the door, " + door.LockReason);

            t.Run(player, null, t.B("door.lock", "Doors", pick, "Seconds", "1", "Position", "closed"));
            t.True(door.IsLocked && !door.IsOpened, "door.lock for a while locks and closes");
            yield return Timing.WaitForSeconds(1.5f);
            t.True(!door.IsLocked, "the lock ends by itself");
            t.Run(player, null, t.B("door.lock", "Doors", pick, "Seconds", "1"));
            t.Run(player, null, t.B("door.lock", "Doors", pick));
            yield return Timing.WaitForSeconds(1.5f);
            t.True(door.IsLocked, "an older timer does not undo a newer lock");
            t.Run(player, null, t.B("door.unlock", "Doors", pick));

            ZProject timed = t.Run(player, null, t.B("door.lock", "Doors", pick, "Seconds", "30"));
            t.True(door.IsLocked, "locked for thirty seconds");
            t.Stop(timed);
            t.True(!door.IsLocked, "stopping the project releases the timed lock");

            t.Run(player, null, t.B("door.break", "Doors", pick));
            t.True(door.IsBroken, "door.break breaks a breakable door");
            t.Run(player, null, t.B("door.repair", "Doors", pick));
            t.True(!door.IsBroken, "door.repair repairs it");

            LabCheckpoint checkpoint = Door.List.OfType<LabCheckpoint>().FirstOrDefault(x => x.DoorName != DoorName.None && x.Base.SubDoors.All(s => s is IDamageableDoor));
            if (checkpoint != null)
            {
                string pickCheckpoint = "doorNamed(" + checkpoint.DoorName + ")";
                t.Run(player, null, t.B("door.break", "Doors", pickCheckpoint));
                t.True(checkpoint.IsBroken, "door.break breaks a checkpoint");
                t.Run(player, null, t.B("door.repair", "Doors", pickCheckpoint));
                t.True(!checkpoint.IsBroken, "door.repair repairs a checkpoint");
            }

            t.Run(player, null, t.B("door.keycard", "Doors", pick, "Permissions", "[ContainmentLevelThree, Checkpoints]"));
            t.Equal(DoorPermissionFlags.ContainmentLevelThree | DoorPermissionFlags.Checkpoints, door.Permissions, "door.keycard changes the permission");
            t.True(door.Base.RequiredPermissions.CheckPermissions(DoorPermissionFlags.Checkpoints), "a card with one of them is enough");
            t.True(!door.Base.RequiredPermissions.CheckPermissions(DoorPermissionFlags.ArmoryLevelOne), "a card with none of them is not");
            door.Base.RequiredPermissions = policy;
            door.IsOpened = false;

            LabElevatorDoor liftDoor = Door.List.OfType<LabElevatorDoor>().FirstOrDefault(x => !x.IsOpened && !x.IsLocked);
            if (liftDoor != null)
            {
                t.Run(player, null, t.B("door.open", "Doors", "nearestDoor(" + Vec(liftDoor.Position) + ")"));
                t.True(!liftDoor.IsOpened, "door.open leaves elevator doors to their elevator");
                t.True(Said("elevator") || Said("Asansör"), "and says why");
                ZLog.ClearProblems();
            }

            Room room = UniqueRoom(x => x.Doors.Any());
            ZProject project = t.Run(player, new[] { Test.Var("inRoom"), Test.Var("inZone"), Test.Var("all"), Test.Var("none", "bool"), Test.Var("nearest", "Door"), Test.Var("far", "Door"), Test.Var("named", "Door"), Test.Var("unnamed", "Door") },
                t.B("var.set", "Target", "inRoom", "Value", "count(doorsIn(roomNamed(" + room.Name + ")))"),
                t.B("var.set", "Target", "inZone", "Value", "count(doorsInZone(HeavyContainment))"),
                t.B("var.set", "Target", "all", "Value", "count(allDoors)"),
                t.B("var.set", "Target", "none", "Value", "count(doorsIn(null)) == 0"),
                t.B("var.set", "Target", "nearest", "Value", "nearestDoor(" + Vec(door.Position + Vector3.up * 0.3f) + ")"),
                t.B("var.set", "Target", "far", "Value", "nearestDoor(" + Vec(door.Position + Vector3.up * 400f) + ", 5)"),
                t.B("var.set", "Target", "named", "Value", "doorNamed(" + door.DoorName + ")"),
                t.B("var.set", "Target", "unnamed", "Value", "doorNamed(None)"));
            t.Equal(room.Doors.Count(), Test.Value(project, "inRoom"), "doorsIn");
            t.Equal(Door.List.Count(x => x.Zone == FacilityZone.HeavyContainment), Test.Value(project, "inZone"), "doorsInZone");
            t.Equal(Door.List.Count, Test.Value(project, "all"), "allDoors");
            t.Equal(true, Test.Value(project, "none"), "doorsIn nothing");
            t.True(Test.Value(project, "nearest") == door, "nearestDoor finds the closest door");
            t.True(Test.Value(project, "far") == null, "nearestDoor honours the distance limit");
            t.True(Test.Value(project, "named") == door, "doorNamed");
            t.True(Test.Value(project, "unnamed") == null, "doorNamed with no name");

            int before = Door.List.Count;
            Vector3 spot = player.Position + Vector3.up * 30f;
            ZProject spawner = t.Run(player, new[] { Test.Var("made", "Door") },
                Test.Store(t.B("door.spawn", "Type", "lcz", "Position", Vec(spot), "Rotation", "vec(0, 90, 0)", "Permissions", "Checkpoints", "Open", "true", "Locked", "true"), "made"));
            Door made = Test.Value(spawner, "made") as Door;
            t.True(made != null, "door.spawn gives the new door back");
            if (made != null)
            {
                t.Equal(before + 1, Door.List.Count, "one door more");
                t.True(made.IsOpened && made.IsLocked, "the new door is open and locked as asked");
                t.Equal(DoorPermissionFlags.Checkpoints, made.Permissions, "the new door needs the keycard");
                t.Near(0f, Vector3.Distance(spot, made.Position), 0.5f, "the new door stands where it was asked to");
                made.Base.RequiredPermissions = new DoorPermissionsPolicy(DoorPermissionFlags.None);
                yield return Timing.WaitForSeconds(2.5f);
                Press(made, player);
                t.True(made.IsOpened, "a player cannot close the locked new door");
                t.Stop(spawner);
                yield return Timing.WaitForSeconds(0.5f);
                t.Equal(before, Door.List.Count, "the door goes away with the project");
            }
        }

        [ZTest("facility.elevators")]
        public static IEnumerator<float> Elevators(Test t)
        {
            Player player = t.Dummy("lift");
            yield return Timing.WaitForSeconds(0.5f);

            Elevator elevator = Elevator.List.FirstOrDefault(x => x.Base != null && x.IsReady);
            if (elevator == null)
            {
                t.True(false, "the map has no elevator that is ready");
                yield break;
            }

            string pick = "elevatorNamed(" + elevator.Group + ")";
            ZProject project = t.Run(player, new[] { Test.Var("found", "Elevator"), Test.Var("count"), Test.Var("all") },
                t.B("var.set", "Target", "found", "Value", pick),
                t.B("var.set", "Target", "count", "Value", "count(elevatorsInGroup(" + elevator.Group + "))"),
                t.B("var.set", "Target", "all", "Value", "count(allElevators)"));
            t.True(Test.Value(project, "found") == elevator || Elevator.GetByGroup(elevator.Group).Contains(Test.Value(project, "found") as Elevator), "elevatorNamed");
            t.Equal(Elevator.GetByGroup(elevator.Group).Count(), Test.Value(project, "count"), "elevatorsInGroup");
            t.Equal(Elevator.List.Count, Test.Value(project, "all"), "allElevators");

            int next = elevator.NextDestinationLevel;
            t.Run(player, null, t.B("elevator.send", "Elevators", pick));
            yield return Timing.WaitForSeconds(0.3f);
            t.Equal(next, elevator.CurrentDestinationLevel, "elevator.send sets off for the other floor");

            t.True(!elevator.IsReady, "it is on its way");
            t.Run(player, null, t.B("elevator.send", "Elevators", pick));
            t.Equal(next, elevator.CurrentDestinationLevel, "a moving elevator finishes first");
            float until = Time.time + 30f;
            while (Time.time < until && elevator.CurrentDestinationLevel == next)
                yield return Timing.WaitForSeconds(0.5f);
            t.True(elevator.CurrentDestinationLevel != next, "and then goes back");

            t.Run(player, null, t.B("elevator.lock", "Elevators", pick));
            t.True((elevator.AnyDoorLockedReason & OwnLock) != 0, "elevator.lock locks the doors");
            t.Run(player, null, t.B("elevator.unlock", "Elevators", pick));
            t.True((elevator.AnyDoorLockedReason & OwnLock) == 0, "elevator.unlock opens the lock");

            t.Run(player, null, t.B("elevator.lock", "Elevators", pick, "Seconds", "1"));
            t.True((elevator.AnyDoorLockedReason & OwnLock) != 0, "locked for a while");
            yield return Timing.WaitForSeconds(1.5f);
            t.True((elevator.AnyDoorLockedReason & OwnLock) == 0, "the elevator lock ends by itself");
        }

        [ZTest("facility.lights")]
        public static IEnumerator<float> Lights(Test t)
        {
            Player player = t.Dummy("lights");
            yield return Timing.WaitForSeconds(0.5f);

            Room room = UniqueRoom(x => x.AllLightControllers.Any() && x.Doors.Any());
            if (room == null)
            {
                t.True(false, "the map has no room with lights and doors");
                yield break;
            }

            string pick = "roomNamed(" + room.Name + ")";
            List<LightsController> lights = room.AllLightControllers.ToList();

            t.Run(player, null, t.B("room.lightsoff", "Rooms", pick));
            t.True(lights.All(x => !x.LightsEnabled), "room.lightsoff turns the lights off");
            t.Run(player, null, t.B("room.lightson", "Rooms", pick));
            t.True(lights.All(x => x.LightsEnabled), "room.lightson turns them on");

            t.Run(player, null, t.B("room.lightsoff", "Rooms", pick, "Seconds", "1"));
            t.True(lights.All(x => !x.LightsEnabled), "off for a while");
            yield return Timing.WaitForSeconds(1.5f);
            t.True(lights.All(x => x.LightsEnabled), "the lights come back by themselves");

            t.Run(player, null, t.B("room.lightsoff", "Rooms", pick, "Seconds", "1"));
            t.Run(player, null, t.B("room.lightsoff", "Rooms", pick));
            yield return Timing.WaitForSeconds(1.5f);
            t.True(lights.All(x => !x.LightsEnabled), "an older timer does not turn on lights that were switched off again");
            t.Run(player, null, t.B("room.lightson", "Rooms", pick));

            t.Run(player, null, t.B("room.lightcolor", "Rooms", pick, "Color", "#FF0000"));
            t.True(lights.All(x => x.OverrideLightsColor.r > 0.9f && x.OverrideLightsColor.g < 0.1f && x.OverrideLightsColor.a > 0.5f), "room.lightcolor changes the colour");
            t.Run(player, null, t.B("room.lightnormal", "Rooms", pick));
            t.True(lights.All(x => x.OverrideLightsColor.a < 0.01f), "room.lightnormal gives the normal colour back");

            t.Run(player, null, t.B("room.flicker", "Rooms", pick, "Seconds", "1"));
            t.True(lights.All(x => !x.LightsEnabled), "room.flicker starts with the lights off");
            yield return Timing.WaitForSeconds(1.6f);
            t.True(lights.All(x => x.LightsEnabled), "room.flicker ends with the lights on");

            t.Run(player, null, t.B("room.flicker", "Rooms", pick, "Seconds", "1"));
            t.Run(player, null, t.B("room.lightsoff", "Rooms", pick));
            yield return Timing.WaitForSeconds(1.6f);
            t.True(lights.All(x => !x.LightsEnabled), "a flicker that was running does not turn the lights on again");
            t.Run(player, null, t.B("room.lightson", "Rooms", pick));

            List<Door> doors = room.Doors.ToList();
            foreach (Door door in doors.Where(x => !(x is LabElevatorDoor)))
                door.IsOpened = true;
            t.Run(player, null, t.B("room.lockdown", "Rooms", pick, "Seconds", "1"));
            t.True(doors.All(x => x.IsLocked && HasOwnLock(x) && (x is LabElevatorDoor || !x.IsOpened)), "room.lockdown closes and locks the doors");
            yield return Timing.WaitForSeconds(1.5f);
            t.True(doors.All(x => !HasOwnLock(x)), "the lockdown ends by itself");

            Vector3 inside = room.Position + Vector3.up;
            ZProject project = t.Run(player, new[] { Test.Var("zone"), Test.Var("all"), Test.Var("same", "Room"), Test.Var("here", "Room"), Test.Var("outside", "Room"), Test.Var("random", "Room"), Test.Var("several") },
                t.B("var.set", "Target", "zone", "Value", "count(roomsInZone(" + room.Zone + "))"),
                t.B("var.set", "Target", "all", "Value", "count(allRooms)"),
                t.B("var.set", "Target", "same", "Value", pick),
                t.B("var.set", "Target", "here", "Value", "roomAt(" + Vec(inside) + ")"),
                t.B("var.set", "Target", "outside", "Value", "roomAt(" + Vec(Vector3.one * 5000f) + ")"),
                t.B("var.set", "Target", "random", "Value", "randomRoom(" + room.Zone + ")"),
                t.B("var.set", "Target", "several", "Value", "count(roomsNamed(" + room.Name + "))"));
            t.Equal(Room.List.Count(x => x.Zone == room.Zone), Test.Value(project, "zone"), "roomsInZone");
            t.Equal(Room.List.Count, Test.Value(project, "all"), "allRooms");
            t.True(Test.Value(project, "same") == room, "roomNamed");
            t.True(Test.Value(project, "here") == room, "roomAt");
            t.True(Test.Value(project, "outside") == null, "roomAt far away");
            t.True(Test.Value(project, "random") is Room random && random.Zone == room.Zone, "randomRoom of a zone");
            t.Equal(1, Test.Value(project, "several"), "roomsNamed");
        }

        [ZTest("facility.lobby", Timeout = 60f)]
        public static IEnumerator<float> Lobby(Test t)
        {
            Player player = t.Dummy("lobbyOne");
            t.Dummy("lobbyTwo");
            yield return Timing.WaitForSeconds(0.5f);

            GameCore.RoundStart start = GameCore.RoundStart.singleton;
            bool lobbyLock = LabApi.Features.Wrappers.Round.IsLobbyLocked;
            LabApi.Features.Wrappers.Round.IsLobbyLocked = false;
            start.NetworkTimer = -2;
            try
            {
                t.Run(player, null, t.B("round.lobbytime", "Seconds", "100"));
                yield return Timing.WaitForSeconds(1.5f);
                t.True(start.Timer > 90 && start.Timer < 100, "round.lobbytime counts down from the seconds asked for: " + start.Timer);

                ZProject locked = t.Run(player, null, t.B("round.lobbylock", "Locked", "true"));
                yield return Timing.WaitForSeconds(1.2f);
                t.Equal((short)-2, start.Timer, "a locked lobby waits");
                t.Stop(locked);
                yield return Timing.WaitForSeconds(1.2f);
                t.True(start.Timer > 90 && start.Timer < 100, "and counts on once the lock is gone: " + start.Timer);

                t.Run(player, null, t.B("round.lobbytime", "Seconds", "1"));
                yield return Timing.WaitForSeconds(2f);
                t.True(LabApi.Features.Wrappers.Round.IsRoundStarted, "the round starts when the countdown ends");
                t.True(!LabApi.Features.Wrappers.Round.IsLobbyLocked, "and the lobby lock is as it was before");
            }
            finally
            {
                start.NetworkTimer = -1;
                LabApi.Features.Wrappers.Round.IsLobbyLocked = lobbyLock;
            }
        }

        [ZTest("facility.round")]
        public static IEnumerator<float> Round(Test t)
        {
            Player player = t.Dummy("round");
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = t.Run(player, new[] { Test.Var("clock"), Test.Var("number") },
                t.B("var.set", "Target", "clock", "Value", "roundTime"),
                t.B("var.set", "Target", "number", "Value", "roundNumber"));
            t.True(ZValues.ToNumber(Test.Value(project, "clock")) > 0d, "roundTime counts seconds in a running round");
            t.True(ZValues.ToNumber(Test.Value(project, "number")) >= 1d, "roundNumber starts at 1");

            bool wasLocked = LabApi.Features.Wrappers.Round.IsLocked;
            LabApi.Features.Wrappers.Round.IsLocked = false;
            ZProject switches = t.Run(player, null, t.B("round.lock"), t.B("round.manualend"), t.B("round.lobbylock"));
            t.True(LabApi.Features.Wrappers.Round.IsLocked, "round.lock locks");
            t.True(LabApi.Features.Wrappers.Round.IsLobbyLocked, "round.lobbylock locks the lobby");
            t.True(!CanEnd(true), "round.manualend stops the normal end");
            t.True(!CanEnd(false), "and keeps a round going that would not end anyway");
            t.Stop(switches);
            t.True(!LabApi.Features.Wrappers.Round.IsLocked, "the round lock goes away with the project");
            t.True(!LabApi.Features.Wrappers.Round.IsLobbyLocked, "so does the lobby lock");
            t.True(CanEnd(true), "and the normal end works again");

            t.Run(player, null, t.B("round.manualend", "Manual", "true"), t.B("round.manualend", "Manual", "false"));
            t.True(CanEnd(true), "turned off it leaves the game's decision alone");

            LabApi.Features.Wrappers.Round.IsLocked = true;
            ZProject same = t.Run(player, null, t.B("round.lock", "Locked", "true"));
            t.Stop(same);
            t.True(LabApi.Features.Wrappers.Round.IsLocked, "an outside lock stays");
            ZProject unlock = t.Run(player, null, t.B("round.lock", "Locked", "false"));
            t.True(!LabApi.Features.Wrappers.Round.IsLocked, "round.lock unlocks");
            t.Stop(unlock);
            t.True(LabApi.Features.Wrappers.Round.IsLocked, "and the outside lock comes back when that project goes");
            LabApi.Features.Wrappers.Round.IsLocked = wasLocked;

            bool lobbyLock = LabApi.Features.Wrappers.Round.IsLobbyLocked;
            t.Run(player, null, t.B("round.start"), t.B("round.lobbytime", "Seconds", "5"));
            t.True(LabApi.Features.Wrappers.Round.IsRoundStarted && LabApi.Features.Wrappers.Round.IsLobbyLocked == lobbyLock, "start and lobby time do nothing in a running round");

            t.Run(player, null, t.B("round.manualend", "Manual", "true"));
            t.Run(player, null, t.B("round.end", "Winner", "chaos"));
            t.True(CanEnd(false), "round.end ends the round even while only scripts may");
            RoundEndingEventArgs ending = new RoundEndingEventArgs(RoundSummary.LeadingTeam.Draw);
            ServerEvents.OnRoundEnding(ending);
            t.Equal(RoundSummary.LeadingTeam.ChaosInsurgency, ending.LeadingTeam, "round.end names the winner");
            ServerEvents.OnRoundEnded(new RoundEndedEventArgs(RoundSummary.LeadingTeam.ChaosInsurgency));
            RoundSummary.singleton.IsRoundEnded = false;
            t.True(!CanEnd(false), "after the end the request is forgotten");
            t.Run(player, null, t.B("round.manualend", "Manual", "false"));
            t.True(LabApi.Features.Wrappers.Round.IsRoundInProgress, "the test round goes on");
        }

        private static bool CanEnd(bool gameSays)
        {
            RoundEndingConditionsCheckEventArgs args = new RoundEndingConditionsCheckEventArgs(gameSays);
            ServerEvents.OnRoundEndingConditionsCheck(args);
            return args.CanEnd;
        }

        [ZTest("facility.roundevents", Timeout = 30f)]
        public static IEnumerator<float> RoundEvents(Test t)
        {
            float now = (float)LabApi.Features.Wrappers.Round.Duration.TotalSeconds;
            ZBundle bundle = new ZBundle { Kind = ZBundle.PackageKind };
            bundle.Variables.Add(Test.Var("fired"));
            bundle.Variables.Add(Test.Var("heardTime"));
            bundle.Variables.Add(Test.Var("up"));
            bundle.Variables.Add(Test.Var("down"));
            bundle.Variables.Add(Test.Var("seen"));
            ZScriptDef script = new ZScriptDef { Id = "s1", Name = "round events" };
            ZTriggerDef timeTrigger = t.Trigger("Round.TimeReached", t.B("var.add", "Target", "fired"), t.B("var.set", "Target", "heardTime", "Value", "elapsed"));
            timeTrigger.Args["Seconds"] = new ZArg(N(now + 1f));
            ZTriggerDef pastTrigger = t.Trigger("Round.TimeReached", t.B("var.add", "Target", "fired", "Amount", "100"));
            pastTrigger.Args["Seconds"] = new ZArg("0");
            int players = ZPlayers.All().Count;
            ZTriggerDef upTrigger = t.Trigger("Round.PlayersReached", t.B("var.add", "Target", "up"), t.B("var.set", "Target", "seen", "Value", "count"));
            upTrigger.Args["Count"] = new ZArg((players + 1).ToString(CultureInfo.InvariantCulture));
            upTrigger.Args["Direction"] = new ZArg("up");
            ZTriggerDef downTrigger = t.Trigger("Round.PlayersReached", t.B("var.add", "Target", "down"));
            downTrigger.Args["Count"] = new ZArg(players.ToString(CultureInfo.InvariantCulture));
            downTrigger.Args["Direction"] = new ZArg("down");
            script.Triggers.AddRange(new[] { timeTrigger, pastTrigger, upTrigger, downTrigger });
            bundle.Scripts.Add(script);
            ZProject project = t.Start(bundle);

            yield return Timing.WaitForSeconds(2.2f);
            t.Equal(1d, Test.Value(project, "fired"), "Round.TimeReached fires once, and not for a time that had passed already");
            t.True(ZValues.ToNumber(Test.Value(project, "heardTime")) >= now + 1d, "the time is told");
            yield return Timing.WaitForSeconds(1f);
            t.Equal(1d, Test.Value(project, "fired"), "and does not fire again");

            Player extra = t.Dummy("extra");
            yield return Timing.WaitForSeconds(0.8f);
            t.Equal(1d, Test.Value(project, "up"), "Round.PlayersReached fires when the number goes up to it");
            t.Equal((double)(players + 1), Test.Value(project, "seen"), "the number is told");
            t.Equal(0d, Test.Value(project, "down"), "going up does not fire the other direction");
            UnityEngine.Object.Destroy(extra.GameObject);
            yield return Timing.WaitForSeconds(1f);
            t.Equal(1d, Test.Value(project, "down"), "Round.PlayersReached fires when the number goes down to it");
            t.Equal(1d, Test.Value(project, "up"), "and does not repeat the other one");
        }

        private static void ResetWarhead()
        {
            if (!Warhead.Exists)
                return;

            Warhead.BaseController.InstantPrepare();
            Warhead.IsLocked = false;
            foreach (Elevator elevator in Elevator.List)
                elevator.Base.ServerLockAllDoors(DoorLockReason.Warhead, false);
            foreach (Door door in Door.List)
                door.Lock(DoorLockReason.Warhead, false);
            Warhead.OpenBlastDoors();
        }

        [ZTest("facility.warhead", Timeout = 90f)]
        public static IEnumerator<float> WarheadBlocks(Test t)
        {
            Player player = t.Dummy("warhead");
            yield return Timing.WaitForSeconds(0.5f);
            if (!Warhead.Exists)
            {
                t.True(false, "the map has no warhead");
                yield break;
            }

            ResetWarhead();
            bool lever = Warhead.LeverStatus;
            t.Run(player, null, t.B("warhead.lever", "On", "false"));
            t.True(!Warhead.LeverStatus, "warhead.lever puts the lever down");
            t.Run(player, null, t.B("warhead.lever", "On", "true"));
            t.True(Warhead.LeverStatus, "warhead.lever puts the lever up");
            Warhead.LeverStatus = lever;

            t.Run(player, null, t.B("warhead.lock", "Locked", "true"), t.B("warhead.start"));
            t.True(Warhead.IsLocked && !Warhead.IsDetonationInProgress, "warhead.lock keeps the warhead from starting");
            t.Run(player, null, t.B("warhead.lock", "Locked", "false"));
            t.True(!Warhead.IsLocked, "warhead.lock unlocks");

            int starts = 0;
            LabApi.Events.LabEventHandler<WarheadStartingEventArgs> count = x => starts++;
            WarheadEvents.Starting += count;
            ZProject project = t.Run(player, new[] { Test.Var("left") }, t.B("warhead.start", "Seconds", "60"), t.B("var.set", "Target", "left", "Value", "warheadSeconds"));
            WarheadEvents.Starting -= count;
            t.True(Warhead.IsDetonationInProgress, "warhead.start starts the countdown");
            t.Near(60f, Warhead.DetonationTime, 3f, "with the seconds asked for");
            t.Near(60f, (float)ZValues.ToNumber(Test.Value(project, "left")), 3f, "warheadSeconds tells the time left");
            t.Equal(1, starts, "setting the time does not start it twice");

            t.Run(player, null, t.B("warhead.stop"));
            t.True(!Warhead.IsDetonationInProgress, "warhead.stop stops it");
            ZProject idle = t.Run(player, new[] { Test.Var("left") }, t.B("var.set", "Target", "left", "Value", "warheadSeconds"));
            t.Equal(0d, Test.Value(idle, "left"), "warheadSeconds is 0 when nothing counts");

            t.Run(player, null, t.B("warhead.start", "Seconds", "6"));
            t.Run(player, null, t.B("warhead.stop"));
            t.True(Warhead.IsDetonationInProgress, "the game does not let it stop in the last ten seconds");
            t.Run(player, null, t.B("warhead.stop", "EvenAtTheEnd", "true"));
            t.True(!Warhead.IsDetonationInProgress, "warhead.stop at the end works when asked to");

            t.Run(player, null, t.B("warhead.start", "Seconds", "60"), t.B("warhead.lock", "Locked", "true"), t.B("warhead.stop"));
            t.True(Warhead.IsDetonationInProgress, "a locked warhead is not stopped");
            t.Run(player, null, t.B("warhead.stop", "EvenAtTheEnd", "true"));
            t.True(!Warhead.IsDetonationInProgress && Warhead.IsLocked, "unless asked to, and it stays locked");
            Warhead.IsLocked = false;

            t.Run(player, null, t.B("warhead.blastclose"));
            t.True(Warhead.BlastDoors.Count == 0 || Warhead.BlastDoors.All(x => !x.IsOpen), "warhead.blastclose closes the blast doors");
            t.Run(player, null, t.B("warhead.blastopen"));
            t.True(Warhead.BlastDoors.All(x => x.IsOpen), "warhead.blastopen opens them");
            t.Run(player, null, t.B("warhead.shake"));

            LightContainmentZoneDecontamination.DecontaminationController.DecontaminationStatus status = Decontamination.Status;
            float offset = Decontamination.Offset;
            t.Run(player, null, t.B("decontamination.stop"));
            t.Equal(LightContainmentZoneDecontamination.DecontaminationController.DecontaminationStatus.Disabled, Decontamination.Status, "decontamination.stop");
            t.Run(player, null, t.B("decontamination.allow"));
            t.Equal(LightContainmentZoneDecontamination.DecontaminationController.DecontaminationStatus.None, Decontamination.Status, "decontamination.allow");
            t.Run(player, null, t.B("decontamination.delay", "Seconds", "90"));
            t.Near(offset - 90f, Decontamination.Offset, 0.5f, "decontamination.delay moves the schedule");
            t.Run(player, null, t.B("decontamination.delay", "Seconds", "-90"));
            t.Near(offset, Decontamination.Offset, 0.5f, "a negative delay brings it back");
            int decontaminations = 0;
            LabApi.Events.LabEventHandler<LczDecontaminationStartingEventArgs> decontaminating = x => decontaminations++;
            ServerEvents.LczDecontaminationStarting += decontaminating;
            t.Run(player, null, t.B("decontamination.start"), t.B("decontamination.start"));
            ServerEvents.LczDecontaminationStarting -= decontaminating;
            t.Equal(LightContainmentZoneDecontamination.DecontaminationController.DecontaminationStatus.Forced, Decontamination.Status, "decontamination.start");
            t.True(decontaminations <= 1, "a second start does not begin it again");
            Decontamination.Status = status;
            ResetWarhead();
        }

        private static List<Cassie.CassieAnnouncement> Queue()
        {
            List<Cassie.CassieAnnouncement> queue = Cassie.CassieAnnouncementDispatcher.AllAnnouncementsPreview.ToList();
            if (Cassie.CassieAnnouncementDispatcher.CurrentAnnouncement != null)
                queue.Add(Cassie.CassieAnnouncementDispatcher.CurrentAnnouncement);
            return queue;
        }

        [ZTest("facility.cassie", Timeout = 90f)]
        public static IEnumerator<float> CassieSpeaking(Test t)
        {
            Player player = t.Dummy("cassie");
            Player scp = t.Dummy("scp", RoleTypeId.Scp173);
            yield return Timing.WaitForSeconds(0.5f);

            string word = Announcer.CollectionNames.FirstOrDefault(x => Announcer.CalculateDuration(x, new Cassie.CassiePlaybackModifiers()) > 0.2d);
            if (word == null)
            {
                t.True(false, "CASSIE has no words");
                yield break;
            }

            float length = (float)Announcer.CalculateDuration(word, new Cassie.CassiePlaybackModifiers());
            List<CassieQueuingScpTerminationEventArgs> terminations = new List<CassieQueuingScpTerminationEventArgs>();
            LabApi.Events.LabEventHandler<CassieQueuingScpTerminationEventArgs> listen = x => terminations.Add(x);
            ServerEvents.CassieQueuingScpTermination += listen;
            Announcer.Clear();
            try
            {
                ZProject project = t.Run(player, new[] { Test.Var("seconds"), Test.Var("none") },
                    t.B("var.set", "Target", "seconds", "Value", "cassieSeconds(\"" + word + "\")"),
                    t.B("var.set", "Target", "none", "Value", "cassieSeconds(\"\")"));
                t.Near(length, (float)ZValues.ToNumber(Test.Value(project, "seconds")), 0.05f, "cassieSeconds");
                t.Equal(0d, Test.Value(project, "none"), "cassieSeconds of nothing");

                t.Run(player, null, t.B("cassie.say", "Text", word, "Noise", "false"));
                Cassie.CassieAnnouncement said = Queue().FirstOrDefault(x => x.Payload.Content != null && x.Payload.Content.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
                t.True(said != null, "cassie.say queues the words");
                t.True(said != null && !said.Payload.PlayBackground, "without background noise");
                t.True(said != null && said.Payload.SubtitleSource == Cassie.CassieTtsPayload.SubtitleMode.Automatic, "with subtitles made from the words");
                Announcer.Clear();

                t.Run(player, null, t.B("cassie.say", "Text", word, "Subtitle", "hello"));
                said = Queue().FirstOrDefault();
                t.True(said != null && said.Payload.PlayBackground && said.Payload.SubtitleSource == Cassie.CassieTtsPayload.SubtitleMode.Custom, "a subtitle of its own, with the noise");
                t.Run(player, null, t.B("cassie.stop"));
                yield return Timing.WaitForSeconds(0.3f);
                t.True(!Announcer.IsSpeaking, "cassie.stop silences it");

                ZProject waiting = t.Run(player, new[] { Test.Var("after", "bool") },
                    t.B("cassie.say", "Text", word, "Noise", "false", "Wait", "true"),
                    t.B("var.set", "Target", "after", "Value", "true"));
                t.Equal(false, Test.Value(waiting, "after"), "cassie.say can wait until it has been said");
                float until = Time.time + length + 6f;
                while (Time.time < until && !(bool)Test.Value(waiting, "after"))
                    yield return Timing.WaitForSeconds(0.2f);
                t.Equal(true, Test.Value(waiting, "after"), "and then goes on");

                ZProject cut = t.Run(player, new[] { Test.Var("after", "bool") },
                    t.B("cassie.say", "Text", word, "Wait", "true"),
                    t.B("var.set", "Target", "after", "Value", "true"));
                t.Run(player, null, t.B("cassie.stop"));
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal(true, Test.Value(cut, "after"), "stopping CASSIE ends the wait");

                t.Run(player, null, t.B("cassie.say", "Text", "{player.Nickname}x"));
                t.Run(scp, null, t.B("cassie.scpdeath", "Scp", "player"));
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal(1, terminations.Count(x => x.Player == scp), "cassie.scpdeath queues the announcement for an SCP");
                t.Run(player, null, t.B("cassie.scpdeath", "Scp", "player", "Cause", "warhead"));
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal(1, terminations.Count, "and nothing for a human");
                t.Run(scp, null, t.B("cassie.scpdeath", "Scp", "player", "Cause", "own", "Words", "TEST WORDS"));
                t.True(terminations.Count == 2 && terminations[1].Announcement.Contains("TEST WORDS"), "with words of its own");
                t.Run(scp, null, t.B("cassie.stop"));
            }
            finally
            {
                ServerEvents.CassieQueuingScpTermination -= listen;
                Announcer.Clear();
            }
        }

        private static void Empty(Locker locker)
        {
            foreach (LockerChamber chamber in locker.Chambers)
            {
                foreach (ItemPickupBase item in chamber.Base.Content)
                    if (item != null)
                        item.DestroySelf();
                chamber.Base.Content.Clear();
                chamber.Base.ToBeSpawned.Clear();
            }
        }

        private static List<ItemPickupBase> Items(Locker locker) => locker.Chambers.SelectMany(x => x.Base.Content).ToList();

        [ZTest("facility.machines", Timeout = 90f)]
        public static IEnumerator<float> Machines(Test t)
        {
            Player player = t.Dummy("machines");
            yield return Timing.WaitForSeconds(0.5f);

            if (global::Scp914.Scp914Controller.Singleton != null)
            {
                float ready = Time.time + 30f;
                while (LabScp914.SequenceCooldown > 0f && Time.time < ready)
                    yield return Timing.WaitForSeconds(0.5f);

                var knob = LabScp914.KnobSetting;
                t.Run(player, null, t.B("scp914.knob", "Setting", "VeryFine"));
                t.Equal(global::Scp914.Scp914KnobSetting.VeryFine, LabScp914.KnobSetting, "scp914.knob turns the knob");
                t.Run(player, null, t.B("scp914.knob", "Setting", "Rough"));
                t.Equal(global::Scp914.Scp914KnobSetting.Rough, LabScp914.KnobSetting, "scp914.knob turns it back");
                LabScp914.KnobSetting = knob;
                t.Run(player, null, t.B("scp914.start"));
                t.True(LabScp914.IsUpgrading, "scp914.start turns SCP-914 on");
            }
            else
            {
                t.True(false, "the map has no SCP-914");
            }

            Tesla gate = Tesla.List.FirstOrDefault(x => x.Base != null);
            if (gate != null)
            {
                string pickGate = "teslasIn(roomAt(" + Vec(gate.Position) + "))";
                t.Run(player, null, t.B("tesla.off", "Gates", pickGate, "Seconds", "5"));
                t.Near(5f, gate.InactiveTime, 0.5f, "tesla.off for a while");
                t.Run(player, null, t.B("tesla.on", "Gates", pickGate));
                t.Equal(0f, gate.InactiveTime, "tesla.on");
                t.Run(player, null, t.B("tesla.off"));
                t.True(Tesla.List.All(x => x.InactiveTime > 1000f), "tesla.off without gates switches them all off");
                t.Run(player, null, t.B("tesla.on"));
                t.True(Tesla.List.All(x => x.InactiveTime == 0f), "tesla.on without gates switches them all on");
                t.Run(player, null, t.B("tesla.trigger", "Gates", pickGate));
                t.True(gate.Base.InProgress, "tesla.trigger shocks");
                ZProject count = t.Run(player, new[] { Test.Var("all"), Test.Var("here") }, t.B("var.set", "Target", "all", "Value", "count(allTeslas)"), t.B("var.set", "Target", "here", "Value", "count(" + pickGate + ")"));
                t.Equal(Tesla.List.Count, Test.Value(count, "all"), "allTeslas");
                t.True(ZValues.ToNumber(Test.Value(count, "here")) >= 1d, "teslasIn");
            }
            else
            {
                t.True(false, "the map has no tesla gate");
            }

            Generator generator = Generator.List.FirstOrDefault(x => x.Base != null && !x.Engaged && x.Room != null);
            if (generator != null)
            {
                string pickGenerator = "generatorsIn(roomNamed(" + generator.Room.Name + "))";
                if (Room.List.Count(x => x.Name == generator.Room.Name) > 1)
                    pickGenerator = "allGenerators";
                bool open = generator.IsOpen;
                bool unlocked = generator.IsUnlocked;
                t.Run(player, null, t.B("generator.open", "Generators", pickGenerator, "Open", "true"));
                t.True(generator.IsOpen, "generator.open opens the cover");
                t.Run(player, null, t.B("generator.open", "Generators", pickGenerator, "Open", "false"));
                t.True(!generator.IsOpen, "generator.open closes it");
                t.Run(player, null, t.B("generator.unlock", "Generators", pickGenerator, "Unlocked", "true"));
                t.True(generator.IsUnlocked, "generator.unlock unlocks");
                t.Run(player, null, t.B("generator.unlock", "Generators", pickGenerator, "Unlocked", "false"));
                t.True(!generator.IsUnlocked, "generator.unlock locks");
                t.Run(player, null, t.B("generator.seconds", "Generators", pickGenerator, "Seconds", "33"));
                yield return Timing.WaitForSeconds(0.3f);
                t.Near(33f, generator.RemainingTime, 1f, "generator.seconds");
                int activated = 0;
                LabApi.Events.LabEventHandler<GeneratorActivatedEventArgs> count = x => activated++;
                ServerEvents.GeneratorActivated += count;
                t.Run(player, null, t.B("generator.activate", "Generators", pickGenerator));
                ServerEvents.GeneratorActivated -= count;
                t.True(generator.Engaged, "generator.activate switches it on");
                t.True(activated >= 1, "and tells the others");
                t.Run(player, null, t.B("generator.activate", "Generators", pickGenerator, "Active", "false"));
                t.True(!generator.Engaged, "generator.activate switches it off");
                generator.IsOpen = open;
                generator.IsUnlocked = unlocked;
                ZProject all = t.Run(player, new[] { Test.Var("all") }, t.B("var.set", "Target", "all", "Value", "count(allGenerators)"));
                t.Equal(Generator.List.Count, Test.Value(all, "all"), "allGenerators");
            }
            else
            {
                t.True(false, "the map has no generator that is off");
            }

            Locker locker = Locker.List.FirstOrDefault(x => x.Base != null && x.Room != null && x.Chambers.Count > 0 && x.Loot.Length > 0 && Room.TryGetRoomAtPosition(x.Position, out Room at) && at == x.Room);
            if (locker != null)
            {
                string pickLocker = "lockersIn(roomAt(" + Vec(locker.Position) + "))";
                t.Run(player, null, t.B("locker.open", "Lockers", pickLocker, "Open", "true"));
                t.True(locker.Chambers.All(x => x.IsOpen), "locker.open opens every drawer");
                t.Run(player, null, t.B("locker.open", "Lockers", pickLocker, "Open", "false"));
                t.True(locker.Chambers.All(x => !x.IsOpen), "locker.open closes them");
                ZProject all = t.Run(player, new[] { Test.Var("all"), Test.Var("here") }, t.B("var.set", "Target", "all", "Value", "count(allLockers)"), t.B("var.set", "Target", "here", "Value", "count(" + pickLocker + ")"));
                t.Equal(Locker.List.Count, Test.Value(all, "all"), "allLockers");
                t.True(ZValues.ToNumber(Test.Value(all, "here")) >= 1d, "lockersIn");
            }
            else
            {
                t.True(false, "the map has no locker with loot");
            }

            Locker stocked = Locker.List.FirstOrDefault(x => x.Base != null && !(x.Base is MapGeneration.Distributors.ExperimentalWeaponLocker)
                && x.Loot.Length > 0 && x.Chambers.Any(c => c.AcceptableItems.Length == 0 || c.AcceptableItems.Any(a => x.Loot.Any(l => l.TargetItem == a))));
            if (stocked != null)
            {
                int[] uses = stocked.Loot.Select(x => x.RemainingUses).ToArray();
                foreach (var loot in stocked.Loot)
                    loot.RemainingUses = 0;
                Empty(stocked);
                stocked.OpenAllChambers();
                t.Run(player, null, t.B("locker.fill", "Lockers", "allLockers"));
                t.True(Items(stocked).Count > 0, "locker.fill puts items into empty drawers, also when the loot was used up");
                t.True(Items(stocked).All(x => x.netId != 0 && !x.Info.Locked), "in an open drawer they can be taken at once");
                t.True(stocked.Loot.All(x => x.RemainingUses == 0), "and the loot of the locker is not changed");

                LockerChamber taken = stocked.Chambers.First(x => x.Base.Content.Count > 0);
                foreach (ItemPickupBase item in taken.Base.Content)
                    item.DestroySelf();
                yield return Timing.WaitForSeconds(0.2f);
                t.Run(player, null, t.B("locker.fill", "Lockers", "allLockers"));
                t.True(taken.Base.Content.Count > 0 && taken.Base.Content.All(x => x != null), "a drawer whose items were taken is filled again");

                Empty(stocked);
                stocked.CloseAllChambers();
                t.Run(player, null, t.B("locker.fill", "Lockers", "allLockers"));
                t.True(Items(stocked).Count > 0 && Items(stocked).All(x => x.Info.Locked), "a closed drawer is filled but stays shut");
                stocked.OpenAllChambers();
                t.True(Items(stocked).All(x => x.netId != 0 && !x.Info.Locked), "and its items can be taken once it is opened");
                stocked.CloseAllChambers();
                for (int i = 0; i < uses.Length; i++)
                    stocked.Loot[i].RemainingUses = uses[i];
            }
            else
            {
                t.True(false, "the map has no locker that can be filled");
            }

            Workstation workstation = Workstation.List.FirstOrDefault(x => x.BaseController != null && x.Room != null);
            if (workstation != null)
            {
                var status = workstation.Status;
                t.Run(player, null, t.B("workstation.power", "Workstations", "allWorkstations", "On", "false"));
                t.Equal(InventorySystem.Items.Firearms.Attachments.WorkstationController.WorkstationStatus.Offline, workstation.Status, "workstation.power switches off");
                t.Run(player, null, t.B("workstation.power", "Workstations", "workstationsIn(roomNamed(" + workstation.Room.Name + "))", "On", "true"));
                if (Room.List.Count(x => x.Name == workstation.Room.Name) > 1)
                    t.Run(player, null, t.B("workstation.power", "Workstations", "allWorkstations", "On", "true"));
                t.Equal(InventorySystem.Items.Firearms.Attachments.WorkstationController.WorkstationStatus.Online, workstation.Status, "workstation.power switches on");
                workstation.Status = status;
            }
            else
            {
                t.True(false, "the map has no workstation");
            }
        }

        private sealed class ProbeNoise : GroovyNoise
        {
            public int Fired;

            protected override void Start()
            {
            }

            protected override void Update()
            {
            }

            public override void Fire() => Fired++;
        }

        private static SchematicObject MakeSchematic(string name, List<GameObject> made)
        {
            GameObject host = new GameObject("facility-" + name);
            made.Add(host);
            SchematicObject schematic = host.AddComponent<SchematicObject>();
            typeof(SchematicObject).GetProperty("Name").GetSetMethod(true).Invoke(schematic, new object[] { name });
            ZAMERTPlugin plugin = ZAMERTPlugin.Singleton;
            plugin.ZAMERTGroup[schematic] = new Dictionary<string, List<ZAMERTInteractable>>();
            plugin.CodeClassPair[schematic] = new Dictionary<int, ZAMERTInteractable>();
            plugin.FunctionExecutors[schematic] = new Dictionary<string, FunctionExecutor>();
            return schematic;
        }

        private static GameObject Child(Component parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform);
            return child;
        }

        private static T Attach<T>(GameObject host, SchematicObject schematic, ZAMERTDTO data, int code, string group) where T : ZAMERTInteractable
        {
            T component = host.AddComponent<T>();
            component.Base = data;
            component.Active = true;
            component.OSchematic = schematic;
            data.Code = code;
            data.ScriptGroup = group;
            ZAMERTPlugin plugin = ZAMERTPlugin.Singleton;
            plugin.CodeClassPair[schematic][code] = component;
            if (!string.IsNullOrEmpty(group))
            {
                if (!plugin.ZAMERTGroup[schematic].TryGetValue(group, out List<ZAMERTInteractable> list))
                    plugin.ZAMERTGroup[schematic][group] = list = new List<ZAMERTInteractable>();
                list.Add(component);
            }

            return component;
        }

        private static void Forget(SchematicObject schematic)
        {
            ZAMERTPlugin plugin = ZAMERTPlugin.Singleton;
            if (plugin == null || schematic == null)
                return;
            plugin.ZAMERTGroup.Remove(schematic);
            plugin.CodeClassPair.Remove(schematic);
            plugin.FunctionExecutors.Remove(schematic);
        }

        private static ZProject StartOn(Test t, ZBundle bundle, SchematicObject schematic, List<ZProject> started)
        {
            bundle.Name = bundle.Name ?? "Facility" + started.Count;
            ZProject project = ZNextgen.StartProject(bundle, schematic);
            started.Add(project);
            foreach (ZDiagnostic item in project.Program.Diagnostics.Items)
                t.True(false, "compiler: " + item);
            return project;
        }

        private static void CleanUp(List<ZProject> started, List<GameObject> made, params SchematicObject[] schematics)
        {
            foreach (ZProject project in started)
                ZNextgen.StopProject(project);
            foreach (GameObject host in made)
                if (host != null)
                    UnityEngine.Object.Destroy(host);
            foreach (SchematicObject schematic in schematics)
                Forget(schematic);
        }

        private static ZBundle Listener(Test t, string name, string whose, ZObjectRef onObject = null)
        {
            ZBundle bundle = new ZBundle { Name = name, Kind = ZBundle.SchematicKind };
            bundle.Variables.Add(Test.Var("used"));
            bundle.Variables.Add(Test.Var("who", "text"));
            bundle.Variables.Add(Test.Var("where", "text"));
            bundle.Variables.Add(Test.Var("hits"));
            bundle.Variables.Add(Test.Var("damages", "list:number"));
            bundle.Variables.Add(Test.Var("healthLeft"));
            bundle.Variables.Add(Test.Var("broken"));
            bundle.Variables.Add(Test.Var("by", "Player"));
            ZScriptDef script = new ZScriptDef { Id = "s1", Name = name, Object = onObject };
            ZTriggerDef used = t.Trigger("Classic.Used", t.B("var.add", "Target", "used"), t.B("var.set", "Target", "who", "Value", "name"), t.B("var.set", "Target", "where", "Value", "schematic"), t.B("var.set", "Target", "by", "Value", "player"));
            used.Args["Whose"] = new ZArg(whose);
            ZTriggerDef damaged = t.Trigger("Classic.Damaged", t.B("var.add", "Target", "hits"), t.B("list.add", "List", "damages", "Value", "damage"), t.B("var.set", "Target", "healthLeft", "Value", "health"));
            damaged.Args["Whose"] = new ZArg(whose);
            ZTriggerDef broken = t.Trigger("Classic.Broken", t.B("var.add", "Target", "broken"));
            broken.Args["Whose"] = new ZArg(whose);
            script.Triggers.AddRange(new[] { used, damaged, broken });
            bundle.Scripts.Add(script);
            return bundle;
        }

        private static string Damages(ZProject project) => ZValues.ToText(Test.Value(project, "damages"));

        [ZTest("facility.classicevents", Timeout = 60f)]
        public static IEnumerator<float> ClassicEvents(Test t)
        {
            Player player = t.Dummy("classic");
            yield return Timing.WaitForSeconds(0.5f);

            List<GameObject> made = new List<GameObject>();
            List<ZProject> started = new List<ZProject>();
            SchematicObject first = MakeSchematic("FacilityOne", made);
            SchematicObject second = MakeSchematic("FacilityTwo", made);
            try
            {
                int key = (int)KeyCode.F13;
                InteractableObject buttonOne = Attach<InteractableObject>(Child(first, "Button"), first, new IODTO { ObjectId = "facility-button", InputKeyCode = key }, 1, null);
                InteractableObject buttonTwo = Attach<InteractableObject>(Child(second, "Button"), second, new IODTO { ObjectId = "facility-button", InputKeyCode = key }, 1, null);
                InteractableObject lever = Attach<FInteractableObject>(Child(first, "Lever"), first, new FIODTO { ObjectId = "facility-lever", InputKeyCode = key }, 3, null);
                HealthObject wallOne = Attach<HealthObject>(Child(first, "Wall"), first, new HODTO { ObjectId = "facility-wall", Health = 100f }, 2, null);
                HealthObject wallTwo = Attach<HealthObject>(Child(second, "Wall"), second, new HODTO { ObjectId = "facility-wall", Health = 100f }, 2, null);
                GameObject panelHost = Child(first, "Panel");
                HealthObject panel = Attach<HealthObject>(panelHost, first, new HODTO { ObjectId = "facility-panel", Health = 100f }, 4, null);
                yield return Timing.WaitForSeconds(0.3f);

                ZProject own = StartOn(t, Listener(t, "OwnEvents", "own"), first, started);
                ZProject other = StartOn(t, Listener(t, "OtherEvents", "own"), second, started);
                ZBundle anyBundle = Listener(t, "AnyEvents", "any");
                anyBundle.Kind = ZBundle.PackageKind;
                ZVariableDef anyUses = Test.Var("facilityAnyUses");
                anyUses.Scope = ZScopes.Server;
                anyBundle.Variables.Add(anyUses);
                anyBundle.Scripts[0].Triggers[0].Blocks.Add(t.B("var.add", "Target", "facilityAnyUses"));
                ZProject any = StartOn(t, anyBundle, null, started);
                ZBundle namedBundle = Listener(t, "NamedEvents", "any");
                namedBundle.Kind = ZBundle.PackageKind;
                namedBundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("Lever");
                ZProject named = StartOn(t, namedBundle, null, started);
                ZProject bound = StartOn(t, Listener(t, "BoundEvents", "own", new ZObjectRef { Path = "Panel" }), first, started);

                t.True(ZAMERTApi.TryRunInteractableObject(buttonOne, player), "the first button can be used");
                t.Equal(1d, Test.Value(own, "used"), "Classic.Used reaches a script about its own schematic");
                t.Equal(0d, Test.Value(other, "used"), "and not the copy of that schematic");
                t.Equal("Button", Test.Value(own, "who"), "the name of the object is told");
                t.Equal("FacilityOne", Test.Value(own, "where"), "the schematic is told");
                t.True(Test.Value(own, "by") == player, "and the player");
                t.Equal(1d, Test.Value(any, "used"), "a script about any object hears it too");
                t.Equal(0d, Test.Value(named, "used"), "a script about another name does not");
                t.True(ZAMERTApi.TryRunInteractableObject(buttonTwo, player), "the copy of the button can be used");
                t.Equal(1d, Test.Value(own, "used"), "a script about its own schematic does not hear the copy");
                t.Equal(1d, Test.Value(other, "used"), "the script of the copy does");
                t.Equal("FacilityTwo", Test.Value(any, "where"), "with its schematic");
                t.True(ZAMERTApi.TryRunInteractableObject(lever, player), "the lever with script values can be used");
                t.Equal(2d, Test.Value(own, "used"), "Classic.Used also runs for a script value Interactable Object");
                t.Equal(1d, Test.Value(named, "used"), "and the one named for it");
                t.Equal("Lever", Test.Value(named, "who"), "with its name");
                t.Equal(0d, Test.Value(bound, "used"), "a script on an object only hears that object");

                wallOne.CheckDead(player, 30f);
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal(1d, Test.Value(own, "hits"), "Classic.Damaged runs after a hit");
                t.Equal("30", Damages(own), "with the damage");
                t.Equal(70d, Test.Value(own, "healthLeft"), "and the health that is left");
                t.Equal(0d, Test.Value(other, "hits"), "the copy is not touched");
                t.Equal(1d, Test.Value(any, "hits"), "also for a script about any object");

                wallOne.CheckDead(player, 20f);
                wallOne.CheckDead(player, 15f);
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal("30, 20, 15", Damages(own), "hits in the same moment are told one by one");
                t.Equal(35d, Test.Value(own, "healthLeft"), "with the health after the last one");

                wallTwo.CheckDead(player, 10f);
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal("30, 20, 15", Damages(own), "a script about its own schematic does not hear the other wall");
                t.Equal("10", Damages(other), "the script of the copy does");
                t.Equal(0d, Test.Value(own, "broken"), "nothing is broken yet");

                wallOne.CheckDead(player, 500f);
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal("30, 20, 15, 500", Damages(own), "the last hit counts as damage too");
                t.Equal(0d, Test.Value(own, "healthLeft"), "and no health left");
                t.Equal(1d, Test.Value(own, "broken"), "Classic.Broken runs when it breaks");
                t.Equal(1d, Test.Value(any, "broken"), "also for a script about any object");
                t.Equal(0d, Test.Value(other, "broken"), "the copy did not break");

                t.Equal(0d, Test.Value(bound, "hits"), "the script on the panel heard none of the walls");
                panel.CheckDead(player, 5f);
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal(1d, Test.Value(bound, "hits"), "but hears its panel");
                UnityEngine.Object.Destroy(panelHost);
                yield return Timing.WaitForSeconds(0.2f);
                wallTwo.CheckDead(player, 1f);
                buttonOne.RunProcess(player);
                yield return Timing.WaitForSeconds(0.2f);
                t.Equal(1d, Test.Value(bound, "hits"), "and with the panel gone it does not start hearing the others");
                t.Equal(0d, Test.Value(bound, "used"), "nor their buttons");

                double counted = ZValues.ToNumber(Test.Value(any, "facilityAnyUses"));
                ZNextgen.StopProject(any);
                started.Remove(any);
                yield return Timing.WaitForSeconds(0.3f);
                t.True(ZAMERTApi.TryRunInteractableObject(buttonOne, player), "the button still works");
                t.Equal(4d, Test.Value(own, "used"), "the own script counts it");
                t.Equal(counted, Test.Value(any, "facilityAnyUses"), "the stopped one does not");
            }
            finally
            {
                CleanUp(started, made, first, second);
            }
        }

        [ZTest("facility.classicblocks", Timeout = 60f)]
        public static IEnumerator<float> ClassicBlocks(Test t)
        {
            Player player = t.Dummy("classic");
            yield return Timing.WaitForSeconds(0.5f);

            List<GameObject> made = new List<GameObject>();
            List<ZProject> started = new List<ZProject>();
            SchematicObject schematic = MakeSchematic("FacilityBlocks", made);
            SchematicObject otherSchematic = MakeSchematic("FacilityOther", made);
            try
            {
                GameObject root = schematic.gameObject;
                GameObject child = Child(schematic, "Child");
                GameObject lonely = Child(otherSchematic, "Lonely");

                ProbeNoise byGroup = Attach<ProbeNoise>(child, schematic, new GNDTO(), 7, "probe");
                ProbeNoise byGroupToo = Attach<ProbeNoise>(child, schematic, new GNDTO(), 8, "probe");
                ProbeNoise byId = Attach<ProbeNoise>(child, schematic, new GNDTO(), 9, null);
                ProbeNoise ticked = Attach<ProbeNoise>(child, schematic, new GNDTO(), 14, "tick");
                ProbeNoise elsewhere = Attach<ProbeNoise>(lonely, otherSchematic, new GNDTO(), 7, "probe");
                HealthObject wall = Attach<HealthObject>(child, schematic, new HODTO { ObjectId = "facility-wall", Health = 100f }, 10, "walls");
                HealthObject sturdy = Attach<HealthObject>(child, schematic, new HODTO { ObjectId = "facility-sturdy", Health = 50f }, 11, "walls");
                HealthObject wallElsewhere = Attach<HealthObject>(lonely, otherSchematic, new HODTO { ObjectId = "facility-lonely", Health = 100f }, 10, "walls");
                LuaModule lua = Attach<LuaModule>(child, schematic, new LMDTO { InlineScript = "function turnoff() api.set_active(false) end" }, 12, "lua");
                FunctionExecutor function = Attach<FunctionExecutor>(root, schematic, new ZAMERTDTO(), 13, null);
                function.Data = Function("Echo", schematic, ArgumentValue());
                ZAMERTPlugin.Singleton.FunctionExecutors[schematic]["Echo"] = function;
                FunctionExecutor plus = Attach<FunctionExecutor>(root, schematic, new ZAMERTDTO(), 15, null);
                plus.Data = Function("Plus", schematic, new ScriptValue { Value = new NumBinomialOp { Operator = NumBinomialOp.NumBiOpType.Add, Value1 = ArgumentValue(), Value2 = new ScriptValue { Value = new Integer { Value = 1 } } } });
                ZAMERTPlugin.Singleton.FunctionExecutors[schematic]["Plus"] = plus;
                TimerRelay timer = Attach<TimerRelay>(root, schematic, new TMDTO { GroovyNoiseGroup = "tick", Repeat = true, Interval = 0.1f }, 16, null);
                yield return Timing.WaitForSeconds(0.4f);

                ZProject last = null;

                void Run(params ZBlockDef[] blocks)
                {
                    ZProject runner = StartOn(t, BlocksBundle(t, blocks), schematic, started);
                    ZSignalEvent.Instance.Fire(x => x.Project == runner, "signal", "go", "player", player);
                    last = runner;
                }

                ZBlockDef On(ZBlockDef block, string path)
                {
                    block.Args["Target"] = new ZArg(new ZObjectRef { Path = path });
                    return block;
                }

                Run(t.B("classic.noise", "Noise", "PROBE"));
                t.Equal(2, byGroup.Fired + byGroupToo.Fired, "classic.noise runs every noise of a group");
                t.Equal(0, byId.Fired + elsewhere.Fired, "and no others");
                Run(t.B("classic.noise", "Noise", "9"));
                t.Equal(1, byId.Fired, "classic.noise runs a noise by its id");
                Run(t.B("classic.noise", "Noise", "probe", "Target", "player"));
                t.Equal(4, byGroup.Fired + byGroupToo.Fired, "a player has no schematic, so the one of the script is used");
                t.Equal(0, elsewhere.Fired, "and no other one");
                Run(On(t.B("classic.noise", "Noise", "probe"), "Missing"));
                t.Equal(4, byGroup.Fired + byGroupToo.Fired, "an object that is not there means nothing, not the whole schematic");

                Run(Test.Store(t.B("classic.function", "Name", "Echo", "Arguments", "[41]"), "result"));
                t.Equal(41, Test.Value(last, "result"), "classic.function gives back what the function returned");
                Run(Test.Store(t.B("classic.function", "Name", "echo", "Arguments", "[\"hello\"]"), "result"));
                t.Equal("hello", Test.Value(last, "result"), "and finds it whatever the case");
                Run(Test.Store(t.B("classic.function", "Name", "Plus", "Arguments", "[41]"), "result"));
                t.Equal(42, Test.Value(last, "result"), "numbers arrive as the function can count with them");

                Run(t.B("classic.lua", "Module", "lua", "Function", "turnoff"));
                t.True(!lua.Active, "classic.lua calls a Lua function");
                lua.Active = true;
                Run(t.B("classic.lua", "Module", "lua", "Function", "missing"));
                t.True(Said("missing"), "a missing Lua function is reported");
                ZLog.ClearProblems();

                Run(t.B("classic.active", "Kind", "health", "On", "false"));
                t.True(!wall.Active && !sturdy.Active && byId.Active && wallElsewhere.Active, "classic.active switches off one kind of component");
                Run(t.B("classic.active", "Kind", "health", "On", "true", "Group", "walls"));
                t.True(wall.Active && sturdy.Active, "and on again, by group");
                Run(On(t.B("classic.active", "Kind", "all", "On", "false"), "Child"));
                t.True(!byId.Active && !lua.Active && !wall.Active, "classic.active reaches everything below an object");
                t.True(function.Active && wallElsewhere.Active, "but nothing above it and no other schematic");
                Run(t.B("classic.active", "On", "true"));
                t.True(byId.Active && lua.Active && wall.Active, "classic.active with only an object switches everything on");

                Run(t.B("classic.active", "Kind", "timer", "On", "false"));
                yield return Timing.WaitForSeconds(0.3f);
                int stopped = ticked.Fired;
                yield return Timing.WaitForSeconds(0.3f);
                t.Equal(stopped, ticked.Fired, "a timer that is switched off stops");
                Run(t.B("classic.active", "Kind", "timer", "On", "true"));
                yield return Timing.WaitForSeconds(0.3f);
                t.True(ticked.Fired > stopped, "and runs again when it is switched on");
                Run(t.B("classic.active", "Kind", "timer", "On", "false"));

                Run(t.B("classic.damage", "Amount", "30", "Target", "player"));
                t.Equal(100f, wall.Health, "a player has no Health Objects");
                Run(t.B("classic.damage", "Amount", "30"));
                t.Equal(70f, wall.Health, "classic.damage hurts a Health Object");
                t.Equal(20f, sturdy.Health, "every one of the schematic");
                t.Equal(100f, wallElsewhere.Health, "and no other schematic");
                Run(t.B("classic.heal", "Amount", "20"));
                t.Equal(90f, wall.Health, "classic.heal heals");
                t.Equal(40f, sturdy.Health, "each one");
                Run(t.B("classic.heal", "Amount", "500"));
                t.Equal(100f, wall.Health, "never above the health it started with");
                t.Equal(50f, sturdy.Health, "also with a different start");
                wall.Health = 150f;
                Run(t.B("classic.heal", "Amount", "20"));
                t.Equal(150f, wall.Health, "healing never takes health away");
                wall.Health = 100f;
                Run(On(t.B("classic.damage", "Amount", "10"), "Child"));
                t.Equal(90f, wall.Health, "classic.damage on a chosen object");

                GameObject ownHost = Child(schematic, "Own");
                HealthObject ownHealth = Attach<HealthObject>(ownHost, schematic, new HODTO { ObjectId = "facility-own", Health = 100f }, 17, null);
                yield return Timing.WaitForSeconds(0.2f);
                ZBundle onOwn = BlocksBundle(t, new[] { t.B("classic.damage", "Amount", "10") });
                onOwn.Scripts[0].Object = new ZObjectRef { Path = "Own" };
                ZProject mine = StartOn(t, onOwn, schematic, started);
                ZSignalEvent.Instance.Fire(x => x.Project == mine, "signal", "go", "player", player);
                t.Equal(90f, ownHealth.Health, "empty means the object of the script");
                t.Equal(90f, wall.Health, "and not the others");
                UnityEngine.Object.Destroy(ownHost);
                yield return Timing.WaitForSeconds(0.2f);
                ZSignalEvent.Instance.Fire(x => x.Project == mine, "signal", "go", "player", player);
                t.Equal(90f, wall.Health, "also once that object is gone");

                Run(t.B("classic.damage", "Amount", "500"));
                t.True(!wall.IsAlive && !sturdy.IsAlive, "enough damage breaks it");
                Run(t.B("classic.heal", "Amount", "20"));
                t.True(wall.Health <= 0f, "a broken object stays broken");
                Run(t.B("classic.damage", "Amount", "0 - 5"), t.B("classic.heal", "Amount", "0 - 5"));
            }
            finally
            {
                CleanUp(started, made, schematic, otherSchematic);
            }
        }

        private static ScriptValue ArgumentValue()
        {
            return new ScriptValue { Value = new Argument { ArgumentName = new ScriptValue { Value = new AdvancedMERTools.String { Value = "n" } } } };
        }

        private static FEDTO Function(string name, SchematicObject schematic, ScriptValue result)
        {
            return new FEDTO
            {
                FunctionName = name,
                ArgumentsName = new[] { "n" },
                OSchematic = schematic,
                Conditions = new List<ScriptValue>(),
                Actions = new List<ScriptAction> { new ScriptAction { ActionType = FunctionType.Return, Function = new Return { ReturnValue = result } } },
            };
        }

        private static ZBundle BlocksBundle(Test t, ZBlockDef[] blocks)
        {
            ZBundle bundle = t.Bundle("Signal.Received", blocks);
            bundle.Name = "ClassicBlocks" + Guid.NewGuid().ToString("N");
            bundle.Kind = ZBundle.SchematicKind;
            bundle.Variables.Add(Test.Var("result", "any"));
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("go");
            return bundle;
        }

        [ZTest("facility.classicmissing", ExpectsProblems = true)]
        public static IEnumerator<float> ClassicMissing(Test t)
        {
            Player player = t.Dummy("missing");
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = t.Run(player, new[] { Test.Var("done", "bool") },
                t.B("classic.noise", "Noise", "nothing"),
                t.B("classic.damage", "Amount", "10"),
                t.B("var.set", "Target", "done", "Value", "true"));
            t.Equal(true, Test.Value(project, "done"), "the script goes on");
            t.True(Said("schematic"), "a script outside every schematic is told to choose an object");

            List<GameObject> made = new List<GameObject>();
            List<ZProject> started = new List<ZProject>();
            SchematicObject empty = MakeSchematic("FacilityEmpty", made);
            try
            {
                ZBundle bundle = BlocksBundle(t, new[]
                {
                    t.B("classic.noise", "Noise", "nothing"),
                    t.B("classic.function", "Name", "nothing"),
                    t.B("classic.lua", "Module", "nothing", "Function", "nothing"),
                    t.B("classic.active", "On", "false"),
                    t.B("classic.damage", "Amount", "10"),
                    t.B("classic.heal", "Amount", "10"),
                });
                ZProject runner = StartOn(t, bundle, empty, started);
                ZSignalEvent.Instance.Fire(x => x.Project == runner, "signal", "go", "player", player);
                t.True(Said("Groovy Noise"), "a missing Groovy Noise is reported");
                t.True(Said("fonksiyon") || Said("function"), "a missing function is reported");
                t.True(Said("Lua"), "a missing Lua Module is reported");
                t.True(!ZLog.Recent.Any(x => x.Details != null), "and nothing throws");
            }
            finally
            {
                CleanUp(started, made, empty);
            }
        }

        [ZTest("facility.nothing")]
        public static IEnumerator<float> Nothing(Test t)
        {
            Player player = t.Dummy("nothing");
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = t.Run(player, new[] { Test.Var("done", "bool") },
                t.B("door.open", "Doors", "[]"), t.B("door.lock", "Doors", "null", "Seconds", "1"), t.B("door.break", "Doors", "doorNamed(None)"),
                t.B("elevator.send", "Elevators", "[]"), t.B("elevator.lock", "Elevators", "null", "Seconds", "1"),
                t.B("room.lightsoff", "Rooms", "[]", "Seconds", "1"), t.B("room.lockdown", "Rooms", "null"), t.B("room.flicker", "Rooms", "[]", "Seconds", "0.1"),
                t.B("tesla.off", "Gates", "[]"), t.B("generator.activate", "Generators", "[]"), t.B("locker.fill", "Lockers", "[]"), t.B("workstation.power", "Workstations", "[]"),
                t.B("cassie.say", "Text", "{\"  \"}"), t.B("cassie.scpdeath", "Scp", "null"),
                t.B("door.keycard", "Doors", "[]", "Permissions", "None"),
                t.B("classic.damage", "Amount", "10", "Target", "null"), t.B("classic.active", "On", "false", "Target", "null"),
                t.B("var.set", "Target", "done", "Value", "true"));
            t.Equal(true, Test.Value(project, "done"), "the script goes on");

            Door door = Door.List.First(x => !x.IsDestroyed);
            ZProject waiting = t.Run(player, null, t.B("door.lock", "Doors", "allDoors", "Seconds", "2"), t.B("room.lightsoff", "Rooms", "allRooms", "Seconds", "2"));
            t.True(door.IsLocked, "everything is locked");
            t.Stop(waiting);
            t.True(Door.List.All(x => !HasOwnLock(x)), "stopping releases every lock");
            t.True(Room.List.All(x => x.AllLightControllers.All(l => l.LightsEnabled)), "and every light");
            yield return Timing.WaitForSeconds(2.3f);
        }

        [ZTest("zz.facility.detonate", Timeout = 60f)]
        public static IEnumerator<float> Detonate(Test t)
        {
            Player player = t.Dummy("boom");
            yield return Timing.WaitForSeconds(0.5f);
            if (!Warhead.Exists)
            {
                t.True(false, "the map has no warhead");
                yield break;
            }

            ResetWarhead();
            t.Run(player, null, t.B("warhead.detonate"));
            yield return Timing.WaitForSeconds(1.5f);
            t.True(Warhead.IsDetonated, "warhead.detonate explodes the warhead");
            ResetWarhead();
        }
    }
}
