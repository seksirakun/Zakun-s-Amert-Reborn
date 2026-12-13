using AdvancedMERTools;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using ProjectMER.Features.Objects;
using MEC;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using String = System.String;

namespace ZAMERT
{
    public class FunctionExecutor : ZAMERTInteractable
    {
        public FEDTO Data { get; set; }

        public void Start()
        {

            if (Data != null && Data.OSchematic == null)
                Data.OSchematic = OSchematic;
        }

        public static bool TryFind(SchematicObject schematic, string name, out FunctionExecutor function)
        {
            function = null;
            return schematic != null
                && !string.IsNullOrEmpty(name)
                && ZAMERTPlugin.Singleton != null
                && ZAMERTPlugin.Singleton.FunctionExecutors.TryGetValue(schematic, out Dictionary<string, FunctionExecutor> functions)
                && functions.TryGetValue(name, out function)
                && function != null;
        }
    }

    public class FunctionArgument
    {
        public List<object> Arguments { get; set; } = new List<object>();
        public List<(object, int)> Levels { get; set; } = new List<(object, int)>();
        public Dictionary<string, object> FunctionVariables { get; set; } = new Dictionary<string, object>();
        public FEDTO Function { get; set; }
        public Player Player { get; set; }
        public SchematicObject Schematic { get; set; }
        public Transform Transform { get; set; }

        public FunctionArgument()
        {
        }

        public FunctionArgument(ZAMERTInteractable interactable, Player player = null)
        {
            Schematic = interactable.OSchematic;
            Transform = interactable.transform;
            this.Player = player;
        }
    }

    public class FunctionReturn
    {
        public object Value { get; set; }
        public FunctionResult Result { get; set; }
        public Action<FunctionReturn> Completed { get; set; }

        public static implicit operator FunctionReturn(Task<FunctionReturn> t) => t.GetAwaiter().GetResult();
    }

    public enum FunctionResult
    {
        Default,
        FunctionCheck,
        Return,
        Continue,
        Break,
        Wait,
    }

    [Serializable]
    public class FEDTO : ActionsFunctioner
    {
        public string FunctionName { get; set; }
        public string[] ArgumentsName { get; set; }
        public SchematicObject OSchematic { get; set; }
        public List<ScriptValue> Conditions { get; set; }
        public Dictionary<string, object> ScriptVariables { get; set; } = new Dictionary<string, object>();

        public override FunctionReturn Execute(FunctionArgument args)
        {
            args.Function = this;
            if (!ConditionCheck(args, Conditions))
                return new FunctionReturn();
            return ExecuteActions(args, FunctionResult.Return);
        }
    }

    [Serializable]
    public class ScriptAction
    {
        public FunctionType ActionType { get; set; }
        public Function Function { get; set; }

        public FunctionReturn Execute(FunctionArgument args)
        {
            if (Function == null)
                return new FunctionReturn();
            if (!EnumToFunc.TryGetValue(ActionType, out _))
            {
                switch (ActionType)
                {
                    case FunctionType.Break:
                        return new FunctionReturn { Result = FunctionResult.Break };
                    case FunctionType.Continue:
                        return new FunctionReturn { Result = FunctionResult.Continue };
                }
                return new FunctionReturn { Result = FunctionResult.FunctionCheck };
            }
            return Function.Execute(args);
        }

        public void OnValidate()
        {
        }

        public static readonly Dictionary<FunctionType, Type> EnumToFunc = new Dictionary<FunctionType, Type>
        {
            { FunctionType.If, typeof(If) },
            { FunctionType.ElseIf, typeof(ElseIf) },
            { FunctionType.Else, typeof(Else) },
            { FunctionType.While, typeof(While) },
            { FunctionType.For, typeof(For) },
            { FunctionType.ForEach, typeof(ForEach) },
            { FunctionType.SetVariable, typeof(SetVariable) },
            { FunctionType.Return, typeof(Return) },
            { FunctionType.Wait, typeof(Wait) },
            { FunctionType.CallFunction, typeof(CallFunction) },
            { FunctionType.CallGroovyNoise, typeof(CallGroovyNoise) },
            { FunctionType.PlayAnimation, typeof(PlayAnimation) },
            { FunctionType.SendMessage, typeof(SendMessage) },
            { FunctionType.SendCommand, typeof(SendCommand) },
            { FunctionType.DropItems, typeof(DropItems) },
            { FunctionType.Explode, typeof(Explode) },
            { FunctionType.GiveEffect, typeof(GiveEffect) },
            { FunctionType.PlayAudio, typeof(PlayAudio) },
            { FunctionType.Warhead, typeof(FWarhead) },
            { FunctionType.ChangePlayerValue, typeof(ChangePlayerValue) },
            { FunctionType.PlayerAction, typeof(PlayerAction) },
            { FunctionType.ChangeEntityValue, typeof(ChangeEntityValue) },
        };
    }

