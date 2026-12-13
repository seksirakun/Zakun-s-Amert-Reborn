using UnityEngine;

namespace ZamertNext
{
    [AddComponentMenu("ZAMERT Nextgen/Package (server-wide)", 21)]
    public sealed class ZamertPackage : ZamertProject
    {
        [SerializeField, HideInInspector] private string uid = string.Empty;

        public string Uid
        {
            get => uid;
            set => uid = value ?? string.Empty;
        }

        protected override void Created(object definition)
        {
            ZBundle bundle = (ZBundle)definition;
            bundle.Kind = ZBundle.PackageKind;
            bundle.Version = "1.0.0";
        }
    }
}
