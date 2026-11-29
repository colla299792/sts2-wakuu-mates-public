using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace WakuuPilotDemo;

// Target: NMultiplayerPlayerStateContainer._Input(InputEvent). R4, v0.114.0.
// Purpose: Let the player select a decision seat by right-clicking its multiplayer character frame.
[HarmonyPatch(typeof(NMultiplayerPlayerStateContainer), nameof(NMultiplayerPlayerStateContainer._Input), [typeof(InputEvent)])]
internal static class NMultiplayerPlayerStateContainerDecisionSeatPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(
        typeof(NMultiplayerPlayerStateContainer),
        nameof(NMultiplayerPlayerStateContainer._Input),
        [typeof(InputEvent)]);

    private static void Postfix(
        NMultiplayerPlayerStateContainer __instance,
        InputEvent inputEvent)
    {
        if (!WakuuMode.IsActive
            || inputEvent is not InputEventMouseButton mouseButton
            || mouseButton.ButtonIndex != MouseButton.Right
            || !mouseButton.Pressed)
        {
            return;
        }

        NRun? run = NRun.Instance;
        var activeScreen = ActiveScreenContext.Instance.GetCurrentScreen();
        bool inRestSite = run?.RestSiteRoom is { } restSite && ReferenceEquals(restSite, activeScreen);
        bool inMerchant = run?.MerchantRoom is { } merchant
            && (ReferenceEquals(merchant, activeScreen) || ReferenceEquals(merchant.Inventory, activeScreen));
        if (run?.EventRoom == null && run?.TreasureRoom == null && !inRestSite && !inMerchant)
        {
            return;
        }

        foreach (NMultiplayerPlayerState state in __instance.GetChildren().OfType<NMultiplayerPlayerState>())
        {
            if (!state.Visible
                || !state.Hitbox.Visible
                || !state.Hitbox.GetGlobalRect().HasPoint(mouseButton.GlobalPosition))
            {
                continue;
            }

            if (WakuuDecisionSeat.Select(state.Player))
            {
                __instance.GetViewport().SetInputAsHandled();
            }
            return;
        }
    }
}
