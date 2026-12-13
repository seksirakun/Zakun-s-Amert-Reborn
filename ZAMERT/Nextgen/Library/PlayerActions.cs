using System.Collections.Generic;
using CustomPlayerEffects;
using InventorySystem.Disarming;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using UnityEngine;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Player)]
    public static class PlayerActions
    {
        internal const string BadgeColors = "default=Default=Varsayılan|pink=Pink=Pembe|red=Red=Kırmızı|brown=Brown=Kahverengi|silver=Silver=Gümüş|light_green=Light green=Açık yeşil|crimson=Crimson=Koyu kırmızı|cyan=Cyan=Camgöbeği|aqua=Aqua=Su mavisi|deep_pink=Deep pink=Koyu pembe|tomato=Tomato=Domates|yellow=Yellow=Sarı|magenta=Magenta=Eflatun|blue_green=Blue green=Mavi yeşil|orange=Orange=Turuncu|lime=Lime=Limon yeşili|green=Green=Yeşil|emerald=Emerald=Zümrüt|carmine=Carmine=Karmin|nickel=Nickel=Nikel|mint=Mint=Nane|army_green=Army green=Haki|pumpkin=Pumpkin=Balkabağı";

        [ZAction("player.heal", "Heal players", "Oyuncuları iyileştir",
            Sentence = "Heal {players} by {amount}", SentenceTr = "{players}: {amount} iyileştir",
            Help = "Never goes above the player's maximum health.", HelpTr = "Oyuncunun en yüksek canını geçmez.",
            Keywords = "health hp medkit can iyileşme")]
        public static void Heal(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Health", "Can", Min = 0)] float amount = 25f)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                player.Heal(Mathf.Clamp(amount, 0f, 100000f));
        }

        [ZAction("player.damage", "Hurt players", "Oyunculara hasar ver",
            Sentence = "Hurt {players} by {amount}", SentenceTr = "{players}: {amount} hasar ver",
            Help = "Without an attacker the reason is shown on the death screen. With an attacker the kill counts for them, and the server's friendly fire rules apply.",
            HelpTr = "Saldıran yoksa sebep ölüm ekranında görünür. Saldıran varsa ölüm onun sayılır ve sunucunun dost ateşi kuralları geçerlidir.",
            Keywords = "damage hit attack hasar vur")]
        public static void Damage(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Damage", "Hasar", Min = 0)] float amount = 10f,
            [ZParam("Reason", "Sebep", Help = "Shown on the death screen.", HelpTr = "Ölüm ekranında görünür.")] string reason = "",
            [ZParam("Attacker", "Saldıran", Optional = true)] Player attacker = null)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                ZPlayerTools.Hurt(player, amount, reason, attacker);
        }

        [ZAction("player.kill", "Kill players", "Oyuncuları öldür",
            Sentence = "Kill {players}", SentenceTr = "{players}: öldür",
            Help = "The reason is shown on the death screen.", HelpTr = "Sebep ölüm ekranında görünür.",
            Keywords = "die death öldür ölüm")]
        public static void Kill(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Reason", "Sebep")] string reason = "")
        {
            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (string.IsNullOrWhiteSpace(reason))
                    player.Kill();
                else
                    player.Kill(reason);
            }
        }

        [ZAction("player.sethealth", "Set health", "Canı ayarla",
            Sentence = "Set the health of {players} to {health}", SentenceTr = "{players}: canını {health} yap",
            Help = "To make someone tougher, give a new maximum as well. 0 as maximum keeps the current one. The health is at least 1, use Kill to kill.",
            HelpTr = "Birini daha dayanıklı yapmak için yeni bir en yüksek can da ver. En yüksek canda 0 şimdiki değeri korur. Can en az 1 olur, öldürmek için Öldür bloğunu kullan.",
            Keywords = "hp max maximum can")]
        public static void SetHealth(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Health", "Can", Min = 1)] float health = 100f,
            [ZParam("Maximum health", "En yüksek can", Min = 0)] float maximum = 0f)
        {
            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (maximum > 0f)
                    player.MaxHealth = Mathf.Clamp(maximum, 1f, 100000f);
                player.Health = Mathf.Clamp(health, 1f, player.MaxHealth);
            }
        }

        [ZAction("player.shield", "Give a shield", "Kalkan ver",
            Sentence = "Give {players} a shield of {amount}", SentenceTr = "{players}: {amount} kalkan ver",
            Help = "The shield takes damage before health does. With 0 loss per second it stays until it is used up.",
            HelpTr = "Kalkan, candan önce hasar alır. Saniyedeki kayıp 0 ise bitene kadar kalır.",
            Keywords = "ahp armor artificial zırh")]
        public static void Shield(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Shield", "Kalkan", Min = 0)] float amount = 50f,
            [ZParam("Loss per second", "Saniyedeki kayıp", Min = 0)] float lossPerSecond = 0f,
            [ZParam("Damage it absorbs (%)", "Emdiği hasar (%)", Min = 1, Max = 100)] float absorbs = 100f)
        {
            amount = Mathf.Clamp(amount, 0f, 10000f);
            foreach (Player player in ZPlayerTools.Living(players))
                player.CreateAhpProcess(amount, Mathf.Max(amount, player.MaxArtificialHealth), Mathf.Clamp(lossPerSecond, 0f, 1000f), Mathf.Clamp(absorbs, 1f, 100f) / 100f, 0f, false);
        }

        [ZAction("player.humeshield", "Set hume shield", "Hume kalkanını ayarla",
            Sentence = "Set the hume shield of {players} to {amount}", SentenceTr = "{players}: hume kalkanını {amount} yap",
            Help = "The hume shield protects SCPs. The maximum grows along when the amount is higher.",
            HelpTr = "Hume kalkanı SCP'leri korur. Miktar yüksekse en yüksek değer de büyür.",
            Keywords = "hs scp shield kalkan")]
        public static void HumeShield(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Hume shield", "Hume kalkanı", Min = 0)] float amount = 100f)
        {
            amount = Mathf.Clamp(amount, 0f, 10000f);
            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (player.MaxHumeShield < amount)
                    player.MaxHumeShield = amount;
                player.HumeShield = amount;
            }
        }

        [ZAction("player.setrole", "Change role", "Rolü değiştir",
            Sentence = "Make {players} a {role}", SentenceTr = "{players}: {role} yap",
            Help = "For a role you made yourself use 'Give a custom role'.", HelpTr = "Kendi yaptığın bir rol için 'Özel rol ver' bloğunu kullan.",
            Keywords = "class team spawn sınıf takım")]
        public static void SetRole(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Role", "Rol")] RoleTypeId role = RoleTypeId.ClassD,
            [ZParam("Go to the spawn point", "Doğma noktasına git")] bool toSpawn = true,
            [ZParam("Get the starting items", "Başlangıç eşyalarını al", Help = "When off, the player keeps what they already carry.", HelpTr = "Kapalıysa oyuncu zaten taşıdıklarını korur.")] bool items = true)
        {
            if (role == RoleTypeId.None)
                return;
            foreach (Player player in ZPlayerTools.Copy(players))
                if (!ZRoles.Assign(player, role.ToString(), toSpawn, items))
                    context.Report(ZText.Pick(ZText.F("'{0}' is not a role.", role), ZText.FTr("'{0}' bir rol değil.", role)));
        }

        [ZAction("player.setcustomrole", "Give a custom role", "Özel rol ver",
            Sentence = "Make {players} the role {role}", SentenceTr = "{players}: {role} rolü yap",
            Help = "Pick one of your own roles. A normal role such as ClassD works too.",
            HelpTr = "Kendi yaptığın bir rolü seç. ClassD gibi normal bir rol de olur.",
            Keywords = "class team sınıf takım")]
        public static void SetCustomRole(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Role", "Rol", Picker = "customrole")] string role)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                if (!ZRoles.Assign(player, role))
                    context.Report(ZText.Pick(ZText.F("There is no role called '{0}'.", role), ZText.FTr("'{0}' adında bir rol yok.", role)));
        }

        [ZAction("player.respawn", "Send to the spawn point", "Doğma noktasına gönder",
            Sentence = "Send {players} back to the spawn point of their role", SentenceTr = "{players}: rollerinin doğma noktasına geri gönder",
            Help = "Starts their role again, so health is full. Dead players are not brought back.",
            HelpTr = "Rolü baştan başlatır, yani can dolar. Ölü oyuncular geri getirilmez.",
            Keywords = "revive spawn doğ canlan")]
        public static void Respawn([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Living(players))
            {
                string custom = ZRoles.Custom?.IdOf(player);
                if (!string.IsNullOrEmpty(custom) && ZRoles.Assign(player, custom))
                    continue;
                player.SetRole(player.Role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
            }
        }

        [ZAction("player.teleport", "Teleport to a place", "Bir yere ışınla",
            Sentence = "Teleport {players} to {position}", SentenceTr = "{players}: {position} yerine ışınla",
            Help = "A place can also be a player, an object or a room. Nothing happens when the place does not exist, such as a dead player.",
            HelpTr = "Yer bir oyuncu, obje ya da oda da olabilir. Yer yoksa, örneğin ölü bir oyuncu ise, bir şey olmaz.",
            Keywords = "tp move position ışınlan taşı")]
        public static void Teleport(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Place", "Yer", Type = "vector")] object position,
            [ZParam("Stand on the floor", "Zeminde dursun", Help = "A place on a floor or just under it puts the player on the floor instead of into it.",
                HelpTr = "Zeminin üstünde ya da hemen altında bir yer, oyuncuyu zeminin içine değil üstüne koyar.")] bool stand = true)
        {
            if (!ZPlayerPlaces.TryPlace(context, position, out Vector3 at))
                return;

            foreach (Player player in ZPlayerTools.Living(players))
                player.Position = stand ? ZPlayerPlaces.Stand(player, at) : at;
        }

        [ZAction("player.teleportroom", "Teleport to a room", "Bir odaya ışınla",
            Sentence = "Teleport {players} to the room {room}", SentenceTr = "{players}: {room} odasına ışınla",
            Help = "If the room exists more than once, one of them is picked. Nothing happens when the map has no such room.",
            HelpTr = "Oda birden fazla varsa biri seçilir. Haritada böyle bir oda yoksa bir şey olmaz.",
            Keywords = "tp room oda ışınlan")]
        public static void TeleportRoom(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Room", "Oda")] RoomName room = RoomName.LczClassDSpawn)
        {
            Room found = ZPlaces.FindRoom(room.ToString());
            if (found == null)
            {
                context.Report(ZText.Pick(ZText.F("This map has no room called {0}.", room), ZText.FTr("Bu haritada {0} adında bir oda yok.", room)));
                return;
            }

            Vector3 spot = ZPlayerPlaces.SpotIn(found);
            foreach (Player player in ZPlayerTools.Living(players))
                player.Position = spot;
        }

        [ZAction("player.teleportzone", "Teleport to a random room of a zone", "Bir bölgenin rastgele odasına ışınla",
            Sentence = "Teleport {players} to a random room of {zone}", SentenceTr = "{players}: {zone} bölgesinde rastgele bir odaya ışınla",
            Help = "Every player gets a room of their own, picked by chance.", HelpTr = "Her oyuncu kendi rastgele odasına gider.",
            Keywords = "tp random zone oda rastgele")]
        public static void TeleportZone(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Zone", "Bölge")] FacilityZone zone = FacilityZone.LightContainment)
        {
            foreach (Player player in ZPlayerTools.Living(players))
            {
                Room found = ZPlaces.RandomRoom(zone);
                if (found == null)
                {
                    context.Report(ZText.Pick(ZText.F("This map has no rooms in {0}.", zone), ZText.FTr("Bu haritada {0} bölgesinde oda yok.", zone)));
                    return;
                }

                player.Position = ZPlayerPlaces.SpotIn(found);
            }
        }

        [ZAction("player.teleportpoint", "Teleport to a point", "Bir noktaya ışınla",
            Sentence = "Teleport {players} to the point {point}", SentenceTr = "{players}: {point} noktasına ışınla",
            Help = "The points are the ones you placed in Unity. They can also turn the player the way the point faces.",
            HelpTr = "Noktalar Unity'de yerleştirdiklerindir. Oyuncuyu noktanın baktığı yöne de çevirebilir.",
            Keywords = "tp marker spawn nokta ışınlan")]
        public static void TeleportPoint(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Point", "Nokta", Picker = "point")] string point,
            [ZParam("Turn the way it faces", "Baktığı yöne çevir")] bool turn = true)
        {
            if (!ZPlaces.TryPoint(context.Project, point, out Vector3 position, out Quaternion rotation))
            {
                context.Report(ZText.Pick(ZText.F("There is no point called '{0}'.", point), ZText.FTr("'{0}' adında bir nokta yok.", point)));
                return;
            }

            Vector3 ahead = rotation * Vector3.forward;
            foreach (Player player in ZPlayerTools.Living(players))
            {
                player.Position = ZPlayerPlaces.Stand(player, position);
                if (turn)
                    player.LookRotation = LookAngles(ahead);
            }
        }

        private static Vector2 LookAngles(Vector3 direction)
        {
            Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
            return new Vector2(-Mathf.DeltaAngle(0f, angles.x), angles.y);
        }

        [ZAction("player.swap", "Swap two players", "İki oyuncunun yerini değiştir",
            Sentence = "Swap the places of {first} and {second}", SentenceTr = "{first} ile {second} yer değiştirsin",
            Keywords = "switch exchange yer değiştir")]
        public static void Swap(
            [ZParam("First player", "Birinci oyuncu", Default = "player")] Player first,
            [ZParam("Second player", "İkinci oyuncu")] Player second)
        {
            if (first == null || second == null || first == second || !(first.RoleBase is IFpcRole) || !(second.RoleBase is IFpcRole))
                return;
            Vector3 place = first.Position;
            first.Position = second.Position;
            second.Position = place;
        }

        [ZAction("player.lookat", "Turn to look at a place", "Bir yere bakacak şekilde çevir",
            Sentence = "Turn {players} to look at {position}", SentenceTr = "{players}: {position} yerine bakacak şekilde çevir",
            Help = "The place can also be a player or an object.", HelpTr = "Yer bir oyuncu ya da obje de olabilir.",
            Keywords = "face rotate aim bak döndür")]
        public static void LookAt(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Place", "Yer", Type = "vector")] object position)
        {
            if (!ZPlayerPlaces.TryPlace(context, position, out Vector3 at))
                return;
            foreach (Player player in ZPlayerTools.Living(players))
            {
                Vector3 direction = at - (player.Camera != null ? player.Camera.position : player.Position);
                if (direction.sqrMagnitude >= 0.0001f)
                    player.LookRotation = LookAngles(direction);
            }
        }

        [ZAction("player.push", "Push players", "Oyuncuları it",
            Sentence = "Push {players} towards {direction} with {strength}", SentenceTr = "{players}: {direction} yönüne {strength} güçle it",
            Help = "The strength is in metres per second; 8 is a clear shove. Walls stop the push.",
            HelpTr = "Güç saniyedeki metredir; 8 belirgin bir itiştir. Duvarlar itişi durdurur.",
            Keywords = "knockback launch throw fırlat it")]
        public static void Push(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Direction", "Yön", Default = "player.LookDirection")] Vector3 direction,
            [ZParam("Strength", "Güç", Min = 0, Max = 100)] float strength = 8f)
        {
            if (!ZPlayerTools.IsUsable(direction) || direction.sqrMagnitude < 0.0001f)
                return;
            Vector3 velocity = direction.normalized * Mathf.Clamp(strength, 0f, 100f);
            foreach (Player player in ZPlayerTools.Living(players))
                ZPlayerTracker.StartPush(player, velocity);
        }

        [ZAction("player.jump", "Make players jump", "Oyuncuları zıplat",
            Sentence = "Make {players} jump", SentenceTr = "{players}: zıplat",
            Help = "0 as strength is a normal jump. Higher values jump higher.", HelpTr = "Güç 0 ise normal zıplama olur. Yüksek değerler daha yükseğe zıplatır.",
            Keywords = "hop leap zıpla")]
        public static void Jump(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Strength", "Güç", Min = 0, Max = 50)] float strength = 0f)
        {
            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (strength > 0f)
                    player.Jump(Mathf.Min(strength, 50f));
                else
                    player.Jump();
            }
        }

        [ZAction("player.size", "Change size", "Boyutu değiştir",
            Sentence = "Make {players} the size {size}", SentenceTr = "{players}: boyutunu {size} yap",
            Help = "1 is normal, 2 is twice as big. Width 0 keeps the width in step with the size. It stays until you change it again, also after respawning.",
            HelpTr = "1 normal, 2 iki kat büyük demektir. Genişlik 0 ise genişlik boyutla birlikte değişir. Yeniden değiştirene kadar, yeniden doğunca da sürer.",
            Keywords = "scale big small giant tiny büyük küçük")]
        public static void Size(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Size", "Boyut", Min = 0.1, Max = 10)] float size = 1f,
            [ZParam("Width", "Genişlik", Min = 0, Max = 10)] float width = 0f)
        {
            size = Mathf.Clamp(size, 0.1f, 10f);
            width = width > 0f ? Mathf.Clamp(width, 0.1f, 10f) : size;
            foreach (Player player in ZPlayerTools.Living(players))
                player.Scale = new Vector3(width, size, width);
        }

        [ZAction("player.gravity", "Change gravity", "Yerçekimini değiştir",
            Sentence = "Set the gravity of {players} to {multiplier}", SentenceTr = "{players}: yerçekimini {multiplier} yap",
            Help = "1 is normal, 0.3 floats, 0 does not pull at all and a negative number pulls upwards. It stays until you change it again, also after respawning.",
            HelpTr = "1 normal, 0.3 süzülme, 0 hiç çekmez, eksi bir sayı yukarı çeker. Yeniden değiştirene kadar, yeniden doğunca da sürer.",
            Keywords = "float fall low yerçekimi süzül")]
        public static void Gravity(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Strength", "Güç", Min = -10, Max = 10)] float multiplier = 1f)
        {
            Vector3 gravity = FpcGravityDefault * Mathf.Clamp(multiplier, -10f, 10f);
            foreach (Player player in ZPlayerTools.Living(players))
                player.Gravity = gravity;
        }

        private static Vector3 FpcGravityDefault => FpcGravityController.DefaultGravity;

        [ZAction("player.freeze", "Freeze players", "Oyuncuları dondur",
            Sentence = "Freeze {players} for {seconds} seconds", SentenceTr = "{players}: {seconds} saniye dondur",
            Help = "They cannot walk, but can still look around. 0 seconds keeps them frozen until you unfreeze them.",
            HelpTr = "Yürüyemezler ama etrafa bakabilirler. 0 saniye, sen çözene kadar dondurur.",
            Keywords = "stop hold immobilize dur çözme")]
        public static void Freeze(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 5f)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                player.EnableEffect<Ensnared>(1, Mathf.Clamp(seconds, 0f, 100000f));
        }

        [ZAction("player.unfreeze", "Unfreeze players", "Oyuncuların dondurmasını çöz",
            Sentence = "Unfreeze {players}", SentenceTr = "{players}: dondurmasını çöz")]
        public static void Unfreeze([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.DisableEffect<Ensnared>();
        }

        [ZAction("player.godmode", "Turn god mode on or off", "Ölümsüzlük modunu aç ya da kapat",
            Sentence = "Set god mode of {players} to {on}", SentenceTr = "{players}: ölümsüzlük modunu {on} yap",
            Help = "In god mode nothing can hurt the player.", HelpTr = "Ölümsüzlük modunda oyuncuya hiçbir şey zarar veremez.",
            Keywords = "invincible immortal ölümsüz")]
        public static void GodMode(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("On", "Açık")] bool on = true)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.IsGodModeEnabled = on;
        }

        [ZAction("player.noclip", "Turn noclip on or off", "Duvarlardan geçmeyi aç ya da kapat",
            Sentence = "Set noclip of {players} to {on}", SentenceTr = "{players}: duvardan geçmesini {on} yap",
            Help = "While it is on the player flies and goes through walls, from that moment until you turn it off or their role changes.",
            HelpTr = "Açıkken oyuncu uçar ve duvarlardan geçer; o andan sen kapatana ya da rolü değişene kadar.",
            Keywords = "fly ghost wall uç duvar")]
        public static void Noclip(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("On", "Açık")] bool on = true)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.IsNoclipEnabled = on;
        }

        [ZAction("player.bypass", "Turn bypass on or off", "Bypass modunu aç ya da kapat",
            Sentence = "Set bypass of {players} to {on}", SentenceTr = "{players}: bypass modunu {on} yap",
            Help = "In bypass mode every door opens for the player.", HelpTr = "Bypass modunda her kapı oyuncu için açılır.",
            Keywords = "doors keycard kapı kart")]
        public static void Bypass(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("On", "Açık")] bool on = true)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.IsBypassEnabled = on;
        }

        [ZAction("player.handcuff", "Handcuff players", "Oyuncuları kelepçele",
            Sentence = "Handcuff {players}", SentenceTr = "{players}: kelepçele",
            Help = "A handcuffed player cannot use items; SCPs cannot be handcuffed. With an enemy as 'Cuffed by' it is a real handcuffing: the items drop, escaping counts for that side, and the cuffs fall off when they are over 90 metres apart.",
            HelpTr = "Kelepçeli oyuncu eşya kullanamaz; SCP'ler kelepçelenemez. 'Kelepçeleyen' olarak bir düşman verirsen gerçek bir kelepçeleme olur: eşyalar düşer, kaçış o tarafa sayılır ve aralarında 90 metreden fazla olursa kelepçe açılır.",
            Keywords = "cuff disarm arrest kelepçe")]
        public static void Handcuff(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Cuffed by", "Kelepçeleyen", Optional = true)] Player by = null,
            [ZParam("Drop their items", "Eşyalarını bıraktır")] bool dropItems = false)
        {
            foreach (Player player in ZPlayerTools.Living(players))
            {
                if (player == by || player.IsSCP)
                    continue;
                if (dropItems)
                    player.DropEverything();

                if (ZPlayerTools.CanBlame(by) && by.ReferenceHub.ValidateDisarmament(player.ReferenceHub) && (by.Position - player.Position).sqrMagnitude <= 8100f)
                    player.DisarmedBy = by;
                else
                    player.IsDisarmed = true;
            }
        }

        [ZAction("player.uncuff", "Free handcuffed players", "Kelepçeli oyuncuları serbest bırak",
            Sentence = "Free {players} from handcuffs", SentenceTr = "{players}: kelepçesini aç",
            Keywords = "release uncuff kelepçe aç")]
        public static void Uncuff([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                if (player.IsDisarmed)
                    player.IsDisarmed = false;
        }

        [ZAction("player.nickname", "Change the shown name", "Görünen adı değiştir",
            Sentence = "Show {players} as {name}", SentenceTr = "{players}: {name} adıyla göster",
            Help = "Everyone sees this name above the player. Leave it empty to show the real name again.",
            HelpTr = "Herkes bu adı oyuncunun üstünde görür. Gerçek adı tekrar göstermek için boş bırak.",
            Keywords = "name display nick ad isim")]
        public static void Nickname(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Name", "Ad")] string name = "")
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.DisplayName = string.IsNullOrWhiteSpace(name) ? null : name;
        }

        [ZAction("player.info", "Show a text under the name", "Adın altında bir yazı göster",
            Sentence = "Show {text} under the name of {players}", SentenceTr = "{players}: adının altında {text} yazısını göster",
            Help = "Everyone who looks at the player sees it. Leave it empty to remove it. Some formatting tags are not allowed by the game.",
            HelpTr = "Oyuncuya bakan herkes görür. Kaldırmak için boş bırak. Oyun bazı biçim etiketlerine izin vermez.",
            Keywords = "custom info title rank unvan yazı")]
        public static void Info(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı")] string text = "")
        {
            text = text ?? string.Empty;
            if (text.Length > 0 && !Player.ValidateCustomInfo(text, out string reason))
            {
                context.Report(ZText.Pick("The game does not accept this text: ", "Oyun bu yazıyı kabul etmiyor: ") + reason);
                return;
            }

            foreach (Player player in ZPlayerTools.Copy(players))
            {
                player.CustomInfo = text;
                player.InfoArea |= PlayerInfoArea.CustomInfo;
            }
        }

        [ZAction("player.badge", "Change the badge", "Rozeti değiştir",
            Sentence = "Give {players} the badge {text} in {color}", SentenceTr = "{players}: {color} renginde {text} rozetini ver",
            Help = "The badge is the coloured text next to the name in the player list. The game does not allow < > [ ] in it; they become round brackets. Leave the text empty to give them their own badge back.",
            HelpTr = "Rozet, oyuncu listesinde adın yanındaki renkli yazıdır. Oyun içinde < > [ ] kullanılmasına izin vermez; bunlar normal parantez olur. Kendi rozetlerini geri vermek için yazıyı boş bırak.",
            Keywords = "tag rank group etiket rütbe")]
        public static void Badge(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Text", "Yazı")] string text = "",
            [ZParam("Colour", "Renk", Choices = BadgeColors)] string color = "default")
        {
            text = (text ?? string.Empty).Replace('<', '(').Replace('>', ')').Replace('[', '(').Replace(']', ')').Replace("\\u003c", string.Empty).Replace("\\u003e", string.Empty);
            foreach (Player player in ZPlayerTools.Copy(players))
            {
                ServerRoles roles = player.ReferenceHub.serverRoles;
                roles.SetColor(string.IsNullOrWhiteSpace(text) ? "default" : string.IsNullOrWhiteSpace(color) ? "default" : color.Trim());
                roles.SetText(string.IsNullOrWhiteSpace(text) ? string.Empty : text);
                if (string.IsNullOrWhiteSpace(text))
                    roles.RefreshPermissions();
            }
        }

        [ZAction("player.stamina", "Set stamina", "Dayanıklılığı ayarla",
            Sentence = "Set the stamina of {players} to {percent} percent", SentenceTr = "{players}: dayanıklılığını yüzde {percent} yap",
            Help = "100 is full, 0 is empty and the player cannot sprint.", HelpTr = "100 dolu, 0 boş demektir ve oyuncu koşamaz.",
            Keywords = "sprint run energy koş enerji")]
        public static void Stamina(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Percent", "Yüzde", Min = 0, Max = 100)] float percent = 100f)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                player.StaminaRemaining = Mathf.Clamp(percent, 0f, 100f) / 100f;
        }

        [ZAction("player.speed", "Change walking speed", "Yürüme hızını değiştir",
            Sentence = "Set the walking speed of {players} to {percent} percent", SentenceTr = "{players}: yürüme hızını yüzde {percent} yap",
            Help = "100 is normal, 150 is one and a half times as fast, 50 is half as fast, 0 stops them. 0 seconds keeps it until they die. It replaces earlier speed changes of this block.",
            HelpTr = "100 normal, 150 bir buçuk kat hızlı, 50 yarı hız, 0 durdurur. 0 saniye, ölene kadar sürer. Bu bloğun önceki hız değişikliklerinin yerini alır.",
            Keywords = "fast slow run sprint hız yavaş hızlı")]
        public static void Speed(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Percent", "Yüzde", Min = 0, Max = 355)] float percent = 100f,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f)
        {
            int change = Mathf.RoundToInt(Mathf.Clamp(percent, 0f, 355f)) - 100;
            seconds = Mathf.Clamp(seconds, 0f, 100000f);
            foreach (Player player in ZPlayerTools.Living(players))
            {
                player.DisableEffect<MovementBoost>();
                player.DisableEffect<Slowness>();
                if (change > 0)
                    player.EnableEffect<MovementBoost>((byte)change, seconds);
                else if (change < 0)
                    player.EnableEffect<Slowness>((byte)-change, seconds);
            }
        }

        [ZAction("player.invisible", "Make players invisible", "Oyuncuları görünmez yap",
            Sentence = "Make {players} invisible for {seconds} seconds", SentenceTr = "{players}: {seconds} saniye görünmez yap",
            Help = "Other players cannot see them. 0 seconds keeps it until you make them visible again.",
            HelpTr = "Diğer oyuncular onları göremez. 0 saniye, tekrar görünür yapana kadar sürer.",
            Keywords = "hide vanish ghost 268 gizle")]
        public static void Invisible(
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 10f)
        {
            foreach (Player player in ZPlayerTools.Living(players))
                player.EnableEffect<Invisible>(1, Mathf.Clamp(seconds, 0f, 100000f));
        }

        [ZAction("player.visible", "Make players visible again", "Oyuncuları tekrar görünür yap",
            Sentence = "Make {players} visible again", SentenceTr = "{players}: tekrar görünür yap")]
        public static void Visible([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                player.DisableEffect<Invisible>();
        }

        [ZAction("player.disguise", "Disguise as another role", "Başka bir rol gibi göster",
            Sentence = "Show {players} to the others as {role}", SentenceTr = "{players}: diğerlerine {role} olarak göster",
            Help = "The others see the model of that role. The player keeps the real role and sees themselves normally. 0 seconds keeps it until you undo it, they die or get a new role, the round ends or this project stops.",
            HelpTr = "Diğerleri o rolün modelini görür. Oyuncu gerçek rolünde kalır ve kendini normal görür. 0 saniye; sen geri alana, oyuncu ölene ya da yeni bir rol alana, raunt bitene veya bu proje durana kadar sürer.",
            Keywords = "fake spy costume role kılık rol")]
        public static void Disguise(
            ZContext context,
            [ZParam("Players", "Oyuncular", Default = "player")] List<Player> players,
            [ZParam("Looks like", "Görünüşü")] RoleTypeId role = RoleTypeId.ClassD,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f)
        {
            if (role == RoleTypeId.None || !PlayerRoleLoader.TryGetRoleTemplate(role, out PlayerRoleBase template) || !(template is FpcStandardRoleBase) || template.Team == Team.Dead)
            {
                if (role != RoleTypeId.None)
                    context.Report(ZText.Pick(ZText.F("{0} is a role nobody can look like.", role), ZText.FTr("{0} kimsenin benzeyemeyeceği bir rol.", role)));
                return;
            }

            foreach (Player player in ZPlayerTools.Living(players))
                ZPlayerTracker.SetDisguise(context.Project, player, role, Mathf.Clamp(seconds, 0f, 100000f));
        }

        [ZAction("player.undisguise", "End a disguise", "Kılığı kaldır",
            Sentence = "Show {players} as themselves again", SentenceTr = "{players}: tekrar gerçek halleriyle göster")]
        public static void Undisguise([ZParam("Players", "Oyuncular", Default = "player")] List<Player> players)
        {
            foreach (Player player in ZPlayerTools.Copy(players))
                ZPlayerTracker.ClearDisguise(player);
        }
    }
}
