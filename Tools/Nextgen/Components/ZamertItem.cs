using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Custom Item", 2)]
    public sealed class ZamertItem : ZamertComponent
    {
        public override Type DataType => typeof(ZItemDef);

        public override string OwnerKind => "item";

        public ZItemDef Data => (ZItemDef)Definition;
    }
}
