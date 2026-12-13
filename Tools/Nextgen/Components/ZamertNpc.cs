using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/NPC", 11)]
    public sealed class ZamertNpc : ZamertComponent
    {
        public override Type DataType => typeof(ZNpcDef);

        public override string OwnerKind => "npc";

        public ZNpcDef Data => (ZNpcDef)Definition;
    }
}
