using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: RestSiteSynchronizer.BeginRestSite(). R4, v0.114.0.
// Purpose: Use the selected seat for native option lookup, including inlined calls.
[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.BeginRestSite))]
internal static class RestSiteSynchronizerDecisionSeatPatch
{
    private static readonly FieldInfo? LocalPlayerId = AccessTools.Field(typeof(RestSiteSynchronizer), "_localPlayerId");

    private static bool Prepare() => DemoPatchTarget.Has(typeof(RestSiteSynchronizer),
        nameof(RestSiteSynchronizer.BeginRestSite), [], "_playerCollection", "_localPlayerId");

    private static void Postfix(RestSiteSynchronizer __instance, IPlayerCollection ____playerCollection)
    {
        if (WakuuMode.IsActive && WakuuDecisionSeat.Resolve(____playerCollection.Players) is { } player)
        {
            Bind(__instance, player.NetId);
        }
    }

    internal static bool Bind(RestSiteSynchronizer synchronizer, ulong id)
    {
        if (LocalPlayerId == null)
        {
            return false;
        }

        LocalPlayerId.SetValue(synchronizer, id);
        return true;
    }
}
