using System;
using System.Collections.Generic;
using System.Linq;
using AdminToys;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using UnityEngine;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace ZamertNext.ServerTests
{
    public static partial class ObjectsTests
    {
        private static ZVariableDef Everywhere(string name, string type = "number") => new ZVariableDef { Name = name, Type = type, Scope = ZScopes.Server };

        [ZTest("objects.zones")]
        public static IEnumerator<float> Zones(Test t)
        {
            Player walker = t.Dummy("zone walker");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            string unique = Guid.NewGuid().ToString("N").Substring(0, 6);
            Vector3 box = rig.World(0f, 2f, 0f);
            Vector3 ball = rig.World(20f, 1f, 0f);
            Vector3 tube = rig.World(-20f, 2f, 0f);
            Vector3 outside = rig.World(0f, 1f, -25f);
            walker.Position = outside;
            yield return Timing.WaitForSeconds(0.3f);

            ZBundle bundle = new ZBundle { Kind = ZBundle.SchematicKind };
            bundle.Zones.Add(new ZZoneDef { Id = "box", Shape = "box", Center = new ZVec(box.x, box.y, box.z), Size = new ZVec(6f, 6f, 6f) });
            bundle.Zones.Add(new ZZoneDef { Id = "ball", Shape = "sphere", Center = new ZVec(ball.x, ball.y, ball.z), Size = new ZVec(6f, 6f, 6f) });
            bundle.Zones.Add(new ZZoneDef { Id = "tube", Shape = "cylinder", Center = new ZVec(tube.x, tube.y, tube.z), Size = new ZVec(6f, 4f, 6f) });
            bundle.Zones.Add(new ZZoneDef { Id = "marker", Shape = "box", Object = new ZObjectRef { Path = "Marker" }, Center = new ZVec(0f, 0f, 0f), Size = new ZVec(4f, 6f, 4f) });
            bundle.Variables.Add(Everywhere("enters" + unique));
            bundle.Variables.Add(Everywhere("lefts" + unique));
            bundle.Variables.Add(Everywhere("ticks" + unique));
            bundle.Variables.Add(Everywhere("last" + unique, "text"));
            bundle.Variables.Add(Everywhere("who" + unique, "text"));
            foreach (string name in new[] { "isBox", "isBall", "isTube", "isMarker", "isNone" })
                bundle.Variables.Add(Everywhere(name + unique, "bool"));
            bundle.Variables.Add(Everywhere("many" + unique));
            bundle.Scripts.Add(new ZScriptDef
            {
                Id = "zones", Name = "zones",
                Triggers =
                {
                    On(t, "Zone.Entered", null, Count(t, "enters" + unique), t.B("var.set", "Target", "last" + unique, "Value", "zone")),
                    On(t, "Zone.Left", null, Count(t, "lefts" + unique), t.B("var.set", "Target", "who" + unique, "Value", "player.Nickname")),
                    On(t, "Zone.Inside", new[] { "Zone", "box", "Seconds", "0.3" }, Count(t, "ticks" + unique)),
                    When(t, "probe",
                        t.B("var.set", "Target", "isBox" + unique, "Value", "inZone(player, \"box\")"),
                        t.B("var.set", "Target", "isBall" + unique, "Value", "inZone(player, \"ball\")"),
                        t.B("var.set", "Target", "isTube" + unique, "Value", "inZone(player, \"tube\")"),
                        t.B("var.set", "Target", "isMarker" + unique, "Value", "inZone(player, \"marker\")"),
                        t.B("var.set", "Target", "isNone" + unique, "Value", "inZone(player, \"nothing\")"),
                        t.B("var.set", "Target", "many" + unique, "Value", "count(playersInsideZone(\"box\"))")),
                    When(t, "off", t.B("zone.switch", "Zone", "box", "State", "off")),
                    When(t, "on", t.B("zone.switch", "Zone", "box", "State", "on")),
                    When(t, "toggle", t.B("zone.switch", "Zone", "box", "State", "toggle")),
                },
            });
            ZProject project = rig.Start(t, bundle);
            double Read(string name) => ZValues.ToNumber(Test.Value(project, name + unique));
            bool Is(string name) => ZValues.ToBool(Test.Value(project, name + unique));
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(0d, Read("enters"), "nobody inside, so nothing entered");

            walker.Position = box;
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1d, Read("enters"), "entering a box zone");
            t.Equal("box", Test.Value(project, "last" + unique), "the event knows the zone");
            Send(project, "probe", walker);
            t.True(Is("isBox") && !Is("isBall") && !Is("isTube") && !Is("isNone"), "inZone says yes for the zone the player is in only");
            t.Equal(1d, Read("many"), "playersInsideZone lists the player");
            yield return Timing.WaitForSeconds(0.8f);
            t.True(Read("ticks") >= 2d, "inside runs every 0.3 seconds: " + Read("ticks"));
            t.Equal(1d, Read("enters"), "and entering was not repeated");

            walker.Position = outside;
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(1d, Read("lefts"), "leaving a zone");
            t.Equal(walker.Nickname, Test.Value(project, "who" + unique), "with the player");
            Send(project, "probe", walker);
            t.True(!Is("isBox"), "no longer inside");
            double ticks = Read("ticks");
            yield return Timing.WaitForSeconds(0.7f);
            t.Equal(ticks, Read("ticks"), "inside stops when the player is gone");

            walker.Position = ball + new Vector3(2f, 0f, 0f);
            Send(project, "probe", walker);
            t.True(Is("isBall") && !Is("isBox"), "inside a sphere");
            walker.Position = ball + new Vector3(3.6f, 0f, 0f);
            Send(project, "probe", walker);
            t.True(!Is("isBall"), "outside a sphere");
            walker.Position = ball + new Vector3(2.4f, 2.4f, 0f);
            Send(project, "probe", walker);
            t.True(!Is("isBall"), "a sphere is round: the corner is outside");
            walker.Position = tube + new Vector3(2f, 1.5f, 0f);
            Send(project, "probe", walker);
            t.True(Is("isTube"), "inside a cylinder");
            walker.Position = tube + new Vector3(0f, 2.5f, 0f);
            Send(project, "probe", walker);
            t.True(!Is("isTube"), "above a cylinder");
            walker.Position = tube + new Vector3(2.4f, 0f, 2.4f);
            Send(project, "probe", walker);
            t.True(!Is("isTube"), "the corner of a cylinder is outside");
            yield return Timing.WaitForSeconds(0.4f);
            walker.Position = outside;
            yield return Timing.WaitForSeconds(0.4f);

            ZObject marker = rig.Find("Marker");
            walker.Position = marker.Position;
            Send(project, "probe", walker);
            t.True(Is("isMarker"), "a zone of an object is where the object is");
            marker.Position += new Vector3(0f, 0f, 10f);
            Send(project, "probe", walker);
            t.True(!Is("isMarker"), "and moves when the object moves");
            walker.Position = marker.Position;
            Send(project, "probe", walker);
            t.True(Is("isMarker"), "so the player has to follow");
            yield return Timing.WaitForSeconds(0.4f);
            walker.Position = outside;
            yield return Timing.WaitForSeconds(0.4f);

            double before = Read("lefts");
            walker.Position = box;
            yield return Timing.WaitForSeconds(0.4f);
            walker.Kill();
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(before + 1d, Read("lefts"), "a player who dies inside has left");
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(before + 1d, Read("lefts"), "and does not leave a second time");
            Send(project, "probe", walker);
            t.True(!Is("isBox"), "a dead player is in no zone");

            Player leaver = t.Dummy("zone leaver");
            yield return Timing.WaitForSeconds(0.4f);
            leaver.Position = box;
            yield return Timing.WaitForSeconds(0.4f);
            double entered = Read("enters");
            NetworkServer.Destroy(leaver.GameObject);
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(before + 1d, Read("lefts"), "a player who disconnects is forgotten without an event");

            Player stayer = t.Dummy("zone stayer");
            yield return Timing.WaitForSeconds(0.4f);
            stayer.Position = box;
            yield return Timing.WaitForSeconds(0.4f);
            double enteredStay = Read("enters");
            Send(project, "off");
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(before + 2d, Read("lefts"), "a player inside a zone that is switched off has left it");
            Send(project, "probe", stayer);
            t.True(!Is("isBox") && Read("many") == 0d, "a zone that is off holds nobody");
            Send(project, "on");
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(enteredStay + 1d, Read("enters"), "switched on again, the player who is still there enters");
            Send(project, "toggle");
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(before + 3d, Read("lefts"), "toggling turns it off");
            Send(project, "toggle");
            yield return Timing.WaitForSeconds(0.4f);
            t.True(entered > 0d, "events kept working");

            double leftsBefore = Read("lefts");
            t.Stop(project);
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(leftsBefore, ZValues.ToNumber(Test.Value(project, "lefts" + unique)), "removing the zones tells nobody");
        }

        [ZTest("objects.zones-room")]
        public static IEnumerator<float> ZonesInRooms(Test t)
        {
            Player walker = t.Dummy("room walker");
            yield return Timing.WaitForSeconds(0.5f);
            Room room = Room.List.FirstOrDefault(x => x != null && !x.IsDestroyed);
            t.True(room != null, "the map has rooms");
            if (room == null)
                yield break;

            string unique = Guid.NewGuid().ToString("N").Substring(0, 6);
            ZBundle bundle = new ZBundle { Kind = ZBundle.PackageKind };
            bundle.Zones.Add(new ZZoneDef { Id = "inRoom", Room = room.Name.ToString(), Center = new ZVec(0f, 1f, 0f), Size = new ZVec(3f, 3f, 3f) });
            bundle.Variables.Add(Everywhere("enters" + unique));
            bundle.Variables.Add(Everywhere("in" + unique, "bool"));
            bundle.Scripts.Add(new ZScriptDef
            {
                Id = "rooms", Name = "rooms",
                Triggers =
                {
                    On(t, "Zone.Entered", new[] { "Zone", "inRoom" }, Count(t, "enters" + unique)),
                    When(t, "probe", t.B("var.set", "Target", "in" + unique, "Value", "inZone(player, \"inRoom\")")),
                },
            });
            ZProject project = t.Start(bundle);
            Vector3 middle = room.Transform.TransformPoint(new Vector3(0f, 1f, 0f));
            walker.Position = middle;
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1d, ZValues.ToNumber(Test.Value(project, "enters" + unique)), "a zone measured from a room");
            ZSignalEvent.Instance.Fire(x => x.Project == project && x.ArgText("Name") == "probe", "signal", "probe", "player", walker);
            t.True(ZValues.ToBool(Test.Value(project, "in" + unique)), "inZone knows too");
        }

        [ZTest("objects.survive-events", ExpectsProblems = true)]
        public static IEnumerator<float> EventsSurvive(Test t)
        {
            Player walker = t.Dummy("survivor");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            walker.Position = rig.World(0f, 1f, 4f);
            yield return Timing.WaitForSeconds(0.3f);

            ZProject project = Scripts(t, rig, new[] { Test.Var("a"), Test.Var("b"), Test.Var("c"), Test.Var("d"), Test.Var("hits") },
                Sits("Door",
                    On(t, "Object.Approached", new[] { "Distance", "5" }, Count(t, "a")),
                    On(t, "Object.Touched", null, Count(t, "d")),
                    On(t, "Object.Used", null, Count(t, "c")),
                    On(t, "Object.Hit", new[] { "Health", "50" }, Count(t, "hits"))),
                Sits("Door",
                    On(t, "Object.Approached", new[] { "Distance", "5" }, Count(t, "b")),
                    On(t, "Object.Used", null, Count(t, "c")),
                    On(t, "Object.Hit", new[] { "Health", "100" }, Count(t, "hits"))),
                Sits("Missing/Nothing", On(t, "Object.Approached", null, Count(t, "a"))));
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(1d, Test.Value(project, "a"), "the first script saw the player");
            t.Equal(1d, Test.Value(project, "b"), "and the second one too");

            ZObject door = rig.Find("Door");
            t.Equal(1, door.GameObject.GetComponentsInChildren<InvisibleInteractableToy>().Length, "two scripts share one area");
            IDestructible target = door.GameObject.GetComponent<IDestructible>();
            target.Damage(10f, new PlayerStatsSystem.CustomReasonDamageHandler("test", 10f), door.Position);
            t.Equal(2d, Test.Value(project, "hits"), "both scripts hear about a hit");
            t.Equal(90d, ZRegistry.ReadMember(door, "Durability"), "which counts once, against the biggest health");

            door.GameObject.GetComponentInChildren<InvisibleInteractableToy>().ServerInteract(walker.ReferenceHub, 0);
            t.Equal(2d, Test.Value(project, "c"), "both scripts are used");

            NetworkServer.Destroy(door.GameObject);
            walker.Position = rig.World(0f, 1f, 20f);
            yield return Timing.WaitForSeconds(0.5f);
            walker.Position = rig.World(0f, 1f, 6f);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(!door.Exists, "the door is gone");

            ZProject second = Scripts(t, rig, new[] { Test.Var("a") }, Sits("Panel", On(t, "Object.Nearby", new[] { "Distance", "50", "Seconds", "0.2" }, Count(t, "a")), On(t, "Object.LookedAt", null, Count(t, "a")), On(t, "Object.Touched", null, Count(t, "a"))));
            yield return Timing.WaitForSeconds(0.5f);
            NetworkServer.Destroy(rig.Schematic.gameObject);
            walker.Position = rig.World(8f, 1f, 0f);
            yield return Timing.WaitForSeconds(0.6f);
            t.True(!second.Running && !project.Running, "the projects ended with the schematic");
            t.True(ZLog.Recent.All(x => x.Details == null), "without any error: " + string.Join(" | ", ZLog.Recent.Where(x => x.Details != null).Select(x => x.Message)));
        }
    }
}
