using System.Collections.Generic;
using System.Reflection;
using AdminToys;
using UnityEngine;

namespace ZamertNext.Library
{
    internal static class ZObjectShape
    {
        private const float KeepSeconds = 0.5f;
        private const float Thinnest = 0.05f;

        private sealed class Measured
        {
            public float At;
            public Bounds Local;
        }

        private static readonly Dictionary<GameObject, Measured> Cache = new Dictionary<GameObject, Measured>();

        public static Vector3 HalfSize(PrimitiveToyType type)
        {
            switch (type)
            {
                case PrimitiveToyType.Capsule:
                case PrimitiveToyType.Cylinder: return new Vector3(0.5f, 1f, 0.5f);
                case PrimitiveToyType.Plane: return new Vector3(5f, 0f, 5f);
                case PrimitiveToyType.Quad:
                case PrimitiveToyType.Triangle:
                case PrimitiveToyType.Triangle90: return new Vector3(0.5f, 0.5f, 0f);
                default: return new Vector3(0.5f, 0.5f, 0.5f);
            }
        }

        public static bool IsHelper(Transform transform) => transform.name == "ZamertUse" || transform.name == "ZamertHit";

        public static Bounds LocalBounds(ZObject target)
        {
            GameObject key = target.GameObject;
            if (key == null)
                return new Bounds();
            if (Cache.TryGetValue(key, out Measured known) && Time.time - known.At < KeepSeconds && Time.time >= known.At)
                return known.Local;

            if (Cache.Count > 256)
                Purge();
            Bounds bounds = Measure(key.transform);
            Cache[key] = new Measured { At = Time.time, Local = bounds };
            return bounds;
        }

        private static void Purge()
        {
            List<GameObject> gone = new List<GameObject>();
            foreach (GameObject key in Cache.Keys)
                if (key == null)
                    gone.Add(key);
            foreach (GameObject key in gone)
                Cache.Remove(key);
        }

        private static Bounds Measure(Transform root)
        {
            Bounds bounds = new Bounds();
            bool any = false;

            foreach (PrimitiveObjectToy toy in root.GetComponentsInChildren<PrimitiveObjectToy>(true))
                if (ZVisibility.HasShape(toy))
                    IncludeBox(ref bounds, ref any, root, toy.transform, Vector3.zero, HalfSize(toy.PrimitiveType));
            if (any)
                return bounds;

            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.enabled || collider.isTrigger || IsHelper(collider.transform))
                    continue;
                if (collider is BoxCollider box)
                    IncludeBox(ref bounds, ref any, root, box.transform, box.center, box.size / 2f);
                else
                    IncludeWorld(ref bounds, ref any, root, collider.bounds);
            }

            if (any)
                return bounds;

