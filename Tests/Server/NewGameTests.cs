using System;
using System.Collections.Generic;
using System.Linq;
using Effects.Outlines;
using LabApi.Features.Wrappers;
using MEC;
using MER.Features.Objects;
using MER.Features.Serializable;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp953;
using PlayerRoles.Voice.LandlinePhones;
using UnityEngine;
using ZamertNext.Features;

namespace ZamertNext.ServerTests
{
    public static class NewGameTests
    {
        private static ZProject Build(Test t, IEnumerable<ZTriggerDef> triggers, params ZVariableDef[] variables)
        {
            ZBundle bundle = new ZBundle { Kind = ZBundle.PackageKind };
            ZScriptDef script = new ZScriptDef { Id = "s1", Name = "script" };
            script.Triggers.AddRange(triggers);
            bundle.Scripts.Add(script);
            bundle.Variables.AddRange(variables);
            return t.Start(bundle);
        }

        private static ZTriggerDef On(ZTriggerDef trigger, string name, string value)
        {
            trigger.Args[name] = new ZArg(value);
            return trigger;
        }

        private static ZTriggerDef Signal(Test t, string name, params ZBlockDef[] blocks) => On(t.Trigger("Signal.Received", blocks), "Name", name);

        private static void Fire(ZProject project, string signal, Player player = null) => ZSignalEvent.Instance.Fire(x => x.Project == project && ZNames.Same(x.ArgText("Name"), signal), "signal", signal, "player", player);

        [ZTest("newgame.patches")]
        public static IEnumerator<float> Patches(Test t)
        {
            yield return Timing.WaitForSeconds(0.1f);
            t.Equal(0, ZGamePatches.Missing, "every new event found its place in the game");
            t.True(ZGamePatches.Working >= 10, "patches: " + ZGamePatches.Working);
        }

        [ZTest("newgame.phones")]
        public static IEnumerator<float> PhoneCalls(Test t)
        {
            LandlinePhone first = LandlinePhone.AllInstances.First();
            LandlinePhone second = LandlinePhone.AllInstances.Last();
            string name = first.PhoneName;
            Player player = t.Dummy("caller");
            yield return Timing.WaitForSeconds(0.3f);
            ZProject project = Build(t, new[]
            {
                On(t.Trigger("Phone.Using", Test.With(t.B("flow.if", "Condition", "block"), t.B("event.cancel"))), "PhoneName", "TEST LINE"),
                On(t.Trigger("Phone.Changed", t.B("var.add", "Target", "calls", "Amount", "1"), t.B("var.set", "Target", "who", "Value", "player"), t.B("var.set", "Target", "line", "Value", "phone")), "State", "InCall"),
            }.Concat(new[]
            {
                Signal(t, "ring", t.B("phone.ring", "Phone", "nearestPhone(player)")),
                Signal(t, "connect", t.B("phone.connect", "Phone", "findPhone(\"TEST LINE\")", "Seconds", "60")),
                Signal(t, "hangup", t.B("phone.hangup", "Phone", "line")),
                Signal(t, "count", t.B("var.set", "Target", "count", "Value", "allPhones.Count")),
            }), Test.Var("block", "bool", "true"), Test.Var("calls"), Test.Var("who", "Player"), Test.Var("line", "Phone"), Test.Var("count"));

            first.PhoneName = "TEST LINE";
            player.Position = first.transform.position;
            yield return Timing.WaitForSeconds(0.1f);
            first.ServerInteract(player.ReferenceHub, 0);
            t.Equal(LandlinePhone.PhoneState.Idle, first.CurState, "a stopped use does nothing");
            project.Variables.Write(project.Bundle.Variables[0], null, null, false, out _);
            Fire(project, "ring", player);
            t.Equal(LandlinePhone.PhoneState.Ringing, first.CurState, "the phone rings");
            t.Equal(LandlinePhone.PhoneState.Idle, second.CurState, "the others stay quiet");
            first.ServerInteract(player.ReferenceHub, 0);
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(LandlinePhone.PhoneState.InCall, first.CurState, "it is answered");
            t.Equal(1d, Test.Value(project, "calls"), "the event ran once");
            t.Equal(player, Test.Value(project, "who"), "it knows who answered");
            t.Equal("TEST LINE", ZValues.ToText(Test.Value(project, "line")), "a phone fits in a variable");
            Fire(project, "hangup", player);
            t.Equal(LandlinePhone.PhoneState.Disconnected, first.CurState, "it hangs up");
            Fire(project, "connect", player);
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(LandlinePhone.PhoneState.InCall, first.CurState, "a block connects it");
            Fire(project, "count");
            t.Equal((double)LandlinePhone.AllInstances.Count, Test.Value(project, "count"), "all phones are listed");
            Fire(project, "hangup", player);
            first.PhoneName = name;
        }

