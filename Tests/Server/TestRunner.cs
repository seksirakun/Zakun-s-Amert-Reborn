using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Paths;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using MEC;
using Mirror;
using NetworkManagerUtils.Dummies;
using PlayerRoles;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ZTestAttribute : Attribute
    {
        public ZTestAttribute(string name)
        {
            Name = name;
        }

        public string Name { get; }
        public float Timeout { get; set; } = 60f;

        public bool ExpectsProblems { get; set; }
    }

    public sealed class TestPlugin : Plugin
    {
        public override string Name => "ZAMERT server tests";
        public override string Description => "Runs the ZAMERT tests when LabAPI/configs/ZAMERT/run-tests.txt exists.";
        public override string Author => "seksirakun48";
        public override Version Version => new Version(1, 0, 0);
        public override Version RequiredApiVersion => new System.Version(LabApi.Features.LabApiProperties.CompiledVersion);
        public override LoadPriority Priority => LoadPriority.Lowest;

        private static string Root => Path.Combine(PathManager.Configs.FullName, "ZAMERT");
        private static string Flag => Path.Combine(Root, "run-tests.txt");
        private static string Report => Path.Combine(Root, "test-report.txt");

        public override void Enable() => ServerEvents.WaitingForPlayers += OnWaiting;

        public override void Disable() => ServerEvents.WaitingForPlayers -= OnWaiting;

        private void OnWaiting()
        {
            if (!File.Exists(Flag))
                return;
            string filter = File.ReadAllText(Flag).Trim();
            File.Delete(Flag);
            Timing.RunCoroutine(Run(filter));
        }

        private static IEnumerator<float> Run(string filter)
        {
            yield return Timing.WaitForSeconds(1f);
            Round.IsLocked = true;
            Round.Start();
            yield return Timing.WaitForSeconds(2f);

            StringBuilder report = new StringBuilder();
            int failed = 0;
            int passed = 0;
            float began = Time.realtimeSinceStartup;
            List<KeyValuePair<ZTestAttribute, MethodInfo>> tests = Assembly.GetExecutingAssembly().GetTypes()
                .SelectMany(x => x.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Select(x => new KeyValuePair<ZTestAttribute, MethodInfo>(x.GetCustomAttribute<ZTestAttribute>(), x))
                .Where(x => x.Key != null && (filter.Length == 0 || filter.Split(',').Any(f => x.Key.Name.IndexOf(f.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)))
                .OrderBy(x => x.Key.Name, StringComparer.Ordinal)
                .ToList();

            List<string> thrown = new List<string>();
            Application.LogCallback watch = (message, stack, type) =>
            {
                if (type == LogType.Exception && message.IndexOf("Parameter name: shader", StringComparison.Ordinal) < 0)
                    thrown.Add(message + "\n" + stack);
            };
            Application.logMessageReceived += watch;

            foreach (KeyValuePair<ZTestAttribute, MethodInfo> pair in tests)
            {
                Test test = new Test();
                ZLog.ClearProblems();
                thrown.Clear();
                string crash = null;
                IEnumerator<float> steps = null;
                try { steps = (IEnumerator<float>)pair.Value.Invoke(null, new object[] { test }); }
                catch (Exception error) { crash = (error.InnerException ?? error).ToString(); }

                float deadline = Time.realtimeSinceStartup + pair.Key.Timeout;
                while (crash == null)
                {
                    bool moved;
                    try { moved = steps.MoveNext(); }
                    catch (Exception error) { crash = error.ToString(); break; }
                    if (!moved)
                        break;
                    if (Time.realtimeSinceStartup > deadline)
                    {
                        crash = "timed out after " + pair.Key.Timeout + " s";
                        break;
                    }

                    yield return steps.Current;
                }

                if (crash != null)
                    test.True(false, "crashed: " + crash);
                if (!pair.Key.ExpectsProblems)
                    foreach (ZLog.Entry problem in ZLog.Recent)
                        test.True(false, "problem logged: " + problem + (problem.Details == null ? string.Empty : "\n" + problem.Details));

                test.Clean();
                yield return Timing.WaitForSeconds(0.2f);
                foreach (string error in thrown)
                    test.True(false, "exception thrown: " + error);
                passed += test.Passed;
                failed += test.Failed;
                report.Append(test.Failed == 0 ? "OK   " : "FAIL ").Append(pair.Key.Name).Append("  (").Append(test.Passed).Append(" passed, ").Append(test.Failed).AppendLine(" failed)");
                foreach (string line in test.Lines)
                    report.Append("     ").AppendLine(line);
            }

            string head = (failed == 0 ? "ALL PASSED" : "FAILED") + ": " + tests.Count + " tests, " + passed + " checks passed, " + failed + " failed, "
                + (Time.realtimeSinceStartup - began).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " s";
            File.WriteAllText(Report, head + "\n" + report);
            ZLog.Info("[tests] " + head);
            yield return Timing.WaitForSeconds(1f);
            Application.Quit(failed == 0 ? 0 : 1);
        }
    }

    public sealed class Test
    {
        public static AdminToys.InvisibleInteractableToy[] Areas(GameObject target) =>
            UnityEngine.Object.FindObjectsByType<AdminToys.InvisibleInteractableToy>(FindObjectsSortMode.None)
                .Where(x => x.TryGetComponent(out ZAMERT.ZamertFollow follow)
                    ? follow.Target != null && follow.Target.IsChildOf(target.transform)
                    : x.transform.IsChildOf(target.transform))
                .ToArray();

        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<ZProject> _projects = new List<ZProject>();
        private readonly HashSet<ushort> _pickups = new HashSet<ushort>(Pickup.List.Select(x => x.Serial));
        private readonly HashSet<Ragdoll> _bodies = new HashSet<Ragdoll>(Ragdoll.List);
        private int _blockIds;

        public List<string> Lines { get; } = new List<string>();
        public int Passed { get; private set; }
        public int Failed { get; private set; }

        public void True(bool condition, string what)
        {
            if (condition)
            {
                Passed++;
                return;
            }

            Failed++;
            if (Lines.Count < 60)
                Lines.Add("- " + what);
        }

        public void Equal(object expected, object actual, string what)
        {
            bool same = Equals(expected, actual) || ZValues.Same(ZValues.FromGame(expected), ZValues.FromGame(actual));
            True(same, what + ": expected <" + ZValues.ToText(ZValues.FromGame(expected)) + "> but got <" + ZValues.ToText(ZValues.FromGame(actual)) + ">");
        }

        public void Near(float expected, float actual, float tolerance, string what)
        {
            True(Mathf.Abs(expected - actual) <= tolerance, what + ": expected about " + expected + " but got " + actual);
        }

        public void Note(string text) => Lines.Add("  " + text);

        public Player Dummy(string name = "Dummy", RoleTypeId role = RoleTypeId.ClassD)
        {
            ReferenceHub hub = DummyUtils.SpawnDummy(name);
            _objects.Add(hub.gameObject);
            Player player = Player.Get(hub);
            player.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.None);
            return player;
        }

        public void Own(GameObject gameObject) => _objects.Add(gameObject);

        public ZProject Start(ZBundle bundle, bool mayHaveProblems = false, MER.Features.Objects.SchematicObject schematic = null)
        {
            bundle.Name = bundle.Name ?? "Test" + _projects.Count;
            ZProject project = ZNextgen.StartProject(bundle, schematic);
            _projects.Add(project);
            if (!mayHaveProblems)
                foreach (ZDiagnostic item in project.Program.Diagnostics.Items)
                    True(false, "compiler: " + item);
            return project;
        }

        public ZBundle Bundle(string ev, params ZBlockDef[] blocks)
        {
            ZBundle bundle = new ZBundle { Kind = ZBundle.PackageKind };
            bundle.Scripts.Add(new ZScriptDef { Id = "s1", Name = "script", Triggers = { Trigger(ev, blocks) } });
            return bundle;
        }

        public ZTriggerDef Trigger(string ev, params ZBlockDef[] blocks)
        {
            ZTriggerDef trigger = new ZTriggerDef { Id = "t" + ++_blockIds, Event = ev };
            trigger.Blocks.AddRange(blocks);
            return trigger;
        }

        public ZBlockDef B(string type, params string[] pairs)
        {
            ZBlockDef block = new ZBlockDef { Id = "b" + ++_blockIds, Type = type };
            for (int i = 0; i + 1 < pairs.Length; i += 2)
                block.Args[pairs[i]] = new ZArg(pairs[i + 1]);
            return block;
        }

        public static ZBlockDef With(ZBlockDef block, params ZBlockDef[] body)
        {
            block.Body.AddRange(body);
            return block;
        }

        public static ZBlockDef Otherwise(ZBlockDef block, params ZBlockDef[] blocks)
        {
            block.Else.AddRange(blocks);
            return block;
        }

        public static ZBlockDef Store(ZBlockDef block, string variable)
        {
            block.Store = variable;
            return block;
        }

        public static ZVariableDef Var(string name, string type = "number", string initial = null, bool perPlayer = false, bool saved = false)
        {
            return new ZVariableDef { Name = name, Type = type, Default = initial == null ? null : new ZArg(initial), PerPlayer = perPlayer, Saved = saved };
        }

        public static object Value(ZProject project, string variable, Player player = null)
        {
            ZVariableDef definition = project.Bundle.Variables.First(x => ZNames.Same(x.Name, variable));
            return project.Variables.Read(definition, null, player);
        }

        public ZProject Run(Player player, IEnumerable<ZVariableDef> variables, params ZBlockDef[] blocks)
        {
            ZBundle bundle = Bundle("Signal.Received", blocks);
            string signal = "test" + ++_blockIds;
            bundle.Scripts[0].Triggers[0].Args["Name"] = new ZArg(signal);
            if (variables != null)
                bundle.Variables.AddRange(variables);
            ZProject project = Start(bundle);
            ZSignalEvent.Instance.Fire(x => x.Project == project, "signal", signal, "player", player);
            return project;
        }

        public void Stop(ZProject project)
        {
            ZNextgen.StopProject(project);
            _projects.Remove(project);
        }

        internal void Clean()
        {
            foreach (ZProject project in _projects.ToArray())
                ZNextgen.StopProject(project);
            _projects.Clear();
            foreach (GameObject target in _objects)
                if (target != null)
                    NetworkServer.Destroy(target);
            _objects.Clear();
            foreach (Pickup pickup in Pickup.List.ToList())
                if (!pickup.IsDestroyed && !_pickups.Contains(pickup.Serial))
                    pickup.Destroy();
            foreach (Ragdoll body in Ragdoll.List.ToList())
                if (!body.IsDestroyed && !_bodies.Contains(body))
                    body.Destroy();
            ZNavigation.Clear();
        }
    }
}
