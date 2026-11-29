using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// CombatManager.SetReadyToBeginEnemyTurn: enqueue each simulated seat's native ready action. R5, v0.113.1.
[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.SetReadyToBeginEnemyTurn))]
internal static class CombatManagerSeatReadyPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(CombatManager),
        nameof(CombatManager.SetReadyToBeginEnemyTurn), [typeof(Player), typeof(Func<Task>)]);

    private static void Prefix(Player player)
    {
        if (!WakuuMode.IsActive || WakuuMode.IsTeammate(player.NetId))
        {
            return;
        }

        foreach (var teammate in player.RunState.Players.Where(p => WakuuMode.IsTeammate(p.NetId)))
        {
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new ReadyToBeginEnemyTurnAction(teammate));
        }
    }
}
