using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LabApi.Features.Wrappers;
using ProjectMER.Features.Objects;
using UnityEngine;
using ZAMERT;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Classic)]
    public static class ClassicActions
    {
        private const string ObjectHelp = "Leave it empty to use the object this script sits on, or else the schematic of the project.";
        private const string ObjectHelpTr = "Boş bırakırsan scriptin durduğu obje, yoksa projenin schematic'i kullanılır.";
        private const string PlayerHelp = "Empty means the player of this event, if there is one.";
        private const string PlayerHelpTr = "Boş bırakırsan varsa bu olayın oyuncusu.";

        private static readonly Dictionary<string, Type[]> Kinds = new Dictionary<string, Type[]>(ZNames.Comparer)
        {
            ["interactable"] = new[] { typeof(InteractableObject) },
            ["pickup"] = new[] { typeof(InteractablePickup) },
            ["toy"] = new[] { typeof(CustomInteractableToy) },
            ["health"] = new[] { typeof(HealthObject) },
            ["groovy"] = new[] { typeof(GroovyNoise) },
            ["function"] = new[] { typeof(FunctionExecutor) },
            ["lua"] = new[] { typeof(LuaModule) },
            ["collider"] = new[] { typeof(CustomCollider) },
            ["door"] = new[] { typeof(CustomDoor) },
            ["speaker"] = new[] { typeof(LoopSpeaker) },
            ["spawner"] = new[] { typeof(ItemSpawner) },
            ["damage"] = new[] { typeof(DamageTrigger) },
            ["count"] = new[] { typeof(PlayerCountTrigger) },
            ["teleporter"] = new[] { typeof(InteractableTeleporter) },
            ["motor"] = new[] { typeof(SpinMotor), typeof(MoveMotor) },
            ["light"] = new[] { typeof(LightController) },
            ["timer"] = new[] { typeof(TimerRelay) },
            ["counter"] = new[] { typeof(Counter) },
        };

        [ZAction("classic.noise", "Run a Groovy Noise", "Groovy Noise çalıştır",
            Sentence = "Run the Groovy Noise {noise}", SentenceTr = "{noise} Groovy Noise'ını çalıştır",
            Help = "Write the group name or the id number of the Groovy Noise. All the noises of a group run. " + ObjectHelp,
            HelpTr = "Groovy Noise'ın grup adını ya da id numarasını yaz. Bir gruptaki bütün noise'lar çalışır. " + ObjectHelpTr,
            Keywords = "groovy noise classic run call fire klasik çalıştır")]
        public static void Noise(ZContext context,
            [ZParam("Group or id", "Grup ya da id", Picker = "groovynoise")] string noise,
            [ZParam("Object", "Obje", Type = ZType.SceneObjectName, Optional = true, Help = ObjectHelp, HelpTr = ObjectHelpTr)] List<object> target = null,
            [ZParam("Player", "Oyuncu", Optional = true, Help = PlayerHelp, HelpTr = PlayerHelpTr)] Player player = null)
        {
            if (!TryPick(target, out ZObject chosen) || !TrySchematic(context, chosen, out SchematicObject schematic))
                return;

            List<GroovyNoise> found = Find(schematic, noise).OfType<GroovyNoise>().ToList();
            if (found.Count == 0)
            {
                context.Report(ZText.Pick(ZText.F("There is no Groovy Noise called '{0}' in this schematic.", noise),
                    ZText.FTr("Bu schematic'te '{0}' adlı bir Groovy Noise yok.", noise)));
                return;
            }

            foreach (GroovyNoise item in found)
            {
                if (item is FGroovyNoise function)
                    function.FireF(new FunctionArgument(function, player ?? context.Player));
                else
                    item.Fire();
            }
        }

        [ZAction("classic.function", "Run a Function Executor function", "Function Executor fonksiyonu çalıştır",
            Sentence = "Run the classic function {name} with {arguments}", SentenceTr = "{name} klasik fonksiyonunu {arguments} ile çalıştır",
            Help = "Runs a function of the schematic's Function Executor and gives back what it returned. A function that waits gives back nothing. " + ObjectHelp,
            HelpTr = "Schematic'in Function Executor'ındaki bir fonksiyonu çalıştırır ve döndürdüğü değeri verir. Bekleyen fonksiyon bir şey döndürmez. " + ObjectHelpTr,
            Keywords = "function executor classic run call klasik fonksiyon çalıştır")]
        public static object RunFunction(ZContext context,
            [ZParam("Function", "Fonksiyon", Picker = "classicfunction")] string name,
            [ZParam("Arguments", "Değerler", Optional = true, Help = "A list of the values the function expects, in order.", HelpTr = "Fonksiyonun beklediği değerlerin sırayla listesi.")] List<object> arguments = null,
            [ZParam("Object", "Obje", Type = ZType.SceneObjectName, Optional = true, Help = ObjectHelp, HelpTr = ObjectHelpTr)] List<object> target = null,
            [ZParam("Player", "Oyuncu", Optional = true, Help = PlayerHelp, HelpTr = PlayerHelpTr)] Player player = null)
        {
            if (!TryPick(target, out ZObject chosen) || !TrySchematic(context, chosen, out SchematicObject schematic))
                return null;

            FunctionExecutor function = FindFunction(schematic, name);
            if (function == null || function.Data == null)
            {
                context.Report(ZText.Pick(ZText.F("There is no function called '{0}' in this schematic.", name), ZText.FTr("Bu schematic'te '{0}' adlı bir fonksiyon yok.", name)));
                return null;
            }

            FunctionReturn result = function.Data.Execute(new FunctionArgument
            {
                Arguments = arguments == null ? new List<object>() : arguments.Select(ToClassic).ToList(),
                Player = player ?? context.Player,
                Schematic = schematic,
                Transform = chosen != null ? chosen.Transform : function.transform,
            });
            return result == null || result.Result == FunctionResult.Wait ? null : ZValues.FromGame(result.Value);
        }

        [ZAction("classic.lua", "Call a Lua function", "Lua fonksiyonu çağır",
            Sentence = "Call the Lua function {function} of the module {module}", SentenceTr = "{module} modülünün {function} Lua fonksiyonunu çağır",
            Help = "Write the group name or the id number of the Lua Module. " + ObjectHelp,
            HelpTr = "Lua Module'ün grup adını ya da id numarasını yaz. " + ObjectHelpTr,
            Keywords = "lua module classic call function klasik fonksiyon çağır")]
        public static void CallLua(ZContext context,
            [ZParam("Module group or id", "Modül grubu ya da id")] string module,
            [ZParam("Function", "Fonksiyon")] string function,
            [ZParam("Object", "Obje", Type = ZType.SceneObjectName, Optional = true, Help = ObjectHelp, HelpTr = ObjectHelpTr)] List<object> target = null,
            [ZParam("Player", "Oyuncu", Optional = true, Help = PlayerHelp, HelpTr = PlayerHelpTr)] Player player = null)
        {
            if (!TryPick(target, out ZObject chosen) || !TrySchematic(context, chosen, out SchematicObject schematic))
                return;

            List<LuaModule> found = Find(schematic, module).OfType<LuaModule>().ToList();
            if (found.Count == 0)
            {
                context.Report(ZText.Pick(ZText.F("There is no Lua Module called '{0}' in this schematic.", module),
                    ZText.FTr("Bu schematic'te '{0}' adlı bir Lua Module yok.", module)));
                return;
            }

            bool exists = false;
            foreach (LuaModule item in found)
            {
                if (!item.Active)
                    continue;
                exists |= item.Script != null && item.Script.Globals.Get(function ?? string.Empty).Type == MoonSharp.Interpreter.DataType.Function;
                LuaRuntime.Call(item, function, player ?? context.Player);
            }

            if (!exists && found.Any(x => x.Active))
                context.Report(ZText.Pick(ZText.F("The Lua Module '{0}' has no function called '{1}'.", module, function),
                    ZText.FTr("'{0}' Lua Module'ünde '{1}' adlı bir fonksiyon yok.", module, function)));
        }

        [ZAction("classic.active", "Switch classic components on or off", "Klasik bileşenleri aç ya da kapat",
            Sentence = "Switch {kind} on {target}: {on}", SentenceTr = "{target} üzerindeki {kind} bileşenlerini aç: {on}",
            Help = "Also reaches everything below the object. A switched off component ignores players until it is switched on again. Fill in the group to reach only the components of that group.",
            HelpTr = "Objenin altındaki her şeye de ulaşır. Kapalı bileşen, tekrar açılana kadar oyuncuları yok sayar. Grubu yazarsan sadece o gruptaki bileşenlere ulaşır.",
            Keywords = "classic component active enable disable switch klasik bileşen aç kapat")]
        public static void SetActive(ZContext context,
            [ZParam("Kind", "Tür", Choices = "all=All=Hepsi|interactable=Interactable Object=Etkileşimli Obje|pickup=Interactable Pickup=Etkileşimli Eşya|toy=Interactable Toy=Etkileşimli Toy|health=Health Object=Can Objesi|groovy=Groovy Noise=Groovy Noise|function=Function Executor=Function Executor|lua=Lua Module=Lua Module|collider=Custom Collider=Custom Collider|door=Custom Door=Custom Door|speaker=Loop Speaker=Loop Speaker|spawner=Item Spawner=Eşya Doğurucu|damage=Damage Trigger=Hasar Tetikleyici|count=Player Count Trigger=Oyuncu Sayısı Tetikleyici|teleporter=Teleporter=Işınlayıcı|motor=Spin and Move Motor=Döndürme ve Hareket Motoru|light=Light Controller=Işık Kontrolcüsü|timer=Timer Relay=Zamanlayıcı|counter=Counter=Sayaç")] string kind = "all",
            [ZParam("Object", "Obje", Type = ZType.SceneObjectName, Optional = true, Help = ObjectHelp, HelpTr = ObjectHelpTr)] List<object> target = null,
            [ZParam("On", "Açık")] bool on = true,
            [ZParam("Group", "Grup", Optional = true)] string group = "")
        {
            foreach (ZAMERTInteractable component in ComponentsOf(context, target))
            {
                if (!string.IsNullOrEmpty(group) && !ZNames.Same(component.Base?.ScriptGroup, group.Trim()))
                    continue;
                if (Kinds.TryGetValue(kind ?? string.Empty, out Type[] types) && !types.Any(x => x.IsInstanceOfType(component)))
                    continue;

                bool wasOff = !component.Active;
                ZAMERTApi.SetInteractableActive(component, on);

                if (on && wasOff && component is TimerRelay timer && timer.Base != null && timer.Base.AutoStart)
                    timer.StartTimer();
            }
        }

        [ZAction("classic.damage", "Damage a Health Object", "Can Objesine hasar ver",
            Sentence = "Damage the Health Objects of {target} by {amount}", SentenceTr = "{target} üzerindeki Can Objelerine {amount} hasar ver",
            Help = "Works like a hit from a player: the Health Object may break and do what it was set up to do. Also reaches everything below the object. " + ObjectHelp,
            HelpTr = "Oyuncu vuruşu gibi çalışır: Can Objesi kırılabilir ve kurulduğu şeyi yapar. Objenin altındaki her şeye de ulaşır. " + ObjectHelpTr,
            Keywords = "health object damage hurt hit classic can obje hasar klasik")]
        public static void Damage(ZContext context,
            [ZParam("Damage", "Hasar", Min = 0)] float amount,
            [ZParam("Object", "Obje", Type = ZType.SceneObjectName, Optional = true, Help = ObjectHelp, HelpTr = ObjectHelpTr)] List<object> target = null,
            [ZParam("Player who did it", "Yapan oyuncu", Optional = true, Help = PlayerHelp, HelpTr = PlayerHelpTr)] Player player = null)
        {
            if (amount <= 0f || float.IsNaN(amount))
                return;

            foreach (HealthObject health in ComponentsOf(context, target).OfType<HealthObject>())
                if (health.IsAlive && health.Active)
                    health.CheckDead(player ?? context.Player, amount);
        }

        [ZAction("classic.heal", "Heal a Health Object", "Can Objesini iyileştir",
            Sentence = "Heal the Health Objects of {target} by {amount}", SentenceTr = "{target} üzerindeki Can Objelerini {amount} iyileştir",
            Help = "Never goes above the health the object started with. Broken objects stay broken. Also reaches everything below the object. " + ObjectHelp,
            HelpTr = "Objenin ilk canını geçmez. Kırılmış objeler kırık kalır. Objenin altındaki her şeye de ulaşır. " + ObjectHelpTr,
            Keywords = "health object heal repair classic can obje iyileştir klasik")]
        public static void Heal(ZContext context,
            [ZParam("Health", "Can", Min = 0)] float amount,
            [ZParam("Object", "Obje", Type = ZType.SceneObjectName, Optional = true, Help = ObjectHelp, HelpTr = ObjectHelpTr)] List<object> target = null)
        {
            if (amount <= 0f || float.IsNaN(amount))
                return;

            foreach (HealthObject health in ComponentsOf(context, target).OfType<HealthObject>())
                if (health.IsAlive)
                    health.Health = Mathf.Max(health.Health, Mathf.Min(MaxHealth(health), health.Health + amount));
        }

        private static float MaxHealth(HealthObject health)
        {
            if (health is FHealthObject function)
                return function.Base?.Health?.GetValue(new FunctionArgument(function), 100f) ?? 100f;
            return health.Base != null ? health.Base.Health : 100f;
        }

        private static bool TryPick(List<object> target, out ZObject chosen)
        {
            chosen = target?.Select(ZValues.ToSceneObject).FirstOrDefault(x => x != null);
            return target == null || chosen != null;
        }

        private static bool TrySchematic(ZContext context, ZObject chosen, out SchematicObject schematic)
        {
            SchematicObject own = chosen?.SchematicObject;
            schematic = own != null ? own : context.This?.SchematicObject ?? context.Project.Schematic;
            if (schematic != null)
                return true;

            context.Report(ZText.Pick("This script is not part of a schematic. Choose an object of one.", "Bu script bir schematic'in parçası değil. Bir schematic'ten obje seç."));
            return false;
        }

        private static IEnumerable<ZAMERTInteractable> ComponentsOf(ZContext context, List<object> target)
        {
            List<ZObject> roots = new List<ZObject>();
            if (target != null)
            {
                roots.AddRange(target.Select(ZValues.ToSceneObject).Where(x => x != null));
            }
            else if (context.Script?.Def.Object != null)
            {
                if (context.This != null)
                    roots.Add(context.This);
            }
            else if (context.Project.Schematic != null)
            {
                roots.Add(ZObject.Of(context.Project.Schematic.gameObject));
            }
            else
            {
                context.Report(ZText.Pick("Choose an object: this script is not on one.", "Bir obje seç: bu script bir objenin üzerinde değil."));
            }

            return roots.SelectMany(x => x.GameObject.GetComponentsInChildren<ZAMERTInteractable>(true)).Distinct().ToList();
        }

        private static object ToClassic(object value)
        {
            switch (value)
            {
                case double number:
                    return number == Math.Floor(number) && Math.Abs(number) <= int.MaxValue ? (object)(int)number : (float)number;
                case List<object> list:
                    return list.Select(ToClassic).ToArray();
                case ZObject scene:
                    return scene.Exists ? scene.GameObject : null;
                default:
                    return value;
            }
        }

        private static List<ZAMERTInteractable> Find(SchematicObject schematic, string key)
        {
            List<ZAMERTInteractable> found = new List<ZAMERTInteractable>();
            ZAMERTPlugin plugin = ZAMERTPlugin.Singleton;
            if (plugin == null || string.IsNullOrWhiteSpace(key))
                return found;

            key = key.Trim();
            if (plugin.ZAMERTGroup.TryGetValue(schematic, out Dictionary<string, List<ZAMERTInteractable>> groups))
            {
                if (!groups.TryGetValue(key, out List<ZAMERTInteractable> group))
                    group = groups.FirstOrDefault(x => ZNames.Same(x.Key, key)).Value;
                if (group != null)
                    found.AddRange(group.Where(x => x != null));
            }

            if (found.Count == 0 && int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int code)
                && plugin.CodeClassPair.TryGetValue(schematic, out Dictionary<int, ZAMERTInteractable> codes) && codes.TryGetValue(code, out ZAMERTInteractable one) && one != null)
                found.Add(one);
            return found;
        }

        private static FunctionExecutor FindFunction(SchematicObject schematic, string name)
        {
            if (FunctionExecutor.TryFind(schematic, name, out FunctionExecutor exact))
                return exact;
            if (string.IsNullOrWhiteSpace(name) || ZAMERTPlugin.Singleton == null || !ZAMERTPlugin.Singleton.FunctionExecutors.TryGetValue(schematic, out Dictionary<string, FunctionExecutor> all))
                return null;
            return all.FirstOrDefault(x => ZNames.Same(x.Key, name.Trim())).Value;
        }
    }
}