        [ZTest("newgame.fox")]
        public static IEnumerator<float> Fox(Test t)
        {
            Player human = t.Dummy("human");
            Player fox = t.Dummy("fox", RoleTypeId.Scp953);
            yield return Timing.WaitForSeconds(1f);
            Foxes.Disguise(fox, RoleTypeId.ClassD, false);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(!Foxes.Disguise(fox, RoleTypeId.ClassD, false), "the look it has already is no change");
            ZProject project = Build(t, new[]
            {
                t.Trigger("Scp953.Disguising", t.B("var.add", "Target", "asked", "Amount", "1"), Test.With(t.B("flow.if", "Condition", "block"), t.B("event.cancel"))),
                t.Trigger("Scp953.Disguised", t.B("var.add", "Target", "done", "Amount", "1"), t.B("var.set", "Target", "became", "Value", "role")),
                t.Trigger("Scp953.Bewitching", t.B("var.set", "Target", "reached", "Value", "targets.Count"), Test.With(t.B("flow.if", "Condition", "block"), t.B("event.cancel"))),
                t.Trigger("Scp953.Pounce", t.B("var.add", "Target", "pounces", "Amount", "1")),
                t.Trigger("Scp953.Hunt", t.B("var.add", "Target", "hunts", "Amount", "1")),
                Signal(t, "look", Test.Store(t.B("scp953.disguise", "Players", "player", "Role", "Scientist"), "ok")),
                Signal(t, "read", t.B("var.set", "Target", "looks", "Value", "player.LooksLike")),
                Signal(t, "essence", t.B("var.set", "Target", "essence", "Value", "player.Essence")),
            }, Test.Var("block", "bool", "true"), Test.Var("asked"), Test.Var("done"), Test.Var("became", "RoleTypeId"), Test.Var("looks", "RoleTypeId"), Test.Var("reached"), Test.Var("pounces"), Test.Var("hunts"), Test.Var("ok", "bool"), Test.Var("essence"));

            Fire(project, "look", fox);
            yield return Timing.WaitForSeconds(0.5f);
            Fire(project, "read", fox);
            t.Equal(true, Test.Value(project, "ok"), "the fox changes its look");
            t.Equal(RoleTypeId.Scientist, Test.Value(project, "looks"), "it looks like a scientist");
            t.Equal(RoleTypeId.Scientist, Test.Value(project, "became"), "the event tells the role");
            t.Equal(0d, Test.Value(project, "asked"), "a block does not ask itself");
            Fire(project, "look", human);
            t.Equal(false, Test.Value(project, "ok"), "a human cannot be disguised");
            Fire(project, "read", human);
            t.Equal(RoleTypeId.ClassD, Test.Value(project, "looks"), "a human looks like the own role");

            Library.FoxActions.SetEssence(fox, 77f);
            Fire(project, "essence", fox);
            t.True(Math.Abs((double)Test.Value(project, "essence") - 77d) < 2d, "essence can be set and read");

            Scp953PolymorphicAbility ability = Foxes.Part<Scp953PolymorphicAbility>(fox);
            double before = (double)Test.Value(project, "done");
            ability.ServerRequestReveal(false);
            yield return Timing.WaitForSeconds(0.4f);
            t.Equal(1d, Test.Value(project, "asked"), "a reveal asks first");
            t.Equal(before, Test.Value(project, "done"), "a stopped reveal does nothing");
            human.Position = fox.Position + Vector3.forward;
            yield return Timing.WaitForSeconds(0.2f);
            Foxes.Part<Scp953BewitchAbility>(fox).ServerActivateAbility();
            t.True((double)Test.Value(project, "reached") >= 1d, "the targets are counted");
            t.True(Foxes.LookOf(fox) == RoleTypeId.Scientist, "a stopped bewitching keeps the disguise");
            project.Variables.Write(project.Bundle.Variables[0], null, null, false, out _);
            ability.ServerRequestReveal(false);
            yield return Timing.WaitForSeconds(0.4f);
            Fire(project, "read", fox);
            t.Equal(RoleTypeId.Scp953, Test.Value(project, "looks"), "now it shows its real form");
            Foxes.Part<Scp953PounceAbility>(fox).State = Scp953PounceState.LandMiss;
            Foxes.Part<Scp953PounceAbility>(fox).State = Scp953PounceState.LandMiss;
            t.Equal(1d, Test.Value(project, "pounces"), "the pounce event runs once for one change");
            Foxes.Part<Scp953FoxHuntAbility>(fox).IsHunting.TargetState = true;
            yield return Timing.WaitForSeconds(0.2f);
            t.Equal(1d, Test.Value(project, "hunts"), "the hunt is seen");
        }

