using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace WakuuPilotDemo;

// Target: NRestSiteRoom.AfterSelectingOptionAsync(RestSiteOption). R4, v0.114.0.
// Purpose: Keep the current seat while the room is fading out and rebuilding its choices.
[HarmonyPatch(typeof(NRestSiteRoom), "AfterSelectingOptionAsync", [typeof(RestSiteOption)])]
internal static class NRestSiteRoomDecisionAnimationPatch
{
    private static NRestSiteRoom? _room;
    private static Task? _animation;

    private static bool Prepare() => DemoPatchTarget.Has(typeof(NRestSiteRoom),
        "AfterSelectingOptionAsync", [typeof(RestSiteOption)]);

    private static void Postfix(NRestSiteRoom __instance, Task __result)
    {
        if (WakuuMode.IsActive)
        {
            _room = __instance;
            _animation = __result;
        }
    }

    internal static bool IsAnimating(NRestSiteRoom room) =>
        ReferenceEquals(_room, room) && _animation is { IsCompleted: false };
}
