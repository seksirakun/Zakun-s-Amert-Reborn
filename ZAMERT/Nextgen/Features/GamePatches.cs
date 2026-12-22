using System;
using System.Reflection;
using HarmonyLib;

namespace ZamertNext.Features
{
    public static class ZGamePatches
    {
        private const string HarmonyId = "zamert.nextgen.game";

        private static Harmony _harmony;

        public static int Working { get; private set; }

        public static int Missing { get; private set; }

        public static void Apply()
        {
            if (_harmony != null)
                return;
            _harmony = new Harmony(HarmonyId);
            Working = 0;
            Missing = 0;
        }

        public static void Remove()
        {
            _harmony?.UnpatchAll(HarmonyId);
            _harmony = null;
        }

        public static void Patch(string label, Func<MethodBase> find, Type owner, string prefix, string postfix)
        {
            Apply();
            try
            {
                MethodBase target = find();
                if (target == null)
                    throw new MissingMethodException(label);
                _harmony.Patch(target, Hook(owner, prefix), Hook(owner, postfix));
                Working++;
            }
            catch (Exception error)
            {
                Missing++;
                ZLog.Problem(null, new ZPlace { Label = label }, ZText.Pick("This event cannot run on this version of the game: " + error.Message, "Bu olay oyunun bu sürümünde çalışamaz: " + error.Message));
            }
        }

        private static HarmonyMethod Hook(Type owner, string name)
        {
            return name == null ? null : new HarmonyMethod(AccessTools.Method(owner, name));
        }

        public static bool Guarded(string label, Func<bool> body)
        {
            try
            {
                return body();
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = label }, error);
                return true;
            }
        }

        public static void Guarded(string label, Action body)
        {
            try
            {
                body();
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = label }, error);
            }
        }
    }
}
