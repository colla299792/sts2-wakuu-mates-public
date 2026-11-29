using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// ActChangeSynchronizer.SetLocalPlayerReady: submit native next-act votes for simulated teammates. R4, v0.114.0.
[HarmonyPatch(typeof(ActChangeSynchronizer), nameof(ActChangeSynchronizer.SetLocalPlayerReady))]
internal static class ActChangeSynchronizerSeatVotesPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(ActChangeSynchronizer),
        nameof(ActChangeSynchronizer.SetLocalPlayerReady), [], "_runState");

    private static void Prefix(RunState ____runState)
    {
        if (!WakuuMode.IsActive)
        {
            return;
        }

        var queue = RunManager.Instance.ActionQueueSynchronizer;
        int actIndex = ____runState.CurrentActIndex;
        foreach (var teammate in ____runState.Players.Where(p => WakuuMode.IsTeammate(p.NetId)))
        {
            queue.RequestEnqueue(new VoteToMoveToNextActAction(teammate, actIndex));
        }
    }
}
