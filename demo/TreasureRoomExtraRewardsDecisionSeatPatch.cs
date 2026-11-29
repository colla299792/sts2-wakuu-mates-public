using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: TreasureRoom.DoExtraRewardsIfNeeded(). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Present treasure-room relic/effect rewards one simulated seat at a time and await each decision.
[HarmonyPatch(typeof(TreasureRoom), nameof(TreasureRoom.DoExtraRewardsIfNeeded))]
internal static class TreasureRoomExtraRewardsDecisionSeatPatch
{
    private static readonly FieldInfo? RunStateField = AccessTools.Field(typeof(TreasureRoom), "_runState");

    private static bool Prepare()
    {
        return DemoPatchTarget.Has(
                typeof(TreasureRoom),
                nameof(TreasureRoom.DoExtraRewardsIfNeeded),
                Type.EmptyTypes,
                "_runState")
            && AccessTools.Method(typeof(RewardsCmd), nameof(RewardsCmd.GenerateForRoomEnd),
                [typeof(Player), typeof(AbstractRoom)]) != null;
    }

    private static bool Prefix(TreasureRoom __instance, ref Task __result)
    {
        if (!WakuuMode.IsActive)
        {
            return true;
        }

        if (RunStateField?.GetValue(__instance) is not IRunState runState)
        {
            Log.Error("[WakuuMate] Treasure-room run state was unavailable. Using the original extra-reward flow.");
            return true;
        }

        __result = OfferExtraRewardsForEachSeat(__instance, runState);
        return false;
    }

    private static async Task OfferExtraRewardsForEachSeat(TreasureRoom room, IRunState runState)
    {
        List<RewardsSet> rewardsBySeat = [];
        foreach (Player player in runState.Players)
        {
            rewardsBySeat.Add(await RewardsCmd.GenerateForRoomEnd(player, room));
        }

        foreach (RewardsSet rewardsSet in rewardsBySeat)
        {
            if (rewardsSet.Player.Creature.IsDead || rewardsSet.Rewards.Count == 0)
            {
                continue;
            }

            await WakuuSeatChoice.Run(rewardsSet.Player, rewardsSet.Offer);
        }
    }
}
