using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Settings Menu and Keys", 5)]
    public sealed class ZamertMenu : ZamertComponent
    {
        public override Type DataType => typeof(ZMenuDef);

        public override string OwnerKind => "menu";

        public ZMenuDef Data => (ZMenuDef)Definition;
    }
}
