using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp953;
using PlayerRoles.PlayableScps.Scp953.Disguises;
using UnityEngine;

namespace ZamertNext.Features
{
    public abstract class Scp953Event : ZSimpleEvent
    {
        protected Scp953Event(string id, bool cancellable, ZText title, ZText sentence, ZText help, params ZValueDef[] values) : base(Define(id, cancellable, title, sentence, help, values))
        {
        }

        private static ZEventDef Define(string id, bool cancellable, ZText title, ZText sentence, ZText help, ZValueDef[] values)
        {
            ZEventDef definition = new ZEventDef
            {
                Id = id, Category = ZCategories.Scp, Cancellable = cancellable, Title = title, Sentence = sentence, Help = help, Keywords = "scp 953 fox kumiho tilki",
                Values = { new ZValueDef { Name = "player", Type = "Player", Help = new ZText("The player who is SCP-953.", "SCP-953 olan oyuncu.") } },
            };
            definition.Values.AddRange(values);
            return definition;
        }

        protected static ZValueDef Value(string name, string type, string en, string tr) => new ZValueDef { Name = name, Type = type, Help = new ZText(en, tr) };
    }

    public sealed class Scp953DisguisingEvent : Scp953Event
    {
        public static Scp953DisguisingEvent Instance { get; private set; }

        public Scp953DisguisingEvent() : base("Scp953.Disguising", true,
            new ZText("When SCP-953 is about to change its look", "SCP-953 kılık değiştirmek üzereyken"),
            new ZText("When SCP-953 is about to change its look", "SCP-953 kılık değiştirmek üzereyken"),
            new ZText("Runs before SCP-953 takes on a disguise or shows its real form with its menu or its bewitching. You can stop it. The disguise it takes from a grappled player is not included.",
                "SCP-953 menüsüyle ya da büyülemesiyle kılığa girmeden veya gerçek hâlini göstermeden önce çalışır. Engelleyebilirsin. Yakaladığı oyuncudan aldığı kılık buna dahil değildir."),
            Value("role", ZRegistry.TypeName(typeof(RoleTypeId)), "What it will look like. SCP-953 means its real form.", "Neye benzeyeceği. SCP-953 gerçek hâli demektir."))
        {
            Instance = this;
        }
    }

    public sealed class Scp953DisguisedEvent : Scp953Event
    {
        public static Scp953DisguisedEvent Instance { get; private set; }

        public Scp953DisguisedEvent() : base("Scp953.Disguised", false,
            new ZText("When SCP-953 changes its look", "SCP-953 kılık değiştirince"),
            new ZText("When SCP-953 changes its look", "SCP-953 kılık değiştirince"),
            new ZText("Runs when SCP-953 has begun to take on a disguise or to show its real form.", "SCP-953 bir kılığa girmeye ya da gerçek hâlini göstermeye başladığında çalışır."),
            Value("role", ZRegistry.TypeName(typeof(RoleTypeId)), "What it looks like now. SCP-953 means its real form.", "Şimdi neye benzediği. SCP-953 gerçek hâli demektir."),
            Value("revealed", "bool", "Yes when it shows its real form.", "Gerçek hâlini gösteriyorsa evet."))
        {
            Instance = this;
        }
    }

    public sealed class Scp953BewitchingEvent : Scp953Event
    {
        public static Scp953BewitchingEvent Instance { get; private set; }

        public Scp953BewitchingEvent() : base("Scp953.Bewitching", true,
            new ZText("When SCP-953 is about to bewitch players", "SCP-953 oyuncuları büyülemek üzereyken"),
            new ZText("When SCP-953 is about to bewitch players", "SCP-953 oyuncuları büyülemek üzereyken"),
            new ZText("Runs before SCP-953 drops its disguise and stuns everybody around it. You can stop it.", "SCP-953 kılığından çıkıp etrafındakileri sersemletmeden önce çalışır. Engelleyebilirsin."),
            Value("targets", ZType.List(ZType.Player).ToString(), "The players it will reach.", "Etkileyeceği oyuncular."))
        {
            Instance = this;
        }
    }

    public sealed class Scp953PounceEvent : Scp953Event
    {
        public static Scp953PounceEvent Instance { get; private set; }

