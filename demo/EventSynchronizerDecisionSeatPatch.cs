using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: EventSynchronizer.get_LocalPlayer(). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Route local and shared event decisions through the currently selected local seat.
[HarmonyPatch(typeof(EventSynchronizer), "get_LocalPlayer")]
internal static class EventSynchronizerDecisionSeatPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(
        typeof(EventSynchronizer),
        "get_LocalPlayer",
        Type.EmptyTypes,
        "_playerCollection");

    private static void Postfix(EventSynchronizer __instance, ref Player __result)
    {
        if (!WakuuMode.IsActive || WakuuDecisionSeat.CurrentPlayerId == null)
        {
            return;
        }

        var collection = AccessTools.Field(typeof(EventSynchronizer), "_playerCollection")?.GetValue(__instance)
            as IPlayerCollection;
        Player? selectedPlayer = collection == null
            ? null
            : WakuuDecisionSeat.Resolve(collection.Players);

        if (selectedPlayer != null)
        {
            __result = selectedPlayer;
        }
    }
}
