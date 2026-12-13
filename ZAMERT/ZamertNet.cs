using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace ZAMERT
{
    public static class ZamertNet
    {
        public static void Publish(Transform target)
        {
            if (!NetworkServer.active)
                return;

            Stack<NetworkIdentity> unsent = new Stack<NetworkIdentity>();
            for (Transform step = target; step != null; step = step.parent)
                if (step.TryGetComponent(out NetworkIdentity identity) && identity.netId != 0 && !NetworkServer.spawned.ContainsKey(identity.netId))
                    unsent.Push(identity);

            while (unsent.Count > 0)
                NetworkServer.Spawn(unsent.Pop().gameObject);
        }
    }

    public sealed class ZamertFollow : MonoBehaviour
    {
        private Vector3 _center;
        private Vector3 _size;

        public Transform Target { get; private set; }

        public static void Attach(GameObject area, Transform target, Vector3 center, Vector3 size)
        {
            ZamertFollow follow = area.AddComponent<ZamertFollow>();
            follow.Target = target;
            follow._center = center;
            follow._size = size;
            follow.Apply();
        }

        private void LateUpdate()
        {
            if (Target != null)
                Apply();
            else
                NetworkServer.Destroy(gameObject);
        }

        private void Apply()
        {
            Vector3 position = Target.TransformPoint(_center);
            Quaternion rotation = Target.rotation;
            Vector3 world = Target.lossyScale;
            Vector3 scale = new Vector3(_size.x * Mathf.Abs(world.x), _size.y * Mathf.Abs(world.y), _size.z * Mathf.Abs(world.z));
            if (transform.position == position && transform.rotation == rotation && transform.localScale == scale)
                return;

            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = scale;
        }
    }
}
