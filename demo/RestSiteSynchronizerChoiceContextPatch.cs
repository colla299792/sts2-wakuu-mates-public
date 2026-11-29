using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: RestSiteSynchronizer.ChooseLocalOption(int). R4, v0.114.0.
// Purpose: Submit the selected seat's choice through the native per-player handler.
[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.ChooseLocalOption), [typeof(int)])]
internal static class RestSiteSynchronizerChoiceContextPatch
{
    private static Func<RestSiteSynchronizer, Player, int, Task<bool>> _chooseOption = null!;
    private static RestSiteSynchronizer? _choosingSynchronizer;
    private static Task<bool>? _choice;

    private static bool Prepare()
    {
        var type = typeof(RestSiteSynchronizer);
        if (!DemoPatchTarget.Has(type, nameof(RestSiteSynchronizer.ChooseLocalOption), [typeof(int)], "_playerCollection")
            || !DemoPatchTarget.Has(type, "ChooseOption", [typeof(Player), typeof(int)]))
        {
            return false;
        }

        _chooseOption = AccessTools.Method(type, "ChooseOption", [typeof(Player), typeof(int)])
            .CreateDelegate<Func<RestSiteSynchronizer, Player, int, Task<bool>>>();
        return true;
    }

    private static bool Prefix(RestSiteSynchronizer __instance, IPlayerCollection ____playerCollection,
        int index, ref Task<bool> __result)
    {
        if (!WakuuMode.IsActive || WakuuDecisionSeat.Resolve(____playerCollection.Players) is not { } player)
        {
            return true;
        }

        var options = __instance.GetOptionsForPlayer(player);
        if (IsChoosing(__instance) || player.Creature.IsDead
            || index < 0 || index >= options.Count || !options[index].IsEnabled)
        {
            __result = Task.FromResult(false);
            return false;
        }

        _choosingSynchronizer = __instance;
        __result = _choice = WakuuSeatChoice.RunManual(player, () => _chooseOption(__instance, player, index));
        return false;
    }

    internal static bool IsChoosing(RestSiteSynchronizer synchronizer) =>
        ReferenceEquals(_choosingSynchronizer, synchronizer) && _choice is { IsCompleted: false };
}
