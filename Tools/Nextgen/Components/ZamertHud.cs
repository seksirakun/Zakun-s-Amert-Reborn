using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/HUD Text", 8)]
    public sealed class ZamertHud : ZamertComponent
    {
        public override Type DataType => typeof(ZHudDef);

        public ZHudDef Data => (ZHudDef)Definition;

        protected override void Created(object definition) => ((ZHudDef)definition).AlwaysOn = true;
    }
}
