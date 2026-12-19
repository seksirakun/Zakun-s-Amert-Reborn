using System.Collections.Generic;
using LabApi.Features.Wrappers;
using PlayerRoles.FirstPersonControl;
using UnityEngine;

namespace ZamertNext.Library
{
    internal static class ZPlayerPlaces
    {
        private const float HalfHeight = 0.96f;

        public static readonly int SolidMask = LayerMask.GetMask("Default", "Glass", "InvisibleCollider", "Door", "Fence");

        public static bool TryPlace(ZContext context, object value, out Vector3 position)
        {
            position = Vector3.zero;
            if (value is List<object> list)
                value = list.Count > 0 ? list[0] : null;
            if (ZValues.IsNothing(value) || value is Player player && (!player.IsAlive || !(player.RoleBase is IFpcRole)))
                return false;

            position = ZValues.ToVector(value);
            if (ZPlayerTools.IsUsable(position))
                return true;
            context.Report(ZText.Pick("This place is not a real position.", "Bu yer gerçek bir konum değil."));
            return false;
        }

        public static Vector3 Stand(Player player, Vector3 position)
        {
            float half = HalfHeight * Mathf.Clamp(player.Scale.y, 0.1f, 10f);
            return Physics.Raycast(position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, half + 0.45f, SolidMask, QueryTriggerInteraction.Ignore)
                ? new Vector3(position.x, hit.point.y + half + 0.02f, position.z)
                : position;
        }

        public static Vector3 SpotIn(Room room)
        {
            Vector3 middle = room.Transform.TransformPoint(Vector3.up);
            foreach (Vector3 spot in Spots(room, middle))
                if (Fits(spot))
                    return spot;
            return middle;
        }

        private static IEnumerable<Vector3> Spots(Room room, Vector3 middle)
        {
            yield return middle;

            foreach (Door door in room.Doors)
            {
                Vector3 inward = room.Position - door.Position;
                inward.y = 0f;
                yield return door.Position + inward.normalized * 1.3f + Vector3.up;
            }

            for (float radius = 1.5f; radius <= 6f; radius += 1.5f)
                for (int angle = 0; angle < 360; angle += 45)
                    yield return middle + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
        }

        private static bool Fits(Vector3 spot)
        {
            return !Physics.CheckCapsule(spot + Vector3.down * (HalfHeight - 0.45f), spot + Vector3.up * (HalfHeight - 0.4f), 0.35f, SolidMask, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(spot, Vector3.down, HalfHeight + 1f, SolidMask, QueryTriggerInteraction.Ignore);
        }
    }
}
