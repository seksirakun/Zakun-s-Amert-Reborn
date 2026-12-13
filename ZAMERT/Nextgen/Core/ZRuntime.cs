using System;
using System.Collections.Generic;
using System.Diagnostics;
using LabApi.Features.Wrappers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ZamertNext
{
    public sealed class ZWait
    {
        internal float Delay;
        internal Func<bool> Condition;
        internal float Limit;
        internal IEnumerator<ZWait> Child;

        private ZWait()
        {
        }

        public static readonly ZWait None = new ZWait();

        public static ZWait NextFrame() => new ZWait { Delay = 0.0001f };

        public static ZWait Seconds(float seconds) => seconds <= 0f ? None : new ZWait { Delay = seconds };

        public static ZWait Until(Func<bool> condition, float limit = 0f) => new ZWait { Condition = condition, Limit = limit };

        internal static ZWait Into(IEnumerator<ZWait> child) => new ZWait { Child = child };

        internal bool IsImmediate => Child == null && Condition == null && Delay <= 0f;
    }

    internal enum ZSignal
    {
        None,
        Break,
        Continue,
        Return,
        Stop,
    }

    public sealed class ZRun
    {
        internal readonly Stack<IEnumerator<ZWait>> Stack = new Stack<IEnumerator<ZWait>>();
        internal ZSignal Signal;
        internal object Returned;
        internal float ResumeAt;
        internal Func<bool> ResumeWhen;
        internal float GiveUpAt;
        internal int BlocksThisFrame;
        internal int BusyFrames;
        internal int Frame;
        internal ZRun Parent;

        internal ZRun(ZContext context, ZTriggerInstance trigger)
        {
            Context = context;
            Trigger = trigger;
            context.Run = this;
        }

        public ZContext Context { get; }

        public ZTriggerInstance Trigger { get; }

        public bool Alive { get; internal set; } = true;

        internal bool TimedOut;

        public void Kill() => Alive = false;

        internal bool IsDescendantOf(ZRun other)
        {
            for (ZRun run = this; run != null; run = run.Parent)
                if (run == other)
                    return true;
            return false;
        }
    }

    public static class ZScheduler
    {
        private const int MaxBusyFrames = 300;

        private const double FrameBudgetMilliseconds = 8d;

        private static readonly List<ZRun> Runs = new List<ZRun>();
        private static readonly Stopwatch Clock = new Stopwatch();
        private static int _cursor;
        private static int _depth;

        public static int Count => Runs.Count;

        public static IReadOnlyList<ZRun> All => Runs;

        internal static int BlocksPerSlice => Math.Max(200, ZNextgen.Settings.MaxBlocksPerFrame);

        internal static void Start(ZRun run)
        {
            if (_depth >= 24)
            {
                run.Context.Report(ZText.Pick("This event keeps causing itself, so it was stopped.", "Bu olay sürekli kendini tetikliyor, durduruldu."));
                run.Alive = false;
                return;
            }

            _depth++;
            try
            {
                if (!Step(run))
                    Runs.Add(run);
            }
            finally
            {
                _depth--;
            }
        }

        internal static void Clear()
        {
            foreach (ZRun run in Runs)
                run.Alive = false;
            Runs.Clear();
            _cursor = 0;
        }

        internal static void KillWhere(Predicate<ZRun> match)
        {
            foreach (ZRun run in Runs.ToArray())
                if (match(run))
                    run.Alive = false;
        }

        internal static void Tick()
        {
            if (Runs.Count == 0)
                return;

            Clock.Restart();
            float now = Time.time;
            int remaining = Runs.Count;
            while (remaining-- > 0 && Runs.Count > 0)
            {
                if (_cursor >= Runs.Count)
                    _cursor = 0;

                ZRun run = Runs[_cursor];
                if (!run.Alive || !run.Context.Project.Running)
                {
                    run.Alive = false;
                    Runs.RemoveAt(_cursor);
                    continue;
                }

                if (!IsReady(run, now))
                {
                    _cursor++;
                    continue;
                }

                if (Step(run))
                {
                    int index = _cursor < Runs.Count && Runs[_cursor] == run ? _cursor : Runs.IndexOf(run);
                    if (index >= 0)
                        Runs.RemoveAt(index);
                }
                else
                {
                    _cursor++;
                }

                if (Clock.Elapsed.TotalMilliseconds > FrameBudgetMilliseconds)
                    return;
            }
        }

        private static bool IsReady(ZRun run, float now)
        {
            if (run.ResumeWhen == null)
                return now >= run.ResumeAt;

            bool holds;
            try
            {
                holds = run.ResumeWhen();
            }
            catch (Exception error)
            {
                run.Context.Report(error);
                holds = true;
            }

            if (!holds && (run.GiveUpAt <= 0f || now < run.GiveUpAt))
                return false;

            run.TimedOut = !holds;
            run.ResumeWhen = null;
            return true;
        }

        private static bool Step(ZRun run)
        {
            run.BlocksThisFrame = 0;
            while (run.Alive && run.Stack.Count > 0)
            {
                IEnumerator<ZWait> top = run.Stack.Peek();
                bool moved;
                try
                {
                    moved = top.MoveNext();
                }
                catch (Exception error)
                {
                    run.Context.Report(error);
                    run.Alive = false;
                    break;
                }

                if (!moved)
                {
                    run.Stack.Pop();
                    continue;
                }

                ZWait wait = top.Current;
                if (wait == null || wait.IsImmediate)
                    continue;

                if (wait.Child != null)
                {
                    run.Stack.Push(wait.Child);
                    continue;
                }

                if (wait.Condition != null)
                {
                    run.ResumeWhen = wait.Condition;
                    run.GiveUpAt = wait.Limit > 0f ? Time.time + wait.Limit : 0f;
                    run.ResumeAt = 0f;
                }
                else
                {
                    run.ResumeWhen = null;
                    run.ResumeAt = Time.time + wait.Delay;
                }

                return false;
            }

            run.Alive = false;
            return true;
        }

        internal static bool MustYield(ZRun run)
        {
            if (++run.BlocksThisFrame <= BlocksPerSlice)
                return false;

            if (run.Frame == Time.frameCount - 1 || run.Frame == Time.frameCount)
                run.BusyFrames++;
            else
                run.BusyFrames = 1;
            run.Frame = Time.frameCount;

            if (run.BusyFrames > MaxBusyFrames)
            {
                run.Context.Report(ZText.Pick("This loop never waits, so it was stopped. Put a Wait block inside it.", "Bu döngü hiç beklemiyor, durduruldu. İçine bir Bekle bloğu koy."));
                run.Alive = false;
            }

            return true;
        }
    }

    internal static class ZInterpreter
    {
        public static IEnumerator<ZWait> Blocks(List<ZBlockCode> blocks, ZContext context)
        {
            ZRun run = context.Run;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (ZScheduler.MustYield(run))
                {
                    yield return ZWait.NextFrame();
                    if (!run.Alive)
                        yield break;
                }

                ZBlockCode block = blocks[i];
                context.Place = block.Place;
                if (ZNextgen.Tracing)
                    ZLog.Trace(context, block);

                if (block.Action.Flow)
                {
                    IEnumerator<ZWait> flow = Flow(block, context);
                    if (flow != null)
                        yield return ZWait.Into(flow);
                }
                else
                {
                    ZWait wait = Action(block, context);
                    if (wait != null && !wait.IsImmediate)
                        yield return wait;
                    if (block.Store != null)
                        Store(block, context.Result, context);
                }

                if (!run.Alive || run.Signal != ZSignal.None)
                    yield break;
            }
        }

        private static ZWait Action(ZBlockCode block, ZContext context)
        {
            context.Result = null;
            if (!(block.Action.Binding is ZMethod method))
                return null;

            if (!ZNextgen.IsAllowed(block.Action.Guard))
            {
                context.Report(ZText.Pick(ZText.F("The server config does not allow this block ({0}).", block.Action.Guard),
                    ZText.FTr("Sunucu ayarı bu bloğa izin vermiyor ({0}).", block.Action.Guard)));
                return null;
            }

            try
            {
                object[] values = new object[block.Args.Length];
                for (int i = 0; i < values.Length; i++)
                    values[i] = block.Args[i] == null ? ZMethod.Missing : ZEvaluator.Evaluate(block.Args[i], context);

                if (!method.TryInvoke(context, null, values, out object result, out ZText problem, out int bad))
                {
                    string field = bad >= 0 && bad < block.Action.Params.Count ? block.Action.Params[bad].Title() + ": " : string.Empty;
                    context.Report(field + problem);
                    return null;
                }

                switch (result)
                {
                    case ZWait wait:
                        return wait;
                    case IEnumerator<ZWait> steps:
                        return ZWait.Into(Guarded(steps, context));
                    default:
                        if (method.Info.ReturnType != typeof(void))
                            context.Result = ZValues.FromGame(result);
                        return null;
                }
            }
            catch (Exception error)
            {
                context.Report(error);
                return null;
            }
        }

        private static IEnumerator<ZWait> Guarded(IEnumerator<ZWait> steps, ZContext context)
        {
            while (true)
            {
                try
                {
                    if (!steps.MoveNext())
                        yield break;
                }
                catch (Exception error)
                {
                    context.Report(error);
                    yield break;
                }

                yield return steps.Current ?? ZWait.None;
            }
        }

        private static void Store(ZBlockCode block, object value, ZContext context)
        {
            if (!ZEvaluator.Assign(block.Store, value, context, out ZText problem))
                context.Report(problem.ToString());
        }

        private static object Value(ZBlockCode block, int index, ZContext context)
        {
            return index < block.Args.Length ? ZEvaluator.Evaluate(block.Args[index], context) : null;
        }

        private static string Name(ZBlockCode block, int index)
        {
            return index < block.Args.Length && block.Args[index] is ZLiteral literal ? literal.Value as string : null;
        }

        private static IEnumerator<ZWait> Flow(ZBlockCode block, ZContext context)
        {
            ZRun run = context.Run;
            try
            {
                switch (block.Action.Id)
                {
                    case ZFlow.Comment:
                        return null;
                    case ZFlow.Group:
                        return Blocks(block.Body, context);
                    case ZFlow.If:
                        return Blocks(ZValues.ToBool(Value(block, 0, context)) ? block.Body : block.Else, context);
                    case ZFlow.Chance:
                        return Blocks(Random.Range(0f, 100f) < ZValues.ToSingle(Value(block, 0, context)) ? block.Body : block.Else, context);
                    case ZFlow.Switch:
                        return Switch(block, context);
                    case ZFlow.Random:
                        return PickRandom(block, context);
                    case ZFlow.Repeat:
                        return Repeat(block, context);
                    case ZFlow.While:
                        return While(block, context);
                    case ZFlow.ForEach:
                        return Each(block, Name(block, 1), ZValues.ToList(Value(block, 0, context)), context);
                    case ZFlow.ForEachPlayer:
                        return Each(block, ZBinder.PlayerSymbol, ZValues.ToPlayers(Value(block, 0, context)).ConvertAll(x => (object)x), context);
                    case ZFlow.Break:
                        run.Signal = ZSignal.Break;
                        return null;
                    case ZFlow.Continue:
                        run.Signal = ZSignal.Continue;
                        return null;
                    case ZFlow.Stop:
                        run.Signal = ZSignal.Stop;
                        return null;
                    case ZFlow.Return:
                        run.Returned = Value(block, 0, context);
                        run.Signal = ZSignal.Return;
                        return null;
                    case ZFlow.StopOthers:
                        StopOthers(ZValues.ToText(Value(block, 0, context)), context);
                        return null;
                    case ZFlow.Wait:
                        return Pause(ZValues.ToSingle(Value(block, 0, context)));
                    case ZFlow.WaitUntil:
                        return WaitUntil(block, context);
                    case ZFlow.Background:
                        Fork(context, x => Blocks(block.Body, x));
                        return null;
                    case ZFlow.After:
                        float delay = ZValues.ToSingle(Value(block, 0, context));
                        Fork(context, x => Later(block, delay, x));
                        return null;
                    case ZFlow.Every:
                        float interval = Mathf.Max(0.05f, ZValues.ToSingle(Value(block, 0, context)));
                        int times = ZValues.ToInt(Value(block, 1, context));
                        Fork(context, x => Every(block, interval, times, x));
                        return null;
                    case ZFlow.Cooldown:
                        return Cooldown(block, context);
                    case ZFlow.Once:
                        Player who = ZValues.ToPlayer(Value(block, 0, context));
                        return Blocks(context.Project.FirstTime(block, who) ? block.Body : block.Else, context);
                    case ZFlow.Call:
                        return Call(block, context);
                    case ZFlow.Set:
                        Assign(block, Value(block, 1, context), context);
                        return null;
                    case ZFlow.Add:
                        Add(block, context);
                        return null;
                    case ZFlow.ListAdd:
                        ChangeList(block, context, list =>
                        {
                            object item = Value(block, 1, context);
                            if (item != null && (!ZValues.ToBool(Value(block, 2, context)) || !list.Exists(x => ZValues.Same(x, item))))
                                list.Add(item);
                        });
                        return null;
                    case ZFlow.ListRemove:
                        ChangeList(block, context, list =>
                        {
                            object item = Value(block, 1, context);
                            list.RemoveAll(x => ZValues.Same(x, item));
                        });
                        return null;
                    case ZFlow.ListClear:
                        ChangeList(block, context, list => list.Clear());
                        return null;
                    case ZFlow.ApiCall:
                        ApiCall(block, context);
                        return null;
                    case ZFlow.Cancel:
                        context.SetAllowed(false);
                        return null;
                    case ZFlow.Allow:
                        context.SetAllowed(true);
                        return null;
                    default:
                        return null;
                }
            }
            catch (Exception error)
            {
                context.Report(error);
                return null;
            }
        }

        private static void Assign(ZBlockCode block, object value, ZContext context)
        {
            if (block.Args.Length > 0 && !ZEvaluator.Assign(block.Args[0], value, context, out ZText problem))
                context.Report(problem.ToString());
        }

        private static void Add(ZBlockCode block, ZContext context)
        {
            object before = Value(block, 0, context);
            object amount = Value(block, 1, context);
            object after;
            if (before is Vector3 vector)
                after = vector + ZValues.ToVector(amount);
            else
                after = ZValues.ToNumber(before) + ZValues.ToNumber(amount);
            Assign(block, after, context);
        }

        private static void ChangeList(ZBlockCode block, ZContext context, Action<List<object>> change)
        {
            List<object> list = new List<object>(ZValues.ToList(Value(block, 0, context)));
            change(list);
            Assign(block, list, context);
        }

        private static void ApiCall(ZBlockCode block, ZContext context)
        {
            if (!(block.Function?.Binding is ZMethod method))
                return;

            if (!ZNextgen.IsAllowed(block.Function.Guard))
            {
                context.Report(ZText.Pick(ZText.F("The server config does not allow this method ({0}).", block.Function.Guard),
                    ZText.FTr("Sunucu ayarı bu metoda izin vermiyor ({0}).", block.Function.Guard)));
                return;
            }

            object target = null;
            if (!block.Function.Static)
            {
                target = Value(block, 1, context);
                if (target is List<object> several)
                    target = several.Count > 0 ? several[0] : null;
                if (ZValues.IsNothing(target))
                    return;
                if (!method.Info.DeclaringType.IsInstanceOfType(target))
                {
                    context.Report(ZText.Pick(ZText.F("This is not a {0}.", method.Info.DeclaringType.Name), ZText.FTr("Bu bir {0} değil.", method.Info.DeclaringType.Name)));
                    return;
                }
            }

            object[] values = new object[block.Function.Params.Count];
            for (int i = 0; i < values.Length; i++)
                values[i] = block.Inputs != null && block.Inputs.TryGetValue(block.Function.Params[i].Name, out ZNode node) && node != null ? ZEvaluator.Evaluate(node, context) : ZMethod.Missing;

            if (!method.TryInvoke(context, target, values, out object result, out ZText problem, out int bad))
            {
                context.Report((bad >= 0 ? block.Function.Params[bad].Name + ": " : string.Empty) + problem);
                return;
            }

            if (block.Store != null)
                Store(block, ZValues.FromGame(result), context);
        }

        private static IEnumerator<ZWait> Switch(ZBlockCode block, ZContext context)
        {
            object value = Value(block, 0, context);
            foreach (ZBlockCode option in block.Body)
            {
                if (option.Action.Id != ZFlow.Case)
                    continue;
                object wanted = Value(option, 0, context);
                if (wanted is List<object> several ? several.Exists(x => ZValues.Same(x, value)) : ZValues.Same(wanted, value))
                    return Blocks(option.Body, context);
            }

            return Blocks(block.Else, context);
        }

        private static IEnumerator<ZWait> PickRandom(ZBlockCode block, ZContext context)
        {
            List<float> weights = new List<float>();
            float total = 0f;
            foreach (ZBlockCode option in block.Body)
            {
                float weight = option.Action.Id == ZFlow.RandomCase ? Mathf.Max(0f, ZValues.ToSingle(Value(option, 0, context))) : 0f;
                weights.Add(weight);
                total += weight;
            }

            if (total <= 0f)
                return null;

            float roll = Random.Range(0f, total);
            int picked = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f)
                    continue;
                picked = i;
                roll -= weights[i];
                if (roll < 0f)
                    break;
            }

            return picked < 0 ? null : Blocks(block.Body[picked].Body, context);
        }

        private static bool LeavesLoop(ZRun run)
        {
            switch (run.Signal)
            {
                case ZSignal.Break:
                    run.Signal = ZSignal.None;
                    return true;
                case ZSignal.Continue:
                    run.Signal = ZSignal.None;
                    return false;
                default:
                    return run.Signal != ZSignal.None || !run.Alive;
            }
        }

        private static IEnumerator<ZWait> Repeat(ZBlockCode block, ZContext context)
        {
            int count = ZValues.ToInt(Value(block, 0, context));
            string counter = Name(block, 1);
            object before = context.ReadLocal(counter);
            for (int i = 1; i <= count; i++)
            {
                context.WriteLocal(counter, (double)i);
                if (block.Body.Count == 0 && ZScheduler.MustYield(context.Run))
                    yield return ZWait.NextFrame();
                yield return ZWait.Into(Blocks(block.Body, context));
                if (LeavesLoop(context.Run))
                    break;
            }

            context.WriteLocal(counter, before);
        }

        private static IEnumerator<ZWait> While(ZBlockCode block, ZContext context)
        {
            while (context.Run.Alive)
            {
                if (ZScheduler.MustYield(context.Run))
                    yield return ZWait.NextFrame();
                context.Place = block.Place;
                if (!context.Run.Alive || !ZValues.ToBool(Value(block, 0, context)))
                    yield break;
                yield return ZWait.Into(Blocks(block.Body, context));
                if (LeavesLoop(context.Run))
                    yield break;
            }
        }

        private static IEnumerator<ZWait> Each(ZBlockCode block, string name, List<object> items, ZContext context)
        {
            object before = context.ReadLocal(name);
            bool existed = context.HasLocal(name);
            foreach (object item in items.ToArray())
            {
                if (ZValues.IsNothing(item))
                    continue;
                context.WriteLocal(name, item);
                yield return ZWait.Into(Blocks(block.Body, context));
                if (LeavesLoop(context.Run))
                    break;
            }

            if (existed)
                context.WriteLocal(name, before);
            else
                context.RemoveLocal(name);
        }

        private static IEnumerator<ZWait> Pause(float seconds)
        {
            yield return seconds <= 0f ? ZWait.NextFrame() : ZWait.Seconds(seconds);
        }

        private static IEnumerator<ZWait> WaitUntil(ZBlockCode block, ZContext context)
        {
            ZNode condition = block.Args[0];
            if (ZEvaluator.Test(condition, context))
                yield break;

            context.Run.TimedOut = false;
            yield return ZWait.Until(() => ZEvaluator.Test(condition, context), ZValues.ToSingle(Value(block, 1, context)));
            if (context.Run.TimedOut)
            {
                context.Run.TimedOut = false;
                yield return ZWait.Into(Blocks(block.Else, context));
            }
        }

        private static void Fork(ZContext context, Func<ZContext, IEnumerator<ZWait>> body)
        {
            ZContext copy = context.Copy();
            ZRun run = new ZRun(copy, context.Run.Trigger) { Parent = context.Run };
            run.Stack.Push(body(copy));
            ZScheduler.Start(run);
        }

        private static IEnumerator<ZWait> Later(ZBlockCode block, float seconds, ZContext context)
        {
            yield return seconds <= 0f ? ZWait.NextFrame() : ZWait.Seconds(seconds);
            yield return ZWait.Into(Blocks(block.Body, context));
        }

        private static IEnumerator<ZWait> Every(ZBlockCode block, float seconds, int times, ZContext context)
        {
            float next = Time.time;
            for (int i = 0; times <= 0 || i < times; i++)
            {
                yield return ZWait.Into(Blocks(block.Body, context));
                if (LeavesLoop(context.Run))
                    yield break;

                next = Mathf.Max(next + seconds, Time.time);
                yield return next - Time.time <= 0f ? ZWait.NextFrame() : ZWait.Seconds(next - Time.time);
            }
        }

        private static IEnumerator<ZWait> Cooldown(ZBlockCode block, ZContext context)
        {
            float seconds = ZValues.ToSingle(Value(block, 0, context));
            Player who = block.Args.Length > 1 ? ZValues.ToPlayer(Value(block, 1, context)) : null;
            float remaining = context.Project.Cooldown(block, who, seconds);
            context.WriteLocal("remaining", (double)remaining);
            return Blocks(remaining <= 0f ? block.Body : block.Else, context);
        }

        private static IEnumerator<ZWait> Call(ZBlockCode block, ZContext context)
        {
            if (block.Routine == null || block.Routine.Broken)
            {
                context.Report(ZText.Pick("The function has an error and cannot run.", "Fonksiyonda hata var, çalıştırılamıyor."));
                yield break;
            }

            if (context.Depth >= 40)
            {
                context.Report(ZText.Pick("Functions call each other without end.", "Fonksiyonlar birbirini sonsuza kadar çağırıyor."));
                yield break;
            }

            Dictionary<string, object> inputs = new Dictionary<string, object>(ZNames.Comparer);
            if (block.Inputs != null)
                foreach (KeyValuePair<string, ZNode> input in block.Inputs)
                    inputs[input.Key] = ZEvaluator.Evaluate(input.Value, context);

            ZRun run = context.Run;
            Dictionary<string, object> outer = context.EnterRoutine(inputs);
            yield return ZWait.Into(Blocks(block.Routine.Blocks, context));
            context.LeaveRoutine(outer);

            object result = run.Returned;
            run.Returned = null;
            if (run.Signal == ZSignal.Return || run.Signal == ZSignal.Stop || run.Signal == ZSignal.Break || run.Signal == ZSignal.Continue)
                run.Signal = ZSignal.None;

            if (block.Store != null)
            {
                context.Place = block.Place;
                Store(block, result, context);
            }
        }

        private static void StopOthers(string what, ZContext context)
        {
            ZRun self = context.Run;
            ZTriggerInstance trigger = self.Trigger;
            ZScheduler.KillWhere(run =>
            {
                if (self.IsDescendantOf(run) || run.Context.Project != context.Project)
                    return false;
                if (ZNames.Same(what, "project"))
                    return true;
                if (ZNames.Same(what, "trigger"))
                    return trigger != null && run.Trigger == trigger;
                return run.Context.Script == context.Script;
            });
        }
    }
}
