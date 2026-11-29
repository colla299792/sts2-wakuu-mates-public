using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rewards;

namespace WakuuPilotDemo;

// RewardsSetSynchronizer.SelectLocalReward: apply the clicked reward to the seat on screen. R3, v0.113.1.
[HarmonyPatch(typeof(RewardsSetSynchronizer), nameof(RewardsSetSynchronizer.SelectLocalReward))]
internal static class RewardsSetSynchronizerSeatSelectPatch
{
    private static Func<RewardsSetSynchronizer, Player, int, Task> _select = null!;

    private static bool Prepare()
    {
        var type = typeof(RewardsSetSynchronizer);
        if (!DemoPatchTarget.Has(type, nameof(RewardsSetSynchronizer.SelectLocalReward), [typeof(Reward)])
            || !DemoPatchTarget.Has(type, "SelectRewardForPlayer", [typeof(Player), typeof(int)])
            || !WakuuRewardQueue.ValidateRewardsScreenTarget())
        {
            return false;
        }

        _select = AccessTools.Method(type, "SelectRewardForPlayer", [typeof(Player), typeof(int)])
            .CreateDelegate<Func<RewardsSetSynchronizer, Player, int, Task>>();
        return true;
    }

    private static bool Prefix(RewardsSetSynchronizer __instance, Reward reward, ref Task<bool> __result)
    {
        if (!WakuuRewardQueue.TryGetVisibleTeammateSet(out var set)
            || set == null)
        {
            return true;
        }

        if (!ReferenceEquals(reward.Player, set.Player))
        {
            return true;
        }

        int index = set.Rewards.IndexOf(reward);
        if (index < 0)
        {
            return true;
        }

        __result = Select(__instance, reward, index);
        return false;
    }

    private static async Task<bool> Select(RewardsSetSynchronizer sync, Reward reward, int index)
    {
        await WakuuSeatChoice.Run(
            reward.Player,
            () => _select(sync, reward.Player, index));
        Log.Info($"[WakuuMate] Seat {reward.Player.NetId} chose {reward.GetType().Name}, taken={reward.SuccessfullySelected}.");
        return reward.SuccessfullySelected;
    }
}
