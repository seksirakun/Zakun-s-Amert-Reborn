using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using CustomPlayerEffects;
using Interactables.Interobjects.DoorUtils;
using InventorySystem.Items;
using InventorySystem.Items.Pickups;
using LabApi.Events;
using LabApi.Events.Arguments.Interfaces;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerRoles.Voice.LandlinePhones;
using MER.Features.Objects;
using UnityEngine;

namespace ZamertNext
{
    public static class ZRegistry
    {
        private const string WrapperNamespace = "LabApi.Features.Wrappers";

        private static readonly HashSet<string> HiddenMembers = new HashSet<string>(StringComparer.Ordinal)
        {
            "Base", "Dictionary", "ReferenceHub", "Connection", "ConnectionToClient", "IpAddress", "Transform", "Inventory",
            "RoleBase", "VoiceModule", "IsOffline", "IsOnline", "IsServer", "UserGroup", "Identifier", "Rooms", "IsDestroyed",
        };

        private static readonly Dictionary<Type, string> EnumNames = new Dictionary<Type, string>();
        private static readonly Dictionary<Type, ZTypeDef> TypeDefs = new Dictionary<Type, ZTypeDef>();
        private static readonly HashSet<Assembly> Assemblies = new HashSet<Assembly>();

        public static ZCatalog Catalog { get; private set; } = new ZCatalog();

        internal static void Build()
        {
            Catalog = new ZCatalog
            {
                ZamertVersion = typeof(ZRegistry).Assembly.GetName().Version?.ToString(3),
                GameVersion = GameCore.Version.VersionString,
                LabApiVersion = typeof(Player).Assembly.GetName().Version?.ToString(3),
            };
            EnumNames.Clear();
            TypeDefs.Clear();
            Assemblies.Clear();

            Catalog.Categories.AddRange(ZCategories.All());
            AddTypes();
            AddBuiltInTypes();
            Catalog.Actions.AddRange(ZFlow.Definitions());
            Register(typeof(ZRegistry).Assembly);
            AddLabApiEvents();
            AddLists();
            ZCatalogTexts.Apply(Catalog);
            Catalog.Invalidate();
        }

        public static void Register(Assembly assembly)
        {
            if (assembly == null || !Assemblies.Add(assembly))
                return;

            foreach (Type type in SafeTypes(assembly))
            {
                if (type.IsAbstract && type.IsSealed && type.GetCustomAttribute<ZLibraryAttribute>() is ZLibraryAttribute library)
                    AddLibrary(type, library);
                else if (!type.IsAbstract && typeof(ZEventSource).IsAssignableFrom(type) && type != typeof(ZLabApiEvent) && type.GetConstructor(Type.EmptyTypes) != null)
                    AddEvent((ZEventSource)Activator.CreateInstance(type));
            }

            Catalog.Invalidate();
        }

