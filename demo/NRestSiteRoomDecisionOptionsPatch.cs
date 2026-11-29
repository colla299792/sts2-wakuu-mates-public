using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: NRestSiteRoom.UpdateRestSiteOptions(). R4, v0.114.0.
// Purpose: Remove stale buttons before building the next seat's options and restore their visibility on switch.
[HarmonyPatch(typeof(NRestSiteRoom), "UpdateRestSiteOptions")]
internal static class NRestSiteRoomDecisionOptionsPatch
{
    private static MethodInfo? _updateOptions;

    private static bool Prepare()
    {
        if (!DemoPatchTarget.Has(typeof(NRestSiteRoom), "UpdateRestSiteOptions", [], "_lastFocused", "_choicesContainer"))
        {
            return false;
        }

        _updateOptions = AccessTools.Method(typeof(NRestSiteRoom), "UpdateRestSiteOptions", []);
        return true;
    }

    private static void Prefix(NRestSiteRoom __instance, Control ____choicesContainer, ref Control? ____lastFocused)
    {
        if (!WakuuMode.IsActive || !__instance.IsInsideTree())
        {
            return;
        }

        ____lastFocused = null;
        foreach (Node child in ____choicesContainer.GetChildren())
        {
            child.QueueFree();
            ____choicesContainer.RemoveChild(child);
        }
    }

    internal static bool Refresh(NRestSiteRoom room)
    {
        if (_updateOptions == null || room.GetNodeOrNull<Control>("%ChoicesScreen") is not { } choices)
        {
            return false;
        }

        foreach (var character in room.Characters)
        {
            character.ShowHoveredRestSiteOption(null);
        }

        _updateOptions.Invoke(room, null);
        choices.Modulate = room.Options.Count > 0 ? Colors.White : Colors.Transparent;
        room.FadeOutOptionDescription();
        return true;
    }
}
