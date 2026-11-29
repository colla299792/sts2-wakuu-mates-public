using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Relics;

namespace WakuuPilotDemo;

// Target: WhisperingEarring.AfterAutoPrePlayPhaseEnteredLate
// Purpose: Skip the one-shot native callback only for explicitly configured demo seats.
// Requirement: R2. Verified game version: v0.114.0.
[HarmonyPatch(typeof(WhisperingEarring), nameof(WhisperingEarring.AfterAutoPrePlayPhaseEnteredLate))]
internal static class WhisperingEarringPilotDemoPatch
{
    private static bool Prepare()
    {
        MethodInfo? target = AccessTools.Method(
            typeof(WhisperingEarring),
            nameof(WhisperingEarring.AfterAutoPrePlayPhaseEnteredLate),
            [typeof(PlayerChoiceContext), typeof(Player)]);

        if (target != null)
        {
            MethodInfo? hookTarget = AccessTools.Method(
                typeof(Hook),
                nameof(Hook.AfterAutoPrePlayPhaseEntered),
                [typeof(HookPlayerChoiceContext), typeof(ICombatState), typeof(Player)]);
            FieldInfo? playerIdField = AccessTools.Field(typeof(HookPlayerChoiceContext), "_localPlayerId");
            if (hookTarget != null && playerIdField != null)
            {
                return true;
            }
        }

        Log.Error("[WakuuMate] Pilot demo could not validate the earring and pre-play hook targets. Native earring behavior remains unchanged.");
        return false;
    }

    private static bool Prefix(PlayerChoiceContext choiceContext, Player player)
    {
        if (!WakuuMode.IsActive)
        {
            return true;
        }

        return !WakuuMode.Controls(player);
    }
}
