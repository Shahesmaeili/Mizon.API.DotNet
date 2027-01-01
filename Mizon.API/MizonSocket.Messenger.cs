using Microsoft.AspNetCore.SignalR.Client;

namespace Mizon.API;

public sealed record MessengerPeer(Guid PeerId, string DisplayName, Guid? ProfileMediaId, bool Online, int Unread, bool Pinned,
    long LastSequence, long ReadThrough, long PeerReadThrough)
{
    public DateTimeOffset? LastSeen { get; init; }
    // Aggregate supplied once on the first inbox row. Older servers omit it.
    public long UnreadOutsideInbox { get; init; }
}
public sealed record DirectMessage(long Sequence, Guid MessageId, Guid SenderId, Guid RecipientId, string Text, DateTimeOffset SentAt);
public sealed record DirectCall(Guid PeerId, Guid CallId, string State, bool Video);

public sealed partial class MizonSocket
{
    public event Action<DirectMessage>? MessengerMessage;
    public event Action<Guid>? MessengerChanged;
    public event Action<Guid, bool>? MessengerPresence;
    public event Action<Guid, bool>? MessengerTyping;
    public event Action<DirectCall>? MessengerCall;
    public event Action<Guid, byte[]>? MessengerMedia;

    private IDisposable[] SubscribeMessenger() =>
    [
        _hubConnection.On<DirectMessage>("MessengerMessage", message =>
        {
            if (MessengerAccountId is Guid me && message is { Sequence: > 0, Text.Length: > 0 and <= 4096 } &&
                message.MessageId != Guid.Empty && message.RecipientId != message.SenderId &&
                (message.SenderId == me || message.RecipientId == me)) MessengerMessage?.Invoke(message);
        }),
        _hubConnection.On<Guid>("MessengerChanged", peer =>
        {
            if (ValidPeer(peer)) MessengerChanged?.Invoke(peer);
        }),
        _hubConnection.On<Guid, bool>("MessengerPresence", (peer, active) =>
        {
            if (ValidPeer(peer)) MessengerPresence?.Invoke(peer, active);
        }),
        _hubConnection.On<Guid, bool>("MessengerTyping", (peer, active) =>
        {
            if (ValidPeer(peer)) MessengerTyping?.Invoke(peer, active);
        }),
        _hubConnection.On<Guid, Guid, string, bool>("MessengerCall", (peer, id, state, video) =>
        {
            if (ValidPeer(peer) && id != Guid.Empty && state is "incoming" or "accepted" or "declined" or "ended" or "busy" or "missed")
                MessengerCall?.Invoke(new(peer, id, state, video));
        }),
        _hubConnection.On<Guid, byte[]>("MessengerMedia", (id, bytes) =>
        {
            if (id != Guid.Empty && bytes is { Length: >= 9 and <= 18000 } && MessengerAccountId.HasValue)
                MessengerMedia?.Invoke(id, bytes);
        })
    ];

    // A stored token can change before SignalR has finished closing the old transport.
    public Guid? MessengerAccountId
    {
        get
        {
            lock (_windowPresenceGate)
                return IsConnected && _windowPresenceConnectionId is not null &&
                    _windowPresenceConnectionId == _hubConnection.ConnectionId &&
                    _accountPresenceConnectionGeneration == _mizonApi.ReadAuthentication().Generation
                    ? _windowPresenceConnectedClientId : null;
        }
    }

    private bool ValidPeer(Guid peer) => peer != Guid.Empty && MessengerAccountId is Guid me && peer != me;

    private async Task<T> MessengerInvokeAsync<T>(string method, Guid? peer, object?[] args, CancellationToken cancellation)
    {
        ThrowIfDisposed();
        cancellation.ThrowIfCancellationRequested();
        if (MessengerAccountId is not Guid me) throw new InvalidOperationException("An authenticated connection is required.");
        if (peer == Guid.Empty || peer == me) throw new ArgumentException("Invalid conversation.", nameof(peer));
        var connection = _hubConnection.ConnectionId;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeToken, cancellation);
        var value = await _hubConnection.InvokeCoreAsync<T>(method, args, linked.Token).ConfigureAwait(false);
        linked.Token.ThrowIfCancellationRequested();
        if (me != MessengerAccountId || connection != _hubConnection.ConnectionId)
            throw new OperationCanceledException("Messenger connection changed.", cancellation);
        return value ?? throw new InvalidDataException("Missing messenger response.");
    }

    public Task<MessengerPeer[]> MessengerShareTargetsAsync(int offset, CancellationToken cancellation = default)
    {
        if (offset is < 0 or > 1000000 || offset % 24 != 0) throw new ArgumentOutOfRangeException(nameof(offset));
        return MessengerInvokeAsync<MessengerPeer[]>("MessengerShareTargets", null, [offset], cancellation);
    }

    public Task<MessengerPeer[]> MessengerInboxAsync(bool seed = false, CancellationToken cancellation = default)
        => MessengerInvokeAsync<MessengerPeer[]>("MessengerInbox", null, [seed], cancellation);

    public Task<bool> MessengerPinAsync(Guid peerId, bool pinned, CancellationToken cancellation = default)
        => MessengerInvokeAsync<bool>("MessengerPin", peerId, [peerId, pinned], cancellation);

    public Task<DirectMessage[]> MessengerHistoryAsync(Guid peerId, long beforeSequence = 0, int limit = 50,
        CancellationToken cancellation = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(beforeSequence);
        if (limit is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(limit));
        return MessengerInvokeAsync<DirectMessage[]>("MessengerHistory", peerId, [peerId, beforeSequence, limit], cancellation);
    }

    public Task<DirectMessage> MessengerSendAsync(Guid peerId, Guid messageId, string text, CancellationToken cancellation = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (text.Length > 4096) throw new ArgumentOutOfRangeException(nameof(text));
        if (messageId == Guid.Empty) throw new ArgumentException("Missing idempotency key.", nameof(messageId));
        return MessengerInvokeAsync<DirectMessage>("MessengerSend", peerId, [peerId, messageId, text], cancellation);
    }

    public Task<bool> MessengerReadAsync(Guid peerId, long throughSequence, CancellationToken cancellation = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(throughSequence);
        return MessengerInvokeAsync<bool>("MessengerRead", peerId, [peerId, throughSequence], cancellation);
    }

    public Task<bool> MessengerTypingAsync(Guid peerId, bool active, CancellationToken cancellation = default)
        => MessengerInvokeAsync<bool>("MessengerTyping", peerId, [peerId, active], cancellation);

    public Task<bool> MessengerCallAsync(Guid peerId, Guid callId, string action, bool video, CancellationToken cancellation = default)
    {
        if (callId == Guid.Empty || action is not ("invite" or "accept" or "decline" or "end"))
            throw new ArgumentException("Invalid call command.");
        return MessengerInvokeAsync<bool>("MessengerCall", peerId, [peerId, callId, action, video], cancellation);
    }

    public Task MessengerMediaAsync(Guid callId, byte[] packet, CancellationToken cancellation = default)
    {
        ThrowIfDisposed();
        cancellation.ThrowIfCancellationRequested();
        if (callId == Guid.Empty || packet is not { Length: >= 9 and <= 18000 }) throw new ArgumentException("Invalid media frame.");
        if (!MessengerAccountId.HasValue) throw new InvalidOperationException("An authenticated connection is required.");
        return _hubConnection.SendCoreAsync("MessengerMedia", [callId, packet], cancellation);
    }
}
