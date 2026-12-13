using System.Collections.Generic;
using System.Linq;
using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Enums;
using LabApi.Features.Wrappers;
using MapGeneration;
using UnityEngine;
using ElevatorGroup = Interactables.Interobjects.ElevatorGroup;

namespace ZamertNext.Library
{
    [ZLibrary(ZCategories.Door)]
    public static class DoorActions
    {
        private const string DoorsHelp = "Use doorsIn(room), doorsInZone(zone), doorNamed(name), nearestDoor(position) or allDoors to choose them.";
        private const string DoorsHelpTr = "Seçmek için doorsIn(oda), doorsInZone(bölge), doorNamed(isim), nearestDoor(konum) ya da allDoors kullan.";
        private const string MoveHelp = DoorsHelp + " Elevator doors open and close with their elevator, so this leaves them alone.";
        private const string MoveHelpTr = DoorsHelpTr + " Asansör kapıları asansörleriyle birlikte açılıp kapanır, bu blok onlara dokunmaz.";

        [ZFunction("The doors of a room.", "Bir odanın kapıları.")]
        public static List<Door> DoorsIn(Room room) => room == null || room.IsDestroyed ? new List<Door>() : FacilityTools.Alive(room.Doors);

        [ZFunction("The doors of a whole zone, for example doorsInZone(HeavyContainment).", "Bir bölgenin bütün kapıları, örneğin doorsInZone(HeavyContainment).")]
        public static List<Door> DoorsInZone(FacilityZone zone) => FacilityTools.Alive(Door.List.ToArray()).Where(x => x.Zone == zone).ToList();

        [ZFunction("The door with a known name, for example doorNamed(Hcz096). Empty when this map has none.", "Adı bilinen kapı, örneğin doorNamed(Hcz096). Bu haritada yoksa boş.")]
        public static Door DoorNamed(DoorName name) => name == DoorName.None ? null : FacilityTools.Alive(Door.List.ToArray()).FirstOrDefault(x => x.DoorName == name);

        [ZFunction("The door nearest to a position. The second number limits the distance in metres, 0 means any distance.", "Bir konuma en yakın kapı. İkinci sayı metre olarak uzaklık sınırıdır, 0 sınır yok demek.")]
        public static Door NearestDoor(Vector3 position, float metres = 0f)
        {
            Door nearest = null;
            float best = metres > 0f ? metres * metres : float.MaxValue;
            foreach (Door door in FacilityTools.Alive(Door.List.ToArray()))
            {
                float distance = (door.Position - position).sqrMagnitude;
                if (distance > best)
                    continue;
                best = distance;
                nearest = door;
            }

            return nearest;
        }

        [ZGlobal("allDoors", "Every door of the facility.", "Tesisteki bütün kapılar.")]
        public static List<Door> AllDoors() => FacilityTools.Alive(Door.List.ToArray());

        [ZAction("door.open", "Open doors", "Kapıları aç",
            Sentence = "Open {doors}", SentenceTr = "{doors}: aç",
            Help = MoveHelp, HelpTr = MoveHelpTr, Keywords = "door open kapı aç")]
        public static void Open(ZContext context, [ZParam("Doors", "Kapılar")] List<Door> doors)
        {
            foreach (Door door in Movable(context, doors))
                door.IsOpened = true;
        }

        [ZAction("door.close", "Close doors", "Kapıları kapat",
            Sentence = "Close {doors}", SentenceTr = "{doors}: kapat",
            Help = MoveHelp, HelpTr = MoveHelpTr, Keywords = "door close shut kapı kapat")]
        public static void Close(ZContext context, [ZParam("Doors", "Kapılar")] List<Door> doors)
        {
            foreach (Door door in Movable(context, doors))
                door.IsOpened = false;
        }

        [ZAction("door.toggle", "Switch doors", "Kapıların durumunu değiştir",
            Sentence = "Open {doors} if they are closed, close them if they are open", SentenceTr = "{doors} kapalıysa aç, açıksa kapat",
            Help = MoveHelp, HelpTr = MoveHelpTr, Keywords = "door toggle flip kapı")]
        public static void Toggle(ZContext context, [ZParam("Doors", "Kapılar")] List<Door> doors)
        {
            foreach (Door door in Movable(context, doors))
                door.IsOpened = !door.IsOpened;
        }

