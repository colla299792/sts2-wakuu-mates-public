using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace WakuuPilotDemo;

internal static class WakuuRewardQueue
{
    private static readonly FieldInfo? RewardsScreenSetField = AccessTools.Field(
        typeof(NRewardsScreen),
        "_rewardsSet");
    private static readonly Queue<RewardsSet> Pending = new();
    internal static RewardsSet? Current { get; private set; }
    internal static NRewardsScreen? Screen { get; private set; }
    internal static bool HasPending => Current != null || Pending.Count > 0;

    internal static bool ValidateRewardsScreenTarget()
    {
        if (RewardsScreenSetField != null)
        {
            return true;
        }

        Log.Error("[WakuuMate] NRewardsScreen._rewardsSet was not found. Teammate reward routing is disabled.");
        return false;
    }

    internal static bool TryGetVisibleTeammateSet(out RewardsSet? set)
    {
        set = null;
        if (!WakuuMode.IsActive
            || NOverlayStack.Instance?.Peek() is not NRewardsScreen screen
            || RewardsScreenSetField?.GetValue(screen) is not RewardsSet visibleSet
            || !WakuuMode.IsTeammate(visibleSet.Player.NetId))
        {
            return false;
        }

        set = visibleSet;
        return true;
    }

    internal static void Queue(RewardsSet set)
    {
        if (set.Room is not CombatRoom
            || !WakuuMode.IsTeammate(set.Player.NetId)
            || RunManager.Instance.RewardsSetSynchronizer.IsRewardsSetCompleted(set))
        {
            return;
        }

        Pending.Enqueue(set);
        // Let Offer finish opening the host terminal screen before pushing a teammate overlay.
        Callable.From(ShowNext).CallDeferred();
    }

    private static void ShowNext()
    {
        if (!WakuuMode.IsActive || Current != null)
        {
            return;
        }

        while (Pending.TryDequeue(out var set))
        {
            if (set.Player.RunState.CurrentRoom != set.Room ||
                RunManager.Instance.RewardsSetSynchronizer.IsRewardsSetCompleted(set))
            {
                continue;
            }

            Current = set;
            var screen = NRewardsScreen.ShowScreen(set, isTerminal: false, set.Player.RunState);
            Screen = screen;
            screen.TreeExited += () => OnScreenClosed(set);
            screen.GetNodeOrNull<MegaLabel>("%HeaderLabel")?.SetTextAutoSize($"席位 {set.Player.NetId} · 战斗奖励");
            Log.Info($"[WakuuMate] Showing rewards for seat {set.Player.NetId}, set {set.Id}.");
            return;
        }
    }

    private static void OnScreenClosed(RewardsSet set)
    {
        if (!ReferenceEquals(Current, set))
        {
            return;
        }

        Current = null;
        Screen = null;
        WakuuSettingsRegistration.Debug($"Closed rewards for seat {set.Player.NetId}, set {set.Id}.");
        Callable.From(ShowNext).CallDeferred();
    }

    internal static void Clear()
    {
        Current = null;
        Screen = null;
        Pending.Clear();
    }
}
