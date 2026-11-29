using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game.Sync;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: RestSiteSynchronizer.BeforeLocalRestSiteExited(). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Complete remaining rest-site options for every simulated teammate before the host exits the room.
[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.BeforeLocalRestSiteExited))]
internal static class RestSiteSynchronizerExitDecisionSeatsPatch
{
    private static readonly FieldInfo? PlayerCollectionField = AccessTools.Field(
        typeof(RestSiteSynchronizer),
        "_playerCollection");
    private static readonly FieldInfo? MessageBufferField = AccessTools.Field(
        typeof(RestSiteSynchronizer),
        "_messageBuffer");
    private static Action<RestSiteSynchronizer, RestSiteSkippedMessage, ulong>? _handleSkippedMessage;

    private static bool Prepare()
    {
        MethodInfo? target = AccessTools.Method(
            typeof(RestSiteSynchronizer),
            nameof(RestSiteSynchronizer.BeforeLocalRestSiteExited),
            Type.EmptyTypes);
        MethodInfo? handler = AccessTools.Method(
            typeof(RestSiteSynchronizer),
            "HandleRestSiteSkippedMessage",
            [typeof(RestSiteSkippedMessage), typeof(ulong)]);

        if (target == null || handler == null || PlayerCollectionField == null || MessageBufferField == null)
        {
            Log.Error("[WakuuMate] Rest-site exit completion target was not found.");
            return false;
        }

        _handleSkippedMessage = handler.CreateDelegate<
            Action<RestSiteSynchronizer, RestSiteSkippedMessage, ulong>>();
        return true;
    }

    private static void Prefix(RestSiteSynchronizer __instance)
    {
        if (!WakuuMode.IsActive
            || PlayerCollectionField?.GetValue(__instance) is not IPlayerCollection players
            || MessageBufferField?.GetValue(__instance) is not RunLocationTargetedMessageBuffer messageBuffer)
        {
            return;
        }

        var message = new RestSiteSkippedMessage { Location = messageBuffer.CurrentLocation };
        foreach (Player player in players.Players)
        {
            if (WakuuMode.IsTeammate(player.NetId))
            {
                _handleSkippedMessage!(__instance, message, player.NetId);
            }
            else
            {
                RestSiteSynchronizerDecisionSeatPatch.Bind(__instance, player.NetId);
            }
        }
    }
}
