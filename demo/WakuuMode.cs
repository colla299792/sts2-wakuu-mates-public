using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Platform;

namespace WakuuPilotDemo;

internal static class WakuuMode
{
    private static readonly string[] TeammateNames = ["蛊障技弃人", "故障机器人", "骨掌击契人"];
    private static Dictionary<ulong, int> _teammateSlots = [];
    private static ulong _hostPlayerId;
    private static string _hostName = "玩家";

    public static bool IsActive { get; private set; }

    public static WakuuModePreset Preset { get; private set; } = WakuuModePreset.WakuuMates;

    public static void Begin(
        ulong humanPlayerId,
        IEnumerable<ulong> playerIds,
        WakuuModePreset preset)
    {
        _hostPlayerId = humanPlayerId;
        _hostName = GetLocalPlayerName();
        _teammateSlots = playerIds.Where(playerId => playerId != humanPlayerId)
            .Distinct()
            .Select((playerId, slot) => (playerId, slot))
            .ToDictionary(teammate => teammate.playerId, teammate => teammate.slot);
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
        _teammateSlots.Clear();
        _hostName = "玩家";
    }

    public static bool IsTeammate(ulong id) => IsActive && _teammateSlots.ContainsKey(id);

    internal static string? GetPlayerName(ulong playerId)
    {
        if (!IsActive)
        {
            return null;
        }

        if (playerId == _hostPlayerId)
        {
            return _hostName;
        }

        return _teammateSlots.TryGetValue(playerId, out int slot)
            ? TeammateNames.ElementAtOrDefault(slot)
            : null;
    }

    private static string GetLocalPlayerName()
    {
        PlatformType platform = PlatformUtil.PrimaryPlatform;
        if (platform == PlatformType.None)
        {
            return "玩家";
        }

        ulong localPlayerId = PlatformUtil.GetLocalPlayerId(platform);
        string name = PlatformUtil.GetPlayerNameRaw(platform, localPlayerId);
        return string.IsNullOrWhiteSpace(name) || name == localPlayerId.ToString() ? "玩家" : name;
    }

    public static bool Controls(Player player)
    {
        if (!IsActive)
        {
            return false;
        }

        return Preset == WakuuModePreset.AllWakuu
            || _teammateSlots.ContainsKey(player.NetId);
    }
}