        [ZTest("newgame.outlines")]
        public static IEnumerator<float> OutlineTest(Test t)
        {
            Player player = t.Dummy("lit");
            Player viewer = t.Dummy("viewer");
            yield return Timing.WaitForSeconds(0.5f);
            Pickup coin = Pickup.Create(ItemType.Coin, player.Position);
            coin.Spawn();
            ZProject project = Build(t, new[]
            {
                Signal(t, "all", t.B("outline.player", "Players", "player", "Color", "\"#FF0000\"", "Seconds", "0", "ThroughWalls", "true")),
                Signal(t, "some", t.B("outline.player", "Players", "player", "Viewers", "playersNamed(\"viewer\")", "Seconds", "0.5", "Name", "two")),
                Signal(t, "coin", t.B("outline.pickup", "Pickup", "coin", "Seconds", "0")),
                Signal(t, "clear", t.B("outline.remove", "Players", "player", "Pickup", "coin")),
            }.Where(x => x.Args["Name"].Value != "some"), Test.Var("coin", "Pickup"));
            project.Variables.Write(project.Bundle.Variables[0], null, null, coin, out _);

            Fire(project, "all", player);
            yield return Timing.WaitForSeconds(0.1f);
            t.True(player.ReferenceHub.CanSeeAnyOutline(player.ReferenceHub) || viewer.ReferenceHub.CanSeeAnyOutline(player.ReferenceHub), "the player is outlined");
            OutlineEffect effect = Outlines.Instance.EffectOf(player);
            t.True(effect != null && effect.OutlineColor == Color.red && effect.SeeThroughWalls, "in the right colour, through walls");
            player.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            yield return Timing.WaitForSeconds(0.5f);
            t.True(!ReferenceEquals(effect, Outlines.Instance.EffectOf(player)) && viewer.ReferenceHub.CanSeeAnyOutline(player.ReferenceHub), "a new role keeps the outline");
            Outlines.Instance.Add(project, "two", player, null, new List<Player> { player }, Color.blue, 0.4f, false, 3f, false);
            t.True(Outlines.Instance.EffectOf(player) is SelectionBasedOutlineEffect some && some.Hubs.Length == 1, "only chosen players see it");
            yield return Timing.WaitForSeconds(0.7f);
            t.True(!(Outlines.Instance.EffectOf(player) is SelectionBasedOutlineEffect), "it ends in time");
            Fire(project, "coin", player);
            t.True(coin.Base.OutlineController != null && coin.Base.OutlineController.AllActiveOutlines.Any(), "an item is outlined");
            Fire(project, "clear", player);
            t.True(!coin.Base.OutlineController.AllActiveOutlines.Any() && !viewer.ReferenceHub.CanSeeAnyOutline(player.ReferenceHub), "both are cleared");
            Fire(project, "all", player);
            player.Kill();
            yield return Timing.WaitForSeconds(0.3f);
            t.Stop(project);
            t.True(Outlines.Instance.EffectOf(player) == null, "a stopped project leaves nothing");
        }

        private static TeleportObject Teleport(Test t, string id, Vector3 position, params string[] targets)
        {
            GameObject made = new GameObject("Teleport " + id);
            made.transform.position = position;
            made.AddComponent<BoxCollider>().isTrigger = true;
            t.Own(made);
            SerializableTeleport settings = new SerializableTeleport { Cooldown = 0f };
            settings.Targets.AddRange(targets);
            return made.AddComponent<TeleportObject>().Init(settings, id, null);
        }

