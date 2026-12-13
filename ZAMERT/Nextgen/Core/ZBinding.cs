using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace ZamertNext
{
    public abstract class ZAccessor
    {
        public abstract bool CanWrite { get; }

        public abstract object Get(ZContext context, object target);

        public virtual bool Set(ZContext context, object target, object value, out ZText problem)
        {
            problem = new ZText("This value cannot be changed.", "Bu değer değiştirilemez.");
            return false;
        }
    }

    internal sealed class ZPropertyAccessor : ZAccessor
    {
        private readonly PropertyInfo _property;

        public ZPropertyAccessor(PropertyInfo property)
        {
            _property = property;
            MethodInfo setter = property.GetSetMethod(false);
            CanWrite = setter != null && !IsInitOnly(setter);
        }

        private static bool IsInitOnly(MethodInfo setter)
        {
            return setter.ReturnParameter != null && Array.Exists(setter.ReturnParameter.GetRequiredCustomModifiers(), x => x.Name == "IsExternalInit");
        }

        public override bool CanWrite { get; }

        public override object Get(ZContext context, object target)
        {
            if (target != null && !_property.DeclaringType.IsInstanceOfType(target))
                return null;

            try
            {
                return ZValues.FromGame(ZInvoke.Call(_property.GetGetMethod(false), target));
            }
            catch (Exception)
            {
                return null;
            }
        }

        public override bool Set(ZContext context, object target, object value, out ZText problem)
        {
            if (target != null && !_property.DeclaringType.IsInstanceOfType(target))
            {
                problem = new ZText(ZText.F("This is not a {0}.", _property.DeclaringType.Name), ZText.FTr("Bu bir {0} değil.", _property.DeclaringType.Name));
                return false;
            }

            if (!ZValues.TryConvert(value, _property.PropertyType, out object converted, out problem))
                return false;
            ZInvoke.Call(_property.GetSetMethod(false), target, converted);
            return true;
        }
    }

    internal sealed class ZMethodAccessor : ZAccessor
    {
        private readonly MethodInfo _getter;
        private readonly MethodInfo _setter;
        private readonly bool _takesContext;
        private readonly Type _targetType;

        public ZMethodAccessor(MethodInfo getter, MethodInfo setter)
        {
            _getter = getter;
            _setter = setter;
            ParameterInfo[] parameters = getter.GetParameters();
            _takesContext = parameters.Length > 0 && parameters[0].ParameterType == typeof(ZContext);
            int index = _takesContext ? 1 : 0;
            _targetType = parameters.Length > index ? parameters[index].ParameterType : null;
        }

        public override bool CanWrite => _setter != null;

        public override object Get(ZContext context, object target)
        {
            if (_targetType == null)
                return ZValues.FromGame(_takesContext ? ZInvoke.Call(_getter, null, context) : ZInvoke.Call(_getter, null));
            if (!ZValues.TryConvert(target, _targetType, out object converted, out _))
                return null;
            return ZValues.FromGame(_takesContext ? ZInvoke.Call(_getter, null, context, converted) : ZInvoke.Call(_getter, null, converted));
        }

        public override bool Set(ZContext context, object target, object value, out ZText problem)
        {
            if (_setter == null)
                return base.Set(context, target, value, out problem);

            ParameterInfo[] parameters = _setter.GetParameters();
            if (!ZValues.TryConvert(target, parameters[0].ParameterType, out object owner, out problem) || !ZValues.TryConvert(value, parameters[1].ParameterType, out object converted, out problem))
                return false;
            ZInvoke.Call(_setter, null, owner, converted);
            return true;
        }
    }

    public sealed class ZLambdaValue
    {
        private readonly ZLambda _lambda;
        private readonly ZContext _context;

        internal ZLambdaValue(ZLambda lambda, ZContext context)
        {
            _lambda = lambda;
            _context = context;
        }

        public object Invoke(object argument)
        {
            return _context.WithLocal(_lambda.Parameter, argument, () => ZEvaluator.Evaluate(_lambda.Body, _context));
        }

        public bool Test(object argument) => ZValues.ToBool(Invoke(argument));

        public double Number(object argument) => ZValues.ToNumber(Invoke(argument));
    }

    internal sealed class ZMethod
    {
        public readonly MethodInfo Info;
        public readonly bool TakesContext;

        public readonly ParameterInfo[] Parameters;

        public readonly bool HasTarget;

        private readonly bool _rest;

        public ZMethod(MethodInfo info, bool hasTarget = false)
        {
            Info = info;
            HasTarget = hasTarget;
            ParameterInfo[] all = info.GetParameters();
            TakesContext = all.Length > 0 && all[0].ParameterType == typeof(ZContext);
            int skip = (TakesContext ? 1 : 0) + (hasTarget && info.IsStatic ? 1 : 0);
            Parameters = new ParameterInfo[all.Length - skip];
            Array.Copy(all, skip, Parameters, 0, Parameters.Length);
            _rest = Parameters.Length > 0 && Parameters[Parameters.Length - 1].IsDefined(typeof(ParamArrayAttribute), false);
        }

        public bool TryInvoke(ZContext context, object target, IReadOnlyList<object> values, out object result, out ZText problem, out int badParameter)
        {
            result = null;
            problem = null;
            badParameter = -1;

            ParameterInfo[] all = Info.GetParameters();
            object[] arguments = new object[all.Length];
            int position = 0;
            if (TakesContext)
                arguments[position++] = context;

            if (HasTarget && Info.IsStatic)
            {
                if (!ZValues.TryConvert(target, all[position].ParameterType, out arguments[position], out problem))
                    return false;
                position++;
            }

            for (int i = 0; i < Parameters.Length; i++)
            {
                ParameterInfo parameter = Parameters[i];
                if (_rest && i == Parameters.Length - 1)
                {
                    List<object> rest = new List<object>();
                    for (int j = i; j < values.Count; j++)
                        rest.Add(values[j]);
                    if (!ZValues.TryConvert(rest, parameter.ParameterType, out arguments[position++], out problem))
                    {
                        badParameter = i;
                        return false;
                    }

                    break;
                }

                object value = i < values.Count ? values[i] : Missing;
                if (value is ZLambdaValue)
                {
                    arguments[position++] = value;
                    continue;
                }

                if (ReferenceEquals(value, Missing))
                {
                    arguments[position++] = parameter.HasDefaultValue && parameter.DefaultValue != DBNull.Value
                        ? parameter.DefaultValue ?? DefaultOf(parameter.ParameterType)
                        : DefaultOf(parameter.ParameterType);
                    continue;
                }

                if (!ZValues.TryConvert(value, parameter.ParameterType, out arguments[position++], out problem))
                {
                    badParameter = i;
                    return false;
                }
            }

            result = ZInvoke.Call(Info, Info.IsStatic ? null : target, arguments);
            return true;
        }

        public static readonly object Missing = new object();

        private static object DefaultOf(Type type)
        {
            if (type == typeof(List<LabApi.Features.Wrappers.Player>))
                return new List<LabApi.Features.Wrappers.Player>();
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }

    internal static class ZInvoke
    {
        public static object Call(MethodInfo method, object target, params object[] arguments)
        {
            try
            {
                return method.Invoke(target, arguments);
            }
            catch (TargetInvocationException error) when (error.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }
    }
}
