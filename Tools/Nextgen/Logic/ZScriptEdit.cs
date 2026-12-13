using System;
using System.Collections.Generic;
using System.Linq;

namespace ZamertNext.Studio
{
    public struct ZSentencePart
    {
        public string Text;
        public ZParamDef Param;
        public bool IsEmpty;
    }

    public static class ZScriptEdit
    {
        public static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 12);

        public static string Unique(string name, Func<string, bool> taken)
        {
            string gap = name.IndexOf(' ') >= 0 ? " " : string.Empty;
            string candidate = name;
            for (int i = 2; taken(candidate); i++)
                candidate = name + gap + i;
            return candidate;
        }

        public static ZScriptDef NewScript(string name)
        {
            return new ZScriptDef { Id = NewId(), Name = name };
        }

        public static ZTriggerDef NewTrigger(ZEventDef definition)
        {
            ZTriggerDef trigger = new ZTriggerDef { Id = NewId(), Event = definition.Id };
            Fill(trigger.Args, definition.Params);
            return trigger;
        }

        public static ZBlockDef NewBlock(ZActionDef definition, ZCatalog catalog)
        {
            ZBlockDef block = new ZBlockDef { Id = NewId(), Type = definition.Id };
            Fill(block.Args, definition.Params);
            if (definition.ChildTypes != null && definition.ChildTypes.Count > 0 && catalog.FindAction(definition.ChildTypes[0]) is ZActionDef child)
            {
                block.Body.Add(NewBlock(child, catalog));
                block.Body.Add(NewBlock(child, catalog));
            }

            return block;
        }

        private static void Fill(Dictionary<string, ZArg> args, IEnumerable<ZParamDef> definitions)
        {
            foreach (ZParamDef param in definitions)
                if (!string.IsNullOrEmpty(param.Default))
                    args[param.Name] = new ZArg(param.Default);
        }

        public static ZBlockDef Copy(ZBlockDef block)
        {
            ZBlockDef copy = ZJson.Copy(block);
            RefreshIds(copy);
            return copy;
        }

        public static ZTriggerDef Copy(ZTriggerDef trigger)
        {
            ZTriggerDef copy = ZJson.Copy(trigger);
            copy.Id = NewId();
            copy.Blocks.ForEach(RefreshIds);
            return copy;
        }

        public static ZRoutineDef Copy(ZRoutineDef routine)
        {
            ZRoutineDef copy = ZJson.Copy(routine);
            copy.Id = NewId();
            copy.Blocks.ForEach(RefreshIds);
            return copy;
        }

        public static void RefreshIds(ZBlockDef block)
        {
            block.Id = NewId();
            block.Body.ForEach(RefreshIds);
            block.Else.ForEach(RefreshIds);
        }

        public static bool RepairIds(ZScriptDef script)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            bool changed = false;
            string Only(string id)
            {
                if (!string.IsNullOrEmpty(id) && seen.Add(id))
                    return id;
                changed = true;
                string fresh = NewId();
                seen.Add(fresh);
                return fresh;
            }

            void Walk(List<ZBlockDef> blocks)
            {
                changed |= blocks.RemoveAll(x => x == null) > 0;
                foreach (ZBlockDef block in blocks)
                {
                    block.Id = Only(block.Id);
                    Walk(block.Body);
                    Walk(block.Else);
                }
            }

            if (string.IsNullOrEmpty(script.Id))
            {
                script.Id = NewId();
                changed = true;
            }

            foreach (ZTriggerDef trigger in script.Triggers)
            {
                trigger.Id = Only(trigger.Id);
                Walk(trigger.Blocks);
            }

            foreach (ZRoutineDef routine in script.Functions)
            {
                routine.Id = Only(routine.Id);
                Walk(routine.Blocks);
            }