    [Serializable]
    public enum FunctionType
    {
        If,
        ElseIf,
        Else,
        While,
        For,
        ForEach,
        Break,
        Continue,
        SetVariable,
        Return,
        Wait,
        CallFunction,
        CallGroovyNoise,
        PlayAnimation,
        SendMessage,
        SendCommand,
        DropItems,
        Explode,
        GiveEffect,
        PlayAudio,
        Warhead,
        ChangePlayerValue,
        PlayerAction,
        ChangeEntityValue,
    }

    [Serializable]
    public class Function
    {
        public virtual void OnValidate() { }
        public virtual FunctionReturn Execute(FunctionArgument args)
        {
            return new FunctionReturn();
        }
    }

    [Serializable]
    public class DFunction : Function
    {
        public override void OnValidate()
        {
        }
    }

    [Serializable]
    public class ActionsFunctioner : Function
    {
        public List<ScriptAction> Actions { get; set; }

        public override void OnValidate()
        {
            Actions.ForEach(x => x.OnValidate());
        }

        protected bool ConditionCheck(FunctionArgument args, object obj)
        {
            if (obj is ScriptValue)
            {
                object obj2 = ((ScriptValue)obj).GetValue(args);
                return obj2 != null && obj2 is bool && Convert.ToBoolean(obj2);
            }
            else if (obj is List<ScriptValue>)
            {
                return ((List<ScriptValue>)obj).TrueForAll(x =>
                {
                    object obj2 = x.GetValue(args);
                    if (obj2 == null || !(obj2 is bool))
                        return false;
                    return Convert.ToBoolean(obj2);
                });
            }
            return false;
        }

        protected FunctionReturn ExecuteActions(FunctionArgument args, FunctionResult result = FunctionResult.Default)
        {
            return ExecuteActionsFrom(args, 0, false, result);
        }

        protected FunctionReturn ExecuteActionsFrom(FunctionArgument args, int startIndex, bool ifActed, FunctionResult result)
        {
            if (Actions == null)
                return new FunctionReturn { Result = result, Value = true };

            for (int i = startIndex; i < Actions.Count; i++)
            {
                if (Actions[i] == null)
                    continue;

                if (Actions[i].ActionType == FunctionType.ElseIf || Actions[i].ActionType == FunctionType.Else)
                {
                    if (ifActed)
                        continue;
                }
                else
                {
                    ifActed = false;
                }

                FunctionReturn v = Actions[i].Execute(args);
                if (v == null)
                    continue;

                switch (v.Result)
                {
                    case FunctionResult.Break:
                    case FunctionResult.Continue:
                    case FunctionResult.Return:
                        return v;
                    case FunctionResult.Wait:
                        if (Actions[i].ActionType == FunctionType.Wait)
                        {
                            float seconds = 0f;
                            try { seconds = Convert.ToSingle(v.Value); }
                            catch { seconds = 0f; }
                            if (seconds > 0f)
                            {
                                float cap = ZAMERTPlugin.Singleton != null ? ZAMERTPlugin.Singleton.Config.MaxFunctionWaitSeconds : 600f;
                                if (cap > 0f && seconds > cap)
                                    seconds = cap;
                                int next = i + 1;
                                bool acted = ifActed;
                                FunctionReturn pending = new FunctionReturn { Result = FunctionResult.Wait, Value = v.Value };
                                Timing.CallDelayed(seconds, () => ResumeActions(args, next, acted, result, pending));
                                return pending;
                            }
                        }
                        else
                        {
                            int following = i + 1;
                            bool taken = ifActed || Actions[i].ActionType == FunctionType.If || Actions[i].ActionType == FunctionType.ElseIf;
                            FunctionReturn waiting = new FunctionReturn { Result = FunctionResult.Wait, Value = v.Value };
                            v.Completed = r =>
                            {
                                switch (r.Result)
                                {
                                    case FunctionResult.Break:
                                    case FunctionResult.Continue:
                                    case FunctionResult.Return:
                                        waiting.Completed?.Invoke(r);
                                        return;
                                }
                                ResumeActions(args, following, taken, result, waiting);
                            };
                            return waiting;
                        }
                        break;
                }

                if (v.Result == FunctionResult.FunctionCheck)
                {
                    switch (Actions[i].ActionType)
                    {
                        case FunctionType.If:
                        case FunctionType.ElseIf:
                            ifActed = v.Value is bool && Convert.ToBoolean(v.Value);
                            break;
                    }
                }
            }
            return new FunctionReturn { Result = result, Value = true };
        }

