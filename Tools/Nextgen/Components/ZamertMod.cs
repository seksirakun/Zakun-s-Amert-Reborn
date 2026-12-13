using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZamertNext
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ZAMERT Nextgen/Mod", 1)]
    public sealed class ZamertMod : ZamertComponent
    {
        [SerializeField] private List<AudioClip> sounds = new List<AudioClip>();

        public override Type DataType => typeof(ZModDef);

        public ZModDef Data => (ZModDef)Definition;

        public List<AudioClip> Sounds => sounds;

        protected override void Created(object definition)
        {
            ZModDef mod = (ZModDef)definition;
            mod.Name = name;
            mod.Id = ZModDef.IdFromName(name);
        }
    }
}
