using Interactables.Interobjects.DoorUtils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using ProjectMER.Features;
using ProjectMER.Features.Objects;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    public static class CatalogTests
    {
        private static readonly string[] KnownPickers =
        {
            "anyitem", "customitem", "customrole", "command", "menu", "menuentry", "zone", "point", "hud", "loot", "npc", "recipe",
            "schematic", "map", "audio", "signal", "function", "variable", "animation", "multiline", "key", "method", "prefab", "cassie", "groovynoise", "classicfunction", "objectname",
        };

        [ZTest("catalog.consistent")]
        public static IEnumerator<float> Consistent(Test t)
        {
            ZCatalog catalog = ZRegistry.Catalog;
            t.Note(catalog.Events.Count + " events, " + catalog.Actions.Count + " blocks, " + catalog.Functions.Count + " functions, " + catalog.Types.Count + " types, " + catalog.Enums.Count + " enums, "
                + catalog.Types.Sum(x => x.Members.Count) + " members, " + catalog.Types.Sum(x => x.Calls.Count) + " LabAPI methods, " + (ZNextgen.Projects.Count) + " projects");

            void CheckType(string type, string where)
            {
                ZType parsed = ZType.Parse(type);
                while (parsed.IsList)
                    parsed = parsed.Element;
                t.True(!parsed.IsEnum || catalog.FindEnum(parsed.Name) != null, where + " uses the unknown enum " + parsed.Name);
                t.True(!parsed.IsObject || catalog.FindType(parsed.Name) != null, where + " uses the unknown type " + parsed.Name);
            }

            void CheckParam(ZParamDef param, string where)
            {
                if (!param.IsLambda && param.Type != ZParamKind.Condition && param.Type != ZParamKind.Target && param.Type != ZParamKind.LocalName && param.Type != "same" && param.Type != "element")
                    CheckType(param.Type, where);
                t.True(string.IsNullOrEmpty(param.Picker) || param.Type == "text" && (KnownPickers.Contains(param.Picker) || param.Picker.StartsWith("list:", StringComparison.Ordinal) && catalog.Lists.ContainsKey(param.Picker.Substring(5))), where + " has the unknown picker " + param.Picker);
                if (string.IsNullOrEmpty(param.Default) || param.Type == ZParamKind.LocalName || param.Type == ZParamKind.Target)
                    return;

                ZScope scope = new ZScope();
                scope.DeclareLocal("player", ZType.Player);
                scope.DeclareLocal("this", ZType.SceneObject);
                ZDiagnostics diagnostics = new ZDiagnostics();
                ZBinder binder = new ZBinder(catalog, scope, diagnostics, new ZPlace());
                if (param.Type == "text")
                    binder.Template(param.Default);
                else
                    binder.Expression(param.Default, param.ValueType);
                t.True(!diagnostics.HasErrors, where + " has a default that does not work (" + param.Default + "): " + string.Join(" | ", diagnostics.Items));
            }

            foreach (IGrouping<string, ZActionDef> same in catalog.Actions.GroupBy(x => x.Id, ZNames.Comparer))
                t.True(same.Count() == 1, "block " + same.Key + " exists " + same.Count() + " times");
            foreach (IGrouping<string, ZEventDef> same in catalog.Events.GroupBy(x => x.Id, ZNames.Comparer))
                t.True(same.Count() == 1, "event " + same.Key + " exists " + same.Count() + " times");
            foreach (string name in catalog.Globals.Select(x => x.Name).Where(x => catalog.FindFunctions(x) != null))
                t.True(false, name + " is both a value and a function");

            foreach (ZActionDef action in catalog.Actions)
            {
                t.True(catalog.FindCategory(action.Category) != null, action.Id + " is in the unknown category " + action.Category);
                t.True(!string.IsNullOrEmpty(action.Title?.En) && !string.IsNullOrEmpty(action.Title.Tr), action.Id + " needs a title in both languages");
                t.True(action.Help == null || !string.IsNullOrEmpty(action.Help.En) && !string.IsNullOrEmpty(action.Help.Tr), action.Id + " needs help in both languages");
                t.True(action.Flow || action.Binding != null, action.Id + " has no code");
                foreach (string sentence in new[] { action.Sentence?.En, action.Sentence?.Tr })
                    foreach (Match slot in Regex.Matches(sentence ?? string.Empty, "\\{(\\w+)\\}"))
                        t.True(action.FindParam(slot.Groups[1].Value) != null, action.Id + " mentions the unknown parameter " + slot.Value);
                foreach (ZParamDef param in action.Params)
                {
                    CheckParam(param, action.Id + "." + param.Name);
                    t.True(!string.IsNullOrEmpty(param.Label?.En) && !string.IsNullOrEmpty(param.Label.Tr), action.Id + "." + param.Name + " needs a label in both languages");
                }

                if (!string.IsNullOrEmpty(action.Returns))
                    CheckType(action.Returns, action.Id + " result");
            }

            foreach (ZEventDef ev in catalog.Events)
            {
                t.True(catalog.FindCategory(ev.Category) != null, ev.Id + " is in the unknown category " + ev.Category);
                t.True(ev.Binding is ZEventSource, ev.Id + " has no source");
                foreach (ZParamDef param in ev.Params)
                    CheckParam(param, ev.Id + "." + param.Name);
                foreach (ZValueDef value in ev.Values)
                {
                    CheckType(value.Type, ev.Id + "." + value.Name);
                    t.True(catalog.FindGlobal(value.Name) == null && !ZParser.IsReserved(value.Name), ev.Id + " has a value with the taken name " + value.Name);
                }
            }

            foreach (ZFunctionDef function in catalog.Functions)
                foreach (ZParamDef param in function.Params)
                    CheckParam(param, "function " + function.Name + "." + param.Name);
            foreach (ZTypeDef type in catalog.Types)
            {
                t.True(string.IsNullOrEmpty(type.Base) || catalog.FindType(type.Base) != null, type.Name + " has the unknown base " + type.Base);
                foreach (ZFunctionDef method in type.Methods)
                    foreach (ZParamDef param in method.Params)
                        CheckParam(param, type.Name + "." + method.Name + "." + param.Name);
            }

            string json = catalog.ToJson();
            t.True(ZCatalog.FromJson(json).ToJson() == json, "the catalog survives writing and reading");
            t.Note("catalog size " + json.Length / 1024 + " KB");
            yield break;
        }

        [ZTest("catalog.members", Timeout = 120f)]
        public static IEnumerator<float> MembersAreReadable(Test t)
        {
            Player player = t.Dummy("reader");
            Player scp = t.Dummy("scp", RoleTypeId.Scp173);
            yield return Timing.WaitForSeconds(0.5f);
            foreach (ItemType item in new[] { ItemType.KeycardO5, ItemType.GunE11SR, ItemType.Medkit, ItemType.Radio, ItemType.GrenadeHE, ItemType.ArmorHeavy, ItemType.Coin })
                player.AddItem(item);
            Pickup pickup = Pickup.Create(ItemType.Coin, player.Position);
            pickup.Spawn();
            t.Own(pickup.GameObject);
            yield return Timing.WaitForSeconds(0.2f);

            List<object> samples = new List<object> { player, scp, "text", 5d, Vector3.one, Color.red, new List<object> { 1d, 2d }, RoleTypeId.ClassD };
            samples.AddRange(player.Items);
            samples.AddRange(Pickup.List.Take(40));
            samples.AddRange(Room.List);
            samples.AddRange(Door.List);
            samples.AddRange(Elevator.List);
            samples.AddRange(Generator.List);
            samples.AddRange(Tesla.List);
            samples.AddRange(Locker.List);
            samples.AddRange(LabApi.Features.Wrappers.Camera.List.Take(20));
            samples.AddRange(AdminToy.List);
            samples.AddRange(LightsController.List.Take(20));
            samples.AddRange(RespawnWaves.PrimaryMtfWave == null ? new object[0] : new object[] { RespawnWaves.PrimaryMtfWave, RespawnWaves.PrimaryChaosWave });
            samples.Add(ZObject.Of(player.GameObject));

            HashSet<string> read = new HashSet<string>();
            foreach (object sample in samples)
            {
                object value = ZValues.FromGame(sample);
                if (value == null)
                    continue;

                ZTypeDef type = TypeOf(value);
                t.True(type != null, "no type for " + value.GetType().Name);
                if (type == null)
                    continue;

                foreach (ZValueDef member in ZRegistry.Catalog.MembersOf(type.Name))
                {
                    if (member.Static)
                        continue;
                    read.Add(type.Name + "." + member.Name);
                    try
                    {
                        object result = ((ZAccessor)member.Binding).Get(null, value);
                        ZValues.ToText(result);
                        t.True(Fits(result, member, value), type.Name + "." + member.Name + " says " + member.Type + " but gave " + (result == null ? "nothing" : result.GetType().Name));
                    }
                    catch (Exception error)
                    {
                        t.True(false, type.Name + "." + member.Name + " threw " + error.GetType().Name + ": " + error.Message);
                    }
                }
            }

            foreach (ZTypeDef type in ZRegistry.Catalog.Types)
            {
                foreach (ZValueDef member in type.Members.Where(x => x.Static))
                {
                    read.Add(type.Name + "." + member.Name);
                    try { ZValues.ToText(((ZAccessor)member.Binding).Get(null, null)); }
                    catch (Exception error) { t.True(false, type.Name + "." + member.Name + " threw " + error.GetType().Name + ": " + error.Message); }
                }
            }

            foreach (ZValueDef global in ZRegistry.Catalog.Globals)
            {
                try { ZValues.ToText(((ZAccessor)global.Binding).Get(new ZContext(null), null)); }
                catch (Exception error) { t.True(false, "value " + global.Name + " threw " + error.GetType().Name + ": " + error.Message); }
            }

            t.Note(read.Count + " members read on " + samples.Count + " objects");
            t.Note("types without a sample: " + string.Join(", ", ZRegistry.Catalog.Types.Where(x => !x.Static && x.Members.Any(m => !m.Static) && !read.Any(r => r.StartsWith(x.Name + ".", StringComparison.Ordinal))).Select(x => x.Name)));
        }

        private static ZTypeDef TypeOf(object value)
        {
            switch (value)
            {
                case string _: return ZRegistry.Catalog.FindType("text");
                case double _: return ZRegistry.Catalog.FindType("number");
                case Vector3 _: return ZRegistry.Catalog.FindType("vector");
                case Color _: return ZRegistry.Catalog.FindType("color");
                case Enum _: return ZRegistry.Catalog.FindType("enum");
                case List<object> _: return ZRegistry.Catalog.FindType("list");
                case ZObject _: return ZRegistry.Catalog.FindType("SceneObject");
            }

            for (Type type = value.GetType(); type != null; type = type.BaseType)
                if (ZRegistry.TypeName(type) is string name && ZRegistry.Catalog.FindType(name) is ZTypeDef found)
                    return found;
            return null;
        }

        private static bool Fits(object value, ZValueDef member, object owner)
        {
            if (value == null || member.Type == "element" || member.Type == "same")
                return true;
            switch (member.ValueType.Kind)
            {
                case ZKind.Number: return value is double;
                case ZKind.Bool: return value is bool;
                case ZKind.Text: return value is string;
                case ZKind.Vector: return value is Vector3;
                case ZKind.Color: return value is Color;
                case ZKind.Enum: return value is Enum;
                case ZKind.List: return value is List<object>;
                case ZKind.Object: return TypeOf(value) is ZTypeDef type && ZRegistry.Catalog.IsSubtype(type.Name, member.ValueType.Name);
                default: return true;
            }
        }

        private static readonly HashSet<string> NotHere = new HashSet<string>(ZNames.Comparer)
        {
            "server.restart", "server.shutdown", "round.restart", "round.end", "round.start",
        };

        private static string Sample(ZParamDef param, int variant)
        {
            if (param.Choices != null && param.Choices.Count > 0)
                return param.Choices[variant % param.Choices.Count].Value;
            if (variant == 0 && !string.IsNullOrEmpty(param.Default))
                return null;

            switch (param.Type)
            {
                case ZParamKind.Condition: return "true";
                case ZParamKind.LocalName: return "sample";
                case ZParamKind.Target: return "number";
                case "text":
                    if (param.Picker == "anyitem")
                        return variant == 2 ? "NoSuchItem" : "Coin";
                    if (param.Picker != null && param.Picker.StartsWith("list:", StringComparison.Ordinal))
                        return ZRegistry.Catalog.Lists[param.Picker.Substring(5)].FirstOrDefault() ?? "x";
                    return variant == 2 ? "{{<b>\"ğüşİ}} {player.Nickname}" : "sample";
                case "any": return variant == 2 ? "null" : "5";
            }

            ZType type = param.ValueType;
            bool list = type.IsList;
            if (list)
                type = type.Element;
            string value;
            switch (type.Kind)
            {
                case ZKind.Number: value = variant == 2 ? "-1" : variant == 3 ? "1000000" : param.Min.HasValue && param.Min > 1 ? ZNames.Number(param.Min.Value) : "1"; break;
                case ZKind.Bool: value = variant == 2 ? "false" : "true"; break;
                case ZKind.Text: value = "\"sample\""; break;
                case ZKind.Vector: value = "player.Position"; break;
                case ZKind.Color: value = "#FF0000"; break;
                case ZKind.Enum: value = ZRegistry.Catalog.FindEnum(type.Name).Values[variant % ZRegistry.Catalog.FindEnum(type.Name).Values.Count]; break;
                case ZKind.Object:
                    switch (type.Name)
                    {
                        case "Player": value = "player"; break;
                        case "SceneObject": value = "player.GameObject"; break;
                        case "Item": value = "player.CurrentItem"; break;
                        case "Room": value = "player.Room"; break;
                        case "Door": value = "Door.List.First"; break;
                        case "Elevator": value = "Elevator.List.First"; break;
                        case "Pickup": value = "Pickup.List.First"; break;
                        default: value = "null"; break;
                    }

                    break;
                default: value = "null"; break;
            }

            return list ? variant == 2 ? "[]" : "[" + value + "]" : value;
        }

        private const string StageName = "ZTestStage";

        private static SchematicObject Stage(Test t)
        {
            string folder = Path.Combine(ProjectMER.ProjectMER.SchematicsDir, StageName);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, StageName + ".json"), "{\"RootObjectId\":1,\"Blocks\":[{\"Name\":\"Box\",\"ObjectId\":2,\"ParentId\":1,"
                + "\"Position\":{\"x\":0,\"y\":1,\"z\":0},\"Rotation\":{\"x\":0,\"y\":0,\"z\":0},\"Scale\":{\"x\":1,\"y\":1,\"z\":1},\"BlockType\":1,"
                + "\"Properties\":{\"PrimitiveType\":3,\"Color\":\"FF0000FF\",\"PrimitiveFlags\":3}}]}");
            SchematicObject schematic = ObjectSpawner.SpawnSchematic(StageName, new Vector3(0f, 1100f, 0f), Vector3.zero);
            t.Own(schematic.gameObject);
            return schematic;
        }

        private static void AddSamples(ZBundle bundle)
        {
            bundle.Items.Add(new ZItemDef { Id = "sample", Name = "Sample", BaseItem = "Coin" });
            bundle.Roles.Add(new ZRoleDef { Id = "sample", Name = "Sample", BaseRole = "ClassD" });
            bundle.Commands.Add(new ZCommandDef { Id = "sample", Name = "zsample" });
            bundle.Menus.Add(new ZMenuDef { Id = "sample", Title = "Sample", Entries = { new ZMenuEntryDef { Id = "sample", Kind = "button", Label = "Sample" } } });
            bundle.Zones.Add(new ZZoneDef { Id = "sample", Center = new ZVec(0f, 1100f, 0f) });
            bundle.Points.Add(new ZPointDef { Id = "sample", Position = new ZVec(0f, 1102f, 0f) });
            bundle.Huds.Add(new ZHudDef { Id = "sample", Text = "sample" });
            bundle.Loot.Add(new ZLootDef { Id = "sample", Entries = { new ZLootEntryDef { Item = "Coin" } } });
            bundle.Npcs.Add(new ZNpcDef { Id = "sample", Name = "sample", SpawnOnStart = false });
        }

        [ZTest("catalog.blocks", Timeout = 600f)]
        public static IEnumerator<float> EveryBlockRuns(Test t)
        {
            int ran = 0;
            var doors = Door.List.ToDictionary(x => x, x => new KeyValuePair<DoorLockReason, bool>(x.LockReason, x.IsOpened));
            foreach (ZActionDef action in ZRegistry.Catalog.Actions.ToList())
            {
                if (action.Flow || NotHere.Contains(action.Id))
                    continue;

                for (int variant = 0; variant < 4; variant++)
                {
                    Player player = t.Dummy("block");
                    yield return Timing.WaitForOneFrame;
                    yield return Timing.WaitForOneFrame;
                    player.AddItem(ItemType.Coin);

                    ZBlockDef block = t.B(action.Id);
                    foreach (ZParamDef param in action.Params)
                        if (Sample(param, variant) is string value)
                            block.Args[param.Name] = new ZArg(value);

                    SchematicObject stage = Stage(t);
                    yield return Timing.WaitForOneFrame;
                    ZLog.ClearProblems();
                    ZBundle bundle = t.Bundle("Signal.Received", t.B("var.set", "Target", "number", "Value", "1"), block, t.B("var.set", "Target", "reached", "Value", "true"));
                    bundle.Kind = ZBundle.SchematicKind;
                    bundle.Scripts[0].Object = new ZObjectRef { Path = "Box" };
                    bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg("sample");
                    bundle.Variables.Add(Test.Var("reached", "bool"));
                    AddSamples(bundle);
                    ZProject project = t.Start(bundle, true, stage);
                    foreach (ZDiagnostic item in project.Program.Diagnostics.Items.Where(x => x.Severity == ZSeverity.Error))
                        t.True(false, action.Id + " variant " + variant + " does not compile: " + item);

                    ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", "sample", "player", player);
                    yield return Timing.WaitForOneFrame;
                    foreach (ZLog.Entry problem in ZLog.Recent.Where(x => x.Details != null))
                        t.True(false, action.Id + " variant " + variant + " threw: " + problem.Message + "\n" + problem.Details);
                    t.True(action.Waits || !project.Running || ZValues.ToBool(Test.Value(project, "reached")), action.Id + " variant " + variant + " did not let the script go on");
                    t.Stop(project);
                    ran++;
                }

                t.Clean();
                if (Round.IsRoundEnded)
                    t.True(false, action.Id + " ended the round");
            }

            Warhead.Stop();
            foreach (var door in doors.Where(x => !x.Key.IsDestroyed))
            {
                DoorLockReason added = door.Key.LockReason & ~door.Value.Key;
                if (added != 0)
                    door.Key.Lock(added, false);
                door.Key.IsOpened = door.Value.Value;
            }

            ZLog.ClearProblems();
            t.Note(ran + " runs of " + ZRegistry.Catalog.Actions.Count(x => !x.Flow) + " blocks");
        }

        [ZTest("catalog.events", Timeout = 120f)]
        public static IEnumerator<float> EveryEventAttaches(Test t)
        {
            ZBundle bundle = new ZBundle { Name = "AllEvents", Kind = ZBundle.PackageKind };
            bundle.Variables.Add(Test.Var("seen", "list:text"));
            bundle.Variables.Add(Test.Var("sample"));
            ZScriptDef script = new ZScriptDef { Id = "all", Name = "all", Owners = { "item:x", "role:x", "command:x", "menu:x", "zone:x", "npc:x", "hud:x" }, Object = null };
            bundle.Scripts.Add(script);
            foreach (ZEventDef ev in ZRegistry.Catalog.Events)
            {
                if (ev.Owner == "object")
                    continue;
                ZTriggerDef trigger = t.Trigger(ev.Id, t.B("list.add", "List", "seen", "Value", "\"" + ev.Id + "\"", "Once", "true"));
                foreach (ZValueDef value in ev.Values)
                    trigger.Blocks.Add(t.B("var.set", "Target", "last", "Value", value.Name));
                foreach (ZParamDef param in ev.Params)
                    if (string.IsNullOrEmpty(param.Default) && !param.Optional && Sample(param, 1) is string sample)
                        trigger.Args[param.Name] = new ZArg(sample);
                script.Triggers.Add(trigger);
            }

            ZProject project = t.Start(bundle);
            t.Equal(script.Triggers.Count, project.Scripts[0].Triggers.Count, "events that can be listened to");

            Player a = t.Dummy("a");
            Player b = t.Dummy("b", RoleTypeId.Scientist);
            yield return Timing.WaitForSeconds(0.5f);
            a.AddItem(ItemType.Medkit);
            Item coin = a.AddItem(ItemType.Coin);
            a.CurrentItem = coin;
            yield return Timing.WaitForSeconds(0.2f);
            a.DropItem(coin);
            b.Damage(10f, a);
            a.Position = b.Position + Vector3.right;
            b.EnableEffect(b.GetEffect<CustomPlayerEffects.Flashed>(), 1, 1f);
            b.SetRole(RoleTypeId.FacilityGuard);
            yield return Timing.WaitForSeconds(0.5f);
            foreach (Door door in Door.List.Take(5))
                door.IsOpened = !door.IsOpened;
            Announcer.Message("test", "test");
            b.Kill();
            yield return Timing.WaitForSeconds(1f);

            List<object> seen = (List<object>)Test.Value(project, "seen");
            t.Note(seen.Count + " of " + script.Triggers.Count + " events fired: " + string.Join(", ", seen));
            foreach (string id in new[] { "Player.Hurting", "Player.Death", "Player.ChangedRole", "Player.ChangedItem", "Project.Started", "Timer.Every" })
                t.True(seen.Any(x => ZValues.Same(x, id)), id + " should have fired");
        }
    }
}
