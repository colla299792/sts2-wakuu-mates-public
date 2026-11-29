using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Logging;

namespace WakuuPilotDemo;

// Hook.AfterAutoPrePlayPhaseEntered: run the pilot after native hooks with a seat-specific choice context. R2/R5, v0.114.0.
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterAutoPrePlayPhaseEntered))]
internal static class HookAfterAutoPrePlayPhasePilotDemoPatch
{
    private static FieldInfo? _localPlayerIdField;

    private static bool Prepare()
    {
        if (!DemoPatchTarget.Has(typeof(Hook), nameof(Hook.AfterAutoPrePlayPhaseEntered),
            [typeof(HookPlayerChoiceContext), typeof(ICombatState), typeof(Player)]))
        {
            return false;
        }

        _localPlayerIdField = AccessTools.Field(typeof(HookPlayerChoiceContext), "_localPlayerId");
        if (_localPlayerIdField == null)
        {
            Log.Error("[WakuuMate] Pilot demo could not find HookPlayerChoiceContext._localPlayerId. Autopilot is disabled.");
            return false;
        }

        return true;
    }

    private static void Prefix(HookPlayerChoiceContext playerChoiceContext,
        ICombatState combatState, Player player, out bool __state)
    {
        __state = false;
        if (!WakuuMode.IsActive || !WakuuMode.Controls(player))
        {
            return;
        }

        try
        {
            WakuuCardSelection.EnsureRunSelectors(combatState.Players);
            // Scope the acting seat to choice synchronization so the host still owns the combat UI.
            _localPlayerIdField!.SetValue(playerChoiceContext, player.NetId);
            __state = true;
        }
        catch (Exception exception)
        {
            Log.Error($"[WakuuMate] Pilot demo could not prepare the choice context for {player.NetId}. {exception}");
        }
    }

    private static void Postfix(ref Task __result, HookPlayerChoiceContext playerChoiceContext,
        ICombatState combatState, Player player, bool __state)
    {
        if (!WakuuMode.IsActive || !__state)
        {
            return;
        }

        __result = RunAfterNativeHooks(__result, playerChoiceContext, combatState, player);
    }

    private static async Task RunAfterNativeHooks(Task nativeHooks,
        HookPlayerChoiceContext choiceContext, ICombatState combatState, Player player)
    {
        await nativeHooks;
        await WakuuPilotDemo.RunTurnAsync(choiceContext, combatState, player);
    }
}