        public Scp953PounceEvent() : base("Scp953.Pounce", false,
            new ZText("When the pounce of SCP-953 changes", "SCP-953'ün atılışı değişince"),
            new ZText("When the pounce of SCP-953 changes", "SCP-953'ün atılışı değişince"),
            new ZText("Runs when SCP-953 starts to charge its pounce, jumps, misses, hits or grabs a player.", "SCP-953 atılışa hazırlandığında, sıçradığında, ıskaladığında, vurduğunda ya da birini yakaladığında çalışır."),
            Value("state", ZRegistry.TypeName(typeof(Scp953PounceState)), "What the pounce does now.", "Atılışın şimdiki hâli."),
            Value("before", ZRegistry.TypeName(typeof(Scp953PounceState)), "What it did before.", "Önceki hâli."))
        {
            Instance = this;
        }
    }

    public sealed class Scp953GrappledEvent : Scp953Event
    {
        public static Scp953GrappledEvent Instance { get; private set; }

        public Scp953GrappledEvent() : base("Scp953.Grappled", false,
            new ZText("When SCP-953 grabs a player", "SCP-953 bir oyuncuyu yakalayınca"),
            new ZText("When SCP-953 grabs a player", "SCP-953 bir oyuncuyu yakalayınca"),
            new ZText("Runs when the pounce of SCP-953 grabs a bewitched player. A few seconds later it chooses what happens to that player.", "SCP-953'ün atılışı büyülenmiş bir oyuncuyu yakaladığında çalışır. Birkaç saniye içinde ona ne olacağını seçer."),
            Value("target", "Player", "The player who was grabbed.", "Yakalanan oyuncu."))
        {
            Instance = this;
        }
    }

    public sealed class Scp953DecidedEvent : Scp953Event
    {
        public static Scp953DecidedEvent Instance { get; private set; }

        public Scp953DecidedEvent() : base("Scp953.Decided", false,
            new ZText("When SCP-953 decides about a grabbed player", "SCP-953 yakaladığı oyuncu için karar verince"),
            new ZText("When SCP-953 decides about a grabbed player", "SCP-953 yakaladığı oyuncu için karar verince"),
            new ZText("Runs when SCP-953 chooses to kill the grabbed player for its strength or to take on the look of that player. The player dies either way.", "SCP-953 yakaladığı oyuncuyu güç için öldürmeyi ya da onun kılığına girmeyi seçtiğinde çalışır. Oyuncu iki durumda da ölür."),
            Value("decision", ZRegistry.TypeName(typeof(Scp953GrappleHandler.GrappleDecision)), "What it chose.", "Seçtiği şey."))
        {
            Instance = this;
        }
    }

    public sealed class Scp953HuntEvent : Scp953Event
    {
        public static Scp953HuntEvent Instance { get; private set; }

        public Scp953HuntEvent() : base("Scp953.Hunt", false,
            new ZText("When SCP-953 starts or ends its fox hunt", "SCP-953 tilki avına başlayınca ya da bitirince"),
            new ZText("When SCP-953 starts or ends its fox hunt", "SCP-953 tilki avına başlayınca ya da bitirince"),
            new ZText("Runs when SCP-953 goes down on four legs to run faster and when it stands up again.", "SCP-953 daha hızlı koşmak için dört ayak üstüne indiğinde ve yeniden kalktığında çalışır."),
            Value("hunting", "bool", "Yes when the hunt starts, no when it ends.", "Av başlarken evet, biterken hayır."))
        {
            Instance = this;
        }
    }

    public sealed class Foxes : ZFeature
    {
        private static readonly AccessTools.FieldRef<Scp953GrappleHandler, Scp953GrappleHandler.GrappleDecision> DecisionOf = Field();
        private static bool _own;

        private readonly Dictionary<uint, bool> _hunting = new Dictionary<uint, bool>();

        public override int Order => 61;

        private static AccessTools.FieldRef<Scp953GrappleHandler, Scp953GrappleHandler.GrappleDecision> Field()
        {
            try
            {
                return AccessTools.FieldRefAccess<Scp953GrappleHandler, Scp953GrappleHandler.GrappleDecision>("_grappleDecision");
            }
            catch (Exception)
            {
                return null;
            }
        }

