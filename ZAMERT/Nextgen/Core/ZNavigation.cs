using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using UnityEngine;
using UnityEngine.AI;

namespace ZamertNext
{
    public enum ZPathResult
    {
        Found,

        Pending,

        NoPath,
    }

    public static class ZNavigation
    {
        private sealed class Area
        {
            public Bounds Bounds;
            public NavMeshData Data;
            public NavMeshDataInstance Instance;
            public AsyncOperation Building;
            public int Version;
            public bool Sampling;
            public bool Dropped;
            private float _readySince = -1f;

            public bool Ready => !Sampling && (Building == null || Building.isDone);

            public bool Fresh
            {
                get
                {
                    if (!Ready)
                        return true;
                    if (_readySince < 0f)
                        _readySince = Time.time;
                    return Time.time - _readySince < 1f;
                }
            }
        }

        private const float SampleFrom = 2.5f;
        private const float Cell = 0.5f;
        private const float ClosedSize = 60f;
        private const double SampleMilliseconds = 4d;
        private const float SampleTo = 3f;
        private const float MaxArea = 320f;

        private const float MaxHeight = 150f;

        private static readonly int Skipped = Layers(2, 8, 9, 10, 13, 17, 18, 20, 21, 27, 28);

        private static readonly List<Area> Areas = new List<Area>();
        private static int _version;

        private static int Layers(params int[] layers) => layers.Aggregate(0, (mask, layer) => mask | 1 << layer);

        public static void Invalidate() => _version++;

        public static void Clear()
        {
            foreach (Area area in Areas)
                Remove(area);
            Areas.Clear();
        }

        private static void Remove(Area area)
        {
            area.Dropped = true;
            if (area.Building != null && !area.Building.isDone)
                NavMeshBuilder.Cancel(area.Data);
            if (area.Instance.valid)
                area.Instance.Remove();
            if (area.Data != null)
                Object.Destroy(area.Data);
        }

        public static ZPathResult TryFindPath(Vector3 from, Vector3 to, List<Vector3> corners)
        {
            corners.Clear();
            Area area = AreaFor(from, to);
            if (area == null)
                return ZPathResult.NoPath;
            if (!area.Ready)
                return ZPathResult.Pending;

            if (!NavMesh.SamplePosition(from, out NavMeshHit start, SampleFrom, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out NavMeshHit end, SampleTo, NavMesh.AllAreas))
                return ZPathResult.NoPath;

            NavMeshPath path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid || path.corners.Length < 2)
                return ZPathResult.NoPath;

            corners.AddRange(path.corners.Skip(1));
            return ZPathResult.Found;
        }

        public static ZPathResult TryRandomPoint(Vector3 from, Vector3 home, float radius, out Vector3 point)
        {
            point = from;
            Room here = RoomAt(home);
            List<Room> rooms = here == null || here.Zone == FacilityZone.Surface ? new List<Room>() : Room.List.Where(x => x != null && !x.IsDestroyed && x.Zone == here.Zone
                && (radius <= 0f || (x.Position - home).sqrMagnitude <= radius * radius)).ToList();
            float near = radius > 0f ? radius : here != null && here.Zone == FacilityZone.Surface ? 50f : 15f;
            List<Vector3> corners = new List<Vector3>();
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector3 wanted;
                if (rooms.Count > 1 && (radius <= 0f || radius > 8f))
                {
                    Room room = rooms[Random.Range(0, rooms.Count)];
                    Vector2 offset = Random.insideUnitCircle * 4f;
                    wanted = room.Position + new Vector3(offset.x, 1f, offset.y);
                }
                else
                {
                    Vector2 offset = Random.insideUnitCircle * near;
                    wanted = home + new Vector3(offset.x, 0f, offset.y);
                }

                ZPathResult result = TryFindPath(from, wanted, corners);
                if (result == ZPathResult.Pending)
                    return result;
                if (result == ZPathResult.Found && (corners[corners.Count - 1] - from).sqrMagnitude > 4f)
                {
                    point = corners[corners.Count - 1];
                    return ZPathResult.Found;
                }
            }

