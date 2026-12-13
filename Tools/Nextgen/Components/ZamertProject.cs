using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Project (shared variables)", 20)]
    public class ZamertProject : ZamertComponent
    {
        public override Type DataType => typeof(ZBundle);

        public ZBundle Data => (ZBundle)Definition;
    }
}