        [ZAction("door.lock", "Lock doors", "Kapıları kilitle",
            Sentence = "Lock {doors} for {seconds} seconds", SentenceTr = "{doors}: {seconds} saniye kilitle",
            Help = "Nobody can open or close a locked door: not with a keycard, not as SCP-079, not with a release lever. Seconds 0 keeps them locked until you unlock them. Locks of the game and of other scripts stay as they are.",
            HelpTr = "Kilitli kapıyı kimse açıp kapatamaz: kartla, SCP-079 ile ya da acil açma koluyla da olmaz. Saniye 0 olursa sen açana kadar kilitli kalır. Oyunun ve diğer scriptlerin kilitlerine dokunulmaz.",
            Keywords = "door lock kapı kilit")]
        public static void Lock(ZContext context,
            [ZParam("Doors", "Kapılar")] List<Door> doors,
            [ZParam("Seconds", "Saniye", Min = 0, Help = "0 means until they are unlocked.", HelpTr = "0, kilit açılana kadar demek.")] float seconds = 0f,
            [ZParam("Position", "Konum", Choices = "asis=As they are=Olduğu gibi|open=Open them=Aç|closed=Close them=Kapat")] string position = "asis")
        {
            List<Door> list = FacilityTools.Alive(doors);
            int[] claims = new int[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                if (!IsElevatorDoor(list[i]) && ZNames.Same(position, "open"))
                    list[i].IsOpened = true;
                else if (!IsElevatorDoor(list[i]) && ZNames.Same(position, "closed"))
                    list[i].IsOpened = false;
                list[i].Lock(FacilityTools.OwnLock, true);
                claims[i] = FacilityTools.Claim(list[i]);
            }

            if (seconds > 0f && list.Count > 0)
                FacilityTools.After(context, seconds, () => Release(list, claims));
        }

        [ZAction("door.unlock", "Unlock doors", "Kapıların kilidini aç",
            Sentence = "Unlock {doors}", SentenceTr = "{doors}: kilidini aç",
            Help = "Removes the lock made by 'Lock doors'. Turn on 'Every lock' to also remove locks of the game and of other scripts.",
            HelpTr = "'Kapıları kilitle' ile konan kilidi kaldırır. Oyunun ve diğer scriptlerin kilitlerini de kaldırmak için 'Her kilidi' aç.",
            Keywords = "door unlock kapı kilit aç")]
        public static void Unlock([ZParam("Doors", "Kapılar")] List<Door> doors,
            [ZParam("Every lock", "Her kilidi")] bool everyLock = false)
        {
            foreach (Door door in FacilityTools.Alive(doors))
            {
                FacilityTools.Claim(door);
                door.Lock(FacilityTools.OwnLock, false);
                if (everyLock)
                    door.Lock(door.LockReason, false);
            }
        }

        [ZAction("door.break", "Break doors", "Kapıları kır",
            Sentence = "Break {doors}", SentenceTr = "{doors}: kır",
            Help = "Only doors that can be broken in the game break, such as the normal ones and checkpoints. Others stay as they are.",
            HelpTr = "Sadece oyunda kırılabilen kapılar kırılır, normal kapılar ve kontrol noktaları gibi. Diğerlerine dokunulmaz.",
            Keywords = "door break destroy kapı kır")]
        public static void Break([ZParam("Doors", "Kapılar")] List<Door> doors)
        {
            foreach (Door door in FacilityTools.Alive(doors))
                if (door.Base is IDamageableDoor damageable)
                    damageable.ServerDamage(float.MaxValue, DoorDamageType.ServerCommand);
        }

        [ZAction("door.repair", "Repair doors", "Kapıları onar",
            Sentence = "Repair {doors}", SentenceTr = "{doors}: onar",
            Help = "Broken doors work again.", HelpTr = "Kırık kapılar yeniden çalışır.",
            Keywords = "door repair fix kapı onar")]
        public static void Repair([ZParam("Doors", "Kapılar")] List<Door> doors)
        {
            foreach (Door door in FacilityTools.Alive(doors))
                if (door.Base is IDamageableDoor damageable)
                    damageable.ServerRepair();
        }

