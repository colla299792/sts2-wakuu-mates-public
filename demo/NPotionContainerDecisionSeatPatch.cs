using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Potions;

namespace WakuuPilotDemo;

// Target: NPotionContainer.AnimatePotion(PotionModel, Vector2?). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Keep teammate potions out of the host-only potion bar animation path.
[HarmonyPatch(typeof(NPotionContainer), nameof(NPotionContainer.AnimatePotion), [typeof(PotionModel), typeof(Godot.Vector2?)])]
internal static class NPotionContainerDecisionSeatPatch
{
    private static bool Prepare()
    {
        return DemoPatchTarget.Has(
            typeof(NPotionContainer),
            nameof(NPotionContainer.AnimatePotion),
            [typeof(PotionModel), typeof(Godot.Vector2?)]);
    }

    private static bool Prefix(PotionModel potion)
    {
        return !WakuuMode.IsActive || !WakuuMode.IsTeammate(potion.Owner.NetId);
    }
}
