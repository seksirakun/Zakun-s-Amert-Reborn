using UnityEngine;

namespace ZamertNext
{
    [AddComponentMenu("ZAMERT Nextgen/Room guide", 2)]
    public sealed class ZamertRoomGuide : MonoBehaviour
    {
        [SerializeField] private string room = string.Empty;

        public string Room
        {
            get => room;
            set => room = value ?? string.Empty;
        }

        public ZModSpawnDef SpawnOf(Transform schematic, string name)
        {
            Vector3 position = Quaternion.Inverse(transform.rotation) * (schematic.position - transform.position);
            Vector3 turn = (Quaternion.Inverse(transform.rotation) * schematic.rotation).eulerAngles;
            Vector3 size = schematic.localScale;
            return new ZModSpawnDef
            {
                Schematic = name,
                Room = room,
                Position = new ZVec(position.x, position.y, position.z),
                Rotation = new ZVec(turn.x, turn.y, turn.z),
                Scale = size == Vector3.one ? null : new ZVec(size.x, size.y, size.z),
            };
        }
    }
}
