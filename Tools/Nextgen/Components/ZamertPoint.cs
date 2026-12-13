using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Point", 7)]
    public sealed class ZamertPoint : ZamertComponent
    {
        public override Type DataType => typeof(ZPointDef);

        public ZPointDef Data => (ZPointDef)Definition;
    }
}
