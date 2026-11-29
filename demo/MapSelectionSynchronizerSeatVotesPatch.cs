using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// MapSelectionSynchronizer.OnLocalPlayerVotedFor: the whole local party follows the chosen route. R4, v0.113.1.
[HarmonyPatch(typeof(MapSelectionSynchronizer), nameof(MapSelectionSynchronizer.OnLocalPlayerVotedFor))]
internal static class MapSelectionSynchronizerSeatVotesPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(MapSelectionSynchronizer),
        nameof(MapSelectionSynchronizer.OnLocalPlayerVotedFor), [typeof(MapCoord)], "_runState");

    private static bool Prefix(MapSelectionSynchronizer __instance, IRunState ____runState, MapCoord coord)
    {
        if (!WakuuMode.IsActive)
        {
            return true;
        }

        if (WakuuRewardQueue.HasPending)
        {
            return false;
        }

        var vote = new MapVote
        {
            coord = coord,
            mapGenerationCount = __instance.MapGenerationCount
        };
        var source = new MapLocation(
            ____runState.CurrentMapCoord,
            ____runState.CurrentActIndex);

        foreach (var player in ____runState.Players.Where(p => WakuuMode.IsTeammate(p.NetId)))
        {
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new VoteForMapCoordAction(player, source, vote));
        }

        return true;
    }
}