            foreach (AdminToyBase toy in root.GetComponentsInChildren<AdminToyBase>(true))
                if (!IsHelper(toy.transform) && IsLeaf(toy.transform))
                    IncludeBox(ref bounds, ref any, root, toy.transform, Vector3.zero, toy is PrimitiveObjectToy primitive ? HalfSize(primitive.PrimitiveType) : new Vector3(0.5f, 0.5f, 0.5f));
            return bounds;
        }

        private static bool IsLeaf(Transform transform)
        {
            foreach (Transform child in transform)
                if (!IsHelper(child))
                    return false;
            return true;
        }

        private static void IncludeBox(ref Bounds bounds, ref bool any, Transform root, Transform owner, Vector3 center, Vector3 half)
        {
            for (int corner = 0; corner < 8; corner++)
                Include(ref bounds, ref any, root.InverseTransformPoint(owner.TransformPoint(center + Corner(corner, half))));
        }

        private static void IncludeWorld(ref Bounds bounds, ref bool any, Transform root, Bounds world)
        {
            for (int corner = 0; corner < 8; corner++)
                Include(ref bounds, ref any, root.InverseTransformPoint(world.center + Corner(corner, world.extents)));
        }

        private static Vector3 Corner(int corner, Vector3 half)
        {
            return new Vector3((corner & 1) == 0 ? -half.x : half.x, (corner & 2) == 0 ? -half.y : half.y, (corner & 4) == 0 ? -half.z : half.z);
        }

        private static void Include(ref Bounds bounds, ref bool any, Vector3 point)
        {
            if (any)
            {
                bounds.Encapsulate(point);
                return;
            }

            bounds = new Bounds(point, Vector3.zero);
            any = true;
        }

        public static void Box(ZObject target, out Vector3 center, out Quaternion rotation, out Vector3 half)
        {
            Bounds local = LocalBounds(target);
            Transform transform = target.Transform;
            Vector3 scale = transform.lossyScale;
            center = transform.TransformPoint(local.center);
            rotation = transform.rotation;
            half = new Vector3(
                Mathf.Max(Thinnest, Mathf.Abs(local.extents.x * scale.x)),
                Mathf.Max(Thinnest, Mathf.Abs(local.extents.y * scale.y)),
                Mathf.Max(Thinnest, Mathf.Abs(local.extents.z * scale.z)));
        }

        public static float Distance(Vector3 center, Quaternion rotation, Vector3 half, Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(rotation) * (point - center);
            Vector3 outside = new Vector3(Mathf.Max(0f, Mathf.Abs(local.x) - half.x), Mathf.Max(0f, Mathf.Abs(local.y) - half.y), Mathf.Max(0f, Mathf.Abs(local.z) - half.z));
            return outside.magnitude;
        }

        public static bool Touches(Vector3 center, Quaternion rotation, Vector3 half, Vector3 middle, float halfLine, float reach)
        {
            float far = half.magnitude + halfLine + reach;
            if ((middle - center).sqrMagnitude > far * far)
                return false;

            int steps = Mathf.Max(1, Mathf.CeilToInt(halfLine * 4f / reach));
            for (int step = 0; step <= steps; step++)
                if (Distance(center, rotation, half, middle + Vector3.up * (halfLine * (2f * step / steps - 1f))) <= reach)
                    return true;
            return false;
        }

        public static bool Hits(Vector3 center, Quaternion rotation, Vector3 half, Ray ray, float limit, out float distance)
        {
            Quaternion inverse = Quaternion.Inverse(rotation);
            Ray local = new Ray(inverse * (ray.origin - center), inverse * ray.direction);
            Bounds box = new Bounds(Vector3.zero, half * 2f);
            if (box.IntersectRay(local, out distance))
                return distance <= limit;
            distance = 0f;
            return false;
        }
    }

    internal static class ZParked
    {
        private static readonly FieldInfo HiddenField = Field("_hidden");
        private static readonly FieldInfo FlagsField = Field("_flags");
        private static readonly FieldInfo IntensityField = Field("_intensity");
        private static readonly FieldInfo TextField = Field("_text");

        private static FieldInfo Field(string name) => typeof(ZVisibility).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        private static ZVisibility Memory(AdminToyBase toy)
        {
            return toy.TryGetComponent(out ZVisibility memory) && HiddenField?.GetValue(memory) is bool hidden && hidden ? memory : null;
        }

        public static bool IsHidden(AdminToyBase toy) => Memory(toy) != null;

        public static bool IsHidden(GameObject target)
        {
            bool any = false;
            foreach (AdminToyBase toy in target.GetComponentsInChildren<AdminToyBase>(true))
            {
                if (toy is PrimitiveObjectToy primitive)
                {
                    if (!ZVisibility.HasShape(primitive))
                        continue;
                }
                else if (!(toy is LightSourceToy) && !(toy is TextToy))
                {
                    continue;
                }

                if (Memory(toy) == null)
                    return false;
                any = true;
            }

            return any;
        }

        public static PrimitiveFlags Flags(PrimitiveObjectToy toy)
        {
            return Memory(toy) is ZVisibility memory && FlagsField?.GetValue(memory) is PrimitiveFlags flags ? flags : toy.PrimitiveFlags;
        }

        public static float Intensity(LightSourceToy light)
        {
            return Memory(light) is ZVisibility memory && IntensityField?.GetValue(memory) is float value ? value : light.LightIntensity;
        }

        public static void SetIntensity(LightSourceToy light, float value)
        {
            if (Memory(light) is ZVisibility memory && IntensityField != null)
                IntensityField.SetValue(memory, value);
            else
                light.NetworkLightIntensity = value;
        }

        public static string Text(TextToy toy)
        {
            return (Memory(toy) is ZVisibility memory ? TextField?.GetValue(memory) as string : toy.TextFormat) ?? string.Empty;
        }

        public static void SetText(TextToy toy, string value)
        {
            if (Memory(toy) is ZVisibility memory && TextField != null)
                TextField.SetValue(memory, value);
            else
                toy.TextFormat = value;
        }
    }

    internal static class ZEasing
    {
        public const string Choices = "linear=Steady=Düzgün|smooth=Smooth=Yumuşak|bounce=Bounce=Zıplayarak|elastic=Elastic=Yay gibi";

        public static float Apply(string kind, float t)
        {
            t = Mathf.Clamp01(t);
            switch ((kind ?? string.Empty).ToLowerInvariant())
            {
                case "linear": return t;
                case "bounce": return Bounce(t);
                case "elastic":
                    if (t <= 0f || t >= 1f)
                        return t;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
                default: return t * t * (3f - 2f * t);
            }
        }

        private static float Bounce(float t)
        {
            const float strength = 7.5625f;
            const float length = 2.75f;
            if (t < 1f / length)
                return strength * t * t;
            if (t < 2f / length)
            {
                t -= 1.5f / length;
                return strength * t * t + 0.75f;
            }

            if (t < 2.5f / length)
            {
                t -= 2.25f / length;
                return strength * t * t + 0.9375f;
            }

            t -= 2.625f / length;
            return strength * t * t + 0.984375f;
        }
    }
}
