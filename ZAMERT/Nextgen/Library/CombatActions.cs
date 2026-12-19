using System.Collections.Generic;
using Footprinting;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;
using Utils;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Combat)]
    public static class CombatActions
    {
        [ZAction("combat.explosion", "Make an explosion", "Patlama yap",
            Sentence = "Explode at {position}", SentenceTr = "{position} yerinde patlat",
            Help = "A grenade explosion that also damages doors. Without damage it only looks and sounds like one. With an attacker the kills count for them and the server's friendly fire rules apply; without one nobody is spared.",
            HelpTr = "Kapılara da zarar veren bir el bombası patlaması. Hasarsızsa sadece patlama gibi görünür ve duyulur. Saldıran verirsen öldürmeler onun sayılır ve sunucunun dost ateşi kuralları geçerli olur; vermezsen kimse korunmaz.",
            Keywords = "bomb grenade blast boom bomba patlat")]
        public static void Explosion(
            ZContext context,
            [ZParam("Place", "Yer", Type = "vector", Default = "player")] object position,
            [ZParam("With damage", "Hasarlı")] bool damage = true,
            [ZParam("Attacker", "Saldıran", Optional = true)] Player attacker = null)
        {
            if (!ZPlayerPlaces.TryPlace(context, position, out Vector3 at))
                return;

            if (damage && ZPlayerTools.CanBlame(attacker))
            {
                ExplosionUtils.ServerExplode(at, new Footprint(attacker.ReferenceHub), ExplosionType.Grenade);
                return;
            }

            ExplosionUtils.ServerSpawnEffect(at, ItemType.GrenadeHE);
            if (damage)
                ZBlasts.Explode(at);
        }

        [ZAction("combat.flash", "Make a flash", "Flaş patlat",
            Sentence = "Flash at {position}", SentenceTr = "{position} yerinde flaş patlat",
            Help = "A flashbang that goes off at once. It blinds everyone who can see it, most of all those who look at it.",
            HelpTr = "Hemen patlayan bir flaş bombası. Onu görebilen herkesi, en çok da ona bakanları kör eder.",
            Keywords = "flashbang blind stun flaş kör")]
        public static void Flash(
            ZContext context,
            [ZParam("Place", "Yer", Type = "vector", Default = "player")] object position)
        {
            if (!ZPlayerPlaces.TryPlace(context, position, out Vector3 at))
                return;

            TimedGrenadeProjectile flash = TimedGrenadeProjectile.SpawnActive(at, ItemType.GrenadeFlash, null, 0.05);
            if (flash == null)
                return;
            ZOwnerlessGrenades.Add(flash.Base);
            context.Project.Own(flash.GameObject);
        }

        [ZAction("combat.throw", "Throw a grenade", "Bomba fırlat",
            Sentence = "Throw a {type} from {position} towards {direction}", SentenceTr = "{position} yerinden {direction} yönüne {type} fırlat",
            Help = "The speed is in metres per second. 0 seconds uses the normal fuse time of the grenade. The thrower gets the kills and friendly fire rules apply; without a thrower nobody is spared.",
            HelpTr = "Hız saniyedeki metredir. 0 saniye, bombanın normal fitil süresini kullanır. Öldürmeler fırlatanın sayılır ve dost ateşi kuralları geçerlidir; fırlatan yoksa kimse korunmaz.",
            Keywords = "grenade frag flashbang scp018 ball projectile bomba top fırlat")]
        public static void Throw(
            ZContext context,
            [ZParam("From", "Nereden", Type = "vector", Default = "player")] object position,
            [ZParam("Direction", "Yön", Default = "player.LookDirection")] Vector3 direction,
            [ZParam("Type", "Tür", Choices = "GrenadeHE=Grenade=El bombası|GrenadeFlash=Flashbang=Flaş bombası|SCP018=SCP-018 ball=SCP-018 topu|SCP2176=SCP-2176 lamp=SCP-2176 lambası")] string type = "GrenadeHE",
            [ZParam("Speed", "Hız", Min = 0, Max = 100)] float speed = 12f,
            [ZParam("Fuse seconds", "Fitil saniyesi", Min = 0)] float fuse = 0f,
            [ZParam("Thrower", "Fırlatan", Optional = true)] Player thrower = null)
        {
            if (!ZPlayerPlaces.TryPlace(context, position, out Vector3 at) || !ZPlayerTools.IsUsable(direction))
                return;

            if (!ZItems.TryType(type, out ItemType item) || item != ItemType.GrenadeHE && item != ItemType.GrenadeFlash && item != ItemType.SCP018 && item != ItemType.SCP2176)
                item = ItemType.GrenadeHE;

            Player owner = ZPlayerTools.CanBlame(thrower) ? thrower : null;
            TimedGrenadeProjectile grenade = TimedGrenadeProjectile.SpawnActive(at, item, owner, fuse > 0f ? System.Math.Min(fuse, 1000f) : -1d);
            if (grenade == null)
                return;

            if (owner == null)
                ZOwnerlessGrenades.Add(grenade.Base);
            context.Project.Own(grenade.GameObject);
            Rigidbody body = grenade.Rigidbody;
            if (body != null && direction.sqrMagnitude > 0.0001f)
                body.linearVelocity = direction.normalized * Mathf.Clamp(speed, 0f, 100f);
        }

        [ZAction("combat.hurtarea", "Hurt everyone in an area", "Bir alandaki herkese hasar ver",
            Sentence = "Hurt everyone within {radius} metres of {position} by {damage}", SentenceTr = "{position} yerinin {radius} metre çevresindeki herkese {damage} hasar ver",
            Help = "Hurts everyone who is there, NPCs too. With fall-off the damage is full in the middle and gets smaller towards the edge. Walls do not stop it. Gives back how many were hurt.",
            HelpTr = "NPC'ler de dahil orada olan herkese zarar verir. Azalarak seçilirse hasar ortada tam olur, kenara doğru azalır. Duvarlar engellemez. Kaç kişinin hasar aldığını geri verir.",
            Keywords = "area radius splash aoe damage alan hasar yarıçap")]
        public static int HurtArea(
            ZContext context,
            [ZParam("Place", "Yer", Type = "vector", Default = "player")] object position,
            [ZParam("Radius (metres)", "Yarıçap (metre)", Min = 0)] float radius = 5f,
            [ZParam("Damage", "Hasar", Min = 0)] float damage = 50f,
            [ZParam("Fall-off", "Uzaklaştıkça azalsın")] bool fallOff = true,
            [ZParam("Reason", "Sebep")] string reason = "",
            [ZParam("Attacker", "Saldıran", Optional = true)] Player attacker = null)
        {
            if (!ZPlayerPlaces.TryPlace(context, position, out Vector3 at) || radius <= 0f)
                return 0;

            int hurt = 0;
            foreach (Player player in ZPlayerTools.Bodies())
            {
                float distance = Vector3.Distance(player.Position, at);
                if (distance <= radius && ZPlayerTools.Hurt(player, fallOff ? damage * (1f - distance / radius) : damage, reason, attacker))
                    hurt++;
            }

            return hurt;
        }

        [ZAction("combat.hitmarker", "Show a hit marker", "Vuruş işareti göster",
            Sentence = "Show {players} a hit marker", SentenceTr = "{players}: vuruş işareti göster",
            Help = "The small cross on the screen that tells a shooter they hit something. Size 1 is normal.",
            HelpTr = "Nişancıya bir şeye vurduğunu söyleyen ekrandaki küçük artı işareti. Boyut 1 normaldir.",
            Keywords = "hit crosshair feedback vuruş işaret")]
        public static void HitMarker(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Size", "Boyut", Min = 0.1, Max = 5)] float size = 1f)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                if (player.IsPlayer)
                    player.SendHitMarker(Mathf.Clamp(size, 0.1f, 5f));
        }

        [ZAction("combat.ragdoll", "Place a dead body", "Ceset yerleştir",
            Sentence = "Place the body of a {role} called {name} at {position}", SentenceTr = "{position} yerine {name} adında bir {role} cesedi yerleştir",
            Help = "The reason is shown when someone inspects the body. Not every role leaves a body.",
            HelpTr = "Biri cesedi incelediğinde sebep görünür. Her rol ceset bırakmaz.",
            Keywords = "corpse body dead ragdoll ceset ölü")]
        public static void PlaceBody(
            ZContext context,
            [ZParam("Place", "Yer", Type = "vector", Default = "player")] object position,
            [ZParam("Role", "Rol")] RoleTypeId role = RoleTypeId.ClassD,
            [ZParam("Name", "Ad")] string name = "Unknown",
            [ZParam("Reason", "Sebep")] string reason = "Unknown",
            [ZParam("Turn (degrees)", "Dönüş (derece)")] float turn = 0f)
        {
            if (role == RoleTypeId.None || !ZPlayerPlaces.TryPlace(context, position, out Vector3 at))
                return;

            LabApi.Features.Wrappers.Ragdoll body = LabApi.Features.Wrappers.Ragdoll.SpawnRagdoll(role, at, Quaternion.Euler(0f, turn, 0f),
                new CustomReasonDamageHandler(string.IsNullOrWhiteSpace(reason) ? "Unknown" : reason), string.IsNullOrWhiteSpace(name) ? "Unknown" : name,
                null, null, ReferenceHub.TryGetHostHub(out ReferenceHub host) ? host : null);
            if (body == null)
                context.Report(ZText.Pick(ZText.F("{0} does not leave a body.", role), ZText.FTr("{0} ceset bırakmaz.", role)));
            else
                context.Project.Own(body.Base.gameObject);
        }

        [ZAction("combat.hazard", "Place a hazard", "Tehlike yerleştir",
            Sentence = "Place a {kind} at {position}", SentenceTr = "{position} yerine {kind} yerleştir",
            Help = "A tantrum is the slime of SCP-173, a sinkhole slows players down and an amnesia cloud is the one of SCP-939. It stays for the given seconds, with 0 until the project stops. Size 2 covers twice as far.",
            HelpTr = "Tantrum SCP-173'ün balçığıdır, sinkhole oyuncuları yavaşlatır, amnezi bulutu SCP-939'unkidir. Verilen saniye kadar durur, 0 ise proje durana kadar. Boyut 2 iki kat uzağa etki eder.",
            Keywords = "tantrum sinkhole cloud 173 939 slime acid tehlike")]
        public static void PlaceHazard(
            ZContext context,
            [ZParam("Place", "Yer", Type = "vector", Default = "player")] object position,
            [ZParam("Kind", "Tür", Choices = "tantrum=Tantrum=Tantrum|sinkhole=Sinkhole=Sinkhole|cloud=Amnesia cloud=Amnezi bulutu")] string kind = "tantrum",
            [ZParam("Size", "Boyut", Min = 0.1, Max = 10)] float size = 1f,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 60f)
        {
            if (!ZPlayerPlaces.TryPlace(context, position, out Vector3 at))
                return;

            size = Mathf.Clamp(size, 0.1f, 10f);
            seconds = Mathf.Clamp(seconds, 0f, 100000f);
            Vector3 scale = Vector3.one * size;
            bool cloud = false;
            LabApi.Features.Wrappers.Hazard hazard;
            switch ((kind ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "sinkhole":
                    hazard = SinkholeHazard.Create(at, Quaternion.identity, scale, false);
                    break;
                case "cloud":
                    cloud = true;
                    hazard = AmnesticCloudHazard.Create(at, Quaternion.identity, scale, seconds > 0f ? seconds : 100000f, byte.MaxValue, null, false);
                    break;
                default:
                    hazard = TantrumHazard.Create(at, Quaternion.identity, scale, false);
                    break;
            }

            if (hazard == null || hazard.Base == null)
                return;

            hazard.Base.MaxDistance *= size;
            hazard.Base.MaxHeightDistance *= size;
            GameObject target = hazard.Base.gameObject;
            if (!hazard.IsNetworkSpawned)
                hazard.Spawn();
            context.Project.Own(target);

            if (!cloud && seconds > 0f)
                ZNextgen.Later(seconds, () =>
                {
                    if (target != null)
                        NetworkServer.Destroy(target);
                });
        }
    }
}
