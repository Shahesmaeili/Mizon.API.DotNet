using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Caching.Memory;
using Mizon.API;
using Mizon.API.AudioFingerprinting;

internal static class SocketChecks
{
    public static async Task RunAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var token = timeout.Token;
        await using var server = new TestHub();
        using var httpClient = new HttpClient();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var language = "fa-IR";
        using var api = new MizonApi(httpClient, cache, ownsHttpClient: false, () => Volatile.Read(ref language));
        var clientId = Guid.NewGuid();
        api.SetToken(CreateToken(clientId));
        await using var socket = new MizonSocket(api, server.Url);
        Ensure(socket.CurrentClientPublicId == clientId, "JWT subject is decoded.");
        Ensure(socket.CurrentClientPublicId == clientId, "JWT subject cache is stable.");
        api.SetToken("e30.eyJzdWIiOjF9.signature");
        Ensure(socket.CurrentClientPublicId is null, "A non-string JWT subject is rejected safely.");
        api.SetToken(CreateToken(clientId));

        var snapshot = new TaskCompletionSource<MizonSocket.MusicListenersSnapshotEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var playback = new TaskCompletionSource<MizonSocket.MusicListenerUpdatedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var removed = new TaskCompletionSource<MizonSocket.MusicListenerRemovedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var viewers = new TaskCompletionSource<MizonSocket.EntityViewersCountChangedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        socket.MusicListenersSnapshotReceived += (_, value) => snapshot.TrySetResult(value);
        socket.MusicListenerUpdated += (_, value) => playback.TrySetResult(value);
        socket.MusicListenerRemoved += (_, value) => removed.TrySetResult(value);
        socket.EntityViewersCountChanged += (_, value) => viewers.TrySetResult(value);

        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => socket.StartAsync(token)));
        var firstSession = await server.Sessions.Reader.ReadAsync(token);
        Ensure(firstSession.Language == "fa-IR" && firstSession.NegotiatedLanguage == "fa-IR",
            "Negotiation and WebSocket upgrade use the application language.");
        Ensure(server.ConnectionCount == 1, "Concurrent starts establish one connection.");
        Ensure(socket.OnlineClients is { Count: 2, Revision: 4 }, "Online count bootstraps after a live handshake.");
        Ensure(await socket.GetOnlineFollowerCountAsync(token) == 1, "Follower count is a typed authenticated hub invocation.");
        await CheckRecognitionAsync(socket, token);
        await CheckMessengerAsync(socket, clientId, token);
        var onlineUpdate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        socket.OnlineClientsChanged += (_, _) =>
        {
            if (socket.OnlineClients is { Count: 5, Revision: 6 }) onlineUpdate.TrySetResult();
        };
        await firstSession.SendOnlineCountAsync(8, 3, token);
        await firstSession.SendOnlineCountAsync(5, 6, token);
        await onlineUpdate.Task.WaitAsync(token);
        await socket.RegisterDeviceAsync(token);
        var firstRegistration = await firstSession.Invocations.Reader.ReadAsync(token);
        Ensure(firstRegistration.Target == "RegisterDevice", "Device registration reaches the hub.");

        var musicId = Guid.NewGuid();
        await socket.JoinEntityAsync("Music", musicId, token);
        var firstJoin = await firstSession.Invocations.Reader.ReadAsync(token);
        Ensure(firstJoin.Target == "JoinEntity" && firstJoin.EntityId == musicId, "Entity join reaches the hub.");
        var listeners = await snapshot.Task.WaitAsync(token);
        Ensure(listeners.MusicPublicId == musicId && listeners.Listeners.Count == 1
            && listeners.Listeners[0].ClientPublicId == TestHub.ListenerId
            && listeners.Listeners[0].FirstName == "آزمایش"
            && listeners.Listeners[0].UpdatedAtUtc.Year == 2026, "Generated metadata reads the presence snapshot and timestamps.");
        Ensure((await viewers.Task.WaitAsync(token)).Count == 2, "Primitive SignalR arguments deserialize.");

        await socket.JoinEntityAsync("music", musicId, token);
        await socket.PublishMusicPlaybackAsync(musicId, TimeSpan.FromSeconds(-1), true, token);
        var firstPlayback = await firstSession.Invocations.Reader.ReadAsync(token);
        Ensure(firstPlayback.Target == "UpdateMusicPlayback" && firstPlayback.PositionMilliseconds == 0,
            "Repeated joins are skipped; negative playback is clamped.");
        Ensure((await playback.Task.WaitAsync(token)).Listener.IsPlaying, "Generated metadata reads a single listener.");

        var otherMusicId = Guid.NewGuid();
        await Task.WhenAll(socket.JoinEntityAsync("Music", otherMusicId, token), socket.LeaveEntityAsync(token));
        Ensure((await firstSession.Invocations.Reader.ReadAsync(token)).Target == "JoinEntity", "Navigation joins in order.");
        Ensure((await firstSession.Invocations.Reader.ReadAsync(token)).Target == "LeaveEntity", "Navigation leaves in order.");
        Ensure((await removed.Task.WaitAsync(token)).ClientPublicId == TestHub.ListenerId, "Removal events deserialize.");
        await socket.PublishMusicPlaybackAsync(otherMusicId, TimeSpan.FromSeconds(12), false, token);
        await socket.JoinEntityAsync("Music", musicId, token);
        Ensure((await firstSession.Invocations.Reader.ReadAsync(token)).Target == "JoinEntity", "No playback is sent after leaving.");

        var refreshedClientId = Guid.NewGuid();
        var refreshedToken = CreateToken(refreshedClientId);
        api.SetToken(refreshedToken);
        Ensure(socket.CurrentClientPublicId == refreshedClientId, "Identity updates when the token changes.");
        var reconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        socket.HubConnectionStateChanged += (_, state) =>
        {
            if (state == HubConnectionState.Connected && server.ConnectionCount > 1)
                reconnected.TrySetResult();
        };
        Volatile.Write(ref language, "en-US");
        firstSession.Abort();
        var secondSession = await server.Sessions.Reader.ReadAsync(token);
        Ensure(secondSession.Language == "en-US" && secondSession.NegotiatedLanguage == "en-US",
            "Reconnect reads the current application language.");
        await reconnected.Task.WaitAsync(token);
        var restoredRegistration = await secondSession.Invocations.Reader.ReadAsync(token);
        var restoredJoin = await secondSession.Invocations.Reader.ReadAsync(token);
        Ensure(restoredRegistration.Target == "RegisterDevice" && restoredRegistration.Token == refreshedToken,
            "Reconnect registers with the current token.");
        Ensure(restoredJoin.Target == "JoinEntity" && restoredJoin.EntityId == musicId,
            "Reconnect restores the current membership before announcing readiness.");

        await socket.StopAsync(token);
        Ensure(!socket.IsConnected && socket.OnlineClients is null, "Stop closes the connection and clears live counts.");
        await socket.StartAsync(token);
        var thirdSession = await server.Sessions.Reader.ReadAsync(token);
        await socket.JoinEntityAsync("Music", otherMusicId, token);
        Ensure((await thirdSession.Invocations.Reader.ReadAsync(token)).Target == "JoinEntity",
            "Stop clears device and entity state before a later start.");

        thirdSession.HoldNextJoin = true;
        var pendingJoin = socket.JoinEntityAsync("Music", musicId, token);
        Ensure((await thirdSession.Invocations.Reader.ReadAsync(token)).Target == "JoinEntity", "An invocation is pending during disposal.");
        await Task.WhenAll(socket.DisposeAsync().AsTask(), socket.DisposeAsync().AsTask()).WaitAsync(token);
        try
        {
            await pendingJoin;
            throw new InvalidOperationException("Disposal did not cancel the pending invocation.");
        }
        catch (OperationCanceledException) { }
        Ensure(!socket.IsConnected, "Disposal closes the transport and is idempotent.");
        try
        {
            await socket.StartAsync(token);
            throw new InvalidOperationException("A disposed socket restarted.");
        }
        catch (ObjectDisposedException) { }
        Console.WriteLine("Socket checks passed: protocol metadata, concurrent lifecycle, navigation, reconnect, token refresh, and disposal.");
    }

    private static async Task CheckRecognitionAsync(MizonSocket socket, CancellationToken token)
    {
        var recognized = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scores = new List<int>();
        await foreach (var update in socket.RecognizeMusicAsync(UploadAsync(), token))
        {
            scores.Add(update.Matches.Length);
            if (update.Status == "searching")
            {
                Ensure(!ended.Task.IsCompleted && update.Matches is [{ Title: "Original" }, { Title: "Remix" }],
                    "The duplex SDK returns both ranked results before the last upload.");
                recognized.TrySetResult();
            }
        }
        Ensure(scores.SequenceEqual([0, 2, 2]) && ended.Task.IsCompleted, "Generated JSON carries live and final snapshots.");

        async IAsyncEnumerable<AudioFingerprintBatch> UploadAsync([EnumeratorCancellation] CancellationToken cancellation = default)
        {
            try
            {
                yield return new(0, [8_589_934_593UL], [1]);
                await recognized.Task.WaitAsync(cancellation);
                yield return new(1, [9UL], [40]);
            }
            finally { ended.TrySetResult(); }
        }
    }

    private static string CreateToken(Guid id) => "e30." + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{{\"sub\":\"{id:D}\"}}"))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_') + ".signature";

    private static async Task CheckMessengerAsync(MizonSocket socket, Guid me, CancellationToken token)
    {
        var peer = TestHub.ListenerId;
        var id = Guid.NewGuid();
        var echo = new TaskCompletionSource<DirectMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var media = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        socket.MessengerMessage += m => echo.TrySetResult(m);
        socket.MessengerMedia += (call, bytes) => { if (call == id) media.TrySetResult(bytes); };
        Ensure((await socket.MessengerInboxAsync(false, token)) is [{ Pinned: true } p] && p.PeerId == peer, "Pinned inbox.");
        var sent = await socket.MessengerSendAsync(peer, id, "سلام", token);
        Ensure(sent == await echo.Task.WaitAsync(token) && sent.SenderId == me && sent.MessageId == id && sent.Text == "سلام",
            "The message acknowledgement matches the real-time echo.");
        Ensure((await socket.MessengerHistoryAsync(peer, cancellation: token)).Length == 0, "History is typed.");
        Ensure(await socket.MessengerTypingAsync(peer, true, token) && await socket.MessengerReadAsync(peer, 1, token)
            && await socket.MessengerPinAsync(peer, true, token) && await socket.MessengerCallAsync(peer, id, "invite", true, token),
            "Accepted messenger commands.");
        byte[] packet = new byte[18000];
        packet[0] = 2;
        await socket.MessengerMediaAsync(id, packet, token);
        var received = await media.Task.WaitAsync(token);
        Ensure(packet.AsSpan().SequenceEqual(received), "Video packet survives JSON transport.");
        try { await socket.MessengerSendAsync(me, id, "self", token); throw new InvalidDataException(); }
        catch (ArgumentException) { }
        try { await socket.MessengerInboxAsync(false, new CancellationToken(true)); throw new InvalidDataException(); }
        catch (OperationCanceledException) { }
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    internal sealed class TestHub : IAsyncDisposable
    {
        public static readonly Guid ListenerId = Guid.Parse("b943eced-70bc-42bb-8ef0-94c4e1d603ff");
        private readonly HttpListener _listener = new();
        private readonly CancellationTokenSource _cancellation = new();
        private readonly ConcurrentBag<Task> _requests = [];
        private readonly ConcurrentDictionary<string, string> _negotiatedLanguages = new(StringComparer.Ordinal);
        private readonly Task _acceptTask;
        private int _connectionCount;
        public int ConnectionCount => Volatile.Read(ref _connectionCount);
        public bool HoldNextHandshake { get; set; }
        public Channel<Session> Sessions { get; } = Channel.CreateUnbounded<Session>();
        public string Url { get; }

        public TestHub()
        {
            using var portReservation = new TcpListener(IPAddress.Loopback, 0);
            portReservation.Start();
            var port = ((IPEndPoint)portReservation.LocalEndpoint).Port;
            portReservation.Stop();
            var root = $"http://127.0.0.1:{port}/";
            Url = root + "hub";
            _listener.Prefixes.Add(root);
            _listener.Start();
            _acceptTask = AcceptAsync();
        }

        private async Task AcceptAsync()
        {
            try
            {
                while (!_cancellation.IsCancellationRequested)
                {
                    var context = await _listener.GetContextAsync().WaitAsync(_cancellation.Token);
                    _requests.Add(HandleAsync(context));
                }
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested) { }
            catch (HttpListenerException) when (_cancellation.IsCancellationRequested) { }
            catch (ObjectDisposedException) when (_cancellation.IsCancellationRequested) { }
        }

        private async Task HandleAsync(HttpListenerContext context)
        {
            if (context.Request.Url!.AbsolutePath.EndsWith("/negotiate", StringComparison.Ordinal))
            {
                var id = Guid.NewGuid().ToString("N");
                if (context.Request.Headers["Accept-Language"] is { } language) _negotiatedLanguages[id] = language;
                var body = Encoding.UTF8.GetBytes($"{{\"negotiateVersion\":1,\"connectionId\":\"{id}\",\"connectionToken\":\"{id}\",\"availableTransports\":[{{\"transport\":\"WebSockets\",\"transferFormats\":[\"Text\",\"Binary\"]}}]}}");
                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = body.Length;
                await context.Response.OutputStream.WriteAsync(body, _cancellation.Token);
                context.Response.Close();
                return;
            }

            if (!context.Request.IsWebSocketRequest)
            {
                context.Response.StatusCode = 404;
                context.Response.Close();
                return;
            }

            var webSocket = await context.AcceptWebSocketAsync(null);
            var bearer = context.Request.Headers["Authorization"]?.Replace("Bearer ", string.Empty, StringComparison.Ordinal);
            var identity = bearer is null ? Guid.Empty : ReadSubject(bearer);
            var connectionId = context.Request.QueryString["id"]!;
            _negotiatedLanguages.TryRemove(connectionId, out var negotiatedLanguage);
            using var session = new Session(webSocket.WebSocket, connectionId, identity, HoldNextHandshake)
            {
                Language = context.Request.Headers["Accept-Language"],
                NegotiatedLanguage = negotiatedLanguage
            };
            HoldNextHandshake = false;
            Interlocked.Increment(ref _connectionCount);
            await Sessions.Writer.WriteAsync(session, _cancellation.Token);
            await session.RunAsync(_cancellation.Token);
        }

        public async ValueTask DisposeAsync()
        {
            await _cancellation.CancelAsync();
            _listener.Close();
            await _acceptTask;
            try { await Task.WhenAll(_requests); }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested) { }
            _cancellation.Dispose();
        }

        private static Guid ReadSubject(string token)
        {
            var body = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
            using var json = JsonDocument.Parse(Convert.FromBase64String(body.PadRight(body.Length + (4 - body.Length % 4) % 4, '=')));
            return json.RootElement.GetProperty("sub").GetGuid();
        }

        public sealed record Invocation(string Target, Guid? EntityId = null, string? Token = null,
            long? PositionMilliseconds = null, bool? IsActive = null, long? Revision = null);

        public sealed class Session(WebSocket socket, string connectionId, Guid clientId, bool holdHandshake) : IDisposable
        {
            private readonly WebSocket _socket = socket;
            private readonly SemaphoreSlim _sendGate = new(1, 1);
            private Guid _entityId;
            public volatile bool HoldNextJoin;
            public volatile bool HoldNextPresence;
            private (string Id, string Json)? _heldPresence;
            public volatile bool HoldNextAccountPresence;
            private (string Id, string Json)? _heldAccountPresence;
            private (string Id, string Upload)? _recognition;
            public TaskCompletionSource ReleaseHandshake { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public string ConnectionId => connectionId;
            public string? Language { get; init; }
            public string? NegotiatedLanguage { get; init; }
            public Guid ClientId => clientId;
            public Channel<Invocation> Invocations { get; } = Channel.CreateUnbounded<Invocation>();
            public void Abort() => _socket.Abort();

            public async Task RunAsync(CancellationToken cancellationToken)
            {
                try
                {
                    var pending = new StringBuilder();
                    var buffer = new byte[8192];
                    while (_socket.State == WebSocketState.Open)
                    {
                        var received = await _socket.ReceiveAsync(buffer.AsMemory(), cancellationToken);
                        if (received.MessageType == WebSocketMessageType.Close)
                        {
                            await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
                            return;
                        }

                        pending.Append(Encoding.UTF8.GetString(buffer, 0, received.Count));
                        while (pending.ToString().IndexOf('\u001e') is var separator && separator >= 0)
                        {
                            var message = pending.ToString(0, separator);
                            pending.Remove(0, separator + 1);
                            using var document = JsonDocument.Parse(message);
                            var root = document.RootElement;
                            if (root.TryGetProperty("protocol", out _))
                            {
                                if (holdHandshake)
                                    await ReleaseHandshake.Task.WaitAsync(cancellationToken);
                                await SendAsync("{}", cancellationToken);
                                continue;
                            }

                            if (!root.TryGetProperty("target", out var target))
                            {
                                if (_recognition is { } recognition)
                                    await ProcessRecognitionAsync(root, recognition, cancellationToken);
                                continue;
                            }
                            var name = target.GetString()!;
                            var arguments = root.GetProperty("arguments");
                            if (name == "MessengerMedia")
                            {
                                await SendEventAsync(name, $"{arguments[0].GetRawText()},{arguments[1].GetRawText()}", cancellationToken);
                                continue;
                            }
                            if (name.StartsWith("Messenger", StringComparison.Ordinal))
                            {
                                var requestId = root.GetProperty("invocationId").GetRawText();
                                var reply = name switch
                                {
                                    "MessengerInbox" => $$"""[{"peerId":"{{ListenerId}}","displayName":"test","pinned":true}]""",
                                    "MessengerHistory" => "[]",
                                    "MessengerSend" => $$"""{"senderId":"{{clientId}}","recipientId":"{{ListenerId}}","messageId":{{arguments[1].GetRawText()}},"sequence":1,"text":{{arguments[2].GetRawText()}}}""",
                                    _ => "true"
                                };
                                if (name == "MessengerSend") await SendEventAsync("MessengerMessage", reply, cancellationToken);
                                await SendAsync($$"""{"type":3,"invocationId":{{requestId}},"result":{{reply}}}""", cancellationToken);
                                continue;
                            }
                            if (name == "RecognizeMusic")
                            {
                                Ensure(root.GetProperty("type").GetInt32() == 4 && arguments.GetArrayLength() == 1 &&
                                    arguments[0].GetInt32() == AudioFingerprintExtractor.Version,
                                    "SDK uses one streaming invocation with a separate upload stream.");
                                var recognitionId = root.GetProperty("invocationId").GetRawText();
                                _recognition = (recognitionId, root.GetProperty("streamIds")[0].GetString()!);
                                await SendAsync($$$"""{"type":2,"invocationId":{{{recognitionId}}},"item":{"status":"listening","matches":[]}}""", cancellationToken);
                                continue;
                            }
                            if (name is "GetOnlineClientCount" or "GetOnlineFollowerCount")
                            {
                                var countInvocationId = root.GetProperty("invocationId").GetRawText();
                                var result = name == "GetOnlineFollowerCount" ? "1" : "{\"count\":2,\"revision\":4}";
                                await SendAsync($"{{\"type\":3,\"invocationId\":{countInvocationId},\"result\":{result}}}", cancellationToken);
                                continue;
                            }
                            var invocation = name switch
                            {
                                "JoinEntity" => new Invocation(name, arguments[1].GetGuid()),
                                "RegisterDevice" => new Invocation(name, Token: arguments[0].GetString()),
                                "UpdateMusicPlayback" => new Invocation(name, arguments[0].GetGuid(), PositionMilliseconds: arguments[1].GetInt64()),
                                "SetWindowPresence" => new Invocation(name, IsActive: arguments[0].GetBoolean(), Revision: arguments[1].GetInt64()),
                                _ => new Invocation(name)
                            };
                            if (name == "WatchAccountPresence")
                            {
                                var watchInvocationId = root.GetProperty("invocationId").GetRawText();
                                var response = new ClientAccountPresenceResponse { ClientPublicId = clientId, Revision = 1 };
                                var json = JsonSerializer.Serialize(response, AccountPresenceTestJsonContext.Default.ClientAccountPresenceResponse);
                                if (HoldNextAccountPresence)
                                {
                                    HoldNextAccountPresence = false;
                                    _heldAccountPresence = (watchInvocationId, json);
                                }
                                else
                                    await SendResultAsync(watchInvocationId, json, cancellationToken);
                                await Invocations.Writer.WriteAsync(invocation, cancellationToken);
                                continue;
                            }
                            if (name == "SetWindowPresence")
                            {
                                var response = new ClientWindowPresenceResponse
                                {
                                    ClientPublicId = clientId, ConnectionId = connectionId,
                                    IsOnline = invocation.IsActive!.Value, Revision = invocation.Revision!.Value,
                                };
                                var json = JsonSerializer.Serialize(response, WindowPresenceTestJsonContext.Default.ClientWindowPresenceResponse);
                                var presenceInvocationId = root.GetProperty("invocationId").GetRawText();
                                bool wasHeld = HoldNextPresence;
                                if (wasHeld)
                                {
                                    HoldNextPresence = false;
                                    _heldPresence = (presenceInvocationId, json);
                                }
                                // A diagnostic reader may release a held request as soon as it sees the invocation.
                                await Invocations.Writer.WriteAsync(invocation, cancellationToken);
                                if (!wasHeld)
                                    await CompletePresenceAsync(presenceInvocationId, json, cancellationToken);
                                continue;
                            }
                            await Invocations.Writer.WriteAsync(invocation, cancellationToken);
                            if (name == "JoinEntity")
                            {
                                _entityId = arguments[1].GetGuid();
                                if (HoldNextJoin)
                                {
                                    HoldNextJoin = false;
                                    continue;
                                }
                                await SendEventAsync("EntityViewersCountUpdated", $"\"Music\",\"{_entityId:D}\",2", cancellationToken);
                                await SendEventAsync("MusicListenersSnapshot", $"\"{_entityId:D}\",[{Presence(1234, true)}]", cancellationToken);
                            }
                            else if (name == "UpdateMusicPlayback")
                                await SendEventAsync("MusicListenerUpdated", $"\"{_entityId:D}\",{Presence(arguments[1].GetInt64(), arguments[2].GetBoolean())}", cancellationToken);
                            else if (name == "LeaveEntity")
                                await SendEventAsync("MusicListenerRemoved", $"\"{_entityId:D}\",\"{ListenerId:D}\"", cancellationToken);
                            else if (name == "UnregisterDevice")
                                await SendEventAsync("UnregistrationConfirmed", "\"test\"", cancellationToken);

                            if (root.TryGetProperty("invocationId", out var id))
                                await SendAsync($"{{\"type\":3,\"invocationId\":{id.GetRawText()}}}", cancellationToken);
                        }
                    }
                }
                catch (WebSocketException) { }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || _socket.State == WebSocketState.Aborted) { }
            }

            private async Task ProcessRecognitionAsync(JsonElement root, (string Id, string Upload) stream, CancellationToken token)
            {
                if (!root.TryGetProperty("invocationId", out var invocation) || invocation.GetString() != stream.Upload)
                    return;
                var type = root.GetProperty("type").GetInt32();
                const string matches = """
                    [{"musicPublicId":"b943eced-70bc-42bb-8ef0-94c4e1d603ff","title":"Original","positionMilliseconds":1240},
                    {"musicPublicId":"006a4249-dc31-41cb-98fa-e20a238b7651","title":"Remix","positionMilliseconds":2040}]
                    """;
                if (type == 2 && root.GetProperty("item") is var batch && batch.GetProperty("sequence").GetInt32() == 0)
                {
                    Ensure(batch.GetProperty("hashes")[0].GetUInt64() == 8_589_934_593UL && batch.GetProperty("frames")[0].GetInt32() == 1,
                        "SDK sends the complete 34-bit hash and frame through generated JSON.");
                    await SendAsync($$$"""{"type":2,"invocationId":{{{stream.Id}}},"item":{"status":"searching","matches":{{{matches}}}}}""", token);
                }
                else if (type == 3)
                {
                    _recognition = null;
                    await SendAsync($$$"""{"type":2,"invocationId":{{{stream.Id}}},"item":{"status":"completed","matches":{{{matches}}}}}""", token);
                    await SendAsync($$"""{"type":3,"invocationId":{{stream.Id}}}""", token);
                }
            }

            private Task SendEventAsync(string target, string arguments, CancellationToken cancellationToken) =>
                SendAsync($"{{\"type\":1,\"target\":\"{target}\",\"arguments\":[{arguments}]}}", cancellationToken);

            public Task SendWindowPresenceAsync(ClientWindowPresenceResponse response, CancellationToken cancellationToken) =>
                SendEventAsync("WindowPresenceChanged", JsonSerializer.Serialize(response,
                    WindowPresenceTestJsonContext.Default.ClientWindowPresenceResponse), cancellationToken);

            public Task SendAccountPresenceAsync(ClientAccountPresenceResponse response, CancellationToken cancellationToken) =>
                SendEventAsync("AccountPresenceChanged", JsonSerializer.Serialize(response,
                    AccountPresenceTestJsonContext.Default.ClientAccountPresenceResponse), cancellationToken);

            public async Task ReleaseAccountPresenceAsync(CancellationToken cancellationToken)
            {
                var held = _heldAccountPresence ?? throw new InvalidOperationException("No account presence invocation is held.");
                _heldAccountPresence = null;
                await SendResultAsync(held.Id, held.Json, cancellationToken);
            }

            private Task SendResultAsync(string id, string json, CancellationToken cancellationToken) =>
                SendAsync($"{{\"type\":3,\"invocationId\":{id},\"result\":{json}}}", cancellationToken);

            public Task SendOnlineCountAsync(int count, long revision, CancellationToken token) =>
                SendEventAsync("OnlineClientCountChanged", $"{{\"count\":{count},\"revision\":{revision}}}", token);

            public async Task ReleasePresenceAsync(CancellationToken cancellationToken)
            {
                var held = _heldPresence ?? throw new InvalidOperationException("No presence invocation is held.");
                _heldPresence = null;
                await CompletePresenceAsync(held.Id, held.Json, cancellationToken);
            }

            private async Task CompletePresenceAsync(string id, string json, CancellationToken cancellationToken)
            {
                await SendEventAsync("WindowPresenceChanged", json, cancellationToken);
                await SendAsync($"{{\"type\":3,\"invocationId\":{id},\"result\":{json}}}", cancellationToken);
            }

            private async Task SendAsync(string json, CancellationToken cancellationToken)
            {
                await _sendGate.WaitAsync(cancellationToken);
                try { await _socket.SendAsync(Encoding.UTF8.GetBytes(json + "\u001e").AsMemory(), WebSocketMessageType.Text, true, cancellationToken); }
                finally { _sendGate.Release(); }
            }

            private static string Presence(long position, bool isPlaying) =>
                $"{{\"clientPublicId\":\"{ListenerId:D}\",\"firstName\":\"آزمایش\",\"lastName\":\"Socket\",\"username\":\"listener\",\"profileMediaPublicId\":null,\"positionMilliseconds\":{position},\"isPlaying\":{(isPlaying ? "true" : "false")},\"updatedAtUtc\":\"2026-11-08T00:00:00+00:00\"}}";

            public void Dispose() => _socket.Dispose();
        }
    }
}
