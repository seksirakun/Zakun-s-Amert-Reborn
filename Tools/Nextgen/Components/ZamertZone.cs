using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Zone", 6)]
    public sealed class ZamertZone : ZamertComponent
    {
        public override Type DataType => typeof(ZZoneDef);

        public override string OwnerKind => "zone";

        public ZZoneDef Data => (ZZoneDef)Definition;
    }
}
