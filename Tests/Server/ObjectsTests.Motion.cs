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
        private static ZTriggerDef When(Test t, string signal, params ZBlockDef[] blocks)
        {
            ZTriggerDef trigger = t.Trigger("Signal.Received", blocks);
            trigger.Args["Name"] = new ZArg(signal);
            return trigger;
        }

        private static ZProject Script(Test t, Rig rig, string path, IEnumerable<ZVariableDef> variables, params ZTriggerDef[] triggers)
        {
            ZBundle bundle = new ZBundle { Kind = ZBundle.SchematicKind };
            bundle.Scripts.Add(new ZScriptDef { Id = "s1", Name = "script", Object = new ZObjectRef { Path = path }, Triggers = triggers.ToList() });
            if (variables != null)
                bundle.Variables.AddRange(variables);
            return rig.Start(t, bundle);
        }

        private static void Send(ZProject project, string signal, Player player = null)
        {
            ZSignalEvent.Instance.Fire(x => x.Project == project && x.ArgText("Name") == signal, "signal", signal, "player", player);
        }

        [ZTest("objects.move")]
        public static IEnumerator<float> Moving(Test t)
        {
            Player player = t.Dummy("mover");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject panel = rig.Find("Panel");
            Vector3 start = panel.Position;

            ZProject project = Script(t, rig, "Panel", new[] { Test.Var("done"), Test.Var("moved"), Test.Var("where", "vector") },
                When(t, "go", t.B("object.moveby", "Offset", "vec(0, 0, 4)", "Seconds", "0.6", "Easing", "linear", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "slow", t.B("object.moveto", "Position", "vec(0, 900, 0)", "Seconds", "3")),
                When(t, "fast", t.B("object.moveto", "Position", "this.Position + vec(1, 0, 0)", "Seconds", "0.3", "Easing", "linear")),
                When(t, "far", t.B("object.moveby", "Offset", "vec(0, 10, 0)", "Seconds", "2", "Easing", "linear")),
                When(t, "stop", t.B("object.stopmoving")),
                When(t, "at once", t.B("object.moveby", "Offset", "vec(0, 0, 1)", "Seconds", "0")),
                When(t, "own", t.B("object.moveby", "Offset", "vec(0, 0, 2)", "Seconds", "0", "Space", "self")),
                When(t, "local", t.B("object.moveto", "Position", "vec(1, 2, 3)", "Seconds", "0", "Space", "local")),
                When(t, "bounce", t.B("object.moveto", "Position", "vec(300, 801, 300)", "Seconds", "0.4", "Easing", "bounce", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "elastic", t.B("object.moveby", "Offset", "vec(0, 2, 0)", "Seconds", "0.4", "Easing", "elastic", "Wait", "true"), t.B("var.add", "Target", "done")),
                t.Trigger("Object.Moved", t.B("var.add", "Target", "moved"), t.B("var.set", "Target", "where", "Value", "position")));

            Send(project, "go");
            t.Equal(0d, Test.Value(project, "done"), "the script waits for the movement");
            yield return Timing.WaitForSeconds(0.3f);
            float partway = panel.Position.z - start.z;
            t.True(partway > 0.8f && partway < 3.2f, "it moves smoothly, not at once: " + partway);
            t.Equal(0d, Test.Value(project, "done"), "still waiting halfway");
            yield return Timing.WaitForSeconds(0.6f);
            t.True(Close(panel.Position, start + new Vector3(0f, 0f, 4f)), "it ends exactly where asked: " + (panel.Position - start));
            t.Equal(1d, Test.Value(project, "done"), "the script went on when it was done");
            t.Equal(1d, Test.Value(project, "moved"), "Object.Moved ran once when it arrived");
            t.True(Close((Vector3)Test.Value(project, "where"), panel.Position), "and tells where it is");

            Vector3 here = panel.Position;
            Send(project, "slow");
            yield return Timing.WaitForSeconds(0.2f);
            Vector3 atFast = panel.Position;
            Send(project, "fast");
            yield return Timing.WaitForSeconds(0.8f);
            t.True(Close(panel.Position, atFast + new Vector3(1f, 0f, 0f)), "the slow movement is replaced by the new one: " + (panel.Position - atFast));
            t.Equal(2d, Test.Value(project, "moved"), "only the movement that arrived counts");

            Send(project, "far");
            yield return Timing.WaitForSeconds(0.4f);
            Send(project, "stop");
            Vector3 stopped = panel.Position;
            yield return Timing.WaitForSeconds(0.5f);
            t.True(Close(stopped, panel.Position, 0.02f), "stop all movement");
            t.True(stopped.y - here.y > 1f, "it had been moving: " + (stopped.y - here.y));
            t.Equal(2d, Test.Value(project, "moved"), "a stopped movement does not count as arrived");

            Vector3 before = panel.Position;
            Send(project, "at once");
            t.True(Close(panel.Position, before + new Vector3(0f, 0f, 1f)), "0 seconds moves at once");
            yield return Timing.WaitForSeconds(0.1f);
            t.Equal(3d, Test.Value(project, "moved"), "also reported");

            before = panel.Position;
            Send(project, "own");
            t.True(Close(panel.Position, before + panel.Transform.rotation * new Vector3(0f, 0f, 2f)), "own direction follows the way the object faces: " + (panel.Position - before));

            Send(project, "local");
            t.True(Close(panel.LocalPosition, new Vector3(1f, 2f, 3f)), "inside its parent: " + panel.LocalPosition);

            Send(project, "bounce");
            yield return Timing.WaitForSeconds(0.7f);
            t.True(Close(panel.Position, new Vector3(300f, 801f, 300f)), "bounce settles exactly on the target: " + panel.Position);
            Vector3 high = panel.Position;
            Send(project, "elastic");
            yield return Timing.WaitForSeconds(0.7f);
            t.True(Close(panel.Position, high + new Vector3(0f, 2f, 0f)), "elastic settles exactly on the target");
            t.Equal(3d, Test.Value(project, "done"), "both waited for their movement");
        }

        [ZTest("objects.turn")]
        public static IEnumerator<float> Turning(Test t)
        {
            Player player = t.Dummy("turner");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject door = rig.Find("Door");
            Quaternion start = door.Transform.rotation;

            ZProject project = Script(t, rig, "Door", new[] { Test.Var("done") },
                When(t, "full", t.B("object.turnby", "Degrees", "vec(0, 360, 0)", "Seconds", "1", "Easing", "linear")),
                When(t, "to", t.B("object.turnto", "Rotation", "vec(0, 90, 0)", "Seconds", "0.3", "Easing", "linear", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "world", t.B("object.turnby", "Degrees", "vec(90, 0, 0)", "Seconds", "0", "Space", "world")),
                When(t, "spin", t.B("object.spin", "Speed", "180")),
                When(t, "unspin", t.B("object.spin", "Speed", "0")),
                When(t, "stop", t.B("object.stopmoving")),
                When(t, "local", t.B("object.turnto", "Rotation", "vec(0, 30, 0)", "Seconds", "0", "Space", "local")));

            Send(project, "full");
            yield return Timing.WaitForSeconds(0.3f);
            float quarter = Quaternion.Angle(start, door.Transform.rotation);
            t.True(quarter > 45f && quarter < 160f, "a full turn passes through the angles on the way (about a quarter after 0.25 s): " + quarter);
            yield return Timing.WaitForSeconds(1f);
            t.True(Quaternion.Angle(start, door.Transform.rotation) < 1f, "a full turn ends where it started");

            Send(project, "to");
            for (float waited = 0f; waited < 5f && !Equals(Test.Value(project, "done"), 1d); waited += 0.2f)
                yield return Timing.WaitForSeconds(0.2f);
            t.True(Mathf.Abs(Mathf.DeltaAngle(door.Rotation.y, 90f)) < 1f, "turn to: " + door.Rotation);
            t.Equal(1d, Test.Value(project, "done"), "waited");

            Send(project, "world");
            t.True(Mathf.Abs(Mathf.DeltaAngle(door.Rotation.x, 90f)) < 1f || Quaternion.Angle(door.Transform.rotation, Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f)) < 1f, "turning around the world axis: " + door.Rotation);

            Send(project, "local");
            t.True(Mathf.Abs(Mathf.DeltaAngle(door.Transform.localEulerAngles.y, 30f)) < 1f, "inside its parent: " + door.Transform.localEulerAngles);

            Send(project, "to");
            yield return Timing.WaitForSeconds(0.5f);
            Send(project, "spin");
            Quaternion spinStart = door.Transform.rotation;
            yield return Timing.WaitForSeconds(0.5f);
            float spun = Quaternion.Angle(spinStart, door.Transform.rotation);
            t.True(spun > 50f && spun < 140f, "spinning 180 degrees per second for half a second: " + spun);
            Send(project, "unspin");
            Quaternion halted = door.Transform.rotation;
            yield return Timing.WaitForSeconds(0.3f);
            t.True(Quaternion.Angle(halted, door.Transform.rotation) < 0.5f, "a speed of 0 stops it");

            Send(project, "spin");
            yield return Timing.WaitForSeconds(0.2f);
            Send(project, "stop");
            halted = door.Transform.rotation;
            yield return Timing.WaitForSeconds(0.3f);
            t.True(Quaternion.Angle(halted, door.Transform.rotation) < 0.5f, "stop all movement also stops spinning");
        }

        [ZTest("objects.resize-paint")]
        public static IEnumerator<float> ResizeAndPaint(Test t)
        {
            Player player = t.Dummy("painter");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject door = rig.Find("Door");
            ZObject group = rig.Find("Group");
            PrimitiveObjectToy g1 = rig.Find("Group/G1").GameObject.GetComponent<PrimitiveObjectToy>();
            PrimitiveObjectToy g2 = rig.Find("Group/G2").GameObject.GetComponent<PrimitiveObjectToy>();
            Vector3 size = door.Transform.localScale;

            ZProject project = Script(t, rig, "Door", new[] { Test.Var("done") },
                When(t, "grow", t.B("object.resize", "Size", "vec(4, 4, 1)", "Seconds", "0.4", "Easing", "linear", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "double", t.B("object.resize", "Size", "vec(2, 2, 2)", "Seconds", "0", "Multiply", "true")),
                When(t, "paint", t.B("object.paint", "Color", "#0000FF", "Seconds", "0.6")),
                When(t, "paint group", t.B("object.paint", "Target", "findObject(\"Group\")", "Color", "#00FF00", "Seconds", "0")),
                When(t, "blink", t.B("object.blink", "Times", "2", "Seconds", "0.15", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "hide", t.B("object.hide")),
                When(t, "show", t.B("object.show")),
                When(t, "solid", t.B("object.solid", "Solid", "false")),
                When(t, "solid again", t.B("object.solid", "Solid", "true")));
            PrimitiveObjectToy toy = door.GameObject.GetComponent<PrimitiveObjectToy>();

            Send(project, "grow");
            yield return Timing.WaitForSeconds(0.2f);
            t.True(door.Transform.localScale.x > size.x && door.Transform.localScale.x < 4f, "growing on the way: " + door.Transform.localScale);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(Close(door.Transform.localScale, new Vector3(4f, 4f, 1f)), "resized: " + door.Transform.localScale);
            t.Equal(1d, Test.Value(project, "done"), "waited for it");
            Send(project, "double");
            t.True(Close(door.Transform.localScale, new Vector3(8f, 8f, 2f)), "multiply: " + door.Transform.localScale);

            Send(project, "paint");
            yield return Timing.WaitForSeconds(0.3f);
            t.True(toy.MaterialColor.r > 0.1f && toy.MaterialColor.r < 0.95f && toy.MaterialColor.b > 0.1f && toy.MaterialColor.b < 0.95f, "half way between red and blue: " + toy.MaterialColor);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(toy.MaterialColor.b > 0.99f && toy.MaterialColor.r < 0.01f, "painted: " + toy.MaterialColor);

            Send(project, "paint group");
            t.True(g1.MaterialColor.g > 0.99f && g2.MaterialColor.g > 0.99f && g1.MaterialColor.b < 0.01f, "painting a group paints everything in it");

            Send(project, "hide");
            t.True(!door.Visible && !door.Solid && toy.PrimitiveFlags == PrimitiveFlags.None, "hidden: not visible, not solid");
            Send(project, "show");
            t.True(door.Visible && door.Solid && toy.PrimitiveFlags == (PrimitiveFlags.Visible | PrimitiveFlags.Collidable), "shown again, solid again");
            Send(project, "solid");
            t.True(!door.Solid && toy.PrimitiveFlags == PrimitiveFlags.Visible, "not solid but visible");
            Send(project, "solid again");
            t.True(door.Solid, "solid again");

            Send(project, "blink");
            yield return Timing.WaitForSeconds(0.08f);
            t.True(!door.Visible, "blinking: it disappeared");
            yield return Timing.WaitForSeconds(0.1f);
            t.True(door.Visible, "and came back");
            yield return Timing.WaitForSeconds(0.7f);
            t.True(door.Visible && door.Solid, "it is visible and solid after the last blink");
            t.Equal(2d, Test.Value(project, "done"), "waited for the blinks");
        }

        [ZTest("objects.light-text")]
        public static IEnumerator<float> LightsAndTexts(Test t)
        {
            Player player = t.Dummy("lighter");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject lamp = rig.Find("Lamp");

            ZProject project = Script(t, rig, "Lamp", new[] { Test.Var("sign", "SceneObject"), Test.Var("done") },
                When(t, "dim", t.B("object.light", "Brightness", "0.5", "Color", "#FF0000", "Range", "20", "Seconds", "0.4", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "off", t.B("object.light", "Brightness", "0")),
                When(t, "flicker", t.B("object.flicker", "Seconds", "0.6", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "text", Test.Store(t.B("object.spawntext", "Text", "one", "Position", "this.Position"), "sign"), t.B("object.settext", "Target", "sign", "Text", "two {player.Nickname}")),
                When(t, "animate", t.B("object.playanimation", "Animation", "NoSuchAnimation"), t.B("object.setanimator", "Name", "x")));

            t.Equal(2f, lamp.Intensity, "the lamp starts as made");
            Send(project, "dim");
            yield return Timing.WaitForSeconds(0.2f);
            t.True(lamp.Intensity > 0.5f && lamp.Intensity < 2f, "dimming on the way: " + lamp.Intensity);
            yield return Timing.WaitForSeconds(0.4f);
            t.Near(0.5f, lamp.Intensity, 0.01f, "brightness");
            t.Near(20f, lamp.Range, 0.01f, "reach");
            t.True(lamp.Color.r > 0.99f && lamp.Color.g < 0.01f, "colour");
            t.Equal(1d, Test.Value(project, "done"), "waited");

            Send(project, "off");
            t.Near(0f, lamp.Intensity, 0.001f, "brightness 0 puts it out at once");
            t.Near(20f, lamp.Range, 0.01f, "an empty field keeps the rest as it was");

            lamp.Intensity = 3f;
            Send(project, "flicker");
            HashSet<float> seen = new HashSet<float>();
            for (int i = 0; i < 20; i++)
            {
                seen.Add(Mathf.Round(lamp.Intensity * 100f));
                yield return Timing.WaitForSeconds(0.04f);
            }

            t.True(seen.Count > 3, "it flickers: " + seen.Count + " different brightnesses");
            yield return Timing.WaitForSeconds(0.3f);
            t.Near(3f, lamp.Intensity, 0.001f, "after flickering it is as bright as before");
            t.Equal(2d, Test.Value(project, "done"), "waited");

            Send(project, "text", player);
            ZObject sign = Obj(project, "sign");
            t.Equal("two " + player.Nickname, sign?.Text, "text changed");
        }

        [ZTest("objects.light-text-missing", ExpectsProblems = true)]
        public static IEnumerator<float> AnimatorsThatAreNotThere(Test t)
        {
            Player player = t.Dummy("animator");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZProject project = Script(t, rig, "Door", null,
                When(t, "animate", t.B("object.playanimation", "Animation", "NoSuchAnimation"), t.B("object.setanimator", "Name", "x")),
                When(t, "light", t.B("object.light", "Brightness", "1"), t.B("object.flicker"), t.B("object.settext", "Text", "x")));
            Send(project, "animate");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("animator") || x.Message.Contains("animatör")), "an object without an animator says so: " + FirstProblem());
            Send(project, "light");
            t.True(ZLog.Recent.All(x => x.Details == null), "lights and text on an object that has none do nothing");
            yield break;
        }

        [ZTest("objects.travel", ExpectsProblems = true)]
        public static IEnumerator<float> Travelling(Test t)
        {
            Player player = t.Dummy("traveller");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject marker = rig.Find("Marker");
            Vector3 start = marker.Position;

            ZProject project = Script(t, rig, "Marker", new[] { Test.Var("done"), Test.Var("moved") },
                When(t, "once", t.B("object.travel", "Points", "[this.Position + vec(4, 0, 0), this.Position + vec(4, 0, 4)]", "Speed", "20", "Wait", "true"), t.B("var.add", "Target", "done")),
                When(t, "loop", t.B("object.travel", "Points", "[vec(0, 0, 0) + this.Position + vec(2, 0, 0), this.Position]", "Speed", "10", "Mode", "loop")),
                When(t, "pingpong", t.B("object.travel", "Points", "[this.Position + vec(2, 0, 0), this.Position + vec(4, 0, 0)]", "Speed", "10", "Mode", "pingpong")),
                When(t, "stop", t.B("object.stopmoving")),
                When(t, "none", t.B("object.travel", "Points", "[]")),
                t.Trigger("Object.Moved", t.B("var.add", "Target", "moved")));

            Send(project, "once");
            yield return Timing.WaitForSeconds(0.9f);
            t.True(Close(marker.Position, start + new Vector3(4f, 0f, 4f), 0.1f), "it went through the points and stopped at the last: " + (marker.Position - start));
            t.Equal(1d, Test.Value(project, "done"), "waited until it arrived");
            t.Equal(1d, Test.Value(project, "moved"), "arrival is reported once");

            marker.Position = start;
            Send(project, "loop");
            yield return Timing.WaitForSeconds(1.2f);
            Vector3 a = marker.Position;
            yield return Timing.WaitForSeconds(0.13f);
            t.True(!Close(a, marker.Position, 0.05f), "a loop never ends");
            t.True(marker.Position.x >= start.x - 0.2f && marker.Position.x <= start.x + 2.2f, "and stays between its points: " + (marker.Position - start));
            Send(project, "stop");
            a = marker.Position;
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Close(a, marker.Position, 0.01f), "stop all movement stops the loop");

            marker.Position = start;
            Send(project, "pingpong");
            yield return Timing.WaitForSeconds(1.7f);
            t.True(marker.Position.x >= start.x + 1.8f && marker.Position.x <= start.x + 4.2f, "back and forth stays between its points: " + (marker.Position - start));
            Send(project, "stop");

            Send(project, "none");
            t.True(ZLog.Recent.Any(x => x.Message.Contains("point") || x.Message.Contains("nokta")) && ZLog.Recent.All(x => x.Details == null), "no points are explained and do not throw");
        }

        [ZTest("objects.follow")]
        public static IEnumerator<float> Following(Test t)
        {
            Player player = t.Dummy("leader");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject marker = rig.Find("Marker");
            ZObject door = rig.Find("Door");
            player.Position = rig.World(0f, 1f, -10f);
            yield return Timing.WaitForSeconds(0.3f);

            ZProject project = Script(t, rig, "Marker", null,
                When(t, "attach", t.B("object.attach", "Leader", "player", "Offset", "vec(0, 2, 0)")),
                When(t, "attach object", t.B("object.attach", "Leader", "findObject(\"Panel\")", "Offset", "vec(0, 3, 0)")),
                When(t, "detach", t.B("object.detach")),
                When(t, "look", t.B("object.look", "Player", "player")));

            Send(project, "attach", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Close(marker.Position, player.Position + new Vector3(0f, 2f, 0f), 0.15f), "it hangs above the player: " + (marker.Position - player.Position));
            player.Position = rig.World(5f, 1f, -10f);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Close(marker.Position, player.Position + new Vector3(0f, 2f, 0f), 0.15f), "and goes where the player goes");
            Send(project, "detach");
            Vector3 left = marker.Position;
            player.Position = rig.World(-5f, 1f, -10f);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Close(left, marker.Position, 0.01f), "detached, it stays");

            Send(project, "attach", player);
            yield return Timing.WaitForSeconds(0.2f);
            player.Kill();
            yield return Timing.WaitForSeconds(0.3f);
            Vector3 whenDead = marker.Position;
            yield return Timing.WaitForSeconds(0.3f);
            t.True(Close(whenDead, marker.Position, 0.01f) && marker.Position.sqrMagnitude > 100f, "it lets go of a dead player instead of flying to the middle of the world: " + marker.Position);

            Send(project, "attach object");
            yield return Timing.WaitForSeconds(0.2f);
            ZObject panel = rig.Find("Panel");
            t.True(Close(marker.Position, panel.Position + new Vector3(0f, 3f, 0f), 0.1f), "attached to an object");
            panel.Position += new Vector3(2f, 0f, 0f);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Close(marker.Position, panel.Position + new Vector3(0f, 3f, 0f), 0.1f), "follows an object");

            Player other = t.Dummy("watched");
            yield return Timing.WaitForSeconds(0.4f);
            other.Position = rig.World(10f, 1f, 12f);
            Send(project, "look", other);
            yield return Timing.WaitForSeconds(0.3f);
            Vector3 toPlayer = other.Position - marker.Position;
            toPlayer.y = 0f;
            t.True(Vector3.Dot(marker.Forward, toPlayer.normalized) > 0.97f, "it faces the player: " + marker.Forward + " " + toPlayer.normalized);
            other.Position = rig.World(-10f, 1f, 20f);
            yield return Timing.WaitForSeconds(0.3f);
            toPlayer = other.Position - marker.Position;
            toPlayer.y = 0f;
            t.True(Vector3.Dot(marker.Forward, toPlayer.normalized) > 0.97f, "and keeps facing it");
            t.True(door != null, "the rest is fine");
        }

        [ZTest("objects.copy-remove")]
        public static IEnumerator<float> CopyingAndRemoving(Test t)
        {
            Player player = t.Dummy("copier");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);

            ZProject project = Script(t, rig, "Group", new[] { Test.Var("copy", "SceneObject") },
                When(t, "copy", Test.Store(t.B("object.copy", "Position", "vec(0, 900, 0)", "Rotation", "vec(0, 0, 0)"), "copy")),
                When(t, "remove door", t.B("object.remove", "Target", "findObject(\"Door\")")),
                When(t, "remove copy", t.B("object.remove", "Target", "copy")));

            Send(project, "copy");
            yield return Timing.WaitForSeconds(0.3f);
            ZObject copy = Obj(project, "copy");
            ZObject group = rig.Find("Group");
            t.True(copy != null && copy.Exists, "a copy was made and handed back");
            if (copy != null && copy.Exists)
            {
                t.True(Close(copy.Position, new Vector3(0f, 900f, 0f)), "at the position asked");
                t.Equal(3, copy.GameObject.GetComponentsInChildren<PrimitiveObjectToy>().Length, "with everything inside");
                t.True(copy.Children.Any(x => x.Name == "G1") && copy.Children.Any(x => x.Name == "G2"), "and the same names");
                ZObject copiedSphere = copy.Children.First(x => x.Name == "G2");
                t.True(Close(copiedSphere.Position - copy.Position, new Vector3(4f, 1f, 0f)), "parts keep their places: " + (copiedSphere.Position - copy.Position));
                t.Near(2f, copiedSphere.Transform.localScale.x, 0.01f, "and sizes");
                t.True(copy.GameObject.GetComponentsInChildren<NetworkIdentity>().All(x => x.netId != 0), "all of it is spawned for players");
                t.True(copy.GameObject.GetComponentsInChildren<PrimitiveObjectToy>().All(x => x.MovementSmoothing > 0 && !x.IsStatic), "and can move");
                t.True(group.Exists && group.Children.Count == 2, "the original is untouched");
            }

            Send(project, "remove copy");
            yield return Timing.WaitForSeconds(0.3f);
            t.True(copy == null || !copy.Exists, "a copy can be removed");

            ZObject door = rig.Find("Door");
            Send(project, "remove door");
            yield return Timing.WaitForSeconds(0.3f);
            t.True(!door.Exists, "an object of the schematic can be removed");
            t.True(rig.Find("Panel") != null, "the others stay");

            Send(project, "copy");
            yield return Timing.WaitForSeconds(0.3f);
            ZObject again = Obj(project, "copy");
            t.True(again != null, "copying goes on");
            t.Stop(project);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(again == null || !again.Exists, "copies belong to the project");
        }

        [ZTest("objects.survive-motion")]
        public static IEnumerator<float> MotionSurvives(Test t)
        {
            Player player = t.Dummy("survivor");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject panel = rig.Find("Panel");
            ZObject door = rig.Find("Door");

            ZProject project = Script(t, rig, "Panel", new[] { Test.Var("after"), Test.Var("other") },
                When(t, "wait", t.B("object.moveto", "Position", "vec(0, 900, 0)", "Seconds", "3", "Wait", "true"), t.B("var.add", "Target", "after")),
                When(t, "twice", t.B("object.moveby", "Offset", "vec(0, 0, 9)", "Seconds", "3", "Wait", "true"), t.B("var.add", "Target", "other")),
                When(t, "replace", t.B("object.moveby", "Offset", "vec(0, 0, 1)", "Seconds", "0.2")),
                When(t, "long", t.B("object.moveby", "Offset", "vec(0, 5, 0)", "Seconds", "3")));

            Send(project, "wait");
            yield return Timing.WaitForSeconds(0.3f);
            NetworkServer.Destroy(panel.GameObject);
            yield return Timing.WaitForSeconds(0.4f);
            t.True(!panel.Exists, "the object is gone");
            t.Equal(1d, Test.Value(project, "after"), "a script that waited for a destroyed object goes on");

            ZProject second = Script(t, rig, "Door", new[] { Test.Var("after"), Test.Var("other") },
                When(t, "twice", t.B("object.moveby", "Offset", "vec(0, 0, 9)", "Seconds", "3", "Wait", "true"), t.B("var.add", "Target", "other")),
                When(t, "replace", t.B("object.moveby", "Offset", "vec(0, 0, 1)", "Seconds", "0.2")),
                When(t, "long", t.B("object.moveby", "Offset", "vec(0, 5, 0)", "Seconds", "3")));
            Send(second, "twice");
            yield return Timing.WaitForSeconds(0.2f);
            Send(second, "replace");
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(1d, Test.Value(second, "other"), "the waiting script goes on when its movement is replaced");

            Vector3 beforeLong = door.Position;
            Send(second, "long");
            yield return Timing.WaitForSeconds(0.3f);
            t.Stop(second);
            Vector3 stopped = door.Position;
            yield return Timing.WaitForSeconds(0.4f);
            t.True(Close(stopped, door.Position, 0.01f) && stopped.y > beforeLong.y, "a stopped project leaves the object where it was");

            ZProject third = Script(t, rig, "Door", null, When(t, "long", t.B("object.moveby", "Offset", "vec(0, 5, 0)", "Seconds", "3")));
            Send(third, "long");
            yield return Timing.WaitForSeconds(0.2f);
            ZNextgen.Feature<Library.ObjectMotion>()?.RoundOver();
            Vector3 over = door.Position;
            yield return Timing.WaitForSeconds(0.3f);
            t.True(Close(over, door.Position, 0.01f), "nothing moves after the round restarted");

            ZProject fourth = Script(t, rig, "Door", new[] { Test.Var("after") },
                When(t, "long", t.B("object.moveby", "Offset", "vec(0, 5, 0)", "Seconds", "3", "Wait", "true"), t.B("var.add", "Target", "after")),
                When(t, "blink", t.B("object.blink", "Times", "0")));
            Send(fourth, "long");
            Send(fourth, "blink");
            yield return Timing.WaitForSeconds(0.2f);
            NetworkServer.Destroy(rig.Schematic.gameObject);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(rig.Schematic == null, "the schematic is gone");
            t.True(!fourth.Running, "and its project ended");
        }
    }
}
