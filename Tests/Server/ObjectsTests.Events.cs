using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdminToys;
using Footprinting;
using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Subroutines;
using PlayerStatsSystem;
using MER.Features.Objects;
using UnityEngine;
using PrimitiveObjectToy = AdminToys.PrimitiveObjectToy;

namespace ZamertNext.ServerTests
{
    public static partial class ObjectsTests
    {
        private static ZTriggerDef On(Test t, string ev, string[] settings, params ZBlockDef[] blocks)
        {
            ZTriggerDef trigger = t.Trigger(ev, blocks);
            for (int i = 0; settings != null && i + 1 < settings.Length; i += 2)
                trigger.Args[settings[i]] = new ZArg(settings[i + 1]);
            return trigger;
        }

        private static ZProject Scripts(Test t, Rig rig, IEnumerable<ZVariableDef> variables, params KeyValuePair<string, ZTriggerDef[]>[] scripts)
        {
            ZBundle bundle = new ZBundle { Kind = ZBundle.SchematicKind };
            int number = 0;
            foreach (KeyValuePair<string, ZTriggerDef[]> script in scripts)
                bundle.Scripts.Add(new ZScriptDef { Id = "s" + ++number, Name = "script " + number, Object = script.Key == null ? null : new ZObjectRef { Path = script.Key }, Triggers = script.Value.ToList() });
            if (variables != null)
                bundle.Variables.AddRange(variables);
            return rig.Start(t, bundle);
        }

        private static KeyValuePair<string, ZTriggerDef[]> Sits(string path, params ZTriggerDef[] triggers) => new KeyValuePair<string, ZTriggerDef[]>(path, triggers);

        private static ZBlockDef Count(Test t, string variable) => t.B("var.add", "Target", variable);

        [ZTest("objects.proximity")]
        public static IEnumerator<float> Proximity(Test t)
        {
            Player walker = t.Dummy("walker");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            walker.Position = rig.World(0f, 1f, -20f);
            walker.LookRotation = new Vector2(0f, 0f);
            yield return Timing.WaitForSeconds(0.3f);

            ZProject project = Script(t, rig, "Door", new[] { Test.Var("near"), Test.Var("away"), Test.Var("nearby"), Test.Var("touch"), Test.Var("untouch"), Test.Var("looked"), Test.Var("who", "text") },
                On(t, "Object.Approached", new[] { "Distance", "4" }, Count(t, "near"), t.B("var.set", "Target", "who", "Value", "player.Nickname")),
                On(t, "Object.Departed", new[] { "Distance", "4" }, Count(t, "away")),
                On(t, "Object.Nearby", new[] { "Distance", "4", "Seconds", "0.3" }, Count(t, "nearby")),
                On(t, "Object.Touched", null, Count(t, "touch")),
                On(t, "Object.Untouched", null, Count(t, "untouch")),
                On(t, "Object.LookedAt", new[] { "Seconds", "0.3", "Distance", "6" }, Count(t, "looked")));

            yield return Timing.WaitForSeconds(0.4f);
            t.True(ZValues.ToNumber(Test.Value(project, "near")) + ZValues.ToNumber(Test.Value(project, "nearby")) + ZValues.ToNumber(Test.Value(project, "touch")) + ZValues.ToNumber(Test.Value(project, "looked")) == 0d, "nobody is near, so nothing happens");

            walker.Position = rig.World(0f, 1f, 3f);
            yield return Timing.WaitForSeconds(0.9f);
            t.Equal(1d, Test.Value(project, "near"), "approached once");
            t.Equal(walker.Nickname, Test.Value(project, "who"), "with the player");
            t.True(ZValues.ToNumber(Test.Value(project, "nearby")) >= 1d, "nearby runs for the player who is near: " + Test.Value(project, "nearby"));
            t.Equal(0d, Test.Value(project, "touch"), "not touching yet");
            t.Equal(1d, Test.Value(project, "looked"), "looking at the door runs once, however long the player looks");

            walker.Position = rig.World(0f, 1f, 5.7f);
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(1d, Test.Value(project, "touch"), "touched when the body overlaps the object");
            t.Equal(1d, Test.Value(project, "near"), "still just one approach");

            walker.Position = rig.World(0f, 1f, -20f);
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(1d, Test.Value(project, "untouch"), "untouched when the player leaves");
            t.Equal(1d, Test.Value(project, "away"), "departed when the player goes away");

            walker.Position = rig.World(0f, 1f, 5.7f);
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(2d, Test.Value(project, "touch"), "touched again");
            t.Equal(2d, Test.Value(project, "near"), "approached again");
            walker.Kill();
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(2d, Test.Value(project, "untouch"), "a player who dies on the object stops touching it");
            t.Equal(2d, Test.Value(project, "away"), "and has gone away");
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(2d, Test.Value(project, "untouch"), "never twice");

            Player leaver = t.Dummy("leaver");
            yield return Timing.WaitForSeconds(0.4f);
            leaver.Position = rig.World(0f, 1f, 5.7f);
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(3d, Test.Value(project, "near"), "another player comes");
            NetworkServer.Destroy(leaver.GameObject);
            yield return Timing.WaitForSeconds(0.5f);
            t.Equal(2d, Test.Value(project, "away"), "a player who disconnects is simply forgotten");
            t.Equal(2d, Test.Value(project, "untouch"), "no event for someone who is no longer there");
        }