        [ZTest("newgame.teleports")]
        public static IEnumerator<float> TeleportTest(Test t)
        {
            Player player = t.Dummy("traveller");
            yield return Timing.WaitForSeconds(0.5f);
            Vector3 start = player.Position;
            Vector3 far = start + new Vector3(0f, 200f, 0f);
            TeleportObject a = Teleport(t, "tpA", start + new Vector3(0f, 100f, 0f), "tpB");
            TeleportObject b = Teleport(t, "tpB", far);
            TeleportObject c = Teleport(t, "tpC", far + new Vector3(0f, 50f, 0f));
            ZProject project = Build(t, new[]
            {
                On(t.Trigger("Teleport.Using", Test.With(t.B("flow.if", "Condition", "block"), t.B("event.cancel"))), "Teleport", "tpA"),
                t.Trigger("Teleport.Used", t.B("var.add", "Target", "used", "Amount", "1"), t.B("var.set", "Target", "where", "Value", "target")),
                Signal(t, "off", t.B("teleport.switch", "Id", "tpA", "On", "false")),
                Signal(t, "on", t.B("teleport.switch", "Id", "tpA", "On", "true")),
                Signal(t, "aim", t.B("teleport.aim", "Id", "tpA", "Target", "tpC")),
                Signal(t, "send", t.B("teleport.send", "Players", "player", "Id", "tpC")),
                Signal(t, "read", t.B("var.set", "Target", "ison", "Value", "teleportOn(\"tpA\")")),
            }, Test.Var("block", "bool", "true"), Test.Var("used"), Test.Var("where", "text"), Test.Var("ison", "bool"));
            Collider body = player.GameObject.GetComponentInChildren<Collider>();

            a.OnTriggerEnter(body);
            t.Equal(0d, Test.Value(project, "used"), "a stopped teleport does not move");
            project.Variables.Write(project.Bundle.Variables[0], null, null, false, out _);
            a.OnTriggerEnter(body);
            t.Equal(1d, Test.Value(project, "used"), "an allowed one does");
            t.Equal("tpB", Test.Value(project, "where"), "to its target");
            t.True(Vector3.Distance(player.Position, far) < 3f, "the player is there");
            Fire(project, "off");
            Fire(project, "read");
            a.OnTriggerEnter(body);
            t.Equal(1d, Test.Value(project, "used"), "a teleport that is off is dead");
            t.Equal(false, Test.Value(project, "ison"), "teleportOn knows it");
            Fire(project, "on");
            Fire(project, "aim");
            a.OnTriggerEnter(body);
            t.Equal("tpC", Test.Value(project, "where"), "a new target works");
            player.Position = start;
            Fire(project, "send", player);
            t.True(Vector3.Distance(player.Position, c.transform.position) < 3f, "a block sends the player there");
            t.Stop(project);
            t.Equal("tpB", a.Base.Targets.Single(), "the old target comes back");
            player.Position = start;
            t.True(b != null, "the other end is untouched");
        }

        [ZTest("newgame.recordings")]
        public static IEnumerator<float> Recordings(Test t)
        {
            MapGeneration.Spawnables.AudioLog log = MapGeneration.Spawnables.AudioLog.Instances.FirstOrDefault();
            if (log == null)
            {
                t.Note("no recordings on this map");
                yield break;
            }

            Player player = t.Dummy("listener");
            yield return Timing.WaitForSeconds(0.3f);
            player.Position = log.transform.position;
            ZProject project = Build(t, new[]
            {
                t.Trigger("AudioLog.Playing", t.B("var.set", "Target", "length", "Value", "seconds"), t.B("event.cancel")),
                Signal(t, "play", Test.Store(t.B("audiolog.play", "Position", "player"), "ok")),
            }, Test.Var("length"), Test.Var("ok", "bool"));
            log.ServerInteract(player.ReferenceHub, 0);
            t.True((double)Test.Value(project, "length") > 1d && !log.IsPlaying, "a recording can be stopped");
            Fire(project, "play", player);
            t.True(log.IsPlaying && Equals(Test.Value(project, "ok"), true), "a block plays it");
        }

        [ZTest("newgame.keyhint")]
        public static IEnumerator<float> KeyHint(Test t)
        {
            Player player = t.Dummy("reader");
            yield return Timing.WaitForSeconds(0.3f);
            ZBundle bundle = new ZBundle { Kind = ZBundle.PackageKind };
            ZScriptDef script = new ZScriptDef { Id = "s1", Name = "script" };
            script.Triggers.Add(Signal(t, "hint", t.B("screen.keyhint", "Players", "player", "Text", "Press [key] {1 + 1}", "Entry", "jump")));
            bundle.Scripts.Add(script);
            bundle.Menus.Add(new ZMenuDef { Id = "keys", Title = "Keys", Entries = { new ZMenuEntryDef { Id = "jump", Kind = "key", Label = "Jump" } } });
            ZProject project = t.Start(bundle);
            Watch.Begin();
            try
            {
                Fire(project, "hint", player);
                t.Equal("Press {0} 2", Watch.LastText(player), "the key is left to the client");
            }
            finally
            {
                Watch.End();
            }
        }
    }
}
