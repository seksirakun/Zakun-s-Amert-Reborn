using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Loot Table", 10)]
    public sealed class ZamertLoot : ZamertComponent
    {
        public override Type DataType => typeof(ZLootDef);

        public ZLootDef Data => (ZLootDef)Definition;
    }
}
