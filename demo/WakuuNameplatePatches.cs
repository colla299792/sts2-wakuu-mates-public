using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace WakuuPilotDemo;

// Other mods can compile these UI methods before the shared name lookup is patched.
[HarmonyPatch(typeof(NRemoteLobbyPlayer), "RefreshVisuals")]
internal static class NRemoteLobbyPlayerWakuuNamePatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(NRemoteLobbyPlayer),
        "RefreshVisuals", [], "_platform", "_isSingleplayer", "_nameplateLabel");

    private static void Postfix(
        NRemoteLobbyPlayer __instance,
        PlatformType ____platform,
        bool ____isSingleplayer,
        MegaLabel ____nameplateLabel)
    {
        if (____platform == PlatformType.None && !____isSingleplayer
            && WakuuMode.GetPlayerName(__instance.PlayerId) is { } name)
        {
            ____nameplateLabel.SetTextAutoSize(name);
        }
    }
}

[HarmonyPatch(typeof(NMultiplayerPlayerState), nameof(NMultiplayerPlayerState._Ready))]
internal static class NMultiplayerPlayerStateWakuuNamePatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(NMultiplayerPlayerState),
        nameof(NMultiplayerPlayerState._Ready), [], "_nameplateLabel");

    private static void Postfix(NMultiplayerPlayerState __instance, MegaLabel ____nameplateLabel)
    {
        if (RunManager.Instance.NetService is WakuuLoopbackHostGameService
            && WakuuMode.GetPlayerName(__instance.Player.NetId) is { } name)
        {
            ____nameplateLabel.SetTextAutoSize(name);
        }
    }
}
