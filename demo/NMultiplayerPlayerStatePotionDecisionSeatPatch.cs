using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace WakuuPilotDemo;

// Target: NMultiplayerPlayerState.OnPotionProcured(PotionModel). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Preserve the teammate's potion-acquired notification when the selected-seat context marks that teammate local.
[HarmonyPatch(typeof(NMultiplayerPlayerState), "OnPotionProcured", [typeof(PotionModel)])]
internal static class NMultiplayerPlayerStatePotionDecisionSeatPatch
{
    private static Func<NMultiplayerPlayerState, PotionModel, Task>? _animatePotionObtained;

    private static bool Prepare()
    {
        MethodInfo? target = AccessTools.Method(
            typeof(NMultiplayerPlayerState),
            "OnPotionProcured",
            [typeof(PotionModel)]);
        MethodInfo? animation = AccessTools.Method(
            typeof(NMultiplayerPlayerState),
            "AnimatePotionObtained",
            [typeof(PotionModel)]);

        if (target == null || animation == null)
        {
            Log.Error("[WakuuMate] Teammate potion-acquired notification target was not found.");
            return false;
        }

        _animatePotionObtained = animation.CreateDelegate<
            Func<NMultiplayerPlayerState, PotionModel, Task>>();
        return true;
    }

    private static bool Prefix(NMultiplayerPlayerState __instance, PotionModel potion)
    {
        if (!WakuuMode.IsActive
            || WakuuSeatChoice.Owner.Value is not { } owner
            || owner.NetId != __instance.Player.NetId
            || !ReferenceEquals(potion.Owner, owner)
            || !WakuuMode.IsTeammate(owner.NetId))
        {
            return true;
        }

        TaskHelper.RunSafely(_animatePotionObtained!(__instance, potion));
        return false;
    }
}
