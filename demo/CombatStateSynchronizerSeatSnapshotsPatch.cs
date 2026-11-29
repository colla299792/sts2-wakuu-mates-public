using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// CombatStateSynchronizer.StartSync: submit the offline seats after host RNG capture. R1, v0.113.1.
[HarmonyPatch(typeof(CombatStateSynchronizer), nameof(CombatStateSynchronizer.StartSync))]
internal static class CombatStateSynchronizerSeatSnapshotsPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(CombatStateSynchronizer),
        nameof(CombatStateSynchronizer.StartSync), [], "_netService", "_runState", "_runLobby");

    private static void Postfix(CombatStateSynchronizer __instance, INetGameService ____netService,
        RunState ____runState, RunLobby? ____runLobby)
    {
        if (!WakuuMode.IsActive
            || __instance.IsDisabled
            || ____runLobby == null
            || ____netService is not WakuuLoopbackHostGameService service)
        {
            return;
        }

        foreach (ulong id in ____runLobby.PlayerIds.Where(WakuuMode.IsTeammate))
        {
            var player = ____runState.GetPlayer(id)
                ?? throw new InvalidOperationException($"Missing local seat {id}");
            service.ReceiveSnapshot(new SyncPlayerDataMessage { player = player.ToSerializable() });
        }
        WakuuSettingsRegistration.Debug("Submitted combat snapshots for local seats.");
    }
}
