using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace WakuuPilotDemo;

// Target: NMultiplayerPlayerState.OnRelicObtained(RelicModel). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Preserve the teammate's relic-acquired notification when the selected-seat context marks that teammate local.
[HarmonyPatch(typeof(NMultiplayerPlayerState), "OnRelicObtained", [typeof(RelicModel)])]
internal static class NMultiplayerPlayerStateRelicDecisionSeatPatch
{
    private static Func<NMultiplayerPlayerState, RelicModel, Task>? _animateRelicObtained;

    private static bool Prepare()
    {
        MethodInfo? target = AccessTools.Method(
            typeof(NMultiplayerPlayerState),
            "OnRelicObtained",
            [typeof(RelicModel)]);
        MethodInfo? animation = AccessTools.Method(
            typeof(NMultiplayerPlayerState),
            "AnimateRelicObtained",
            [typeof(RelicModel)]);

        if (target == null || animation == null)
        {
            Log.Error("[WakuuMate] Teammate relic-acquired notification target was not found.");
            return false;
        }

        _animateRelicObtained = animation.CreateDelegate<
            Func<NMultiplayerPlayerState, RelicModel, Task>>();
        return true;
    }

    private static bool Prefix(NMultiplayerPlayerState __instance, RelicModel relic)
    {
        if (!WakuuMode.IsActive
            || WakuuSeatChoice.Owner.Value is not { } owner
            || owner.NetId != __instance.Player.NetId
            || !ReferenceEquals(relic.Owner, owner)
            || !WakuuMode.IsTeammate(owner.NetId))
        {
            return true;
        }

        TaskHelper.RunSafely(_animateRelicObtained!(__instance, relic));
        return false;
    }
}