        [ZAction("door.keycard", "Change the keycard a door needs", "Kapının istediği kartı değiştir",
            Sentence = "Doors {doors} need {permissions}", SentenceTr = "{doors}: {permissions} istesin",
            Help = "Choose none to make the doors open for everybody. Choosing several means a card with any of them works.",
            HelpTr = "Hiçbiri seçilirse kapı herkese açılır. Birkaçını seçersen onlardan birine sahip kart yeter.",
            Keywords = "door keycard permission card kapı kart yetki")]
        public static void Keycard([ZParam("Doors", "Kapılar")] List<Door> doors,
            [ZParam("Keycard permission", "Kart yetkisi")] DoorPermissionFlags permissions)
        {
            foreach (Door door in FacilityTools.Alive(doors))
                door.Base.RequiredPermissions = new DoorPermissionsPolicy(permissions, false, door.Bypass2176);
        }

        [ZAction("door.spawn", "Place a new door", "Yeni kapı koy",
            Sentence = "Place a {type} door at {position}", SentenceTr = "{position} konumuna {type} türünde kapı koy",
            Help = "Makes a real door that works like the ones of the game. It goes away together with this project. Store the result to open or lock it later.",
            HelpTr = "Oyundakiler gibi çalışan gerçek bir kapı yapar. Bu projeyle birlikte kaybolur. Sonra açıp kilitlemek için sonucu bir değişkene kaydet.",
            Keywords = "door spawn create place kapı koy oluştur")]
        public static Door Spawn(ZContext context,
            [ZParam("Kind", "Tür", Choices = "hcz=Heavy containment=Ağır koruma|lcz=Light containment=Hafif koruma|ez=Entrance=Giriş|bulk=Large bulkhead=Büyük sürgülü|gate=Gate=Geçit")] string type,
            [ZParam("Position", "Konum")] Vector3 position,
            [ZParam("Rotation", "Dönüş", Default = "vec(0, 0, 0)", Help = "In degrees. The turn around the up axis is the one that matters.", HelpTr = "Derece olarak. Önemli olan yukarı eksen etrafındaki dönüştür.")] Vector3 rotation,
            [ZParam("Keycard permission", "Kart yetkisi")] DoorPermissionFlags permissions = DoorPermissionFlags.None,
            [ZParam("Open", "Açık")] bool open = false,
            [ZParam("Locked", "Kilitli")] bool locked = false)
        {
            if (!ZAMERT.WorldSpawn.TryFromName(type, out ProjectMER.Features.Enums.DoorType kind))
                kind = ProjectMER.Features.Enums.DoorType.Hcz;

            GameObject spawned = ZAMERT.WorldSpawn.SpawnDoor(kind, position, Quaternion.Euler(rotation), Vector3.one, permissions, false, open, false);
            if (spawned == null)
            {
                context.Report(ZText.Pick("The door could not be made, the map is not ready yet.", "Kapı yapılamadı, harita henüz hazır değil."));
                return null;
            }

            context.Project.Own(spawned);
            Door door = Door.Get(spawned.GetComponent<DoorVariant>());
            if (door != null && locked)
                door.Lock(FacilityTools.OwnLock, true);
            return door;
        }

        private static bool IsElevatorDoor(Door door) => door is LabApi.Features.Wrappers.ElevatorDoor;

        private static List<Door> Movable(ZContext context, List<Door> doors)
        {
            List<Door> alive = FacilityTools.Alive(doors);
            List<Door> movable = alive.Where(x => !IsElevatorDoor(x)).ToList();
            if (movable.Count == 0 && alive.Count > 0)
                context.Report(ZText.Pick("Elevator doors open and close with their elevator. Use the elevator blocks.", "Asansör kapıları asansörleriyle birlikte açılıp kapanır. Asansör bloklarını kullan."));
            return movable;
        }