            return changed;
        }

        public static IEnumerable<List<ZBlockDef>> Lists(ZScriptDef script)
        {
            foreach (ZTriggerDef trigger in script.Triggers)
                foreach (List<ZBlockDef> list in Lists(trigger.Blocks))
                    yield return list;
            foreach (ZRoutineDef routine in script.Functions)
                foreach (List<ZBlockDef> list in Lists(routine.Blocks))
                    yield return list;
        }

        public static IEnumerable<List<ZBlockDef>> Lists(List<ZBlockDef> blocks)
        {
            yield return blocks;
            foreach (ZBlockDef block in blocks)
            {
                foreach (List<ZBlockDef> inner in Lists(block.Body))
                    yield return inner;
                foreach (List<ZBlockDef> inner in Lists(block.Else))
                    yield return inner;
            }
        }

        public static List<ZBlockDef> ListOf(ZScriptDef script, ZBlockDef block) => Lists(script).FirstOrDefault(x => x.Contains(block));

        public static ZBlockDef FindBlock(ZScriptDef script, string id) => Lists(script).SelectMany(x => x).FirstOrDefault(x => x.Id == id);

        public static ZBlockDef OwnerOf(ZScriptDef script, ZBlockDef block)
        {
            return Lists(script).SelectMany(x => x).FirstOrDefault(x => x.Body.Contains(block) || x.Else.Contains(block));
        }

        public static bool FindPlace(ZScriptDef script, string selected, string type, ZCatalog catalog, out List<ZBlockDef> list, out int index)
        {
            ZBlockDef block = selected == null ? null : FindBlock(script, selected);
            if (block != null && catalog.FindAction(block.Type)?.HasBody == true && block.Body.Count == 0 && Allowed(type, block, block.Body, catalog))
            {
                list = block.Body;
                index = 0;
                return true;
            }

            for (ZBlockDef current = block; current != null; current = OwnerOf(script, current))
            {
                list = ListOf(script, current);
                if (Allowed(type, OwnerOf(script, current), list, catalog))
                {
                    index = list.IndexOf(current) + 1;
                    return true;
                }

                if (catalog.FindAction(current.Type)?.HasBody == true && Allowed(type, current, current.Body, catalog))
                {
                    list = current.Body;
                    index = list.Count;
                    return true;
                }
            }

            list = script.Triggers.FirstOrDefault(x => x.Id == selected)?.Blocks ?? script.Functions.FirstOrDefault(x => x.Id == selected)?.Blocks ?? script.Triggers.LastOrDefault()?.Blocks;
            index = list?.Count ?? 0;
            return list != null && Allowed(type, null, list, catalog);
        }

        public static bool Contains(ZBlockDef outer, ZBlockDef inner)
        {
            return outer == inner || outer.Body.Any(x => Contains(x, inner)) || outer.Else.Any(x => Contains(x, inner));
        }

        public static bool Move(ZScriptDef script, ZBlockDef block, List<ZBlockDef> target, int index, ZCatalog catalog, ZBlockDef targetOwner)
        {
            List<ZBlockDef> source = ListOf(script, block);
            if (source == null || target == null || targetOwner != null && Contains(block, targetOwner) || !Allowed(block.Type, targetOwner, target, catalog))
                return false;

            int from = source.IndexOf(block);
            if (source == target && (index == from || index == from + 1))
                return false;
            source.RemoveAt(from);
            if (source == target && index > from)
                index--;
            target.Insert(Math.Max(0, Math.Min(target.Count, index)), block);
            return true;
        }

        public static bool Allowed(string type, ZBlockDef owner, List<ZBlockDef> list, ZCatalog catalog)
        {
            if (type == ZFlow.Comment)
                return true;
            ZActionDef action = catalog.FindAction(type);
            ZActionDef parent = owner == null ? null : catalog.FindAction(owner.Type);
            bool restrictedList = parent?.ChildTypes != null && owner.Body == list;
            if (restrictedList)
                return parent.ChildTypes.Contains(type);
            return action?.ParentTypes == null || action.ParentTypes.Count == 0;
        }

        public static bool UsesThis(ZScriptDef script, ZCatalog catalog)
        {
            bool Blocks(List<ZBlockDef> blocks)
            {
                return blocks.Any(block => block != null && !block.Disabled
                    && (catalog.FindAction(block.Type)?.Params.Any(param => param.Default == ZCompiler.ThisSymbol && block.Arg(param.Name)?.IsEmpty != false) == true
                        || block.Args.Values.Any(x => Mentions(x?.Value)) || Blocks(block.Body) || Blocks(block.Else)));
            }

            return script.Variables.Any(x => Mentions(x.Default?.Value))
                || script.Triggers.Any(x => !x.Disabled && (catalog.FindEvent(x.Event)?.Owner == "object"
                    || x.Args.Values.Any(a => Mentions(a?.Value)) || x.Conditions.Any(Mentions) || Blocks(x.Blocks)))
                || script.Functions.Any(x => Blocks(x.Blocks));
        }

        private static bool Mentions(string text)
        {
            return text != null && text.IndexOf("this", StringComparison.OrdinalIgnoreCase) >= 0
                && (ZRenaming.InExpression(text, ZCompiler.ThisSymbol, "\u0001") != text || ZRenaming.InText(text, ZCompiler.ThisSymbol, "\u0001") != text);
        }

        public static HashSet<string> NamesUsed(ZBundle bundle, ZCatalog catalog, string picker)
        {
            HashSet<string> names = new HashSet<string>(ZNames.Comparer);
            bool computed = false;
            IEnumerable<List<ZBlockDef>> lists = bundle.Scripts.SelectMany(Lists).Concat(bundle.Functions.SelectMany(x => Lists(x.Blocks)));
            foreach (ZBlockDef block in lists.SelectMany(x => x))
            {
                ZActionDef action = catalog.FindAction(block.Type);
                foreach (ZParamDef param in action?.Params.Where(x => x.Picker == picker) ?? Enumerable.Empty<ZParamDef>())
                {
                    string value = block.Arg(param.Name)?.Value;
                    if (string.IsNullOrEmpty(value))
                        continue;
                    computed |= value.IndexOf('{') >= 0;
                    names.Add(value.Trim());
                }
            }

            return computed ? null : names;
        }

        public static List<ZSentencePart> Sentence(ZActionDef definition, ZBlockDef block, ZCatalog catalog, Func<ZObjectRef, string> objectName = null)
        {
            return Parts(definition.Sentence, definition.Title, definition.Params, name => block.Arg(name), catalog, objectName);
        }

        public static List<ZSentencePart> Sentence(ZEventDef definition, ZTriggerDef trigger, ZCatalog catalog, Func<ZObjectRef, string> objectName = null)
        {
            return Parts(definition.Sentence, definition.Title, definition.Params, name => trigger.Args.TryGetValue(name, out ZArg arg) ? arg : null, catalog, objectName);
        }

        private static List<ZSentencePart> Parts(ZText sentence, ZText title, List<ZParamDef> definitions, Func<string, ZArg> find, ZCatalog catalog, Func<ZObjectRef, string> objectName)
        {
            string text = sentence != null && !sentence.IsEmpty ? sentence.ToString() : title?.ToString() ?? string.Empty;
            List<ZSentencePart> parts = new List<ZSentencePart>();
            int position = 0;
            while (position < text.Length)
            {
                int open = text.IndexOf('{', position);
                int close = open < 0 ? -1 : text.IndexOf('}', open);
                if (close < 0)
                    break;

                ZParamDef param = definitions.FirstOrDefault(x => ZNames.Same(x.Name, text.Substring(open + 1, close - open - 1)));
                if (open > position)
                    parts.Add(new ZSentencePart { Text = text.Substring(position, open - position) });
                if (param != null)
                {
                    string value = Describe(param, find(param.Name), catalog, objectName);
                    bool missing = string.IsNullOrEmpty(value) && !param.Optional;
                    string shown = !string.IsNullOrEmpty(value) ? value : missing ? "…" : ZFieldModel.EmptyWord(param);
                    parts.Add(new ZSentencePart { Text = shown, Param = param, IsEmpty = missing });
                }

                position = close + 1;
            }

            if (position < text.Length)
                parts.Add(new ZSentencePart { Text = text.Substring(position) });
            return parts;
        }

        public static string Describe(ZParamDef param, ZArg arg, ZCatalog catalog, Func<ZObjectRef, string> objectName = null)
        {
            if (arg?.Object != null)
                return objectName?.Invoke(arg.Object) ?? arg.Object.ToString();

            string text = arg?.Value;
            if (string.IsNullOrEmpty(text))
                text = param.Default;
            if (string.IsNullOrEmpty(text))
                return null;

            string trimmed = text.Trim();
            if (param.Choices != null && param.Choices.FirstOrDefault(x => ZNames.Same(x.Value, trimmed)) is ZChoice choice)
                return choice.Label.ToString();
            if (param.ValueType.IsEnum && catalog.FindEnum(param.ValueType.Name) is ZEnumDef enumeration && enumeration.FindValue(trimmed) is string value)
                return enumeration.LabelOf(value);
            if (param.Type == "bool")
                return ZParser.IsTrue(trimmed) ? ZText.Pick("yes", "evet") : ZParser.IsFalse(trimmed) ? ZText.Pick("no", "hayır") : trimmed;
            if (param.Picker == "anyitem" && catalog.FindEnum("ItemType") is ZEnumDef items && items.FindValue(trimmed) is string item)
                return items.LabelOf(item);
            if (ZFieldModel.IsNpc(param) && ZFieldModel.IsThisNpc(trimmed))
                return ZFieldModel.EmptyWord(param);
            if (ZFieldModel.IsNpc(param) && ZFieldModel.TryNpc(trimmed, out string npc))
                return npc;
            if (param.ValueType == ZType.Players || param.ValueType == ZType.Player)
            {
                ZChoice player = ZFieldModel.PlayerChoices(null, true).FirstOrDefault(x => x.Value == trimmed);
                if (player != null)
                    return player.Label.ToString();
            }

            ZType type = param.ValueType.IsList ? param.ValueType.Element : param.ValueType;
            if ((type == ZType.Vector || type == ZType.SceneObject) && ZFieldModel.ThingLabel(trimmed) is string thing)
                return thing;
            return param.Type == ZParamKind.Condition ? Condition(trimmed) : Short(text);
        }

        private static string Condition(string text)
        {
            ZConditionModel model = ZConditionModel.TryParse(text);
            if (model == null || model.Rows.Count == 0)
                return Short(text);

            List<string> rows = model.Rows.Where(x => !x.IsBlank).Select(Describe).ToList();
            if (rows.Count == 0)
                return model.Any ? ZText.Pick("never", "hiçbir zaman") : "…";
            return string.Join(model.Any ? ZText.Pick(" or ", " veya ") : ZText.Pick(" and ", " ve "), rows);
        }

        private static string Describe(ZConditionRow row)
        {
            switch (row.Operator)
            {
                case ZConditionRow.IsTrue: return row.Left;
                case ZConditionRow.IsFalse: return ZText.Pick(ZText.F("not {0}", row.Left), ZText.FTr("{0} değil", row.Left));
                case "==": return row.Left + " = " + row.Right;
                case "!=": return row.Left + " ≠ " + row.Right;
                case ">=": return row.Left + " ≥ " + row.Right;
                case "<=": return row.Left + " ≤ " + row.Right;
                default: return row.Left + " " + (row.Operator == ">" || row.Operator == "<" ? row.Operator : ZConditionModel.OperatorLabel(row.Operator)) + " " + row.Right;
            }
        }

        private static string Short(string text)
        {
            string line = text.Replace("\r", string.Empty).Replace('\n', ' ');
            return line.Length <= 60 ? line : line.Substring(0, 57) + "…";
        }

        public static string ToReadable(ZScriptDef script, ZCatalog catalog, Func<ZObjectRef, string> objectName = null)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            foreach (ZVariableDef variable in script.Variables)
            {
                ZObjectRef picked = variable.Default?.Object;
                string start = picked != null ? objectName?.Invoke(picked) ?? picked.ToString() : variable.Default?.Value ?? "…";
                text.Append(ZText.Pick("Variable ", "Değişken ")).Append(variable.Name).Append(" = ").AppendLine(start);
            }

            foreach (ZTriggerDef trigger in script.Triggers)
            {
                ZEventDef definition = catalog.FindEvent(trigger.Event);
                text.AppendLine().Append("").AppendLine(definition == null ? trigger.Event : string.Concat(Sentence(definition, trigger, catalog, objectName).Select(x => x.Text)));
                foreach (string condition in trigger.Conditions.Where(x => !string.IsNullOrWhiteSpace(x) && x != "true"))
                    text.Append("   ").Append(ZText.Pick("if ", "eğer ")).AppendLine(Condition(condition));
                Write(text, trigger.Blocks, catalog, objectName, 1);
            }

            foreach (ZRoutineDef routine in script.Functions)
            {
                text.AppendLine().Append("ƒ ").Append(routine.Name).Append('(').Append(string.Join(", ", routine.Inputs.Select(x => x.Name))).AppendLine(")");
                Write(text, routine.Blocks, catalog, objectName, 1);
            }

            return text.ToString().Trim();
        }

        private static void Write(System.Text.StringBuilder text, List<ZBlockDef> blocks, ZCatalog catalog, Func<ZObjectRef, string> objectName, int depth)
        {
            foreach (ZBlockDef block in blocks)
            {
                ZActionDef definition = catalog.FindAction(block.Type);
                text.Append(' ', depth * 3).Append("• ").Append(definition == null ? block.Type : string.Concat(Sentence(definition, block, catalog, objectName).Select(x => x.Text)));
                if (!string.IsNullOrEmpty(block.Store))
                    text.Append(" > ").Append(block.Store);
                if (block.Disabled)
                    text.Append(ZText.Pick("  (off)", "  (devre dışı)"));
                text.AppendLine();
                Write(text, block.Body, catalog, objectName, depth + 1);
                if (block.Else.Count == 0)
                    continue;
                text.Append(' ', depth * 3).Append("  ").AppendLine((definition?.ElseLabel?.ToString() ?? ZText.Pick("otherwise", "değilse")) + ":");
                Write(text, block.Else, catalog, objectName, depth + 1);
            }
        }
    }

    public interface IZSceneNode
    {
        string Name { get; }
        int Id { get; }

        bool IsExported { get; }

        IZSceneNode Parent { get; }
        IEnumerable<IZSceneNode> Children { get; }
        bool IsSame(IZSceneNode other);
    }

    public static class ZScenePaths
    {
        public static ZObjectRef Reference(IZSceneNode root, IZSceneNode node)
        {
            if (node.IsSame(root))
                return new ZObjectRef();

            List<string> names = new List<string>();
            for (IZSceneNode current = node; current != null && !current.IsSame(root); current = current.Parent)
            {
                int ordinal = 0;
                if (current.Parent != null)
                {
                    foreach (IZSceneNode sibling in current.Parent.Children)
                    {
                        if (sibling.IsSame(current))
                            break;
                        if (sibling.IsExported && sibling.Name == current.Name)
                            ordinal++;
                    }
                }

                string name = current.Name.Replace("/", "\\/");
                names.Insert(0, ordinal > 0 || current.Name.IndexOf('#') >= 0 ? name + "#" + ordinal : name);
            }

            return new ZObjectRef { Id = node.Id, Path = string.Join("/", names) };
        }

        public static List<string> Steps(string path)
        {
            List<string> steps = new List<string>();
            System.Text.StringBuilder step = new System.Text.StringBuilder();
            for (int i = 0; i < path.Length; i++)
            {
                if (path[i] == '\\' && i + 1 < path.Length && path[i + 1] == '/')
                {
                    step.Append('/');
                    i++;
                }
                else if (path[i] == '/')
                {
                    steps.Add(step.ToString());
                    step.Length = 0;
                }
                else
                {
                    step.Append(path[i]);
                }
            }

            steps.Add(step.ToString());
            return steps;
        }

        public static void Step(string step, out string name, out int ordinal)
        {
            int mark = step.LastIndexOf('#');
            if (mark >= 0 && int.TryParse(step.Substring(mark + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out ordinal))
            {
                name = step.Substring(0, mark);
                return;
            }

            name = step;
            ordinal = 0;
        }

        public static IZSceneNode Exported(IZSceneNode root, IZSceneNode node)
        {
            IZSceneNode best = node;
            for (IZSceneNode current = node; current != null && !current.IsSame(root); current = current.Parent)
                if (!current.IsExported)
                    best = current.Parent;
            return best ?? root;
        }
    }
}
