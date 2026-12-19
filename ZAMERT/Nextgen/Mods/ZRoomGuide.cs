using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using LabApi.Features.Wrappers;
using MEC;
using UnityEngine;

namespace ZamertNext
{
    public static class ZRoomGuide
    {
        private const float Step = 0.5f;
        private const float Large = 4f;
        private const float Facing = 0.55f;
        private const int Layers = 8;

        private sealed class Strip
        {
            public int First;
            public int Last;
            public Vector3 Point;
            public Vector3 Normal;
        }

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
            Timing.RunCoroutine(WriteEach(rooms));
            return rooms.Count;
        }

        private static IEnumerator<float> WriteEach(List<Room> rooms)
        {
            foreach (Room room in rooms)
            {
                if (!room.IsDestroyed)
                    Write(room);
                yield return Timing.WaitForOneFrame;
            }

            ZLog.Info(ZText.Pick(ZText.F("The room guides are written to {0}", Folder), ZText.FTr("Oda rehberleri yazıldı: {0}", Folder)));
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
            Vector3 size = bounds.size;
            float middle = size.x + size.y + size.z - Mathf.Min(size.x, Mathf.Min(size.y, size.z)) - Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (collider is MeshCollider && middle > Large && Sample(collider, out points, out triangles))
                return true;

            Box(bounds.center, size, out points, out triangles);
            Outward(points, triangles);
            return size.sqrMagnitude > 0f;
        }

        public static bool Sample(Collider collider, out Vector3[] points, out int[] triangles)
        {
            List<Vector3> corners = new List<Vector3>();
            List<int> faces = new List<int>();
            Bounds bounds = collider.bounds;
            for (int axis = 0; axis < 3; axis++)
            {
                Scan(collider, bounds, axis, 1f, corners, faces);
                Scan(collider, bounds, axis, -1f, corners, faces);
            }

            points = corners.ToArray();
            triangles = faces.ToArray();
            return faces.Count > 0;
        }

        private static void Scan(Collider collider, Bounds bounds, int axis, float sign, List<Vector3> corners, List<int> faces)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            Vector3 direction = Vector3.zero;
            direction[axis] = sign;
            int columns = Mathf.CeilToInt(bounds.size[u] / Step), rows = Mathf.CeilToInt(bounds.size[v] / Step);
            for (int row = 0; row < rows; row++)
            {
                List<Strip> strips = new List<Strip>();
                for (int column = 0; column < columns; column++)
                {
                    Vector3 origin = Vector3.zero;
                    origin[u] = bounds.min[u] + (column + 0.5f) * Step;
                    origin[v] = bounds.min[v] + (row + 0.5f) * Step;
                    origin[axis] = sign > 0f ? bounds.min[axis] - 0.1f : bounds.max[axis] + 0.1f;
                    float left = bounds.size[axis] + 0.2f;
                    for (int layer = 0; layer < Layers && left > 0f && collider.Raycast(new Ray(origin, direction), out RaycastHit hit, left); layer++)
                    {
                        if (Vector3.Dot(hit.normal, -direction) > Facing)
                            Extend(strips, column, hit);
                        origin = hit.point + direction * 0.05f;
                        left -= hit.distance + 0.05f;
                    }
                }

                float near = bounds.min[v] + row * Step;
                foreach (Strip strip in strips)
                    Quad(strip, axis, bounds.min[u], near, corners, faces);
            }
        }

        private static void Extend(List<Strip> strips, int column, RaycastHit hit)
        {
            foreach (Strip strip in strips)
            {
                if (strip.Last != column - 1 || Vector3.Dot(strip.Normal, hit.normal) < 0.999f || Mathf.Abs(Vector3.Dot(hit.point - strip.Point, strip.Normal)) > 0.03f)
                    continue;
                strip.Last = column;
                return;
            }

            strips.Add(new Strip { First = column, Last = column, Point = hit.point, Normal = hit.normal });
        }

        private static void Quad(Strip strip, int axis, float start, float near, List<Vector3> corners, List<int> faces)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            float low = start + strip.First * Step, high = start + (strip.Last + 1) * Step;
            int first = corners.Count;
            foreach (Vector2 corner in new[] { new Vector2(low, near), new Vector2(high, near), new Vector2(high, near + Step), new Vector2(low, near + Step) })
            {
                Vector3 point = Vector3.zero;
                point[u] = corner.x;
                point[v] = corner.y;
                point[axis] = strip.Point[axis] - (strip.Normal[u] * (corner.x - strip.Point[u]) + strip.Normal[v] * (corner.y - strip.Point[v])) / strip.Normal[axis];
                corners.Add(point);
            }

            bool turned = Vector3.Dot(Vector3.Cross(corners[first + 1] - corners[first], corners[first + 2] - corners[first]), strip.Normal) < 0f;
            foreach (int corner in turned ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 })
                faces.Add(first + corner);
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
