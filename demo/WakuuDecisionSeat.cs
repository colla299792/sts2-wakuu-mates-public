using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace WakuuPilotDemo;

internal static class WakuuDecisionSeat
{
    public static ulong? CurrentPlayerId { get; private set; }

    public static void Reset(ulong playerId)
    {
        CurrentPlayerId = playerId;
    }

    public static void Clear()
    {
        CurrentPlayerId = null;
    }

    public static Player? Resolve(IEnumerable<Player> players)
    {
        if (!WakuuMode.IsActive || CurrentPlayerId is not { } playerId)
        {
            return null;
        }

        return players.FirstOrDefault(player => player.NetId == playerId);
    }

    public static bool Select(Player player)
    {
        if (!WakuuMode.IsActive)
        {
            return false;
        }

        if (CurrentPlayerId == player.NetId)
        {
            return true;
        }

        var run = NRun.Instance;
        if (run?.TreasureRoom != null
            && TreasureRoomRelicSynchronizerDecisionSeatPatch.HasPendingVote())
        {
            return false;
        }

        if (run?.MerchantRoom is { } merchant && !WakuuMerchantSeat.Show(merchant, player))
        {
            return false;
        }

        ulong? previous = CurrentPlayerId;
        if (run?.RestSiteRoom is { } restSite)
        {
            var synchronizer = RunManager.Instance.RestSiteSynchronizer;
            if (player.Creature.IsDead || RestSiteSynchronizerChoiceContextPatch.IsChoosing(synchronizer)
                || NRestSiteRoomDecisionAnimationPatch.IsAnimating(restSite))
            {
                return false;
            }

            synchronizer.LocalOptionHovered(null);
            if (!RestSiteSynchronizerDecisionSeatPatch.Bind(synchronizer, player.NetId))
            {
                return false;
            }

            CurrentPlayerId = player.NetId;
            if (!NRestSiteRoomDecisionOptionsPatch.Refresh(restSite))
            {
                CurrentPlayerId = previous;
                if (previous is ulong previousId)
                {
                    RestSiteSynchronizerDecisionSeatPatch.Bind(synchronizer, previousId);
                }
                return false;
            }
        }

        CurrentPlayerId = player.NetId;
        RefreshNameplates(player.NetId);

        if (run?.EventRoom is { } eventRoom)
        {
            NEventRoomDecisionSeatPatch.RefreshForPlayer(eventRoom, player);
        }

        Log.Info($"[WakuuMate] Decision seat changed to player {player.NetId}.");
        return true;
    }

    internal static void RefreshNameplates(ulong selectedPlayerId)
    {
        NMultiplayerPlayerStateContainer? container = NRun.Instance?.GlobalUi.MultiplayerPlayerContainer;
        if (container == null)
        {
            return;
        }

        foreach (NMultiplayerPlayerState state in container.GetChildren().OfType<NMultiplayerPlayerState>())
        {
            MegaLabel nameplate = state.GetNode<MegaLabel>("%NameplateLabel");
            string playerName = PlatformUtil.GetPlayerNameRaw(
                RunManager.Instance.NetService.Platform,
                state.Player.NetId);
            string marker = state.Player.NetId == selectedPlayerId ? "▶ " : string.Empty;
            nameplate.SetTextAutoSize(marker + playerName);
        }
    }
}
