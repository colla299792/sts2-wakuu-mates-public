using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: NRestSiteRoom.ExtinguishFireIfAble(). R4, v0.114.0.
// Purpose: Keep the campfire lit while another living seat can still select an option.
[HarmonyPatch(typeof(NRestSiteRoom), "ExtinguishFireIfAble")]
internal static class NRestSiteRoomPartyFirePatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(NRestSiteRoom), "ExtinguishFireIfAble", []);

    private static bool Prefix(NRestSiteRoom __instance)
    {
        if (!WakuuMode.IsActive)
        {
            return true;
        }

        var synchronizer = RunManager.Instance.RestSiteSynchronizer;
        return !__instance.Characters.Any(character => !character.Player.Creature.IsDead
            && synchronizer.GetOptionsForPlayer(character.Player).Any(option => option.IsEnabled));
    }
}