            return ZPathResult.NoPath;
        }

        private static Room RoomAt(Vector3 position) => Room.TryGetRoomAtPosition(position, out Room room) ? room : null;

        private static Area AreaFor(Vector3 from, Vector3 to)
        {
            Area existing = Areas.FirstOrDefault(x => x.Bounds.Contains(from) && x.Bounds.Contains(to));
            if (existing != null && (existing.Version == _version || existing.Fresh))
                return existing;

            Bounds bounds = existing?.Bounds ?? BoundsFor(from, to);
            if (TooLarge(bounds))
                return null;

            for (int i = Areas.Count - 1; i >= 0; i--)
            {
                Area other = Areas[i];
                Bounds joined = bounds;
                joined.Encapsulate(other.Bounds);
                if (other != existing && (!other.Bounds.Intersects(bounds) || TooLarge(joined)))
                    continue;

                bounds = joined;
                Remove(other);
                Areas.RemoveAt(i);
                i = Areas.Count;
            }

            Area area = Build(bounds);
            Areas.Add(area);
            return area;
        }

        private static bool TooLarge(Bounds bounds) => bounds.size.x > MaxArea || bounds.size.z > MaxArea || bounds.size.y > MaxHeight;

        private static Bounds BoundsFor(Vector3 from, Vector3 to)
        {
            Bounds bounds = new Bounds(from, Vector3.zero);
            bounds.Encapsulate(to);
            bounds.Expand(new Vector3(30f, 12f, 30f));

            Room start = RoomAt(from);
            Room end = RoomAt(to);
            if (start == null || end == null || start.Zone != end.Zone || start.Zone == FacilityZone.Surface || start.Zone == FacilityZone.None)
            {
                if (start != null && start.Zone == FacilityZone.Surface)
                {
                    float low = bounds.min.y - 40f;
                    float high = bounds.max.y + 40f;
                    foreach (Room part in Room.List.Where(x => x != null && !x.IsDestroyed && x.Zone == FacilityZone.Surface))
                        foreach (Collider collider in part.GameObject.GetComponentsInChildren<Collider>())
                            if (!collider.isTrigger && (Skipped & 1 << collider.gameObject.layer) == 0 && collider.bounds.size.y < 40f)
                                bounds.Encapsulate(collider.bounds);
                    Vector3 middle = (from + to) * 0.5f;
                    float half = MaxArea * 0.5f;
                    Vector3 min = bounds.min;
                    Vector3 max = bounds.max;
                    min.x = Mathf.Max(min.x, middle.x - half);
                    max.x = Mathf.Min(max.x, middle.x + half);
                    min.z = Mathf.Max(min.z, middle.z - half);
                    max.z = Mathf.Min(max.z, middle.z + half);
                    min.y = Mathf.Max(min.y, low);
                    max.y = Mathf.Min(max.y, high);
                    bounds.SetMinMax(min, max);
                    bounds.Encapsulate(from);
                    bounds.Encapsulate(to);
                }

                return bounds;
            }

            foreach (Room room in Room.List.Where(x => x != null && !x.IsDestroyed && x.Zone == start.Zone))
                bounds.Encapsulate(new Bounds(room.Position, new Vector3(22f, 8f, 22f)));
            bounds.Expand(2f);
            return bounds;
        }

        private static Area Build(Bounds bounds)
        {
            List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
            bool closed = false;
            foreach (Collider collider in Physics.OverlapBox(bounds.center, bounds.extents, Quaternion.identity, ~Skipped, QueryTriggerInteraction.Ignore))
            {
                if (collider == null || !collider.enabled || collider.attachedRigidbody != null && !collider.attachedRigidbody.isKinematic)
                    continue;

                closed |= Closed(collider);
                switch (collider)
                {
                    case BoxCollider box:
                        sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = box.size, transform = box.transform.localToWorldMatrix * Matrix4x4.Translate(box.center) });
                        break;
                    case MeshCollider mesh when mesh.sharedMesh != null && mesh.sharedMesh.isReadable:
                        sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh.sharedMesh, transform = mesh.transform.localToWorldMatrix });
                        break;
                    case SphereCollider sphere:
                        sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Sphere, size = Vector3.one * (sphere.radius * 2f), transform = sphere.transform.localToWorldMatrix * Matrix4x4.Translate(sphere.center) });
                        break;
                    case CapsuleCollider capsule:
                        sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Capsule, size = new Vector3(capsule.radius * 2f, capsule.height, capsule.radius * 2f), transform = capsule.transform.localToWorldMatrix * Matrix4x4.Translate(capsule.center) });
                        break;
                }
            }

            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = 0.3f;
            settings.agentHeight = 1.7f;
            settings.agentClimb = 0.5f;
            settings.agentSlope = 50f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = Mathf.Max(bounds.size.x, bounds.size.z) > 120f ? 0.15f : 0.1f;

            Area area = new Area { Bounds = bounds, Version = _version, Data = new NavMeshData(settings.agentTypeID) };
            area.Instance = NavMesh.AddNavMeshData(area.Data);
            if (closed)
            {
                area.Sampling = true;
                Timing.RunCoroutine(SampleFloor(area, sources, settings, bounds));
                return area;
            }

            area.Building = NavMeshBuilder.UpdateNavMeshDataAsync(area.Data, settings, sources, bounds);
            return area;
        }

        private static bool Closed(Collider collider) => collider is MeshCollider mesh && mesh.sharedMesh != null && !mesh.sharedMesh.isReadable
            && Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.z) > ClosedSize;

        private static IEnumerator<float> SampleFloor(Area area, List<NavMeshBuildSource> sources, NavMeshBuildSettings settings, Bounds bounds)
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            int mask = ~Skipped;
            int columns = Mathf.CeilToInt(bounds.size.x / Cell);
            int rows = Mathf.CeilToInt(bounds.size.z / Cell);
            List<Strip> open = new List<Strip>();
            for (int row = 0; row < rows; row++)
            {
                float z = bounds.min.z + (row + 0.5f) * Cell;
                open.Clear();
                for (int column = 0; column < columns; column++)
                {
                    float x = bounds.min.x + (column + 0.5f) * Cell;
                    float top = bounds.max.y;
                    for (int level = 0; level < 5 && top > bounds.min.y; level++)
                    {
                        if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit hit, top - bounds.min.y, mask, QueryTriggerInteraction.Ignore))
                            break;

                        top = hit.point.y - 0.3f;
                        if (hit.normal.y < 0.65f || !Closed(hit.collider)
                            || Physics.CheckCapsule(hit.point + Vector3.up * 0.65f, hit.point + Vector3.up * 1.5f, 0.28f, mask, QueryTriggerInteraction.Ignore))
                            continue;

                        int at = open.FindIndex(o => o.Last == column - 1 && Mathf.Abs(o.Height - hit.point.y) < 0.06f);
                        if (at < 0)
                        {
                            open.Add(new Strip { First = column, Last = column, Height = hit.point.y });
                            continue;
                        }

                        Strip grown = open[at];
                        grown.Last = column;
                        open[at] = grown;
                    }

                    for (int i = open.Count - 1; i >= 0; i--)
                        if (open[i].Last < column)
                        {
                            sources.Add(open[i].Source(bounds.min.x, z));
                            open.RemoveAt(i);
                        }

                    if (watch.Elapsed.TotalMilliseconds > SampleMilliseconds)
                    {
                        yield return Timing.WaitForOneFrame;
                        if (area.Dropped)
                            yield break;
                        watch.Restart();
                    }
                }

                foreach (Strip strip in open)
                    sources.Add(strip.Source(bounds.min.x, z));
            }

            if (area.Dropped)
                yield break;

            area.Building = NavMeshBuilder.UpdateNavMeshDataAsync(area.Data, settings, sources, bounds);
            area.Sampling = false;
        }

        private struct Strip
        {
            public int First;
            public int Last;
            public float Height;

            public NavMeshBuildSource Source(float left, float z) => new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3((Last - First + 1) * Cell, 0.1f, Cell),
                transform = Matrix4x4.Translate(new Vector3(left + (First + Last + 1) * 0.5f * Cell, Height - 0.05f, z)),
            };
        }
    }
}