        private static void Release(List<Door> doors, int[] claims)
        {
            for (int i = 0; i < doors.Count; i++)
                if (!doors[i].IsDestroyed && FacilityTools.Holds(doors[i], claims[i]))
                    doors[i].Lock(FacilityTools.OwnLock, false);
        }

        [ZFunction("The elevator of a group, for example elevatorNamed(GateA01). Empty when this map has none.", "Bir gruptaki asansör, örneğin elevatorNamed(GateA01). Bu haritada yoksa boş.")]
        public static Elevator ElevatorNamed(ElevatorGroup group) => AllElevators().FirstOrDefault(x => x.Group == group);

        [ZFunction("Every elevator of a group.", "Bir gruptaki bütün asansörler.")]
        public static List<Elevator> ElevatorsInGroup(ElevatorGroup group) => AllElevators().Where(x => x.Group == group).ToList();

        [ZGlobal("allElevators", "Every elevator of the facility.", "Tesisteki bütün asansörler.")]
        public static List<Elevator> AllElevators() => Elevator.List.Where(x => x != null && x.Base != null).ToList();

        [ZAction("elevator.send", "Send elevators to the other floor", "Asansörleri diğer kata gönder",
            Sentence = "Send {elevators} to the other floor", SentenceTr = "{elevators}: diğer kata gönder",
            Help = "Use elevatorNamed(group), elevatorsInGroup(group) or allElevators to choose them. An elevator that is already moving finishes first.",
            HelpTr = "Seçmek için elevatorNamed(grup), elevatorsInGroup(grup) ya da allElevators kullan. Zaten hareket eden asansör önce yolunu bitirir.",
            Keywords = "elevator lift move asansör gönder")]
        public static void SendElevator([ZParam("Elevators", "Asansörler")] List<Elevator> elevators)
        {
            foreach (Elevator elevator in FacilityTools.Copy(elevators))
                if (elevator.Base != null)
                    elevator.Base.ServerSetDestination(elevator.Base.NextLevel, true);
        }

        [ZAction("elevator.lock", "Lock elevators", "Asansörleri kilitle",
            Sentence = "Lock {elevators} for {seconds} seconds", SentenceTr = "{elevators}: {seconds} saniye kilitle",
            Help = "Nobody can call or use a locked elevator. Seconds 0 keeps it locked until you unlock it.",
            HelpTr = "Kilitli asansör çağrılamaz ve kullanılamaz. Saniye 0 olursa sen açana kadar kilitli kalır.",
            Keywords = "elevator lift lock asansör kilit")]
        public static void LockElevator(ZContext context,
            [ZParam("Elevators", "Asansörler")] List<Elevator> elevators,
            [ZParam("Seconds", "Saniye", Min = 0)] float seconds = 0f)
        {
            List<Elevator> list = FacilityTools.Copy(elevators).Where(x => x.Base != null).ToList();
            int[] claims = new int[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                list[i].Base.ServerLockAllDoors(FacilityTools.OwnLock, true);
                claims[i] = FacilityTools.Claim(list[i]);
            }

            if (seconds > 0f && list.Count > 0)
                FacilityTools.After(context, seconds, () =>
                {
                    for (int i = 0; i < list.Count; i++)
                        if (list[i].Base != null && FacilityTools.Holds(list[i], claims[i]))
                            list[i].Base.ServerLockAllDoors(FacilityTools.OwnLock, false);
                });
        }

        [ZAction("elevator.unlock", "Unlock elevators", "Asansörlerin kilidini aç",
            Sentence = "Unlock {elevators}", SentenceTr = "{elevators}: kilidini aç",
            Help = "Removes the lock made by 'Lock elevators'.", HelpTr = "'Asansörleri kilitle' ile konan kilidi kaldırır.",
            Keywords = "elevator lift unlock asansör kilit aç")]
        public static void UnlockElevator([ZParam("Elevators", "Asansörler")] List<Elevator> elevators)
        {
            foreach (Elevator elevator in FacilityTools.Copy(elevators))
            {
                if (elevator.Base == null)
                    continue;
                FacilityTools.Claim(elevator);
                elevator.Base.ServerLockAllDoors(FacilityTools.OwnLock, false);
            }
        }
    }
}
