using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game.Sync;
using MegaCrit.Sts2.Core.Rewards;

namespace WakuuPilotDemo;

// RewardsSetSynchronizer.SkipLocalRewardsSet: send a skip for the visible teammate's set. R3, v0.113.1.
[HarmonyPatch(typeof(RewardsSetSynchronizer), nameof(RewardsSetSynchronizer.SkipLocalRewardsSet))]
internal static class RewardsSetSynchronizerSeatSkipPatch
{
    private static bool Prepare()
    {
        return DemoPatchTarget.Has(
                typeof(RewardsSetSynchronizer),
                nameof(RewardsSetSynchronizer.SkipLocalRewardsSet), [])
            && WakuuRewardQueue.ValidateRewardsScreenTarget();
    }

    private static bool Prefix(RewardsSetSynchronizer __instance)
    {
        if (!WakuuRewardQueue.TryGetVisibleTeammateSet(out var set)
            || set == null)
        {
            return true;
        }

        __instance.HandleRewardSetSkippedMessage(
            new RewardSetSkippedMessage { setId = set.Id },
            set.Player.NetId);
        return false;
    }
}
