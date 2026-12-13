using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using PlayerRoles;
using UnityEngine;

namespace ZamertNext.ServerTests
{
    public static class NavigationTests
    {
        [ZTest("nav.surface", Timeout = 60f)]
        public static IEnumerator<float> Surface(Test t)
        {
            Player guard = t.Dummy("guard", RoleTypeId.NtfPrivate);
            Player inside = t.Dummy("inside");
            yield return Timing.WaitForSeconds(0.5f);
            guard.SetRole(RoleTypeId.NtfPrivate, RoleChangeReason.RemoteAdmin);
            inside.SetRole(RoleTypeId.Scientist, RoleChangeReason.RemoteAdmin);
            yield return Timing.WaitForSeconds(1.5f);

            Vector3 from = guard.Position;
            t.True(Room.TryGetRoomAtPosition(from, out Room room) && room.Zone == FacilityZone.Surface, "the guard starts on the surface: " + from);
            Bounds bounds = (Bounds)typeof(ZNavigation).GetMethod("BoundsFor", BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { from, from + Vector3.forward * 3f });
            t.Note("surface area " + bounds.size + " around " + from + ", facility at " + inside.Position);
            t.True(bounds.size.x <= 320f && bounds.size.z <= 320f && bounds.size.y <= 300f, "the surface fits one area: " + bounds.size);

            ZPathResult result = ZPathResult.Pending;
            Vector3 there = from;
            for (float waited = 0f; waited < 20f && result == ZPathResult.Pending; waited += 0.25f)
            {
                result = ZNavigation.TryRandomPoint(from, from, 12f, out there);
                yield return Timing.WaitForSeconds(0.25f);
            }

            t.True(result == ZPathResult.Found, "there is a way on the surface: " + result + " to " + there);
            List<Vector3> corners = new List<Vector3>();
            t.True(ZNavigation.TryFindPath(from, inside.Position, corners) == ZPathResult.NoPath, "nobody walks from the surface into the facility");
            t.True(ZNavigation.TryFindPath(from, there, corners) == ZPathResult.Found, "and the surface keeps its mesh after that");
        }
    }
}
