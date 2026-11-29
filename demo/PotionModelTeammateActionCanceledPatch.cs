using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Potions;

namespace WakuuPilotDemo;

// Native cancellation resets the host's belt. Reset the teammate's display holder as well.
[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.AfterUsageCanceled))]
internal static class PotionModelTeammateActionCanceledPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(PotionModel),
        nameof(PotionModel.AfterUsageCanceled), []);

    private static void Postfix(PotionModel __instance)
    {
        if (!WakuuMode.IsActive || !WakuuMode.IsTeammate(__instance.Owner.NetId)
            || NPotionHolderTeammateActionsPatch.FindDisplay(__instance.Owner) is not { } display)
        {
            return;
        }

        var holder = display.GetChildren()
            .Where(slot => !slot.IsQueuedForDeletion())
            .SelectMany(slot => slot.GetChildren().OfType<NPotionHolder>())
            .FirstOrDefault(candidate => ReferenceEquals(candidate.Potion?.Model, __instance));
        holder?.CancelPotionUseOrDiscard();
    }
}
