using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace WakuuPilotDemo;

// Combat sync replaces potion models without raising the belt change events that the display listens to.
[HarmonyPatch(typeof(Player), nameof(Player.SyncWithSerializedPlayer), [typeof(SerializablePlayer)])]
internal static class PlayerTeammatePotionDisplaySyncPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(Player),
        nameof(Player.SyncWithSerializedPlayer), [typeof(SerializablePlayer)]);

    private static void Postfix(Player __instance)
    {
        if (!WakuuMode.IsActive || !WakuuMode.IsTeammate(__instance.NetId))
        {
            return;
        }

        var display = NPotionHolderTeammateActionsPatch.FindDisplay(__instance);
        if (display?.HasMethod("RefreshPotions") == true)
        {
            display.Call("RefreshPotions");
        }
    }
}
