using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: OneOffSynchronizer.DoLocalTreasureRoomRewards(). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Grant the normal chest reward to every fake local seat when the local player opens the chest.
[HarmonyPatch(typeof(OneOffSynchronizer), nameof(OneOffSynchronizer.DoLocalTreasureRoomRewards))]
internal static class OneOffSynchronizerTreasureRewardsPatch
{
    private static readonly MethodInfo? DoTreasureRoomRewardsMethod = AccessTools.Method(
        typeof(OneOffSynchronizer),
        "DoTreasureRoomRewards",
        [typeof(Player)]);

    private static bool Prepare()
    {
        bool targetsFound = DemoPatchTarget.Has(
                typeof(OneOffSynchronizer),
                nameof(OneOffSynchronizer.DoLocalTreasureRoomRewards),
                Type.EmptyTypes,
                "_playerCollection")
            && DoTreasureRoomRewardsMethod != null;

        if (!targetsFound)
        {
            Log.Error("[WakuuMate] The per-player treasure reward handler was not found. Local seat rewards will use the original path.");
        }

        return targetsFound;
    }

    private static bool Prefix(OneOffSynchronizer __instance, ref Task<int> __result)
    {
        if (!WakuuMode.IsActive)
        {
            return true;
        }

        var collection = AccessTools.Field(typeof(OneOffSynchronizer), "_playerCollection")?.GetValue(__instance)
            as IPlayerCollection;
        if (collection == null || DoTreasureRoomRewardsMethod == null)
        {
            Log.Error("[WakuuMate] Could not route treasure chest rewards to the local seats.");
            return true;
        }

        __result = GrantRewardsToLocalSeats(__instance, collection.Players);
        return false;
    }

    private static async Task<int> GrantRewardsToLocalSeats(
        OneOffSynchronizer synchronizer,
        IEnumerable<Player> players)
    {
        int totalGold = 0;
        foreach (Player player in players)
        {
            if (DoTreasureRoomRewardsMethod?.Invoke(synchronizer, [player]) is not Task<int> rewardTask)
            {
                throw new InvalidOperationException("Could not invoke the native treasure room reward handler.");
            }

            totalGold += await rewardTask;
        }

        return totalGold;
    }
}
