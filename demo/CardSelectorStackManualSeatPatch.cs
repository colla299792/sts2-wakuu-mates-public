using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.TestSupport;

namespace WakuuPilotDemo;

// Target: CardSelectorStack.GetSelector(Player). R4, v0.114.0.
// Purpose: Let manual fire and shop decisions open the native card picker for that seat.
[HarmonyPatch(typeof(CardSelectorStack), nameof(CardSelectorStack.GetSelector), [typeof(Player)])]
internal static class CardSelectorStackManualSeatPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(CardSelectorStack),
        nameof(CardSelectorStack.GetSelector), [typeof(Player)]);

    private static void Postfix(Player player, ref ICardSelector? __result)
    {
        if (WakuuMode.IsActive && ReferenceEquals(WakuuSeatChoice.ManualOwner.Value, player)
            && __result is VakuuCardSelector)
        {
            __result = null;
        }
    }
}
