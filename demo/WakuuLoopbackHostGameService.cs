using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Quality;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Platform;

namespace WakuuPilotDemo;

/// <summary>
/// Presents the run as a host session while keeping every seat in this game process.
/// Host actions are applied by the game's host code, so sending them back through host
/// message handlers would incorrectly make them look like messages from remote clients.
/// </summary>
internal sealed class WakuuLoopbackHostGameService : INetHostGameService
{
    private static readonly IReadOnlyList<NetClientData> NoRemotePeers = Array.Empty<NetClientData>();

    private readonly ulong _hostPlayerId;
    private MessageHandlerDelegate<SyncPlayerDataMessage>? _combatSnapshot;

    public WakuuLoopbackHostGameService(ulong hostPlayerId)
    {
        _hostPlayerId = hostPlayerId;
        LocalVersion = PeerVersionInfo.LocalDefault();
    }

    public ulong NetId => LocalContext.NetId ?? _hostPlayerId;

    public bool IsConnected { get; private set; } = true;

    public bool IsGameLoading { get; private set; }

    public NetGameType Type => NetGameType.Host;

    public PlatformType Platform => PlatformType.None;

    public PeerVersionInfo LocalVersion { get; }

    public IReadOnlyList<NetClientData> ConnectedPeers => NoRemotePeers;

    public NetHost? NetHost => null;

    public event Action<NetErrorInfo>? Disconnected;

    // The session has no remote clients, so these connection events have no producers.
    public event Action<ulong>? ClientConnected
    {
        add { }
        remove { }
    }

    public event Action<ulong, NetErrorInfo>? ClientDisconnected
    {
        add { }
        remove { }
    }

    public event Action<ulong, NetErrorInfo>? ClientConnectionFailed
    {
        add { }
        remove { }
    }

    public void SendMessage<T>(T message, ulong playerId) where T : INetMessage
    {
        // There are no remote peers to receive host-directed messages.
    }

    public void SendMessage<T>(T message) where T : INetMessage
    {
        // Host broadcasts are already applied locally. Only explicit seat replies are delivered.
    }

    public void RegisterMessageHandler<T>(MessageHandlerDelegate<T> handler) where T : INetMessage
    {
        if (handler is MessageHandlerDelegate<SyncPlayerDataMessage> receive)
        {
            _combatSnapshot += receive;
        }
    }

    public void UnregisterMessageHandler<T>(MessageHandlerDelegate<T> handler) where T : INetMessage
    {
        if (handler is MessageHandlerDelegate<SyncPlayerDataMessage> receive)
        {
            _combatSnapshot -= receive;
        }
    }

    public void ReceiveSnapshot(SyncPlayerDataMessage message)
    {
        var receive = _combatSnapshot ?? throw new InvalidOperationException("Missing loopback combat snapshot receiver.");
        receive(message, message.player.NetId);
    }

    public void Update() { }

    public void Disconnect(NetError reason, bool now = false)
    {
        if (!IsConnected)
        {
            return;
        }

        IsConnected = false;
        Disconnected?.Invoke(new NetErrorInfo(reason, selfInitiated: true));
    }

    public void DisconnectClient(ulong peerId, NetError reason, bool now = false, string? debugReason = null)
    {
        // This host has no client connections to close.
    }

    public void SetPeerReadyForBroadcasting(ulong peerId) { }

    public PeerVersionInfo? GetVersionInfoForPeer(ulong peerId) => LocalVersion;

    public ConnectionStats? GetStatsForPeer(ulong peerId) => null;

    public void SetGameLoading(bool isLoading) => IsGameLoading = isLoading;

    public void SetBufferMessages(bool bufferMessages)
    {
        // No messages are received, so there is nothing to buffer during screen changes.
    }

    public string? GetRawLobbyIdentifier() => "wakuu-local-host";
}