        [ZTest("objects.used")]
        public static IEnumerator<float> Using(Test t)
        {
            Player plain = t.Dummy("plain");
            Player carded = t.Dummy("carded");
            Player far = t.Dummy("far");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            plain.Position = rig.World(0f, 1f, 4.5f);
            carded.Position = rig.World(0.5f, 1f, 4.5f);
            far.Position = rig.World(0f, 1f, -5f);
            Item card = carded.AddItem(ItemType.KeycardO5);
            carded.CurrentItem = card;
            far.AddItem(ItemType.KeycardO5);
            yield return Timing.WaitForSeconds(0.4f);

            ZProject project = Scripts(t, rig, new[] { Test.Var("used"), Test.Var("free"), Test.Var("refused"), Test.Var("held", "text"), Test.Var("missing", "text"), Test.Var("panel"), Test.Var("group") },
                Sits("Door",
                    On(t, "Object.Used", new[] { "Distance", "3", "Permission", "ContainmentLevelOne" }, Count(t, "used"), t.B("var.set", "Target", "held", "Value", "\"{item.Type}\"")),
                    On(t, "Object.Refused", null, Count(t, "refused"), t.B("var.set", "Target", "missing", "Value", "\"{permission}\""))),
                Sits("Door", On(t, "Object.Used", new[] { "Distance", "3" }, Count(t, "free"))),
                Sits("Panel", On(t, "Object.Used", null, Count(t, "panel"))),
                Sits("Group", On(t, "Object.Used", null, Count(t, "group"))));
            yield return Timing.WaitForSeconds(0.4f);

            ZObject door = rig.Find("Door");
            InvisibleInteractableToy[] toys = Test.Areas(door.GameObject);
            t.Equal(1, toys.Length, "one area for the object, shared by all the events on it");
            InvisibleInteractableToy toy = toys[0];
            t.True(toy.netId != 0 && toy.InteractionDuration == 0f, "spawned, and the key works at once");
            t.True(toy.transform.parent == null, "it hangs on nothing, so a player cannot get it before the thing it belongs to");
            Collider area = toy.GetComponent<Collider>();
            Bounds doorBox = new Bounds(door.Position, new Vector3(2f, 2f, 0.2f));
            t.True(area != null && area.bounds.Contains(doorBox.min) && area.bounds.Contains(doorBox.max), "the area covers the door: " + area?.bounds);
            t.True(area != null && area.bounds.size.x < 3f && area.bounds.size.z < 1f, "and is not much bigger: " + area?.bounds.size);

            toy.ServerInteract(plain.ReferenceHub, 0);
            t.Equal(0d, Test.Value(project, "used"), "without the right keycard it is not used");
            t.Equal(1d, Test.Value(project, "free"), "the event without a permission is used");
            t.Equal(1d, Test.Value(project, "refused"), "and the player is refused");
            t.True(ZValues.ToText(Test.Value(project, "missing")).Contains("ContainmentLevelOne"), "told which permission was missing: " + Test.Value(project, "missing"));

            toy.ServerInteract(carded.ReferenceHub, 0);
            t.Equal(1d, Test.Value(project, "used"), "with the keycard it is used");
            t.Equal("KeycardO5", Test.Value(project, "held"), "and tells what the player holds");
            t.Equal(2d, Test.Value(project, "free"), "both events run");
            t.Equal(1d, Test.Value(project, "refused"), "nobody is refused");

            toy.ServerInteract(far.ReferenceHub, 0);
            t.True(ZValues.ToNumber(Test.Value(project, "used")) == 1d && ZValues.ToNumber(Test.Value(project, "free")) == 2d, "a player who is too far away does nothing");

            plain.IsBypassEnabled = true;
            toy.ServerInteract(plain.ReferenceHub, 0);
            t.Equal(2d, Test.Value(project, "used"), "bypass mode opens it, like a door");
            plain.IsBypassEnabled = false;

            plain.Kill();
            toy.ServerInteract(plain.ReferenceHub, 0);
            t.Equal(2d, Test.Value(project, "used"), "a dead player does nothing");

            ZObject panel = rig.Find("Panel");
            Collider panelArea = Test.Areas(panel.GameObject).First().GetComponent<Collider>();
            t.True(Quaternion.Angle(panelArea.transform.rotation, panel.Transform.rotation) < 1f, "the area of a turned object is turned with it");
            t.True(Close(panelArea.transform.lossyScale, new Vector3(3f, 1f, 1f), 0.05f), "and as big as it: " + panelArea.transform.lossyScale);
            t.True(Close(panelArea.ClosestPoint(panel.Position), panel.Position, 0.01f), "and around it");

            ZObject group = rig.Find("Group");
            Collider groupArea = Test.Areas(group.GameObject).First().GetComponent<Collider>();
            foreach (string part in new[] { "Group/G1", "Group/G2" })
                t.True(Close(groupArea.ClosestPoint(rig.Find(part).Position), rig.Find(part).Position, 0.01f), "the area of an empty group covers " + part);
            t.True(groupArea.bounds.size.z > 5f, "along the turned group: " + groupArea.bounds.size);

            panel.Position += new Vector3(0f, 0f, 3f);
            yield return Timing.WaitForSeconds(0.2f);
            t.True(Close(panelArea.ClosestPoint(panel.Position), panel.Position, 0.01f), "the area goes with the object");

            ZProject holding = Scripts(t, rig, new[] { Test.Var("used") }, Sits("Marker", On(t, "Object.Used", new[] { "HoldSeconds", "2" }, Count(t, "used"))));
            InvisibleInteractableToy markerToy = Test.Areas(rig.Find("Marker").GameObject).First();
            t.Near(2f, markerToy.InteractionDuration, 0.001f, "the key has to be held for the time asked");
            far.Position = rig.World(0f, 1f, 11f);
            markerToy.ServerInteract(far.ReferenceHub, 0);
            t.Equal(0d, Test.Value(holding, "used"), "pressing is not enough");
            FieldInfo searched = typeof(InvisibleInteractableToy).GetField("OnSearched", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            ((System.Action<ReferenceHub>)searched.GetValue(markerToy))?.Invoke(far.ReferenceHub);
            t.Equal(1d, Test.Value(holding, "used"), "holding it long enough uses it");

            NetworkServer.Destroy(door.GameObject);
            yield return Timing.WaitForSeconds(0.3f);
            t.Stop(project);
            t.Stop(holding);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(markerToy == null, "when the project ends the area it made is removed");
        }

        [ZTest("objects.hit")]
        public static IEnumerator<float> Hitting(Test t)
        {
            Player shooter = t.Dummy("shooter");
            Rig rig = Rig.Spawn(t);
            yield return Timing.WaitForSeconds(0.5f);
            ZObject door = rig.Find("Door");
            ZObject group = rig.Find("Group");

            ZProject project = Scripts(t, rig, new[] { Test.Var("hits"), Test.Var("broken"), Test.Var("left"), Test.Var("who", "text"), Test.Var("shield", "bool"), Test.Var("kind", "text"), Test.Var("groupHits"), Test.Var("groupLeft"), Test.Var("tough"), Test.Var("both") },
                Sits("Door",
                    On(t, "Object.Hit", new[] { "Health", "100" },
                        Count(t, "hits"),
                        t.B("var.set", "Target", "left", "Value", "health"),
                        t.B("var.set", "Target", "kind", "Value", "damageType"),
                        Test.With(t.B("flow.if", "Condition", "shield"), t.B("var.set", "Target", "damage", "Value", "0")),
                        Test.With(t.B("flow.if", "Condition", "not shield"), t.B("var.set", "Target", "damage", "Value", "damage * 2"))),
                    On(t, "Object.Broken", null, Count(t, "broken"), t.B("var.set", "Target", "who", "Value", "player.Nickname"))),
                Sits("Group", On(t, "Object.Hit", new[] { "Health", "100" }, Count(t, "groupHits"), t.B("var.set", "Target", "groupLeft", "Value", "health"))),
                Sits("Panel", On(t, "Object.Hit", null, Count(t, "tough"))),
                Sits("Panel", On(t, "Object.Hit", new[] { "Health", "50" }, Count(t, "both"))),
                Sits("Door", When(t, "shield on", t.B("var.set", "Target", "shield", "Value", "true")), When(t, "shield off", t.B("var.set", "Target", "shield", "Value", "false")),
                    When(t, "set", t.B("var.set", "Target", "this.Durability", "Value", "7")), When(t, "empty", t.B("var.set", "Target", "this.Durability", "Value", "0"))));
            yield return Timing.WaitForSeconds(0.5f);

            IDestructible target = door.GameObject.GetComponent<IDestructible>();
            t.True(target != null, "the shape of the object answers as something that can be damaged");
            if (target == null)
                yield break;

            ScpDamageHandler Hit(float damage) => new ScpDamageHandler(shooter.ReferenceHub, damage, DeathTranslations.Unknown);
            t.Equal(100d, ZRegistry.ReadMember(door, "Durability"), "the object starts with the health asked for");
            t.True(target.Damage(10f, Hit(10f), door.Position), "a hit is registered");
            t.Equal(1d, Test.Value(project, "hits"), "Object.Hit ran");
            t.Equal(90d, Test.Value(project, "left"), "and says how much health is left");
            t.Equal("Unknown", Test.Value(project, "kind"), "and what hit it");
            t.Equal(80d, ZRegistry.ReadMember(door, "Durability"), "the event changed the damage: twice as much was taken off");

            Ray ray = new Ray(rig.World(0f, 1f, 0f), Vector3.forward);
            bool found = Physics.Raycast(ray, out RaycastHit hit, 20f) && hit.collider.TryGetComponent(out IDestructible byBullet);
            t.True(found && hit.collider.GetComponentInParent<SchematicObject>() == rig.Schematic, "a ray from the middle hits the door and finds something to damage");

            IDestructible first = rig.Find("Group/G1").GameObject.GetComponent<IDestructible>();
            IDestructible second = rig.Find("Group/G2").GameObject.GetComponent<IDestructible>();
            t.True(first != null && second != null, "every shape of a group answers");
            ExplosionDamageHandler Blast(float damage) => new ExplosionDamageHandler(new Footprint(shooter.ReferenceHub), new Footprint(shooter.ReferenceHub), Vector3.zero, damage, 50, ExplosionType.Grenade);
            first.Damage(40f, Blast(40f), group.Position);
            second.Damage(70f, Blast(70f), group.Position);
            t.Equal(0d, Test.Value(project, "groupHits"), "an explosion is worked out a moment later");
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(1d, Test.Value(project, "groupHits"), "once for the whole object");
            t.Equal(30d, ZRegistry.ReadMember(group, "Durability"), "with the biggest hit: " + ZRegistry.ReadMember(group, "Durability"));

            Player scp = t.Dummy("scp", RoleTypeId.Scp939);
            yield return Timing.WaitForSeconds(0.5f);
            scp.Position = rig.World(0f, 1f, 4.5f);
            yield return Timing.WaitForSeconds(0.4f);
            List<IDestructible> seen = ScpAttackAbilityBase<PlayerRoles.PlayableScps.Scp939.Scp939Role>.DetectDestructibles(scp.ReferenceHub, 0f, 4f, false).ToList();
            t.True(seen.Any(x => x.GetType().Name == "ZHitTarget" && ((Component)x).transform.IsChildOf(door.Transform)), "an SCP attack finds the door: " + string.Join(", ", seen.Select(x => x.GetType().Name)));
            IDestructible bySlash = seen.FirstOrDefault(x => x.GetType().Name == "ZHitTarget" && ((Component)x).transform.IsChildOf(door.Transform));
            if (bySlash != null)
            {
                bySlash.Damage(5f, new ScpDamageHandler(scp.ReferenceHub, 5f, DeathTranslations.Unknown), bySlash.CenterOfMass);
                t.Equal(2d, Test.Value(project, "hits"), "and hits it");
                t.Equal("Unknown", Test.Value(project, "kind"), "with the damage type of the attack");
                t.Equal(70d, ZRegistry.ReadMember(door, "Durability"), "the damage counts");
            }

            door.Solid = false;
            yield return Timing.WaitForSeconds(0.5f);
            t.True(!ScpAttackAbilityBase<PlayerRoles.PlayableScps.Scp939.Scp939Role>.DetectDestructibles(scp.ReferenceHub, 0f, 4f, false).Any(x => x.GetType().Name == "ZHitTarget" && ((Component)x).transform.IsChildOf(door.Transform)), "an SCP does not find a shape that is not solid");
            door.Solid = true;
            yield return Timing.WaitForSeconds(0.5f);

            t.True(target.Damage(40f, Hit(40f), door.Position), "a big hit");
            t.Equal(1d, Test.Value(project, "broken"), "when the health has run out Object.Broken runs, once");
            t.Equal(shooter.Nickname, Test.Value(project, "who"), "with the one who broke it");
            t.Equal(0d, ZRegistry.ReadMember(door, "Durability"), "nothing is left");
            t.True(!target.Damage(10f, Hit(10f), door.Position), "a broken object takes no more hits");
            t.Equal(3d, Test.Value(project, "hits"), "and runs nothing more");

            ZProject repairing = RunOn(t, rig, "Door", shooter, null, t.B("object.repair", "Amount", "30"));
            t.Equal(30d, ZRegistry.ReadMember(door, "Durability"), "repair gives health back: " + ZRegistry.ReadMember(door, "Durability"));
            t.True(target.Damage(10f, Hit(10f), door.Position), "it can be hit again");
            ZProject full = RunOn(t, rig, "Door", shooter, null, t.B("object.repair"));
            t.Equal(100d, ZRegistry.ReadMember(door, "Durability"), "repair with 0 mends it completely");
            t.True(repairing != null && full != null, "projects ran");

            Send(project, "shield on");
            t.True(target.Damage(40f, Hit(40f), door.Position), "a shielded object is still hit");
            t.Equal(100d, ZRegistry.ReadMember(door, "Durability"), "but the script set the damage to 0");
            Send(project, "shield off");

            Send(project, "set");
            t.Equal(7d, ZRegistry.ReadMember(door, "Durability"), "the durability can be written");
            Send(project, "empty");
            t.Equal(0d, ZRegistry.ReadMember(door, "Durability"), "also down to nothing");
            t.Equal(2d, Test.Value(project, "broken"), "which breaks it");

            IDestructible tough = rig.Find("Panel").GameObject.GetComponent<IDestructible>();
            t.True(tough.Damage(500f, Hit(500f), rig.Find("Panel").Position), "an object without health can be hit");
            t.Equal(1d, Test.Value(project, "tough"), "it reports it");
            t.Equal(1d, Test.Value(project, "both"), "also for the other script on the same object");
            t.Equal(0d, ZRegistry.ReadMember(rig.Find("Panel"), "Durability"), "a 500 damage hit broke the panel that has 50 health: " + ZRegistry.ReadMember(rig.Find("Panel"), "Durability"));

            Player gone = t.Dummy("gone");
            yield return Timing.WaitForSeconds(0.4f);
            ScpDamageHandler lastHit = new ScpDamageHandler(gone.ReferenceHub, 1f, DeathTranslations.Unknown);
            NetworkServer.Destroy(gone.GameObject);
            yield return Timing.WaitForSeconds(0.3f);
            target.Damage(1f, lastHit, door.Position);
            NetworkServer.Destroy(door.GameObject);
            yield return Timing.WaitForSeconds(0.3f);
            t.True(!door.Exists, "the door is gone");
        }
    }
}
