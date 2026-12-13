using System;
using System.Collections.Generic;
using System.Linq;

namespace ZamertNext.Studio
{
    public static class ZRenaming
    {
        public static string Tidy(string typed)
        {
            string name = (typed ?? string.Empty).Trim();
            if (ZNames.IsIdentifier(name) || !name.All(x => char.IsLetterOrDigit(x) || x == '_' || char.IsWhiteSpace(x)) || !name.Any(char.IsWhiteSpace))
                return name;
            string joined = ZIds.FromName(name);
            return ZNames.IsIdentifier(joined) ? joined : name;
        }

        public static ZText Refusal(string before, string name, ZCatalog catalog, IEnumerable<string> taken)
        {
            if (!ZNames.IsIdentifier(name))
                return new ZText(ZText.F("'{0}' cannot be a name. Use letters, digits and _, starting with a letter.", name),
                    ZText.FTr("'{0}' isim olamaz. Harfle başla; harf, rakam ve _ kullan.", name));
            if (ZNames.Same(before, name))
                return null;
            if (ZParser.IsReserved(name))
                return new ZText(ZText.F("'{0}' already means something in formulas. Pick another name.", name),
                    ZText.FTr("'{0}' formüllerde zaten bir anlama geliyor. Başka bir isim seç.", name));

            ZTypeDef type = catalog.FindType(name);
            bool builtIn = ZNames.Same(name, ZCompiler.ThisSymbol) || ZNames.Same(name, ZBinder.PlayerSymbol) || catalog.FindGlobal(name) != null || catalog.FindEnum(name) != null
                || type != null && (type.Static || type.Members.Any(x => x.Static) || type.Methods.Any(x => x.Static));
            if (builtIn)
                return new ZText(ZText.F("'{0}' is built in. Pick another name.", name), ZText.FTr("'{0}' hazır bir isim. Başka bir isim seç.", name));
            if (taken != null && taken.Any(x => ZNames.Same(x, name)))
                return new ZText(ZText.F("There is already something called '{0}' here.", name), ZText.FTr("Burada '{0}' adında zaten bir şey var.", name));
            return null;
        }

        public static IEnumerable<string> NamesIn(ZScriptDef script, ZCatalog catalog)
        {
            List<string> names = script.Variables.Select(x => x.Name).ToList();
            foreach (ZRoutineDef routine in script.Functions)
                names.AddRange(NamesIn(routine, catalog));
            foreach (ZTriggerDef trigger in script.Triggers)
            {
                ZEventDef definition = catalog.FindEvent(trigger.Event);
                if (definition != null)
                    names.AddRange(definition.Values.Select(x => x.Name));
                foreach (string text in trigger.Conditions.Concat(trigger.Args.Values.Select(x => x?.Value)))
                    Lambdas(text, names);
                Declared(trigger.Blocks, catalog, names);
            }

            return names.Where(x => !string.IsNullOrEmpty(x));
        }

        public static IEnumerable<string> NamesIn(ZRoutineDef routine, ZCatalog catalog)
        {
            List<string> names = routine.Inputs.Select(x => x.Name).ToList();
            Declared(routine.Blocks, catalog, names);
            return names.Where(x => !string.IsNullOrEmpty(x));
        }

        private static void Declared(List<ZBlockDef> blocks, ZCatalog catalog, List<string> names)
        {
            foreach (ZBlockDef block in blocks)
            {
                if (block == null)
                    continue;

                ZActionDef action = catalog.FindAction(block.Type);
                if (action?.BodyLocals != null)
                    names.AddRange(action.BodyLocals.Select(x => x.NameFrom == null ? x.Name : block.Arg(x.NameFrom)?.Value));
                if (ZNames.IsIdentifier(block.Store))
                    names.Add(block.Store);
                if (block.Type == ZFlow.Set && ZNames.IsIdentifier(block.Arg("Target")?.Value))
                    names.Add(block.Arg("Target").Value);
                foreach (ZArg arg in block.Args.Values)
                    Lambdas(arg?.Value, names);
                Declared(block.Body, catalog, names);
                Declared(block.Else, catalog, names);
            }
        }

        private static void Lambdas(string text, List<string> names)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf("=>", StringComparison.Ordinal) < 0)
                return;

