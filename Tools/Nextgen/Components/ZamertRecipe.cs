using System;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/914 Recipe", 9)]
    public sealed class ZamertRecipe : ZamertComponent
    {
        public override Type DataType => typeof(ZRecipeDef);

        public ZRecipeDef Data => (ZRecipeDef)Definition;
    }
}
