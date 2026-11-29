using MegaCrit.Sts2.Core.Entities.Players;

namespace WakuuPilotDemo;

internal static class WakuuMode
{
    private static HashSet<ulong> _wakuuPlayers = [];

    public static bool IsActive { get; private set; }

    public static WakuuModePreset Preset { get; private set; } = WakuuModePreset.WakuuMates;

    public static void Begin(
        ulong humanPlayerId,
        IEnumerable<ulong> playerIds,
        WakuuModePreset preset)
    {
        _wakuuPlayers = playerIds.Where(playerId => playerId != humanPlayerId).ToHashSet();
        Preset = preset;
        WakuuDecisionSeat.Reset(humanPlayerId);
        IsActive = true;
    }

    public static void End()
    {
        IsActive = false;
        WakuuRewardQueue.Clear();
        WakuuDecisionSeat.Clear();
        Preset = WakuuModePreset.WakuuMates;
        _wakuuPlayers.Clear();
    }

    public static bool IsTeammate(ulong id) => IsActive && _wakuuPlayers.Contains(id);

    public static bool Controls(Player player)
    {
        if (!IsActive)
        {
            return false;
        }

        return Preset == WakuuModePreset.AllWakuu
            || _wakuuPlayers.Contains(player.NetId);
    }
}