        private void ResumeActions(FunctionArgument args, int next, bool acted, FunctionResult result, FunctionReturn pending)
        {
            if (!ReferenceEquals(args.Schematic, null) && args.Schematic == null)
                return;

            try
            {
                FunctionReturn r = ExecuteActionsFrom(args, next, acted, result);
                if (r.Result == FunctionResult.Wait)
                    r.Completed = f => pending.Completed?.Invoke(f);
                else
                    pending.Completed?.Invoke(r);
            }
            catch (Exception ex) { ZAMERTLogger.Error("Function wait continuation failed: " + ex.Message); }
        }

        protected FunctionReturn ExecuteLoop(FunctionArgument args, int start, int max, Func<int, bool> begin)
        {
            for (int i = start; i < max; i++)
            {
                if (!begin(i))
                    return new FunctionReturn();

                FunctionReturn result = ExecuteActions(args);
                switch (result.Result)
                {
                    case FunctionResult.Break:
                        return new FunctionReturn();
                    case FunctionResult.Return:
                        return result;
                    case FunctionResult.Wait:
                        int following = i + 1;
                        FunctionReturn pending = new FunctionReturn { Result = FunctionResult.Wait, Value = result.Value };
                        result.Completed = r =>
                        {
                            switch (r.Result)
                            {
                                case FunctionResult.Break:
                                    pending.Completed?.Invoke(new FunctionReturn());
                                    return;
                                case FunctionResult.Return:
                                    pending.Completed?.Invoke(r);
                                    return;
                            }

                            try
                            {
                                FunctionReturn rest = ExecuteLoop(args, following, max, begin);
                                if (rest.Result == FunctionResult.Wait)
                                    rest.Completed = f => pending.Completed?.Invoke(f);
                                else
                                    pending.Completed?.Invoke(rest);
                            }
                            catch (Exception ex) { ZAMERTLogger.Error("Function wait continuation failed: " + ex.Message); }
                        };
                        return pending;
                }
            }
            return new FunctionReturn();
        }
    }

    [Serializable]
    public class ScriptValue
    {
        public ValueType ValueType { get; set; }
        public Value Value { get; set; }

        public object GetValue(FunctionArgument args)
        {
            switch (ValueType)
            {
                case ValueType.Null:
                    return null;
                case ValueType.ZeroVector:
                    return Vector3.zero;
                case ValueType.EmptyArray:
                    return new object[] { };
            }

            if (Value == null)
                return null;
            return Value.GetValue(args);
        }
        public T GetValue<T>(FunctionArgument args, T def)
        {
            object obj = GetValue(args);
            if (obj == null)
                return def;

            if ((typeof(int) == typeof(T) || typeof(float) == typeof(T)) && (obj is int || obj is float))
            {
                if (typeof(int) == typeof(T))
                    return (T)(object)(obj is int ? Convert.ToInt32(obj) : Mathf.RoundToInt(Convert.ToSingle(obj)));
                else
                    return (T)(object)Convert.ToSingle(obj);
            }
            if (obj is T)
                return (T)obj;
            return def;
        }

        public void OnValidate()
        {
        }

