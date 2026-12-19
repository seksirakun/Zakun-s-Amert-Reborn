using System;
using System.Collections.Generic;
using System.Reflection;
using CustomPlayerEffects;
using LabApi.Events;
using PlayerStatsSystem;
using RemoteAdmin;

namespace ZamertNext
{
    public abstract class ZEventSource
    {
        private ZTriggerInstance[] _snapshot;
        private readonly List<ZTriggerInstance> _triggers = new List<ZTriggerInstance>();

        public abstract ZEventDef Definition { get; }

        public IReadOnlyList<ZTriggerInstance> Triggers => _triggers;

        internal void Attach(ZTriggerInstance trigger)
        {
            _triggers.Add(trigger);
            _snapshot = null;
            if (_triggers.Count == 1)
                Activate();
            Added(trigger);
        }

        internal void Detach(ZTriggerInstance trigger)
        {
            if (!_triggers.Remove(trigger))
                return;
            _snapshot = null;
            Removed(trigger);
            if (_triggers.Count == 0)
                Deactivate();
        }

        protected virtual void Activate()
        {
        }

        protected virtual void Deactivate()
        {
        }

        protected virtual void Added(ZTriggerInstance trigger)
        {
        }

        protected virtual void Removed(ZTriggerInstance trigger)
        {
        }

        protected ZEventInstance Dispatch(ZEventInstance source, Func<ZTriggerInstance, bool> filter = null)
        {
            ZTriggerInstance[] triggers = _snapshot ?? (_snapshot = _triggers.ToArray());
            foreach (ZTriggerInstance trigger in triggers)
                if (filter == null || filter(trigger))
                    trigger.Fire(source);
            source.Over = true;
            return source;
        }
    }

    public class ZSimpleEvent : ZEventSource
    {
        public ZSimpleEvent(ZEventDef definition)
        {
            Definition = definition;
        }

        public override ZEventDef Definition { get; }

        public bool HasListeners => Triggers.Count > 0;

        public ZEventInstance Fire(Func<ZTriggerInstance, bool> filter, params object[] values)
        {
            Dictionary<string, object> map = new Dictionary<string, object>(ZNames.Comparer);
            for (int i = 0; i + 1 < values.Length; i += 2)
                map[(string)values[i]] = ZValues.FromGame(values[i + 1]);
            return Dispatch(new ZEventInstance(Definition, null, map), filter);
        }
    }

    internal sealed class ZLabApiEvent : ZEventSource
    {
        private readonly FieldInfo _event;
        private readonly MethodInfo _add;
        private readonly MethodInfo _remove;
        private readonly Delegate _handler;

        public ZLabApiEvent(ZEventDef definition, FieldInfo info, Type arguments)
        {
            Definition = definition;
            _event = info;
            Type kind = arguments == null ? typeof(LabEventHandler) : typeof(LabEventHandler<>).MakeGenericType(arguments);
            _handler = arguments == null
                ? (Delegate)new LabEventHandler(OnPlain)
                : Delegate.CreateDelegate(kind, this, typeof(ZLabApiEvent).GetMethod(nameof(OnEvent), BindingFlags.Instance | BindingFlags.NonPublic).MakeGenericMethod(arguments));
            _add = info.FieldType.GetMethod("op_Addition", new[] { info.FieldType, kind });
            _remove = info.FieldType.GetMethod("op_Subtraction", new[] { info.FieldType, kind });
        }

        public override ZEventDef Definition { get; }

        protected override void Activate() => _add.Invoke(null, new object[] { _event.GetValue(null), _handler });

        protected override void Deactivate() => _remove.Invoke(null, new object[] { _event.GetValue(null), _handler });

        private void OnPlain() => Dispatch(new ZEventInstance(Definition));

        private void OnEvent<T>(T arguments) where T : EventArgs => Dispatch(new ZEventInstance(Definition, arguments));
    }

    internal sealed class ZEventExtra : ZAccessor
    {
        private readonly PropertyInfo _source;
        private readonly Func<object, object> _read;
        private readonly Func<object, object, bool> _write;

        public ZEventExtra(PropertyInfo source, string name, string type, string help, string helpTr, Func<object, object> read, Func<object, object, bool> write = null)
        {
            _source = source;
            _read = read;
            _write = write;
            Name = name;
            Type = type;
            Help = new ZText(help, helpTr);
        }

        public string Name { get; }
        public string Type { get; }
        public ZText Help { get; }

        public override bool CanWrite => _write != null;

        public override object Get(ZContext context, object target)
        {
            object source = target == null ? null : ZInvoke.Call(_source.GetGetMethod(false), target);
            return source == null ? null : ZValues.FromGame(_read(source));
        }

        public override bool Set(ZContext context, object target, object value, out ZText problem)
        {
            problem = null;
            object source = target == null ? null : ZInvoke.Call(_source.GetGetMethod(false), target);
            if (source != null && _write != null && _write(source, value))
                return true;
            problem = new ZText(ZText.F("This kind of event does not let '{0}' change.", Name), ZText.FTr("Bu tür olayda '{0}' değiştirilemez.", Name));
            return false;
        }
    }

