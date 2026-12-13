using System;
using System.Collections.Generic;
using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;

namespace ZamertNext.Library
{
    internal static class FacilityTools
    {
        public const DoorLockReason OwnLock = (DoorLockReason)0x400;

        private static readonly Dictionary<object, int> Claims = new Dictionary<object, int>();
        private static readonly Dictionary<ZProject, List<Action>> Waiting = new Dictionary<ZProject, List<Action>>();

        public static int Claim(object target)
        {
            Claims.TryGetValue(target, out int number);
            Claims[target] = ++number;
            return number;
        }

        public static bool Holds(object target, int claim) => Claims.TryGetValue(target, out int number) && number == claim;

        public static void Forget() => Claims.Clear();

        public static void After(ZContext context, float seconds, Action finish)
        {
            ZProject project = context?.Project;
            if (project == null || finish == null)
                return;

            if (!Waiting.TryGetValue(project, out List<Action> list))
            {
                list = new List<Action>();
                Waiting[project] = list;
                project.OnStop(() =>
                {
                    Waiting.Remove(project);
                    foreach (Action pending in list.ToArray())
                        Run(pending);
                    list.Clear();
                });
            }

            list.Add(finish);
            ZNextgen.Later(seconds, () =>
            {
                if (list.Remove(finish))
                    Run(finish);
            });
        }

        private static void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                ZLog.Problem(null, null, error);
            }
        }

        public static List<T> Copy<T>(IEnumerable<T> items) where T : class
        {
            List<T> result = new List<T>();
            if (items != null)
                foreach (T item in items)
                    if (item != null)
                        result.Add(item);
            return result;
        }

        public static List<Door> Alive(IEnumerable<Door> doors)
        {
            List<Door> result = new List<Door>();
            if (doors != null)
                foreach (Door door in doors)
                    if (door != null && !door.IsDestroyed)
                        result.Add(door);
            return result;
        }

        public static List<Room> Alive(IEnumerable<Room> rooms)
        {
            List<Room> result = new List<Room>();
            if (rooms != null)
                foreach (Room room in rooms)
                    if (room != null && !room.IsDestroyed)
                        result.Add(room);
            return result;
        }

        public static int PlayerCount()
        {
            int count = 0;
            foreach (Player player in Player.ReadyList)
                if (player != null && !player.IsDestroyed && !player.IsHost && !ZPlayers.IsNpc(player))
                    count++;
            return count;
        }
    }
}