            void Walk(ZNode node)
            {
                if (node is ZLambda lambda)
                    names.Add(lambda.Parameter);
                foreach (ZNode child in Children(node))
                    Walk(child);
            }

            try
            {
                Walk(ZParser.ParseExpression(text));
            }
            catch (ZSyntaxException)
            {
                try
                {
                    foreach (ZTemplatePart part in ZParser.ParseTemplate(text).Parts)
                        if (part.Expression != null)
                            Walk(part.Expression);
                }
                catch (ZSyntaxException)
                {
                }
            }
        }

        private static IEnumerable<ZNode> Children(ZNode node)
        {
            switch (node)
            {
                case ZMember member:
                    yield return member.Target;
                    break;
                case ZCall call:
                    if (call.Target != null)
                        yield return call.Target;
                    foreach (ZNode argument in call.Arguments)
                        yield return argument;
                    break;
                case ZIndex index:
                    yield return index.Target;
                    yield return index.Key;
                    break;
                case ZUnary unary:
                    yield return unary.Operand;
                    break;
                case ZBinary binary:
                    yield return binary.Left;
                    yield return binary.Right;
                    break;
                case ZConditional choice:
                    yield return choice.Condition;
                    yield return choice.Then;
                    yield return choice.Else;
                    break;
                case ZListNode list:
                    foreach (ZNode item in list.Items)
                        yield return item;
                    break;
                case ZLambda lambda:
                    yield return lambda.Body;
                    break;
            }
        }

        public static string InExpression(string text, string before, string after)
        {
            return InExpression(text, before, after, null, null, null);
        }

        public static string InExpression(string text, string before, string after, ZCatalog catalog, ZScope scope, ZType expected)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(before))
                return text;

            ZNode root;
            try
            {
                root = ZParser.ParseExpression(text);
            }
            catch (ZSyntaxException)
            {
                return text;
            }

            List<ZNode> found = new List<ZNode>();
            Collect(root, text, 0, before, found);
            KeepGameValues(found, text, before, catalog, scope, expected ?? ZType.Any, false);
            return Splice(text, found, after);
        }

        public static string InText(string text, string before, string after)
        {
            return InText(text, before, after, null, null);
        }

        public static string InText(string text, string before, string after, ZCatalog catalog, ZScope scope)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(before) || text.IndexOf('{') < 0)
                return text;

            List<ZNode> found = new List<ZNode>();
            if (!CollectTemplate(text, 0, before, found))
                return text;
            KeepGameValues(found, text, before, catalog, scope, ZType.Text, true);
            return Splice(text, found, after);
        }

        private static bool CollectTemplate(string source, int offset, string before, List<ZNode> found)
        {
            ZTemplate template;
            try
            {
                template = ZParser.ParseTemplate(source);
            }
            catch (ZSyntaxException)
            {
                return false;
            }

            foreach (ZTemplatePart part in template.Parts)
                if (part.Expression != null)
                    Collect(part.Expression, source, offset, before, found);
            return true;
        }

        private static void Collect(ZNode node, string source, int offset, string before, List<ZNode> found)
        {
            switch (node)
            {
                case ZName name:
                    if (ZNames.Same(name.Name, before))
                        found.Add(new ZName { Name = name.Name, Start = name.Start + offset, Length = name.Length });
                    break;
                case ZLambda lambda:
                    if (!ZNames.Same(lambda.Parameter, before))
                        Collect(lambda.Body, source, offset, before, found);
                    break;
                case ZLiteral literal when literal.Value is string:
                    if (literal.Start >= 0 && literal.Start + literal.Length <= source.Length)
                        CollectTemplate(source.Substring(literal.Start, literal.Length), offset + literal.Start, before, found);
                    break;
                default:
                    foreach (ZNode child in Children(node))
                        Collect(child, source, offset, before, found);
                    break;
            }
        }

        private static void KeepGameValues(List<ZNode> found, string text, string name, ZCatalog catalog, ZScope scope, ZType expected, bool template)
        {
            if (found.Count == 0 || catalog == null || !catalog.Enums.Any(x => x.FindValue(name) != null))
                return;

            ZSymbol real = scope?.Find(name);
            ZScope probe = new ZScope(scope);
            probe.Declare(new ZSymbol { Name = name, Type = ZType.Any, Kind = real?.Kind ?? ZSymbolKind.Variable, Writable = true, Definition = real?.Definition });
            ZBinder binder = new ZBinder(catalog, probe, new ZDiagnostics(), new ZPlace());
            ZNode bound = template ? binder.Template(text) : binder.Expression(text, expected);
            if (bound == null)
            {
                found.Clear();
                return;
            }

            HashSet<int> values = new HashSet<int>();
            if (bound is ZTemplate whole && template)
            {
                foreach (ZTemplatePart part in whole.Parts)
                    GameValues(part.Expression, 0, real?.Type, catalog, values);
            }
            else
            {
                GameValues(bound, 0, real?.Type, catalog, values);
            }

            found.RemoveAll(x => values.Contains(x.Start));
        }

        private static void GameValues(ZNode node, int offset, ZType variable, ZCatalog catalog, HashSet<int> found)
        {
            switch (node)
            {
                case null:
                    break;
                case ZLiteral literal:
                    if (literal.Enum != null && (variable == null || variable.IsAny || !catalog.CanConvert(variable, literal.Type)))
                        found.Add(literal.Start + offset);
                    break;
                case ZTemplate quoted:
                    foreach (ZTemplatePart part in quoted.Parts)
                        GameValues(part.Expression, offset + quoted.Start + 1, variable, catalog, found);
                    break;
                default:
                    foreach (ZNode child in Children(node))
                        GameValues(child, offset, variable, catalog, found);
                    break;
            }
        }

        private static string Splice(string text, List<ZNode> found, string after)
        {
            foreach (ZNode node in found.OrderByDescending(x => x.Start))
                if (node.Start >= 0 && node.Start + node.Length <= text.Length)
                    text = text.Substring(0, node.Start) + after + text.Substring(node.Start + node.Length);
            return text;
        }

        private sealed class Reading
        {
            public string Before;
            public string After;
            public ZCatalog Catalog;
            public IReadOnlyList<ZRoutineDef> Routines;

            public ZBundle Project;

            public string ScriptId;
            private readonly Dictionary<string, ZScope> _scopes = new Dictionary<string, ZScope>(StringComparer.Ordinal);

            public static Reading Of(string before, string after, ZCatalog catalog, IReadOnlyList<ZRoutineDef> routines, ZBundle project, ZScriptDef script)
            {
                Reading reading = new Reading { Before = before, After = after, Catalog = catalog, Routines = routines };
                if (!catalog.Enums.Any(x => x.FindValue(before) != null))
                    return reading;

                ZBundle copy = ZJson.Copy(project ?? new ZBundle { Scripts = script == null ? new List<ZScriptDef>() : new List<ZScriptDef> { script }, Functions = script == null ? routines.ToList() : new List<ZRoutineDef>() });

                void On(List<ZBlockDef> blocks)
                {
                    foreach (ZBlockDef block in blocks.Where(x => x != null))
                    {
                        block.Disabled = false;
                        On(block.Body);
                        On(block.Else);
                    }
                }

                foreach (ZScriptDef other in copy.Scripts.Where(x => x != null))
                {
                    other.Triggers.ForEach(x => On(x.Blocks));
                    other.Functions.ForEach(x => On(x.Blocks));
                }

                copy.Functions.ForEach(x => On(x.Blocks));
                reading.Project = copy;
                reading.ScriptId = script?.Id;
                return reading;
            }

            public ZScope Scope(string trigger, string block)
            {
                if (Project == null)
                    return null;
                string key = trigger + "/" + block;
                if (!_scopes.TryGetValue(key, out ZScope scope))
                    _scopes[key] = scope = ZCompiler.ScopeAt(Catalog, ZJson.Copy(Project), ScriptId, trigger, block);
                return scope;
            }

            public ZType TypeOf(string text, ZScope scope)
            {
                return string.IsNullOrWhiteSpace(text) ? ZType.Any : new ZBinder(Catalog, scope, new ZDiagnostics(), new ZPlace()).Expression(text, ZType.Any)?.Type ?? ZType.Any;
            }

            public string Expression(string text, ZScope scope, ZType expected) => InExpression(text, Before, After, Project == null ? null : Catalog, scope, expected);

            public string Text(string text, ZScope scope) => InText(text, Before, After, Project == null ? null : Catalog, scope);
        }

        public static int InScript(ZScriptDef script, string before, string after, ZCatalog catalog, IReadOnlyList<ZRoutineDef> shared = null, ZBundle project = null)
        {
            List<ZRoutineDef> routines = script.Functions.Concat(shared ?? new List<ZRoutineDef>()).ToList();
            Reading reading = Reading.Of(before, after, catalog, routines, project, script);
            int count = 0;
            foreach (ZTriggerDef trigger in script.Triggers)
            {
                ZEventDef definition = catalog.FindEvent(trigger.Event);
                ZScope scope = reading.Scope(trigger.Id, null);
                foreach (KeyValuePair<string, ZArg> pair in trigger.Args)
                {
                    ZParamDef param = definition?.Params.FirstOrDefault(x => ZNames.Same(x.Name, pair.Key));
                    count += InArg(pair.Value, param, reading, scope, param?.ValueType);
                }

                if (definition?.Values.Any(x => ZNames.Same(x.Name, before)) == true || CommandInput(script, trigger, definition, project, before))
                    continue;

                for (int i = 0; i < trigger.Conditions.Count; i++)
                {
                    string changed = reading.Expression(trigger.Conditions[i], scope, ZType.Bool);
                    if (changed == trigger.Conditions[i])
                        continue;
                    trigger.Conditions[i] = changed;
                    count++;
                }

                count += InBlocks(trigger.Blocks, reading, trigger.Id, null);
            }

            foreach (ZRoutineDef routine in script.Functions)
                count += InRoutine(routine, reading);
            return count;
        }

        private static bool CommandInput(ZScriptDef script, ZTriggerDef trigger, ZEventDef definition, ZBundle project, string name)
        {
            if (project == null || definition?.Owner != "command")
                return false;
            string id = trigger.Args.TryGetValue("Command", out ZArg arg) ? arg?.Value : null;
            if (string.IsNullOrEmpty(id))
                id = script.Owners.FirstOrDefault(x => x != null && x.StartsWith("command:", StringComparison.OrdinalIgnoreCase))?.Substring(8);
            return project.Commands.FirstOrDefault(x => ZNames.Same(x.Id, id))?.Inputs.Any(x => ZNames.Same(x.Name, name)) == true;
        }

        public static int InRoutines(IEnumerable<ZRoutineDef> list, string before, string after, ZCatalog catalog, IReadOnlyList<ZRoutineDef> all, ZBundle project = null)
        {
            Reading reading = Reading.Of(before, after, catalog, all, project, null);
            return list.Sum(x => InRoutine(x, reading));
        }

        private static int InRoutine(ZRoutineDef routine, Reading reading)
        {
            return routine.Inputs.Any(x => ZNames.Same(x.Name, reading.Before)) ? 0 : InBlocks(routine.Blocks, reading, routine.Id, null);
        }

        private static int InBlocks(List<ZBlockDef> blocks, Reading reading, string trigger, ZType switchType)
        {
            int count = 0;
            foreach (ZBlockDef block in blocks)
            {
                if (block == null)
                    continue;

                ZActionDef action = reading.Catalog.FindAction(block.Type);
                ZScope scope = reading.Scope(trigger, block.Id);

                Dictionary<string, ZType> expected = new Dictionary<string, ZType>(ZNames.Comparer);
                foreach (string key in block.Args.Keys)
                    expected[key] = Expected(action, block, key, reading, scope, switchType);
                ZType inner = block.Type == ZFlow.Switch && reading.Project != null ? reading.TypeOf(block.Arg("Value")?.Value, scope) : null;

                foreach (KeyValuePair<string, ZArg> pair in block.Args)
                    count += InArg(pair.Value, ParamOf(action, block, pair.Key, reading), reading, scope, expected[pair.Key]);
                string store = reading.Expression(block.Store, scope, ZType.Any);
                if (store != block.Store)
                {
                    block.Store = store;
                    count++;
                }

                bool hidden = action?.BodyLocals != null && action.BodyLocals.Any(x => ZNames.Same(x.NameFrom == null ? x.Name : block.Arg(x.NameFrom)?.Value, reading.Before));
                if (hidden)
                    continue;
                count += InBlocks(block.Body, reading, trigger, inner) + InBlocks(block.Else, reading, trigger, inner);
            }

            return count;
        }

        private static ZType Expected(ZActionDef action, ZBlockDef block, string key, Reading reading, ZScope scope, ZType switchType)
        {
            if (reading.Project == null)
                return null;

            if (ZNames.Same(key, "Value") && block.Type == ZFlow.Set)
                return reading.TypeOf(block.Arg("Target")?.Value, scope);
            if (ZNames.Same(key, "Value") && (block.Type == ZFlow.ListAdd || block.Type == ZFlow.ListRemove))
            {
                ZType list = reading.TypeOf(block.Arg("List")?.Value, scope);
                return list.IsList ? list.Element : ZType.Any;
            }

            if (ZNames.Same(key, "Value") && block.Type == ZFlow.Case && switchType != null)
                return block.Arg(key)?.Value?.TrimStart().StartsWith("[", StringComparison.Ordinal) == true ? ZType.List(switchType) : switchType;

            ZParamDef param = ParamOf(action, block, key, reading);
            return param == null ? null : param.Type == ZParamKind.Target ? ZType.Any : param.ValueType;
        }

        private static ZParamDef ParamOf(ZActionDef action, ZBlockDef block, string key, Reading reading)
        {
            if (!key.StartsWith(ZFlow.InputPrefix, StringComparison.Ordinal))
                return action?.Params.FirstOrDefault(x => ZNames.Same(x.Name, key));

            string name = key.Substring(ZFlow.InputPrefix.Length);
            if (block.Type == ZFlow.ApiCall)
                return reading.Catalog.FindCall(block.Arg("Method")?.Value, out _)?.Params.FirstOrDefault(x => ZNames.Same(x.Name, name));

            ZFieldDef input = reading.Routines.FirstOrDefault(x => ZNames.Same(x.Name, block.Arg("Function")?.Value))?.Inputs.FirstOrDefault(x => ZNames.Same(x.Name, name));
            return input == null ? null : new ZParamDef { Name = name, Type = ZCompiler.InputType(input.Type).ToString() };
        }

        private static int InArg(ZArg arg, ZParamDef param, Reading reading, ZScope scope, ZType expected)
        {
            if (arg?.Value == null || param == null || param.Type == ZParamKind.LocalName)
                return 0;

            string changed;
            if (param.Type != "text")
                changed = reading.Expression(arg.Value, scope, expected);
            else
                changed = param.Picker == "variable" && ZNames.Same(arg.Value, reading.Before) ? reading.After : reading.Text(arg.Value, scope);
            if (changed == arg.Value)
                return 0;
            arg.Value = changed;
            return 1;
        }

        public static int Function(ZScriptDef script, string before, string after)
        {
            int count = 0;
            foreach (ZBlockDef block in ZScriptEdit.Lists(script).SelectMany(x => x))
            {
                if (block.Type != ZFlow.Call || !ZNames.Same(block.Arg("Function")?.Value, before))
                    continue;
                block.Args["Function"] = new ZArg(after);
                count++;
            }

            return count;
        }

        public static void Input(ZScriptDef script, ZRoutineDef routine, ZFieldDef input, string name, ZCatalog catalog)
        {
            string before = input.Name;
            InBlocks(routine.Blocks, Reading.Of(before, name, catalog, script.Functions, null, script), routine.Id, null);
            input.Name = name;
            InCalls(script, routine.Name, before, name);
        }

        public static int InCalls(ZScriptDef script, string function, string before, string after)
        {
            int count = 0;
            foreach (ZBlockDef block in ZScriptEdit.Lists(script).SelectMany(x => x))
            {
                if (block.Type != ZFlow.Call || !ZNames.Same(block.Arg("Function")?.Value, function))
                    continue;
                string key = block.Args.Keys.FirstOrDefault(x => ZNames.Same(x, ZFlow.InputPrefix + before));
                if (key == null)
                    continue;
                ZArg value = block.Args[key];
                block.Args.Remove(key);
                block.Args[ZFlow.InputPrefix + after] = value;
                count++;
            }

            return count;
        }
    }
}