        public override void Enable()
        {
            ZGamePatches.Patch("SCP-953", () => AccessTools.Method(typeof(Scp953Utils), nameof(Scp953Utils.WriteDisguise)), typeof(Foxes), nameof(FillDisguise), null);
            ZGamePatches.Patch("Scp953.Disguising", () => AccessTools.Method(typeof(Scp953PolymorphicAbility), nameof(Scp953PolymorphicAbility.ServerRequestDisguise)), typeof(Foxes), nameof(BeforeDisguise), null);
            ZGamePatches.Patch("Scp953.Disguised", () => AccessTools.Method(typeof(Scp953DisguiseController), "ServerSaveCustomDisguiseData"), typeof(Foxes), null, nameof(AfterDisguise));
            ZGamePatches.Patch("Scp953.Bewitching", () => AccessTools.Method(typeof(Scp953BewitchAbility), nameof(Scp953BewitchAbility.ServerActivateAbility)), typeof(Foxes), nameof(BeforeBewitch), null);
            ZGamePatches.Patch("Scp953.Pounce", () => AccessTools.PropertySetter(typeof(Scp953PounceAbility), nameof(Scp953PounceAbility.State)), typeof(Foxes), nameof(BeforePounce), nameof(AfterPounce));
            ZGamePatches.Patch("Scp953.Grappled", () => AccessTools.Method(typeof(Scp953GrappleHandler), nameof(Scp953GrappleHandler.ServerInitializeGrapple)), typeof(Foxes), null, nameof(AfterGrapple));
            ZGamePatches.Patch("Scp953.Decided", () => AccessTools.Method(typeof(Scp953GrappleHandler), "ServerProcessDecision"), typeof(Foxes), nameof(BeforeDecision), nameof(AfterDecision));
        }

        private static void FillDisguise(ref Scp953DisguiseBase disguise)
        {
            if (disguise == null)
                disguise = Scp953DisguiseRegistry.RevealForm;
        }

        public override void Disable() => _hunting.Clear();

        public override void Tick()
        {
            Scp953HuntEvent ev = Scp953HuntEvent.Instance;
            if (ev == null || !ev.HasListeners)
            {
                _hunting.Clear();
                return;
            }

            foreach (Player player in ZPlayers.All())
            {
                bool hunting = player.RoleBase is Scp953Role role && role.SubroutineModule.TryGetSubroutine(out Scp953FoxHuntAbility hunt) && hunt.IsHunting.TargetState;
                _hunting.TryGetValue(player.NetworkId, out bool before);
                if (hunting == before)
                    continue;
                _hunting[player.NetworkId] = hunting;
                ev.Fire(null, "player", player, "hunting", hunting);
            }
        }

        public static T Part<T>(Player player) where T : PlayerRoles.Subroutines.SubroutineBase
        {
            return player != null && !player.IsDestroyed && player.RoleBase is Scp953Role role && role.SubroutineModule.TryGetSubroutine(out T part) ? part : null;
        }

        public static RoleTypeId LookOf(Player player)
        {
            Scp953DisguiseController controller = Part<Scp953DisguiseController>(player);
            return controller == null || controller.CurrentDisguise == null ? player?.Role ?? RoleTypeId.None : RoleOf(controller.CurrentDisguise);
        }

        public static bool Disguise(Player player, RoleTypeId role, bool pay)
        {
            Scp953PolymorphicAbility ability = Part<Scp953PolymorphicAbility>(player);
            if (ability == null)
                return false;

            Scp953DisguiseBase disguise = role == RoleTypeId.Scp953 ? Scp953DisguiseRegistry.RevealForm : null;
            if (disguise == null)
            {
                Scp953DisguiseRegistry.TryGetDisguise(role, out Scp953RoleDisguise found, false);
                disguise = found;
            }

            if (disguise == null || LookOf(player) == role || pay && !ability.CanChangeDisguise(disguise, out _))
                return false;

            _own = true;
            try
            {
                ability.ServerRequestDisguise(disguise, pay);
            }
            finally
            {
                _own = false;
            }

            return true;
        }

