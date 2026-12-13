using System;
using System.Reflection;
using HarmonyLib;
using Hints;
using LabApi.Features.Wrappers;

namespace ZamertNext.Features
{
    [HarmonyPatch(typeof(HintDisplay), nameof(HintDisplay.Show))]
    internal static class HudHintPatch
    {
        private static readonly PropertyInfo TextOf = typeof(TextHint).GetProperty("Text", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly PropertyInfo ParametersOf = typeof(Hint).GetProperty("Parameters", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static bool Prefix(HintDisplay __instance, Hint hint)
        {
            try
            {
                Hud hud = Hud.Instance;
                if (hud == null || Hud.Sending || hint == null || __instance == null)
                    return true;

                Player player = ReferenceHub.TryGetHub(__instance.gameObject, out ReferenceHub hub) ? Player.Get(hub) : null;
                if (player == null)
                    return true;

                string text = hint is TextHint ? TextOf?.GetValue(hint) as string : null;
                return hud.TakeOver(player, text, hint.DurationScalar, text != null && CanMerge(text) && HasNoValues(hint));
            }
            catch (Exception error)
            {
                ZLog.Problem(null, new ZPlace { Label = "HUD" }, error);
                return true;
            }
        }

        private static bool CanMerge(string text)
        {
            return text.Length <= Hud.MaxText && text.IndexOf('{') < 0
                && text.IndexOf("<line-height", StringComparison.OrdinalIgnoreCase) < 0
                && text.IndexOf("<voffset", StringComparison.OrdinalIgnoreCase) < 0
                && text.IndexOf("<pos", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static bool HasNoValues(Hint hint)
        {
            if (ParametersOf == null)
                return false;
            if (!(ParametersOf.GetValue(hint) is HintParameter[] parameters))
                return true;
            foreach (HintParameter parameter in parameters)
                if (!(parameter is StringHintParameter))
                    return false;
            return true;
        }
    }
}
