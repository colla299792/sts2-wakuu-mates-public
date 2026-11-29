using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Multiplayer.Game;

namespace WakuuPilotDemo;

// Target: EventSynchronizer.ChooseOptionForEvent(Player, int). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Carry the chosen seat through each asynchronous event option handler.
[HarmonyPatch(typeof(EventSynchronizer), "ChooseOptionForEvent", [typeof(Player), typeof(int)])]
internal static class EventSynchronizerChoiceContextPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(
        typeof(EventSynchronizer),
        "ChooseOptionForEvent",
        [typeof(Player), typeof(int)]);

    private static void Prefix(Player player, out Player? __state)
    {
        __state = WakuuSeatChoice.Owner.Value;
        if (WakuuMode.IsActive)
        {
            WakuuSeatChoice.Owner.Value = player;
        }
    }

    private static void Postfix(Player? __state)
    {
        if (WakuuMode.IsActive)
        {
            WakuuSeatChoice.Owner.Value = __state;
        }
    }
}
