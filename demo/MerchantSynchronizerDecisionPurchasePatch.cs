using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace WakuuPilotDemo;

// Target: MerchantSynchronizer.PurchaseLocalEntry(MerchantEntry). R4, v0.114.0.
// Purpose: Charge the displayed seat and let its purchases open the native selection UI.
[HarmonyPatch(typeof(MerchantSynchronizer), nameof(MerchantSynchronizer.PurchaseLocalEntry))]
internal static class MerchantSynchronizerDecisionPurchasePatch
{
    private static Task<bool>? _purchase;

    private static bool Prepare() => DemoPatchTarget.Has(typeof(MerchantSynchronizer),
        nameof(MerchantSynchronizer.PurchaseLocalEntry), [typeof(MerchantEntry)]);

    internal static bool IsPurchasing => _purchase is { IsCompleted: false };

    private static bool Prefix(MerchantSynchronizer __instance, MerchantEntry entry, ref Task<bool> __result)
    {
        if (!WakuuMode.IsActive || NMerchantRoom.Instance?.Inventory is not { IsOpen: true } screen)
        {
            return true;
        }

        if (IsPurchasing || entry == null || entry.Id is not uint id || entry.Player.Creature.IsDead
            || screen.Inventory is not { } stock || !ReferenceEquals(stock.Player, entry.Player)
            || !ReferenceEquals(stock, __instance.GetInventoryFor(entry.Player))
            || !stock.AllEntries.Contains(entry))
        {
            __result = Task.FromResult(false);
            return false;
        }

        __result = _purchase = Purchase(stock, id);
        return false;
    }

    private static async Task<bool> Purchase(MerchantInventory stock, uint id)
    {
        if (!stock.TryBeginPurchase())
        {
            return false;
        }

        try
        {
            bool purchased = await WakuuSeatChoice.RunManual(stock.Player,
                () => stock.TryPurchaseEntryWithIdUnsynchronized(id));
            WakuuSettingsRegistration.Debug($"Merchant purchase for seat {stock.Player.NetId}, entry {id}: {purchased}.");
            return purchased;
        }
        finally
        {
            stock.EndPurchase();
        }
    }
}
