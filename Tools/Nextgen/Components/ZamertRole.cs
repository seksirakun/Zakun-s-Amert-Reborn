using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Custom Role", 3)]
    public sealed class ZamertRole : ZamertComponent
    {
        public override Type DataType => typeof(ZRoleDef);

        public override string OwnerKind => "role";

        public ZRoleDef Data => (ZRoleDef)Definition;
    }
}