        private static IEnumerable<Type> SafeTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException error)
            {
                return error.Types.Where(x => x != null);
            }
        }

        public static void AddEvent(ZEventSource source)
        {
            ZEventDef definition = source.Definition;
            definition.Binding = source;
            foreach (ZValueDef value in definition.Values)
                EnsureEnum(value.Type);
            Catalog.Events.RemoveAll(x => ZNames.Same(x.Id, definition.Id));
            Catalog.Events.Add(definition);
        }

        private static void EnsureEnum(string type)
        {
            ZType parsed = ZType.Parse(type);
            while (parsed.IsList)
                parsed = parsed.Element;
            if (parsed.IsEnum && !EnumNames.ContainsValue(parsed.Name))
                throw new InvalidOperationException("Enum " + parsed.Name + " is used by an event before it is known. Use ZRegistry.TypeName(typeof(...)).");
        }

        public static string TypeName(Type type) => MapType(type)?.ToString();

        internal static ZType MapType(Type type)
        {
            if (type == null || type == typeof(void))
                return null;

            Type plain = Nullable.GetUnderlyingType(type) ?? type;
            if (plain.IsByRef || plain.IsPointer || plain.IsGenericParameter)
                return null;
            if (plain == typeof(object))
                return ZType.Any;
            if (plain == typeof(string) || plain == typeof(char) || plain == typeof(DateTime))
                return ZType.Text;
            if (plain == typeof(bool))
                return ZType.Bool;
            if (plain == typeof(Vector3) || plain == typeof(Vector2) || plain == typeof(Quaternion))
                return ZType.Vector;
            if (plain == typeof(Color) || plain == typeof(Color32))
                return ZType.Color;
            if (plain == typeof(TimeSpan) || plain.IsPrimitive && plain != typeof(IntPtr) && plain != typeof(UIntPtr))
                return ZType.Number;
            if (plain.IsEnum)
                return ZType.Enum(EnumName(plain));
            if (TypeDefs.TryGetValue(plain, out ZTypeDef known))
                return known.Static ? null : ZType.Object(known.Name);
            if (plain == typeof(ReferenceHub))
                return ZType.Player;
            if (plain == typeof(PlayerRoleBase))
                return ZType.Enum(EnumName(typeof(RoleTypeId)));
            if (typeof(ItemBase).IsAssignableFrom(plain))
                return ZType.Object("Item");
            if (typeof(ItemPickupBase).IsAssignableFrom(plain))
                return ZType.Object("Pickup");
            if (typeof(DoorVariant).IsAssignableFrom(plain))
                return ZType.Object("Door");
            if (plain == typeof(RoomIdentifier))
                return ZType.Object("Room");
            if (plain == typeof(LandlinePhone))
                return ZType.Object(ZType.PhoneName);
            if (plain == typeof(SchematicObject) || plain == typeof(GameObject) || typeof(Component).IsAssignableFrom(plain))
                return ZType.SceneObject;

            if (plain.IsArray)
                return plain.GetArrayRank() == 1 && MapType(plain.GetElementType()) is ZType item ? ZType.List(item) : null;

            if (plain.IsGenericType && plain.GetGenericArguments().Length == 1 && typeof(IEnumerable).IsAssignableFrom(plain))
                return MapType(plain.GetGenericArguments()[0]) is ZType element ? ZType.List(element) : null;
            return null;
        }

        private static string EnumName(Type type)
        {
            if (EnumNames.TryGetValue(type, out string name))
                return name;

            name = type.Name;
            if (EnumNames.ContainsValue(name))
                name = (type.DeclaringType != null ? type.DeclaringType.Name : (type.Namespace ?? "Game").Split('.').Last()) + name;
            EnumNames[type] = name;

            ZEnumDef definition = new ZEnumDef { Name = name, Flags = type.IsDefined(typeof(FlagsAttribute), false), Binding = type };
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                if (!field.IsDefined(typeof(ObsoleteAttribute), false))
                    definition.Values.Add(field.Name);
            Catalog.Enums.Add(definition);
            return name;
        }

        private static void AddTypes()
        {
            List<Type> wrappers = SafeTypes(typeof(Player).Assembly)
                .Where(x => x.Namespace == WrapperNamespace && x.IsClass && x.IsPublic && !x.IsGenericType && !x.IsDefined(typeof(ObsoleteAttribute), false))
                .OrderBy(x => x.Name, StringComparer.Ordinal)
                .ToList();
            foreach (Type type in wrappers)
                AddType(type, type.Name);
            AddType(typeof(ZObject), ZType.SceneObjectName);
            AddType(typeof(ZPhone), ZType.PhoneName);
            AddType(typeof(StatusEffectBase), "Effect");
            foreach (KeyValuePair<Type, ZTypeDef> pair in TypeDefs.ToArray())
                AddMembers(pair.Key, pair.Value);
        }

        private static void AddType(Type type, string name)
        {
            ZTypeDef definition = new ZTypeDef { Name = name, Static = type.IsAbstract && type.IsSealed, Help = HelpOf(type) };
            TypeDefs[type] = definition;
            Catalog.Types.Add(definition);
        }

        private static ZText HelpOf(MemberInfo member)
        {
            ZHelpAttribute help = member.GetCustomAttribute<ZHelpAttribute>(false);
            return help == null ? null : new ZText(help.Help, help.HelpTr);
        }

        private static void AddMembers(Type type, ZTypeDef definition)
        {
            for (Type up = type.BaseType; up != null && string.IsNullOrEmpty(definition.Base); up = up.BaseType)
                if (TypeDefs.TryGetValue(up, out ZTypeDef parent))
                    definition.Base = parent.Name;

            bool own = type == typeof(ZObject) || type == typeof(ZPhone);
            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (HiddenMembers.Contains(property.Name) && !own || property.GetIndexParameters().Length > 0 || property.GetGetMethod(false) == null || property.IsDefined(typeof(ObsoleteAttribute), false))
                    continue;

                ZHelpAttribute help = property.GetCustomAttribute<ZHelpAttribute>(false);
                if (own && help == null && (property.Name != "GameObject" || type != typeof(ZObject)))
                    continue;

                ZType mapped = MapType(property.PropertyType);
                if (mapped == null)
                    continue;

                ZPropertyAccessor accessor = new ZPropertyAccessor(property);
                bool isStatic = property.GetGetMethod(false).IsStatic;
                definition.Members.Add(new ZValueDef
                {
                    Name = help?.Name ?? property.Name,
                    Type = mapped.ToString(),
                    Writable = accessor.CanWrite && !mapped.IsList,
                    Static = isStatic,
                    Help = help == null ? null : new ZText(help.Help, help.HelpTr),
                    Binding = accessor,
                });
            }

            if (own || type == typeof(StatusEffectBase))
                return;

            Dictionary<string, int> names = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (method.IsSpecialName || method.IsGenericMethod || method.IsDefined(typeof(ObsoleteAttribute), false) || method.DeclaringType == typeof(object) || method.Name == "ToString")
                    continue;

                ZFunctionDef call = DescribeCall(method);
                if (call == null)
                    continue;

                names.TryGetValue(method.Name, out int count);
                names[method.Name] = count + 1;
                if (count > 0)
                    call.Name = method.Name + "_" + (count + 1);
                definition.Calls.Add(call);
            }
        }

        private static ZFunctionDef DescribeCall(MethodInfo method)
        {
            ZFunctionDef definition = new ZFunctionDef
            {
                Name = method.Name,
                Static = method.IsStatic,
                Returns = MapType(method.ReturnType)?.ToString(),
                Guard = GuardOf(method),
                Binding = new ZMethod(method),
            };

            foreach (ParameterInfo parameter in method.GetParameters())
            {
                ZType mapped = parameter.ParameterType.IsByRef ? null : MapType(parameter.ParameterType);
                if (mapped == null)
                    return null;

                definition.Params.Add(new ZParamDef
                {
                    Name = Pascal(parameter.Name),
                    Type = mapped.ToString(),
                    Optional = parameter.HasDefaultValue,
                    Default = DefaultText(parameter),
                });
            }

            return definition;
        }

        private static string GuardOf(MethodInfo method)
        {
            if (method.Name == "RunCommand" || method.DeclaringType == typeof(Server) && (method.Name == "Restart" || method.Name == "Shutdown"))
                return "command";
            foreach (string word in new[] { "Ban", "Kick", "Mute", "Disconnect", "Redirect", "Whitelist" })
                if (method.Name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                    return "moderation";
            return method.DeclaringType == typeof(Whitelist) || method.DeclaringType == typeof(ReservedSlots) ? "moderation" : null;
        }

        private static string Pascal(string name) => string.IsNullOrEmpty(name) ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

        private static string DefaultText(ParameterInfo parameter)
        {
            if (!parameter.HasDefaultValue || parameter.DefaultValue == null || parameter.DefaultValue == DBNull.Value)
                return null;

            Type type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
            object value = parameter.DefaultValue;
            if (type.IsEnum)
                return Enum.GetName(type, value is Enum ? value : Enum.ToObject(type, value));
            if (value is bool flag)
                return flag ? "true" : "false";
            if (value is string text)
                return text;
            return value is IConvertible ? ZNames.Number(Convert.ToDouble(value, CultureInfo.InvariantCulture)) : null;
        }

        private static void AddBuiltInTypes()
        {
            foreach (string name in new[] { "text", "number", "vector", "color", "list", "enum", "bool" })
                Catalog.Types.Add(new ZTypeDef { Name = name });
        }

        private static void AddLibrary(Type type, ZLibraryAttribute library)
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                try
                {
                    if (method.GetCustomAttribute<ZActionAttribute>() is ZActionAttribute action)
                        AddAction(method, action, library);
                    else if (method.GetCustomAttribute<ZFunctionAttribute>() is ZFunctionAttribute function)
                        AddFunction(method, function, library);
                    else if (method.GetCustomAttribute<ZMemberAttribute>() is ZMemberAttribute member)
                        AddMember(type, method, member);
                    else if (method.GetCustomAttribute<ZGlobalAttribute>() is ZGlobalAttribute global)
                        AddGlobal(method, global);
                }
                catch (Exception error)
                {
                    ZLog.Error("Skipped " + type.Name + "." + method.Name + ": " + error.Message);
                }
            }
        }

        private static void AddAction(MethodInfo method, ZActionAttribute attribute, ZLibraryAttribute library)
        {
            if (Catalog.Actions.Any(x => ZNames.Same(x.Id, attribute.Id)))
                throw new InvalidOperationException("there is already a block with the id " + attribute.Id);

            ZMethod binding = new ZMethod(method);
            bool steps = typeof(IEnumerator<ZWait>).IsAssignableFrom(method.ReturnType);
            bool waits = steps || method.ReturnType == typeof(ZWait);
            ZActionDef definition = new ZActionDef
            {
                Id = attribute.Id,
                Category = attribute.Category ?? library.Category,
                Title = new ZText(attribute.Title, attribute.TitleTr),
                Help = attribute.Help == null ? null : new ZText(attribute.Help, attribute.HelpTr),
                Keywords = attribute.Keywords,
                Advanced = attribute.Advanced,
                Guard = attribute.Guard,
                Waits = attribute.Waits || steps,
                Returns = attribute.Returns ?? (waits ? null : RequireType(method.ReturnType, "the result")),
                Binding = binding,
            };
            foreach (ParameterInfo parameter in binding.Parameters)
                definition.Params.Add(DescribeParam(parameter, true));

            definition.Sentence = new ZText(Capitalized(attribute.Sentence, definition) ?? attribute.Title + Slots(definition), Capitalized(attribute.SentenceTr, definition) ?? attribute.TitleTr + Slots(definition));
            Catalog.Actions.Add(definition);
        }

        private static string RequireType(Type type, string what)
        {
            if (type == typeof(void))
                return null;
            return MapType(type)?.ToString() ?? throw new InvalidOperationException(what + " has a type scripts cannot hold: " + type.Name);
        }

        private static string Slots(ZActionDef definition)
        {
            return string.Concat(definition.Params.Take(3).Select(x => " {" + x.Name + "}"));
        }

        private static string Capitalized(string sentence, ZActionDef definition)
        {
            if (sentence == null)
                return null;
            foreach (ZParamDef param in definition.Params)
                sentence = sentence.Replace("{" + ZNames.Camel(param.Name) + "}", "{" + param.Name + "}");
            return sentence;
        }

        private static ZParamDef DescribeParam(ParameterInfo parameter, bool action)
        {
            ZParamAttribute attribute = parameter.GetCustomAttribute<ZParamAttribute>();
            bool rest = parameter.IsDefined(typeof(ParamArrayAttribute), false);
            Type clr = rest ? parameter.ParameterType.GetElementType() : parameter.ParameterType;
            string type = attribute?.Type;
            if (type == null)
                type = clr == typeof(ZLambdaValue) ? ZParamKind.LambdaAny : RequireType(clr, "parameter " + parameter.Name);

            string fallback = attribute?.Default ?? DefaultText(parameter);
            ZParamDef definition = new ZParamDef
            {
                Name = action ? Pascal(parameter.Name) : parameter.Name,
                Label = attribute == null ? null : new ZText(attribute.Label, attribute.LabelTr),
                Help = attribute?.Help == null ? null : new ZText(attribute.Help, attribute.HelpTr),
                Type = type,
                Default = fallback,
                Optional = attribute != null && attribute.Optional || parameter.HasDefaultValue,
                Rest = rest,
                Picker = attribute?.Picker,
            };

            if (attribute != null && !double.IsNaN(attribute.Min))
                definition.Min = attribute.Min;
            if (attribute != null && !double.IsNaN(attribute.Max))
                definition.Max = attribute.Max;
            if (!string.IsNullOrEmpty(attribute?.Choices))
            {
                definition.Choices = new List<ZChoice>();
                foreach (string choice in attribute.Choices.Split('|'))
                {
                    string[] parts = choice.Split('=');
                    definition.Choices.Add(new ZChoice(parts[0], parts.Length > 1 ? parts[1] : parts[0], parts.Length > 2 ? parts[2] : parts.Length > 1 ? parts[1] : parts[0]));
                }
            }

            return definition;
        }

        private static void AddFunction(MethodInfo method, ZFunctionAttribute attribute, ZLibraryAttribute library)
        {
            ZMethod binding = new ZMethod(method);
            ZFunctionDef definition = new ZFunctionDef
            {
                Name = attribute.Name ?? ZNames.Camel(method.Name),
                Category = library.Category,
                Help = new ZText(attribute.Help, attribute.HelpTr),
                Returns = attribute.Returns ?? RequireType(method.ReturnType, "the result"),
                Binding = binding,
            };
            foreach (ParameterInfo parameter in binding.Parameters)
                definition.Params.Add(DescribeParam(parameter, false));
            Catalog.Functions.Add(definition);
        }

        private static void AddGlobal(MethodInfo method, ZGlobalAttribute attribute)
        {
            if (Catalog.Globals.Any(x => ZNames.Same(x.Name, attribute.Name)))
                throw new InvalidOperationException("there is already a value called " + attribute.Name);
            Catalog.Globals.Add(new ZValueDef
            {
                Name = attribute.Name,
                Type = RequireType(method.ReturnType, "the result"),
                Help = new ZText(attribute.Help, attribute.HelpTr),
                Binding = new ZMethodAccessor(method, null),
            });
        }

        private static void AddMember(Type library, MethodInfo method, ZMemberAttribute attribute)
        {
            ParameterInfo[] parameters = method.GetParameters();
            int first = parameters.Length > 0 && parameters[0].ParameterType == typeof(ZContext) ? 1 : 0;
            if (parameters.Length <= first)
                throw new InvalidOperationException("a member needs the object it belongs to as its first parameter");

            string owner = attribute.On;
            if (owner == null)
            {
                ZType mapped = MapType(parameters[first].ParameterType);
                owner = mapped == null ? null : mapped.IsObject ? mapped.Name : mapped.Kind.ToString().ToLowerInvariant();
            }

            ZTypeDef target = Catalog.Types.FirstOrDefault(x => string.Equals(x.Name, owner, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("there is no type called " + owner);
            string name = attribute.Name ?? method.Name;

            if (parameters.Length == first + 1)
            {
                MethodInfo setter = attribute.Setter == null ? null : library.GetMethod(attribute.Setter, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    ?? throw new InvalidOperationException("there is no method called " + attribute.Setter);
                target.Members.RemoveAll(x => ZNames.Same(x.Name, name));
                target.Members.Add(new ZValueDef
                {
                    Name = name,
                    Type = attribute.Returns ?? RequireType(method.ReturnType, "the result"),
                    Writable = setter != null,
                    Help = new ZText(attribute.Help, attribute.HelpTr),
                    Binding = new ZMethodAccessor(method, setter),
                });
                return;
            }

            ZMethod binding = new ZMethod(method, true);
            ZFunctionDef definition = new ZFunctionDef
            {
                Name = name,
                Help = new ZText(attribute.Help, attribute.HelpTr),
                Returns = attribute.Returns ?? RequireType(method.ReturnType, "the result"),
                Binding = binding,
            };
            foreach (ParameterInfo parameter in binding.Parameters)
                definition.Params.Add(DescribeParam(parameter, false));
            target.Methods.Add(definition);
        }

        private static void AddLabApiEvents()
        {
            foreach (Type handlers in SafeTypes(typeof(Player).Assembly).Where(x => x.Namespace == "LabApi.Events.Handlers" && x.IsPublic).OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                string group = handlers.Name.EndsWith("Events", StringComparison.Ordinal) ? handlers.Name.Substring(0, handlers.Name.Length - 6) : handlers.Name;
                foreach (FieldInfo info in handlers.GetFields(BindingFlags.Public | BindingFlags.Static).Where(x => typeof(LabEvent).IsAssignableFrom(x.FieldType)))
                {
                    if (info.IsDefined(typeof(ObsoleteAttribute), false))
                        continue;

                    Type arguments = info.FieldType.IsGenericType ? info.FieldType.GetGenericArguments()[0] : null;
                    ZEventDef definition = new ZEventDef
                    {
                        Id = group + "." + info.Name,
                        Category = ZCategories.ForEvents(group),
                        Title = new ZText((group == "Server" ? string.Empty : ZNames.Humanize(group) + ": ") + ZNames.Humanize(info.Name)),
                        Cancellable = arguments != null && typeof(ICancellableEvent).IsAssignableFrom(arguments),
                    };
                    if (arguments != null)
                        AddEventValues(definition, arguments);
                    AddEvent(new ZLabApiEvent(definition, info, arguments));
                }
            }
        }

        private static void AddEventValues(ZEventDef definition, Type arguments)
        {
            foreach (PropertyInfo property in arguments.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.Name == "IsAllowed" || property.GetGetMethod(false) == null || property.GetIndexParameters().Length > 0 || property.IsDefined(typeof(ObsoleteAttribute), false))
                    continue;

                foreach (ZEventExtra extra in ZEventExtras.For(property))
                    if (definition.FindValue(extra.Name) == null)
                        definition.Values.Add(new ZValueDef { Name = extra.Name, Type = extra.Type, Writable = extra.CanWrite, Help = extra.Help, Binding = extra });

                ZType mapped = MapType(property.PropertyType);
                string name = ZNames.Camel(property.Name);
                if (mapped == null || definition.FindValue(name) != null)
                    continue;

                ZPropertyAccessor accessor = new ZPropertyAccessor(property);
                definition.Values.Add(new ZValueDef { Name = name, Type = mapped.ToString(), Writable = accessor.CanWrite && !mapped.IsList, Binding = accessor });
            }
        }

        private static void AddLists()
        {
            Catalog.Lists["effects"] = EffectTypes.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();
            Catalog.Lists["keys"] = Enum.GetNames(typeof(KeyCode)).Where(x => !x.StartsWith("Joystick", StringComparison.Ordinal)).ToList();
        }

        private static Dictionary<string, Type> _effectTypes;

        public static Dictionary<string, Type> EffectTypes
        {
            get
            {
                if (_effectTypes == null)
                {
                    _effectTypes = new Dictionary<string, Type>(ZNames.Comparer);
                    foreach (Type type in SafeTypes(typeof(StatusEffectBase).Assembly))
                        if (!type.IsAbstract && type.IsPublic && typeof(StatusEffectBase).IsAssignableFrom(type))
                            _effectTypes[type.Name] = type;
                }

                return _effectTypes;
            }
        }

        private static ZValueDef FindRuntimeMember(object target, string name)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
                if (TypeDefs.TryGetValue(type, out ZTypeDef definition) && definition.FindMember(name) is ZValueDef member && !member.Static)
                    return member;

            string builtIn = target is string ? "text" : target is double ? "number" : target is Vector3 ? "vector" : target is Color ? "color" : target is List<object> ? "list" : target is Enum ? "enum" : null;
            return builtIn == null ? null : Catalog.FindType(builtIn)?.FindMember(name);
        }

        public static object ReadMember(object target, string name, ZContext context = null)
        {
            return target != null && FindRuntimeMember(target, name)?.Binding is ZAccessor accessor ? accessor.Get(context, target) : null;
        }

        public static bool WriteMember(object target, string name, object value, ZContext context, out ZText problem)
        {
            if (target != null && FindRuntimeMember(target, name)?.Binding is ZAccessor accessor)
                return accessor.Set(context, target, value, out problem);
            problem = new ZText(ZText.F("A {0} has no '{1}'.", ZValues.FriendlyName(target), name), ZText.FTr("{0} içinde '{1}' yok.", ZValues.FriendlyName(target), name));
            return false;
        }
    }
}
