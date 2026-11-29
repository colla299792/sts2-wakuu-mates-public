using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace WakuuPilotDemo;

// Target: NRelicInventory.AnimateRelic(RelicModel, Vector2?, Vector2?). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Keep teammate relics out of the host-only relic inventory animation path.
[HarmonyPatch(typeof(NRelicInventory), nameof(NRelicInventory.AnimateRelic), [typeof(RelicModel), typeof(Vector2?), typeof(Vector2?)])]
internal static class NRelicInventoryDecisionSeatPatch
{
    private static bool Prepare()
    {
        return DemoPatchTarget.Has(
            typeof(NRelicInventory),
            nameof(NRelicInventory.AnimateRelic),
            [typeof(RelicModel), typeof(Vector2?), typeof(Vector2?)]);
    }

    private static bool Prefix(RelicModel relic)
    {
        return !WakuuMode.IsActive || !WakuuMode.IsTeammate(relic.Owner.NetId);
    }
}
