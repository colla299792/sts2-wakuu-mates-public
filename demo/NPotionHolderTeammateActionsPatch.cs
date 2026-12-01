using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Multiplayer Potion View 0.4.0 uses read-only NPotionHolders in its player-frame display.
[HarmonyPatch(typeof(NPotionHolder), "OnRelease")]
internal static class NPotionHolderTeammateActionsPatch
{
    private const string DisplayType =
        "STS2MultiPlayerPotionView.Patches.NMultiplayerPlayerStatePatch+PotionDisplayContainer";
    private static Action<NPotionHolder> _openPotionPopup = null!;

    private static bool Prepare()
    {
        if (!DemoPatchTarget.Has(typeof(NPotionHolder), "OnRelease", [], "_isUsable", "_popup")
            || !DemoPatchTarget.Has(typeof(NPotionHolder), "OpenPotionPopup", []))
        {
            return false;
        }

        _openPotionPopup = AccessTools.Method(typeof(NPotionHolder), "OpenPotionPopup", [])
            .CreateDelegate<Action<NPotionHolder>>();
        return true;
    }

    private static void Postfix(NPotionHolder __instance, bool ____isUsable, NPotionPopup? ____popup)
    {
        if (!WakuuMode.IsActive || ____isUsable
            || Input.IsKeyPressed(Key.Alt)
            || __instance.Potion?.Model is not { } potion
            || !IsTeammateDisplayHolder(__instance)
            || potion.Owner.GetPotionSlotIndex(potion) < 0
            || potion.IsQueued
            || NTargetManager.Instance?.IsInSelection == true
            || RunManager.Instance.NetService is not WakuuLoopbackHostGameService)
        {
            return;
        }

        if (!GodotObject.IsInstanceValid(____popup) || ____popup!.IsMarkedForRemoval)
        {
            _openPotionPopup(__instance);
        }

        __instance.GetViewport().SetInputAsHandled();
    }

    internal static bool IsPotionViewDisplay(Node node) => node.GetType().FullName == DisplayType;

    internal static bool IsTeammateDisplayHolder(NPotionHolder holder) =>
        holder.Potion?.Model.Owner is { } player
        && WakuuMode.IsTeammate(player.NetId)
        && holder.GetParent()?.GetParent() is { } display
        && IsPotionViewDisplay(display)
        && display.GetParent() is NMultiplayerPlayerState frame
        && ReferenceEquals(frame.Player, player);

    internal static Node? FindDisplay(Player player)
    {
        var frames = NRun.Instance?.GlobalUi.MultiplayerPlayerContainer;
        var frame = frames?.GetChildren().OfType<NMultiplayerPlayerState>()
            .FirstOrDefault(state => ReferenceEquals(state.Player, player));
        return frame?.GetChildren().FirstOrDefault(IsPotionViewDisplay);
    }
}
