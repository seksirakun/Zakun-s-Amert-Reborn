using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Features.Permissions;
using LabApi.Features.Wrappers;
using MapGeneration;
using PlayerRoles;
using PlayerRoles.FirstPersonControl;
using UnityEngine;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Player)]
    public static class PlayerFunctions
    {
        private static List<Player> Filter(System.Func<Player, bool> test) => ZPlayers.All().Where(test).ToList();

        private static bool HasBody(Player player) => player != null && !player.IsDestroyed && player.RoleBase is IFpcRole;

        [ZGlobal("everyone", "All players on the server. NPCs and the server itself are not in it.", "Sunucudaki bütün oyuncular. NPC'ler ve sunucunun kendisi dahil değildir.")]
        public static List<Player> Everyone() => ZPlayers.All();

        [ZGlobal("alive", "All players who are alive, including SCPs and Tutorials.", "Hayatta olan bütün oyuncular; SCP'ler ve Tutorial'lar dahil.")]
        public static List<Player> Alive() => Filter(x => x.IsAlive);

        [ZGlobal("spectators", "All players who are dead and watching.", "Ölmüş ve izleyici olan bütün oyuncular.")]
        public static List<Player> Spectators() => Filter(x => x.Role == RoleTypeId.Spectator);

        [ZGlobal("humans", "All living humans: Class-D, scientists, guards, MTF, Chaos and Tutorials. SCPs are not humans.", "Hayatta olan bütün insanlar: D sınıfı, bilim insanı, muhafız, MTF, Chaos ve Tutorial. SCP'ler insan sayılmaz.")]
        public static List<Player> Humans() => Filter(x => x.IsHuman);

        [ZGlobal("scps", "All players who are an SCP.", "SCP olan bütün oyuncular.")]
        public static List<Player> Scps() => Filter(x => x.IsSCP);

        [ZGlobal("classD", "All Class-D players.", "Bütün D sınıfı oyuncuları.")]
        public static List<Player> ClassD() => Filter(x => x.Role == RoleTypeId.ClassD);

        [ZGlobal("scientists", "All scientists.", "Bütün bilim insanları.")]
        public static List<Player> Scientists() => Filter(x => x.Role == RoleTypeId.Scientist);

        [ZGlobal("guards", "All facility guards.", "Bütün tesis muhafızları.")]
        public static List<Player> Guards() => Filter(x => x.Role == RoleTypeId.FacilityGuard);

        [ZGlobal("mtf", "All Foundation forces (Nine-Tailed Fox), without the facility guards.", "Bütün Vakıf kuvvetleri (Nine-Tailed Fox); tesis muhafızları dahil değildir.")]
        public static List<Player> Mtf() => Filter(x => x.Team == Team.FoundationForces && x.Role != RoleTypeId.FacilityGuard);

        [ZGlobal("chaos", "All Chaos Insurgency players.", "Bütün Chaos Insurgency oyuncuları.")]
        public static List<Player> Chaos() => Filter(x => x.Team == Team.ChaosInsurgency);

        [ZGlobal("tutorials", "All players with the Tutorial role.", "Tutorial rolündeki bütün oyuncular.")]
        public static List<Player> Tutorials() => Filter(x => x.Role == RoleTypeId.Tutorial);

        [ZGlobal("playerCount", "How many players are on the server. NPCs are not counted.", "Sunucuda kaç oyuncu var. NPC'ler sayılmaz.")]
        public static int PlayerCount() => ZPlayers.All().Count;

        [ZFunction("Players with a role: playersWithRole(\"ClassD\") or the id of a custom role.", "Belirli roldeki oyuncular: playersWithRole(\"ClassD\") ya da özel bir rolün adı.")]
        public static List<Player> PlayersWithRole(string roleName)
        {
            return string.IsNullOrWhiteSpace(roleName) ? new List<Player>() : Filter(x => ZNames.Same(ZRoles.NameOf(x), roleName.Trim()));
        }

        [ZFunction("Players in a team: playersInTeam(Team.SCPs).", "Bir takımdaki oyuncular: playersInTeam(Team.SCPs).")]
        public static List<Player> PlayersInTeam(Team team) => Filter(x => x.Team == team);

        [ZFunction("Players who are in a room.", "Bir odadaki oyuncular.")]
        public static List<Player> PlayersInRoom(Room room)
        {
            return room == null || room.IsDestroyed ? new List<Player>() : Filter(x => x.IsAlive && x.Room == room);
        }

        [ZFunction("Players who are in a zone of the facility.", "Tesisin bir bölgesindeki oyuncular.")]
        public static List<Player> PlayersInZone(FacilityZone zone) => Filter(x => x.IsAlive && x.Zone == zone);

        [ZFunction("Living players closer than the given number of metres to a place.", "Bir yere verilen metreden daha yakın olan hayattaki oyuncular.")]
        public static List<Player> PlayersNear(Vector3 position, double metres)
        {
            float squared = (float)(metres * metres);
            return metres < 0d ? new List<Player>() : Filter(x => HasBody(x) && (x.Position - position).sqrMagnitude <= squared);
        }

        [ZFunction("The living player closest to a place, or nobody. Give a list as the second value to look only among those.", "Bir yere en yakın hayattaki oyuncu, yoksa hiç kimse. İkinci değer olarak bir liste verirsen sadece onların arasında arar.")]
        public static Player NearestPlayer(Vector3 position, object among = null)
        {
            IEnumerable<Player> candidates = among == null ? ZPlayers.All() : ZValues.ToPlayers(among);
            return candidates.Where(HasBody).OrderBy(x => (x.Position - position).sqrMagnitude).FirstOrDefault();
        }

        [ZFunction("Finds a player by id, user id or name. A unique beginning of the name is enough. Nobody when it is not clear.", "Bir oyuncuyu id, kullanıcı id'si ya da adıyla bulur. Adın başı yeterli. Belli değilse hiç kimse.")]
        public static Player FindPlayer(string text) => ZValues.FindPlayer(text);

        [ZMember("Yes when the player is closer than the given number of metres to a place. No for dead players.", "Oyuncu bir yere verilen metreden daha yakınsa evet. Ölü oyuncular için hayır.")]
        public static bool IsNear(Player player, Vector3 position, float metres)
        {
            return HasBody(player) && (player.Position - position).sqrMagnitude <= metres * metres;
        }

        [ZMember("Distance in metres between the player and a place. Nothing for dead players.", "Oyuncu ile bir yer arasındaki uzaklık, metre olarak. Ölü oyuncular için boş.")]
        public static float? DistanceTo(Player player, Vector3 position) => HasBody(player) ? Vector3.Distance(player.Position, position) : (float?)null;

        [ZMember("Where the player is looking: the first solid thing in the way, or a point far ahead. Nothing for dead players.", "Oyuncunun baktığı yer: yoldaki ilk katı şey ya da çok uzaktaki bir nokta. Ölü oyuncular için boş.")]
        public static Vector3? LookPoint(Player player)
        {
            if (!HasBody(player) || player.Camera == null)
                return null;
            return ZPlayerTools.Look(player, 100f, out RaycastHit hit) ? hit.point : player.Camera.position + player.Camera.forward * 100f;
        }

        [ZMember("The map object the player is looking at, or nothing. Needs to be solid.", "Oyuncunun baktığı obje, yoksa hiçbir şey. Objenin katı olması gerekir.")]
        public static ZObject LookTarget(Player player)
        {
            if (!ZPlayerTools.Look(player, 100f, out RaycastHit hit))
                return null;
            ReferenceHub hub = hit.collider.GetComponentInParent<ReferenceHub>();
            Player other = hub != null ? Player.Get(hub) : null;
            return ZObject.Of(other != null && !other.IsDestroyed ? other.GameObject : hit.collider.gameObject);
        }

        [ZMember("Yes when the player looks straight at the object, as near as the given metres. 0 metres means any distance.", "Oyuncu objeye doğrudan bakıyorsa, verilen metre kadar yakınsa evet. 0 metre her mesafe demektir.")]
        public static bool IsLookingAt(Player player, ZObject target, float metres = 0f)
        {
            if (target == null || !target.Exists || !ZPlayerTools.Look(player, metres > 0f ? metres : 100f, out RaycastHit hit))
                return false;
            return hit.collider.transform.IsChildOf(target.Transform);
        }

        [ZMember("The direction the player looks in, as an arrow one metre long.", "Oyuncunun baktığı yön, bir metrelik ok olarak.")]
        public static Vector3 LookDirection(Player player) => player == null || player.IsDestroyed || player.Camera == null ? Vector3.forward : player.Camera.forward;

        [ZMember("The place of the player's eyes. Nothing for dead players.", "Oyuncunun gözlerinin olduğu yer. Ölü oyuncular için boş.")]
        public static Vector3? EyePosition(Player player) => HasBody(player) && player.Camera != null ? player.Camera.position : (Vector3?)null;

        [ZMember("Yes while the player is walking or running, not just looking around.", "Oyuncu yürüyor ya da koşuyorsa evet; sadece etrafa bakmak sayılmaz.")]
        public static bool IsMoving(Player player)
        {
            if (!HasBody(player))
                return false;
            Vector3 velocity = player.Velocity;
            return velocity.x * velocity.x + velocity.z * velocity.z > 0.25f;
        }

        [ZMember("Yes while the player is running fast (sprinting).", "Oyuncu koşuyorsa evet.")]
        public static bool IsSprinting(Player player) => IsMoving(player) && ((IFpcRole)player.RoleBase).FpcModule.CurrentMovementState == PlayerMovementState.Sprinting;

        [ZMember("Yes while the player sneaks: walking slowly and quietly with the sneak key.", "Oyuncu sessiz yürüme tuşuyla yavaş ve sessiz yürürken evet.")]
        public static bool IsSneaking(Player player) => HasBody(player) && ((IFpcRole)player.RoleBase).FpcModule.CurrentMovementState == PlayerMovementState.Sneaking;

        [ZMember("Yes when the player has the item. A name is an item type or the id of a custom item.", "Oyuncuda eşya varsa evet. İsim bir eşya türü ya da özel eşyanın adıdır.")]
        public static bool HasItem(Player player, string name) => CountItems(player, name) > 0;

        [ZMember("How many of the item the player has. For ammo names it is the number of bullets.", "Oyuncuda eşyadan kaç tane var. Cephane adlarında mermi sayısıdır.")]
        public static int CountItems(Player player, string name)
        {
            if (player == null || player.IsDestroyed || string.IsNullOrWhiteSpace(name))
                return 0;
            if (ZItems.TryType(name.Trim(), out ItemType type) && ZItems.IsAmmo(type) && !(ZItems.Custom?.Knows(name.Trim()) ?? false))
                return player.GetAmmo(type);
            return player.Items.Count(x => ZItems.Matches(x, name));
        }

        [ZMember("Yes when the player holds the item in the hand right now.", "Oyuncu eşyayı şu an elinde tutuyorsa evet.")]
        public static bool Holds(Player player, string name)
        {
            return player != null && !player.IsDestroyed && player.CurrentItem != null && ZItems.Matches(player.CurrentItem, name);
        }

        [ZMember("The name of the item in the hand, or nothing when the hand is empty.", "Eldeki eşyanın adı, el boşsa boş.")]
        public static string HeldItemName(Player player) => player == null || player.IsDestroyed || player.CurrentItem == null ? string.Empty : ZItems.NameOf(player.CurrentItem);

        [ZMember("How many bullets of this ammo the player carries.", "Oyuncunun bu cephaneden kaç mermisi var.")]
        public static int AmmoOf(Player player, ItemType type) => player == null || player.IsDestroyed ? 0 : player.GetAmmo(type);

        [ZMember("Yes when the player has this status effect right now.", "Oyuncuda bu etki şu an varsa evet.")]
        public static bool HasEffect(Player player, string name) => EffectIntensity(player, name) > 0;

        [ZMember("How strong the status effect is, 0 when the player does not have it.", "Etkinin gücü, oyuncuda yoksa 0.")]
        public static int EffectIntensity(Player player, string name)
        {
            StatusEffectBase effect = ZPlayerTools.FindEffect(player, name);
            return effect != null && effect.IsEnabled ? effect.Intensity : 0;
        }

        [ZMember("Yes while the player is frozen in place.", "Oyuncu olduğu yerde dondurulmuşsa evet.")]
        public static bool IsFrozen(Player player) => EffectIntensity(player, "Ensnared") > 0;

        [ZMember("The role as text: the role type (ClassD) or the id of the custom role.", "Rol, yazı olarak: rol türü (ClassD) ya da özel rolün adı.")]
        public static string RoleName(Player player) => ZRoles.NameOf(player);

        [ZMember("Yes when this is an NPC made by a map and not a real player.", "Gerçek oyuncu değil de bir harita tarafından yapılmış NPC ise evet.")]
        public static bool IsNpc(Player player) => ZPlayers.IsNpc(player);

        [ZMember("Yes when the player has this permission, for example from the server's permission plugin.", "Oyuncuda bu yetki varsa evet; örneğin sunucunun yetki eklentisinden.")]
        public static bool HasPermission(Player player, string permission)
        {
            return player != null && !player.IsDestroyed && !string.IsNullOrWhiteSpace(permission) && PermissionsManager.HasPermission(player, permission.Trim());
        }

        [ZMember("Seconds since the player got the current role. 0 for dead players.", "Oyuncunun şu anki rolü aldığından beri geçen saniye. Ölüler için 0.")]
        public static float SecondsAlive(Player player) => player == null || player.IsDestroyed || !player.IsAlive ? 0f : player.RoleBase.ActiveTime;

        [ZMember("How many players the player killed in this round.", "Oyuncunun bu raunt kaç oyuncu öldürdüğü.")]
        public static int Kills(Player player) => ZPlayerTracker.KillsOf(player);

        [ZMember("Health in percent of the maximum, 0 to 100.", "Canın en yüksek cana oranı, yüzde olarak 0-100.")]
        public static float HealthPercent(Player player)
        {
            return player == null || player.IsDestroyed || player.MaxHealth <= 0f ? 0f : Mathf.Clamp(player.Health / player.MaxHealth * 100f, 0f, 100f);
        }
    }
}