        private static RoleTypeId RoleOf(Scp953DisguiseBase disguise)
        {
            return disguise is Scp953RevealForm ? RoleTypeId.Scp953 : disguise is Scp953RoleDisguise role ? role.TargetRole : RoleTypeId.None;
        }

        private static Player OwnerOf(PlayerRoles.Subroutines.SubroutineBase part) => part.Role.TryGetOwner(out ReferenceHub hub) ? Player.Get(hub) : null;

        private static bool BeforeDisguise(Scp953PolymorphicAbility __instance, Scp953DisguiseBase disguise, bool useEssence)
        {
            Scp953DisguisingEvent ev = Scp953DisguisingEvent.Instance;
            if (_own || ev == null || !ev.HasListeners || disguise == null)
                return true;
            return ZGamePatches.Guarded("Scp953.Disguising", () => useEssence && !__instance.CanChangeDisguise(disguise, out _)
                || ev.Fire(null, "player", OwnerOf(__instance), "role", RoleOf(disguise)).IsAllowed);
        }

        private static void AfterDisguise(Scp953DisguiseController __instance, bool __0, Scp953DisguiseBase __1)
        {
            Scp953DisguisedEvent ev = Scp953DisguisedEvent.Instance;
            if (!__0 || ev == null || !ev.HasListeners)
                return;
            ZGamePatches.Guarded("Scp953.Disguised", () =>
            {
                Player player = OwnerOf(__instance);
                RoleTypeId role = RoleOf(__1);
                ZNextgen.Later(0f, () => ev.Fire(null, "player", player, "role", role, "revealed", role == RoleTypeId.Scp953));
            });
        }

        private static bool BeforeBewitch(Scp953BewitchAbility __instance)
        {
            Scp953BewitchingEvent ev = Scp953BewitchingEvent.Instance;
            if (ev == null || !ev.HasListeners)
                return true;
            return ZGamePatches.Guarded("Scp953.Bewitching", () =>
            {
                Player player = OwnerOf(__instance);
                if (player == null)
                    return true;
                float range = __instance.AbilityRange * __instance.AbilityRange;
                List<Player> targets = Player.List.Where(x => x != player && !x.IsHost && x.IsAlive && HitboxIdentity.IsEnemy(x.ReferenceHub, player.ReferenceHub)
                    && (x.Position - player.Position).sqrMagnitude < range).ToList();
                if (ev.Fire(null, "player", player, "targets", targets).IsAllowed)
                    return true;
                __instance.Cooldown.Trigger(1d);
                return false;
            });
        }

        private static void BeforePounce(Scp953PounceAbility __instance, out Scp953PounceState __state) => __state = __instance.State;

        private static void AfterPounce(Scp953PounceAbility __instance, Scp953PounceState __state)
        {
            Scp953PounceEvent ev = Scp953PounceEvent.Instance;
            if (ev == null || !ev.HasListeners || __state == __instance.State)
                return;
            ZGamePatches.Guarded("Scp953.Pounce", () => { ev.Fire(null, "player", OwnerOf(__instance), "state", __instance.State, "before", __state); });
        }

        private static void AfterGrapple(Scp953GrappleHandler __instance, ReferenceHub target)
        {
            Scp953GrappledEvent ev = Scp953GrappledEvent.Instance;
            if (ev == null || !ev.HasListeners)
                return;
            ZGamePatches.Guarded("Scp953.Grappled", () => { ev.Fire(null, "player", OwnerOf(__instance), "target", target == null ? null : Player.Get(target)); });
        }

        private static void BeforeDecision(Scp953GrappleHandler __instance, out Scp953GrappleHandler.GrappleDecision __state)
        {
            __state = DecisionOf == null ? Scp953GrappleHandler.GrappleDecision.NotDecidedYet : DecisionOf(__instance);
        }

        private static void AfterDecision(Scp953GrappleHandler __instance, Scp953GrappleHandler.GrappleDecision __state)
        {
            Scp953DecidedEvent ev = Scp953DecidedEvent.Instance;
            if (ev == null || !ev.HasListeners || DecisionOf == null || DecisionOf(__instance) == __state)
                return;
            ZGamePatches.Guarded("Scp953.Decided", () => { ev.Fire(null, "player", OwnerOf(__instance), "decision", DecisionOf(__instance)); });
        }
    }
}
