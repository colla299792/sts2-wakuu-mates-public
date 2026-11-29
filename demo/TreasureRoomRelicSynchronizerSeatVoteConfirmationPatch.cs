using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace WakuuPilotDemo;

// Target: TreasureRoomRelicSynchronizer.OnPicked(Player, int?, int). Requirement: R4. API build-checked against v0.114.0.
// Purpose: Release the predicted-vote lock after a simulated local seat's vote is confirmed.
[HarmonyPatch(typeof(TreasureRoomRelicSynchronizer), nameof(TreasureRoomRelicSynchronizer.OnPicked), [typeof(Player), typeof(int?), typeof(int)])]
internal static class TreasureRoomRelicSynchronizerSeatVoteConfirmationPatch
{
    private static readonly FieldInfo? PredictedVoteField = AccessTools.Field(
        typeof(TreasureRoomRelicSynchronizer),
        "_predictedVote");
    private static readonly FieldInfo? VotesField = AccessTools.Field(
        typeof(TreasureRoomRelicSynchronizer),
        "_votes");
    private static readonly FieldInfo? CurrentRoundField = AccessTools.Field(
        typeof(TreasureRoomRelicSynchronizer),
        "_currentRound");

    private static bool Prepare()
    {
        bool targetsFound = DemoPatchTarget.Has(
                typeof(TreasureRoomRelicSynchronizer),
                nameof(TreasureRoomRelicSynchronizer.OnPicked),
                [typeof(Player), typeof(int?), typeof(int)],
                "_predictedVote",
                "_votes",
                "_currentRound")
            && PredictedVoteField != null
            && VotesField != null
            && CurrentRoundField != null;

        if (!targetsFound)
        {
            Log.Error("[WakuuMate] Treasure relic vote confirmation target was not found.");
        }

        return targetsFound;
    }

    private static void Postfix(
        TreasureRoomRelicSynchronizer __instance,
        Player player,
        int? index,
        int roundIndex)
    {
        if (!WakuuMode.IsActive
            || WakuuDecisionSeat.CurrentPlayerId != player.NetId
            || PredictedVoteField?.GetValue(__instance) == null
            || CurrentRoundField?.GetValue(__instance) is not int currentRound
            || currentRound != roundIndex
            || VotesField?.GetValue(__instance) is not List<TreasureRoomRelicSynchronizer.PlayerVote> votes)
        {
            return;
        }

        int playerSlotIndex = player.RunState.GetPlayerSlotIndex(player);
        if (playerSlotIndex < 0
            || playerSlotIndex >= votes.Count
            || !votes[playerSlotIndex].voteReceived
            || votes[playerSlotIndex].index != index)
        {
            return;
        }

        PredictedVoteField.SetValue(__instance, null);
    }
}
