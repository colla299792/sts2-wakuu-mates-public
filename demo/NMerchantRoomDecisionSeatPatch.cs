using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace WakuuPilotDemo;

// Target: NMerchantRoom._Ready(). R4, v0.114.0.
// Purpose: Start the shop with the seat whose inventory is displayed and show that seat's balance.
[HarmonyPatch(typeof(NMerchantRoom), nameof(NMerchantRoom._Ready))]
internal static class NMerchantRoomDecisionSeatPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(NMerchantRoom), nameof(NMerchantRoom._Ready), []);

    private static void Postfix(NMerchantRoom __instance)
    {
        if (!WakuuMode.IsActive || __instance.Inventory?.Inventory?.Player is not { } player)
        {
            return;
        }

        WakuuDecisionSeat.Reset(player.NetId);
        WakuuDecisionSeat.RefreshNameplates(player.NetId);
        WakuuMerchantSeat.AddBalance(__instance.Inventory, player);
    }
}
