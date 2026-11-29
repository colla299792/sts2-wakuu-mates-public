using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rewards;

namespace WakuuPilotDemo;

// RewardsSetSynchronizer.BeginRewardsSet: present each registered teammate's combat rewards once. R3, v0.113.1.
[HarmonyPatch(typeof(RewardsSetSynchronizer), nameof(RewardsSetSynchronizer.BeginRewardsSet))]
internal static class RewardsSetSynchronizerSeatQueuePatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(RewardsSetSynchronizer),
        nameof(RewardsSetSynchronizer.BeginRewardsSet), [typeof(RewardsSet)]);

    private static void Postfix(RewardsSet set)
    {
        if (!WakuuMode.IsActive)
        {
            return;
        }

        WakuuRewardQueue.Queue(set);
    }
}
