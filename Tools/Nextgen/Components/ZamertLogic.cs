using System;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Logic (blocks)", 1)]
    public sealed class ZamertLogic : ZamertComponent
    {
        public override Type DataType => typeof(ZScriptDef);

        public ZScriptDef Data => (ZScriptDef)Definition;

        protected override void Created(object definition) => ((ZScriptDef)definition).Id = ZScriptEdit.NewId();

        private void OnEnable()
        {
        }
    }
}
