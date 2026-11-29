using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;

namespace WakuuPilotDemo;

// LocalContext.IsMe(Player): route native choice UI only within the simulated seat's async action. R2/R3, v0.113.1.
[HarmonyPatch(typeof(LocalContext), nameof(LocalContext.IsMe), [typeof(Player)])]
internal static class LocalContextSeatChoicePatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(LocalContext),
        nameof(LocalContext.IsMe), [typeof(Player)]);

    private static bool Prefix(Player? player, ref bool __result)
    {
        if (!WakuuMode.IsActive || WakuuSeatChoice.Owner.Value is not { } owner)
        {
            return true;
        }

        __result = ReferenceEquals(player, owner);
        return false;
    }
}

internal static class WakuuSeatChoice
{
    internal static readonly AsyncLocal<Player?> Owner = new();
    internal static readonly AsyncLocal<Player?> ManualOwner = new();

    internal static async Task<T> RunManual<T>(Player player, Func<Task<T>> action)
    {
        Player? previousOwner = Owner.Value;
        Player? previousManualOwner = ManualOwner.Value;
        Owner.Value = player;
        ManualOwner.Value = player;
        try
        {
            return await action();
        }
        finally
        {
            ManualOwner.Value = previousManualOwner;
            Owner.Value = previousOwner;
        }
    }

    internal static async Task Run(Player player, Func<Task> action)
    {
        var previous = Owner.Value;
        Owner.Value = player;
        try
        {
            await action();
        }
        finally
        {
            Owner.Value = previous;
        }
    }
}
