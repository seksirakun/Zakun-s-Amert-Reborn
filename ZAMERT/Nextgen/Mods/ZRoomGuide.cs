using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using LabApi.Features.Wrappers;
using UnityEngine;

namespace ZamertNext
{
    public static class ZRoomGuide
    {
        private static readonly int Skipped = (1 << 2) | (1 << 8) | (1 << 9) | (1 << 10) | (1 << 13) | (1 << 17) | (1 << 18) | (1 << 20) | (1 << 21);

        public static string Folder => Path.Combine(ZPaths.Root, "Guides");

        public static string Write(Room room)
        {
            StringBuilder text = new StringBuilder();
            text.Append("# ZAMERT room guide: ").Append(room.Name).Append(". Units are metres from the middle of the room.\n");
            int first = 1;
            int parts = 0;
            foreach (Collider collider in room.GameObject.GetComponentsInChildren<Collider>())
            {
                if (collider.isTrigger || !collider.enabled || (Skipped & 1 << collider.gameObject.layer) != 0)
                    continue;
                if (!Shape(collider, out Vector3[] points, out int[] triangles))
                    continue;

                for (int i = 0; i < points.Length; i++)
                    points[i] = room.Transform.InverseTransformPoint(points[i]);

                text.Append("o part").Append(parts++).Append('\n');
                foreach (Vector3 point in points)
                    text.Append("v ").Append(Number(-point.x)).Append(' ').Append(Number(point.y)).Append(' ').Append(Number(point.z)).Append('\n');
                for (int i = 0; i + 2 < triangles.Length; i += 3)
                    text.Append("f ").Append(first + triangles[i]).Append(' ').Append(first + triangles[i + 2]).Append(' ').Append(first + triangles[i + 1]).Append('\n');
                first += points.Length;
            }

            Directory.CreateDirectory(Folder);
            string file = Path.Combine(Folder, room.Name + ".obj");
            File.WriteAllText(file, text.ToString(), new UTF8Encoding(false));
            return file;
        }

        public static int WriteAll()
        {
            List<Room> rooms = Room.List.Where(x => x != null && !x.IsDestroyed).GroupBy(x => x.Name).Select(x => x.First()).ToList();
            foreach (Room room in rooms)
                Write(room);
            return rooms.Count;
        }

        private static bool Shape(Collider collider, out Vector3[] points, out int[] triangles)
        {
            if (collider is BoxCollider box)
            {
                Box(box.center, box.size, out points, out triangles);
                for (int i = 0; i < points.Length; i++)
                    points[i] = box.transform.TransformPoint(points[i]);
                Outward(points, triangles);
                return true;
            }

            if (collider is MeshCollider mesh && mesh.sharedMesh != null && mesh.sharedMesh.isReadable)
            {
                Matrix4x4 matrix = mesh.transform.localToWorldMatrix;
                points = mesh.sharedMesh.vertices.Select(x => matrix.MultiplyPoint3x4(x)).ToArray();
                triangles = mesh.sharedMesh.triangles;
                if (matrix.determinant < 0f)
                    for (int i = 0; i + 2 < triangles.Length; i += 3)
                        (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                return points.Length > 0;
            }

            Bounds bounds = collider.bounds;
            Box(bounds.center, bounds.size, out points, out triangles);
            Outward(points, triangles);
            return bounds.size.sqrMagnitude > 0f;
        }

        private static void Box(Vector3 center, Vector3 size, out Vector3[] points, out int[] triangles)
        {
            points = new Vector3[8];
            for (int i = 0; i < 8; i++)
                points[i] = center + Vector3.Scale(size / 2f, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            triangles = new[]
            {
                0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4,
                2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5,
            };
        }

        private static void Outward(Vector3[] points, int[] triangles)
        {
            Vector3 middle = points.Aggregate(Vector3.zero, (sum, x) => sum + x) / points.Length;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - middle) < 0f)
                    (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            }
        }

        private static string Number(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
