using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace WakuuPilotDemo;

// Target: TreasureRoomRelicSynchronizer.BeginRelicPicking(). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Replace fake multiplayer's random teammate votes with explicit decisions from each selected seat.
[HarmonyPatch(typeof(TreasureRoomRelicSynchronizer), nameof(TreasureRoomRelicSynchronizer.BeginRelicPicking))]
internal static class TreasureRoomRelicSynchronizerSeatVotesPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(
        typeof(TreasureRoomRelicSynchronizer),
        nameof(TreasureRoomRelicSynchronizer.BeginRelicPicking),
        Type.EmptyTypes,
        "_votes");

    private static void Postfix(TreasureRoomRelicSynchronizer __instance)
    {
        if (!WakuuMode.IsActive)
        {
            return;
        }

        var votes = AccessTools.Field(typeof(TreasureRoomRelicSynchronizer), "_votes")?.GetValue(__instance)
            as List<TreasureRoomRelicSynchronizer.PlayerVote>;
        if (votes == null)
        {
            Log.Error("[WakuuMate] Could not reset fake multiplayer treasure relic votes.");
            return;
        }

        foreach (TreasureRoomRelicSynchronizer.PlayerVote vote in votes)
        {
            vote.index = null;
            vote.voteReceived = false;
        }
    }
}