        public static readonly Dictionary<ValueType, Type> EnumToV = new Dictionary<ValueType, Type>
        {
            { ValueType.Integer, typeof(Integer) },
            { ValueType.Real, typeof(Real) },
            { ValueType.Bool, typeof(Bool) },
            { ValueType.String, typeof(String) },
            { ValueType.Compare, typeof(Compare) },
            { ValueType.IfThenElse, typeof(IfThenElse) },
            { ValueType.Array, typeof(global::AdvancedMERTools.Array) },
            { ValueType.Variable, typeof(Variable) },
            { ValueType.Argument, typeof(Argument) },
            { ValueType.Function, typeof(VFunction) },
            { ValueType.Vector, typeof(Vector) },
            { ValueType.NumUnaryOp, typeof(NumUnaryOp) },
            { ValueType.NumBinomialOp, typeof(NumBinomialOp) },
            { ValueType.ArrUnaryOp, typeof(ArrUnaryOp) },
            { ValueType.ArrBinomialOp, typeof(ArrBinomialOp) },
            { ValueType.VecUnaryOp, typeof(VecUnaryOp) },
            { ValueType.VecBinomialOp, typeof(VecBinomialOp) },
            { ValueType.StrUnaryOp, typeof(StrUnaryOp) },
            { ValueType.StrBinomialOp, typeof(StrBinomialOp) },
            { ValueType.ArrayEvaluateHelper, typeof(ArrayEvaluateHelper) },
            { ValueType.ConstValue, typeof(ConstValue) },
            { ValueType.EvaluateOnce, typeof(EvaluateOnce) },
            { ValueType.CollisionType, typeof(VCollisionType) },
            { ValueType.CollisionDetectTarget, typeof(CollisionDetectTarget) },
            { ValueType.EffectActionType, typeof(EffectActionType) },
            { ValueType.EffectType, typeof(VEffectType) },
            { ValueType.TeleportInvokeType, typeof(VTeleportInvokeType) },
            { ValueType.WarheadActionType, typeof(VWarheadActionType) },
            { ValueType.AnimationActionType, typeof(AnimationActionType) },
            { ValueType.ParameterType, typeof(VParameterType) },
            { ValueType.MessageType, typeof(VMessageType) },
            { ValueType.PlayerArray, typeof(PlayerArray) },
            { ValueType.Scp914Mode, typeof(VScp914Mode) },
            { ValueType.ItemType, typeof(VItemType) },
            { ValueType.RoleType, typeof(VRoleType) },
            { ValueType.PlayerUnaryOp, typeof(PlayerUnaryOp) },
            { ValueType.SingleTarget, typeof(SingleTarget) },
            { ValueType.ItemUnaryOp, typeof(ItemUnaryOp) },
            { ValueType.EntityUnaryOp, typeof(EntityUnaryOp) },
            { ValueType.EntityBinomialOp, typeof(EntityBinomialOp) },
        };
    }

    [Serializable]
    public enum ValueType
    {
        Integer,
        Real,
        Bool,
        String,
        Null,
        Compare,
        IfThenElse,
        EmptyArray,
        Array,
        Variable,
        Argument,
        Function,
        ZeroVector,
        Vector,
        NumUnaryOp,
        NumBinomialOp,
        ArrUnaryOp,
        ArrBinomialOp,
        VecUnaryOp,
        VecBinomialOp,
        StrUnaryOp,
        StrBinomialOp,
        ArrayEvaluateHelper,
        ConstValue,
        EvaluateOnce,
        CollisionType,
        CollisionDetectTarget,
        EffectActionType,
        EffectType,
        TeleportInvokeType,
        WarheadActionType,
        AnimationActionType,
        ParameterType,
        MessageType,
        PlayerArray,
        Scp914Mode,
        ItemType,
        RoleType,
        SingleTarget,
        ItemUnaryOp,
        PlayerUnaryOp,
        EntityUnaryOp,
        EntityBinomialOp,
    }

    [Serializable]
    public class Value
    {
        public virtual void OnValidate() { }
        public virtual object GetValue(FunctionArgument args)
        {
            return null;
        }
    }

    [Serializable]
    public class DValue : Value
    {
        public override void OnValidate()
        {
        }
    }
}