    internal static class ZEventExtras
    {
        public static IEnumerable<ZEventExtra> For(PropertyInfo property)
        {
            Type type = property.PropertyType;
            if (typeof(DamageHandlerBase).IsAssignableFrom(type))
            {
                yield return new ZEventExtra(property, "damage", "number", "How much damage. Can be changed before it lands.", "Hasar miktarı. Vurmadan önce değiştirilebilir.",
                    x => x is StandardDamageHandler standard ? standard.Damage : 0f,
                    (x, value) =>
                    {
                        if (!(x is StandardDamageHandler standard))
                            return false;
                        standard.Damage = ZValues.ToSingle(value);
                        return true;
                    });
                yield return new ZEventExtra(property, "damageType", "text", "What caused it: Firearm, Explosion, Scp173, Falldown, Tesla, Custom…", "Neyin sebep olduğu: Firearm, Explosion, Scp173, Falldown, Tesla, Custom…",
                    x => ZDamage.TypeOf((DamageHandlerBase)x));
                yield return new ZEventExtra(property, "weapon", "text", "Item type of the weapon, empty when there was none.", "Silahın eşya tipi, silah yoksa boş.",
                    x => ZDamage.WeaponOf((DamageHandlerBase)x));
                yield return new ZEventExtra(property, "isHeadshot", "bool", "Hit the head.", "Kafadan vuruldu mu.",
                    x => x is StandardDamageHandler standard && standard.Hitbox == HitboxType.Headshot);
            }
            else if (typeof(StatusEffectBase).IsAssignableFrom(type))
            {
                yield return new ZEventExtra(property, "effectName", "text", "Name of the effect.", "Etkinin adı.", x => x.GetType().Name);
            }
            else if (type == typeof(BanDetails))
            {
                yield return new ZEventExtra(property, "banName", "text", "Name on the ban.", "Banlanan isim.", x => ((BanDetails)x).OriginalName);
                yield return new ZEventExtra(property, "banId", "text", "User id or address that is banned.", "Banlanan kullanıcı kimliği.", x => ((BanDetails)x).Id);
                yield return new ZEventExtra(property, "banReason", "text", "Reason of the ban.", "Ban sebebi.", x => ((BanDetails)x).Reason);
                yield return new ZEventExtra(property, "banIssuer", "text", "Who banned.", "Banlayan kişi.", x => ((BanDetails)x).Issuer);
            }
            else if (type == typeof(CommandSender))
            {
                yield return new ZEventExtra(property, "player", "Player", "The player who sent it, empty for the server console.", "Gönderen oyuncu, sunucu konsolunda boş.",
                    x => x is PlayerCommandSender sender ? LabApi.Features.Wrappers.Player.Get(sender.ReferenceHub) : null);
            }
            else if (type == typeof(CommandSystem.ICommand))
            {
                yield return new ZEventExtra(property, "commandName", "text", "Name of the command.", "Komutun adı.", x => ((CommandSystem.ICommand)x).Command);
            }
            else if (type == typeof(UserGroup))
            {
                yield return new ZEventExtra(property, "groupBadge", "text", "Badge text of the group.", "Grubun rozet yazısı.", x => ((UserGroup)x).BadgeText);
            }
            else if (type == typeof(ArraySegment<string>))
            {
                yield return new ZEventExtra(property, "argumentText", "text", "Everything typed after the command name.", "Komut adından sonra yazılan her şey.",
                    x =>
                    {
                        ArraySegment<string> segment = (ArraySegment<string>)x;
                        return segment.Array == null ? string.Empty : string.Join(" ", segment.Array, segment.Offset, segment.Count);
                    });
            }
        }
    }

    public static class ZDamage
    {
        private static readonly FieldInfo ScpTranslation = typeof(ScpDamageHandler).GetField("_translationId", BindingFlags.Instance | BindingFlags.NonPublic);

        private static string Translation(byte id)
        {
            foreach (FieldInfo field in typeof(DeathTranslations).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.GetValue(null) is DeathTranslation translation && translation.Id == id)
                    return field.Name;
            return null;
        }

        public static string TypeOf(DamageHandlerBase handler)
        {
            switch (handler)
            {
                case null: return string.Empty;
                case UniversalDamageHandler universal:
                    return Translation(universal.TranslationId) ?? "Universal";
                case ScpDamageHandler scp when ScpTranslation?.GetValue(scp) is byte id:
                    return Translation(id) ?? "Scp";
                case CustomReasonDamageHandler _:
                case CustomReasonFirearmDamageHandler _:
                    return "Custom";
                default:
                    string name = handler.GetType().Name;
                    return name.EndsWith("DamageHandler", StringComparison.Ordinal) ? name.Substring(0, name.Length - 13) : name;
            }
        }

        public static string WeaponOf(DamageHandlerBase handler)
        {
            switch (handler)
            {
                case FirearmDamageHandler firearm: return firearm.WeaponType.ToString();
                case MicroHidDamageHandler _: return ItemType.MicroHID.ToString();
                case JailbirdDamageHandler _: return ItemType.Jailbird.ToString();
                case DisruptorDamageHandler _: return ItemType.ParticleDisruptor.ToString();
                default: return string.Empty;
            }
        }
    }
}
