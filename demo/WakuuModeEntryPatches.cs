using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.addons.mega_text;

namespace WakuuPilotDemo;

// Target: NMultiplayerHostSubmenu.OnSubmenuOpened and OnCustomPressed
// Purpose: Add the Wakuu Mates entry to the host menu and open a local loopback custom-run lobby.
// Requirement: R1, R6. Verified game version: v0.113.1.
[HarmonyPatch]
internal static class WakuuModeEntryPatch
{
    private static MethodBase? TargetMethod() => AccessTools.Method(
        typeof(NMultiplayerHostSubmenu),
        "OnCustomPressed",
        [typeof(NButton)]);

    private static bool Prepare()
    {
        MethodInfo? target = AccessTools.Method(typeof(NMultiplayerHostSubmenu), "OnCustomPressed", [typeof(NButton)]);
        FieldInfo? submenuStackField = AccessTools.Field(typeof(NSubmenu), "_stack");
        if (target != null && submenuStackField != null)
        {
            return true;
        }

        Log.Error("[WakuuMate] Mode entry target or submenu stack field was not found. The vanilla custom-run entry remains available.");
        return false;
    }

    private static bool Prefix(NMultiplayerHostSubmenu __instance)
    {
        if (WakuuMode.IsActive || !WakuuSettingsRegistration.Current.EnableWakuuMode)
        {
            return true;
        }

        NSubmenuStack? submenuStack = AccessTools.Field(typeof(NSubmenu), "_stack")?.GetValue(__instance) as NSubmenuStack;
        if (submenuStack == null)
        {
            Log.Error("[WakuuMate] Could not open Wakuu mode because the host submenu stack was unavailable.");
            return true;
        }

        ulong? previousLocalPlayerId = LocalContext.NetId;
        NCustomRunScreen? screen = null;
        WakuuLoopbackHostGameService? netService = null;
        try
        {
            WakuuSettings settings = WakuuSettingsRegistration.Current;
            int playerCount = Math.Clamp(settings.DefaultTeammateCount, 1, 3) + 1;
            // NetSingleplayerGameService and the game's offline platform strategy both use ID 1.
            const ulong primaryPlayerId = 1;

            ulong[] playerIds = Enumerable.Range(0, playerCount)
                .Select(index => checked(primaryPlayerId + (ulong)index))
                .ToArray();
            LocalContext.NetId = primaryPlayerId;
            WakuuMode.Begin(primaryPlayerId, playerIds, settings.DefaultMode);

            netService = new WakuuLoopbackHostGameService(primaryPlayerId);
            netService.Disconnected += _ =>
            {
                WakuuCardSelection.Clear();
                WakuuMode.End();
                LocalContext.NetId = primaryPlayerId;
            };

            screen = submenuStack.GetSubmenuType<NCustomRunScreen>();
            screen.InitializeMultiplayerAsHost(netService, playerCount);
            AddLocalTeammates(screen.Lobby, playerIds.Skip(1), settings);
            submenuStack.Push(screen);
            MarkLocalTeammatesReady(screen.Lobby, playerIds.Where(playerId => playerId != primaryPlayerId));

            Log.Info($"[WakuuMate] Opened local Wakuu run lobby with {playerCount} seats.");
            return false;
        }
        catch (Exception exception)
        {
            if (screen != null)
            {
                try
                {
                    screen.Lobby.CleanUp(disconnectSession: true, NetError.InternalError);
                }
                catch (Exception cleanupException)
                {
                    Log.Error($"[WakuuMate] Lobby cleanup after initialization failure also failed. {cleanupException}");
                }
            }

            netService?.Disconnect(NetError.InternalError, now: true);

            WakuuCardSelection.Clear();
            WakuuMode.End();
            LocalContext.NetId = previousLocalPlayerId;
            Log.Error($"[WakuuMate] Could not initialize the Wakuu run lobby. {exception}");
            return true;
        }
    }

