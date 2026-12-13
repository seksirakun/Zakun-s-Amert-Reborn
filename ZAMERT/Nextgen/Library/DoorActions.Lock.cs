using HarmonyLib;
using Interactables.Interobjects.DoorUtils;
using ZamertNext.Library;

namespace ZamertNext.Features
{
    public sealed class DoorLockFeature : ZFeature
    {
        private const string PatchId = "ZAMERT.Nextgen.DoorLock";
        private Harmony _harmony;

        public override void Enable()
        {
            _harmony = new Harmony(PatchId);
            _harmony.Patch(AccessTools.Method(typeof(DoorLockUtils), nameof(DoorLockUtils.GetMode), new[] { typeof(DoorLockReason) }),
                postfix: new HarmonyMethod(typeof(DoorLockFeature), nameof(OwnLockIsFull)));
        }

        public override void Disable()
        {
            _harmony?.UnpatchAll(PatchId);
            _harmony = null;
        }

        private static void OwnLockIsFull(DoorLockReason reason, ref DoorLockMode __result)
        {
            if ((reason & FacilityTools.OwnLock) != 0)
                __result = DoorLockMode.FullLock;
        }
    }
}
