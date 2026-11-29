using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game.Flavor;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: RestSiteSynchronizer.LocalOptionHovered(RestSiteOption). R4, v0.114.0.
// Purpose: Route hover indicators using the option list of the seat displayed by the buttons.
[HarmonyPatch(typeof(RestSiteSynchronizer), nameof(RestSiteSynchronizer.LocalOptionHovered))]
internal static class RestSiteSynchronizerSeatHoverPatch
{
    private const string HandlerName = "HandleRestSiteOptionHoveredMessage";
    private static Action<RestSiteSynchronizer, RestSiteOptionHoveredMessage, ulong> _handle = null!;

    private static bool Prepare()
    {
        var type = typeof(RestSiteSynchronizer);
        if (!DemoPatchTarget.Has(type, nameof(RestSiteSynchronizer.LocalOptionHovered), [typeof(RestSiteOption)], "_playerCollection")
            || !DemoPatchTarget.Has(type, HandlerName, [typeof(RestSiteOptionHoveredMessage), typeof(ulong)]))
        {
            return false;
        }

        _handle = AccessTools.Method(type, HandlerName, [typeof(RestSiteOptionHoveredMessage), typeof(ulong)])
            .CreateDelegate<Action<RestSiteSynchronizer, RestSiteOptionHoveredMessage, ulong>>();
        return true;
    }

    private static bool Prefix(RestSiteSynchronizer __instance, IPlayerCollection ____playerCollection,
        RestSiteOption? option)
    {
        if (!WakuuMode.IsActive || WakuuDecisionSeat.Resolve(____playerCollection.Players) is not { } player)
        {
            return true;
        }

        int index = -1;
        if (option != null)
        {
            var options = __instance.GetOptionsForPlayer(player);
            for (int i = 0; i < options.Count; i++)
            {
                if (ReferenceEquals(options[i], option))
                {
                    index = i;
                    break;
                }
            }
        }

        _handle(__instance, new RestSiteOptionHoveredMessage { optionIndex = index < 0 ? null : (uint)index }, player.NetId);
        return false;
    }
}
