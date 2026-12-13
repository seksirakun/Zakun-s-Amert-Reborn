using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Command", 4)]
    public sealed class ZamertCommand : ZamertComponent
    {
        public override Type DataType => typeof(ZCommandDef);

        public override string OwnerKind => "command";

        public ZCommandDef Data => (ZCommandDef)Definition;
    }
}
