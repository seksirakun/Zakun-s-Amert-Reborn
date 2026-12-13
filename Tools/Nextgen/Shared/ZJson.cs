using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ZamertNext
{
    public static class ZJson
    {
        private const int ReadingStack = 8 * 1024 * 1024;

        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            DateParseHandling = DateParseHandling.None,
            MaxDepth = 256,
            Culture = System.Globalization.CultureInfo.InvariantCulture,
            ContractResolver = new Resolver(),
        };

        public static string Write(object value, bool indented = true)
        {
            return JsonConvert.SerializeObject(value, indented ? Formatting.Indented : Formatting.None, Settings);
        }

        public static T Read<T>(string json) => (T)Read(json, typeof(T));

        public static object Read(string json, Type type)
        {
            object result = null;
            ExceptionDispatchInfo problem = null;
            Thread reader = new Thread(() =>
            {
                try
                {
                    result = JsonConvert.DeserializeObject(json, type, Settings);
                }
                catch (Exception error)
                {
                    problem = ExceptionDispatchInfo.Capture(error);
                }
            }, ReadingStack);
            reader.Start();
            reader.Join();
            problem?.Throw();
            return result;
        }

        public static T Copy<T>(T value)
        {
            return Read<T>(Write(value, false));
        }

        private sealed class Resolver : DefaultContractResolver
        {
            private readonly Dictionary<Type, object> _fresh = new Dictionary<Type, object>();

            protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
            {
                JsonProperty property = base.CreateProperty(member, memberSerialization);
                Type owner = member.DeclaringType;
                IValueProvider provider = property.ValueProvider;
                if (provider == null || owner == null || owner.Assembly != typeof(ZJson).Assembly)
                    return property;

                object fresh = Fresh(owner);
                object initial = fresh != null ? provider.GetValue(fresh) : null;
                property.ShouldSerialize = instance =>
                {
                    object value = provider.GetValue(instance);
                    if (value == null)
                        return false;
                    if (value is ICollection collection && collection.Count == 0)
                        return initial is ICollection before && before.Count > 0;
                    return !Equals(value, initial);
                };
                return property;
            }

            private object Fresh(Type type)
            {
                if (_fresh.TryGetValue(type, out object value))
                    return value;
                if (!type.IsAbstract && type.GetConstructor(Type.EmptyTypes) != null)
                    value = Activator.CreateInstance(type);
                _fresh[type] = value;
                return value;
            }
        }
    }
}
