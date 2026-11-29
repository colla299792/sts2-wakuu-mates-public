using HarmonyLib;
using MegaCrit.Sts2.Core.Platform;

namespace WakuuPilotDemo;

// The native lobby and in-run nameplates both resolve local multiplayer names here.
[HarmonyPatch(typeof(PlatformUtil), nameof(PlatformUtil.GetPlayerNameRaw), [typeof(PlatformType), typeof(ulong)])]
internal static class PlatformUtilWakuuPlayerNamesPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(PlatformUtil),
        nameof(PlatformUtil.GetPlayerNameRaw), [typeof(PlatformType), typeof(ulong)]);

    private static bool Prefix(PlatformType platformType, ulong playerId, ref string __result)
    {
        if (!WakuuMode.IsActive || platformType != PlatformType.None
            || WakuuMode.GetPlayerName(playerId) is not { } name)
        {
            return true;
        }

        __result = name;
        return false;
    }
}
