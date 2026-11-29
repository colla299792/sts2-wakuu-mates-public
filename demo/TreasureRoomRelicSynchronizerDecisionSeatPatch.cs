using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: TreasureRoomRelicSynchronizer.get_LocalPlayer(). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Submit relic votes as the character selected from the multiplayer player frames.
[HarmonyPatch(typeof(TreasureRoomRelicSynchronizer), "get_LocalPlayer")]
internal static class TreasureRoomRelicSynchronizerDecisionSeatPatch
{
    private static readonly FieldInfo? PredictedVoteField = AccessTools.Field(
        typeof(TreasureRoomRelicSynchronizer),
        "_predictedVote");

    private static bool Prepare() => DemoPatchTarget.Has(
        typeof(TreasureRoomRelicSynchronizer),
        "get_LocalPlayer",
        Type.EmptyTypes,
        "_runState",
        "_predictedVote");

    private static void Postfix(TreasureRoomRelicSynchronizer __instance, ref Player __result)
    {
        if (!WakuuMode.IsActive || WakuuDecisionSeat.CurrentPlayerId == null)
        {
            return;
        }

        var runState = AccessTools.Field(typeof(TreasureRoomRelicSynchronizer), "_runState")?.GetValue(__instance)
            as MegaCrit.Sts2.Core.Runs.IRunState;
        Player? selectedPlayer = runState == null
            ? null
            : WakuuDecisionSeat.Resolve(runState.Players);

        if (selectedPlayer != null)
        {
            __result = selectedPlayer;
        }
    }

    internal static bool HasPendingVote()
    {
        TreasureRoomRelicSynchronizer? synchronizer = RunManager.Instance?.TreasureRoomRelicSynchronizer;
        return synchronizer != null && PredictedVoteField?.GetValue(synchronizer) != null;
    }
}