    private static void AddLocalTeammates(StartRunLobby lobby, IEnumerable<ulong> playerIds, WakuuSettings settings)
    {
        ulong? previousLocalPlayerId = LocalContext.NetId;
        try
        {
            UnlockState unlockState = SaveManager.Instance.GenerateUnlockStateFromProgress();
            SerializableUnlockState unlocks = unlockState.ToSerializable();
            CharacterModel[] unlockedCharacters = unlockState.Characters.ToArray();
            int teammateNumber = 0;
            foreach (ulong playerId in playerIds)
            {
                teammateNumber++;
                if (lobby.Players.Any(player => player.id == playerId))
                {
                    continue;
                }

                LocalContext.NetId = playerId;

                StartRunLobbyPlayer? addedPlayer = lobby.AddLocalHostPlayerInternal(
                    unlocks,
                    SaveManager.Instance.Progress.MaxMultiplayerAscension,
                    SaveManager.Instance.Progress.MaxBlitzAscension);

                if (!addedPlayer.HasValue)
                {
                    throw new InvalidOperationException($"The local run lobby rejected teammate {playerId}.");
                }

                CharacterModel character = settings.ResolveTeammateCharacter(teammateNumber, unlockedCharacters);
                if (character != addedPlayer.Value.character)
                {
                    lobby.SetLocalCharacter(character);
                }
            }
        }
        finally
        {
            LocalContext.NetId = previousLocalPlayerId;
        }
    }

    private static void MarkLocalTeammatesReady(StartRunLobby lobby, IEnumerable<ulong> playerIds)
    {
        foreach (ulong playerId in playerIds)
        {
            int playerIndex = lobby.Players.FindIndex(player => player.id == playerId);
            if (playerIndex < 0)
            {
                continue;
            }

            StartRunLobbyPlayer readyPlayer = lobby.Players[playerIndex];
            readyPlayer.isReady = true;
            lobby.Players[playerIndex] = readyPlayer;
            lobby.LobbyListener.PlayerConnected(readyPlayer);
        }
    }
}

// The entry and its label are intentionally available before a run starts.
[HarmonyPatch(typeof(NMultiplayerHostSubmenu), nameof(NMultiplayerHostSubmenu.OnSubmenuOpened))]
internal static class WakuuModeEntryLabelPatch
{
    private static bool Prepare()
    {
        MethodInfo? target = AccessTools.Method(
            typeof(NMultiplayerHostSubmenu),
            nameof(NMultiplayerHostSubmenu.OnSubmenuOpened));
        FieldInfo? customButtonField = AccessTools.Field(typeof(NMultiplayerHostSubmenu), "_customButton");
        FieldInfo? titleField = AccessTools.Field(typeof(NSubmenuButton), "_title");
        if (target != null && customButtonField != null && titleField != null)
        {
            return true;
        }

        Log.Error("[WakuuMate] Mode entry label target or button fields were not found.");
        return false;
    }

    private static void Postfix(NMultiplayerHostSubmenu __instance)
    {
        if (WakuuMode.IsActive)
        {
            return;
        }

        NSubmenuButton? customButton = AccessTools.Field(typeof(NMultiplayerHostSubmenu), "_customButton")
            ?.GetValue(__instance) as NSubmenuButton;
        MegaLabel? title = customButton == null
            ? null
            : AccessTools.Field(typeof(NSubmenuButton), "_title")?.GetValue(customButton) as MegaLabel;
        string titleText = WakuuSettingsRegistration.Current.EnableWakuuMode
            ? "瓦库队友模式"
            : new LocString("main_menu_ui", "CUSTOM_MP").GetFormattedText();
        title?.SetTextAutoSize(titleText);
    }
}

// Target: RunManager.CleanUp
// Purpose: Clear the per-run mode flag after leaving a Wakuu run.
// Requirement: R7. Verified game version: v0.113.1.
[HarmonyPatch(typeof(RunManager), nameof(RunManager.CleanUp))]
internal static class WakuuModeCleanupPatch
{
    private static bool Prepare()
    {
        MethodInfo? target = AccessTools.Method(typeof(RunManager), nameof(RunManager.CleanUp));
        if (target != null)
        {
            return true;
        }

        Log.Error("[WakuuMate] RunManager.CleanUp was not found. Mode state will be cleared when the game process exits.");
        return false;
    }

    private static void Postfix()
    {
        if (!WakuuMode.IsActive)
        {
            return;
        }

        WakuuCardSelection.Clear();
        WakuuMode.End();
    }
}
