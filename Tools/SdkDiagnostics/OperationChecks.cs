using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Mizon.API;
using Mizon.API.Client.Operations.Clients;
using Mizon.API.Client.Operations.Media;
using Mizon.API.Client.Operations.Musics;
using Mizon.API.Client.Operations.Persons;
using Mizon.API.Client.Operations.Search;
using Mizon.API.Client.Operations.Stories;
using Mizon.API.Client.Requests.Stories;

internal static class OperationChecks
{
    private const string PublicId = "0195dd3c-9a3e-7c4a-8c6f-2e9c0f6b1a72";
    private const string OtherPublicId = "0195dd3c-9a3e-7c4a-8c6f-2e9c0f6b1a73";
    private static readonly Guid Id = Guid.Parse(PublicId);
    private static readonly Guid OtherId = Guid.Parse(OtherPublicId);

    public static async Task RunAsync()
    {
        Ensure(!JsonSerializer.IsReflectionEnabledByDefault, "Run these checks with JsonSerializerIsReflectionEnabledByDefault=false.");
        using var handler = new OperationHandler();
        using var httpClient = new HttpClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        using var api = new MizonApi(httpClient, cache);
        api.SetToken("sdk-diagnostics-token");

        await CheckAsync(api, handler, new LoginOperation(new() { Username = "sample", Password = "test" }, updateToken: false), "/Clients/Login", "POST", authorized: false);
        await CheckAsync(api, handler, new RegisterOperation(new() { Username = "sample", Password = "test", FirstName = "نام", LastName = "نمونه", EmailAddress = "sample@example.test" }, updateToken: false), "/Clients/Register", "POST", authorized: false);
        await CheckAsync(api, handler, new LogoutOperation(new()), "/Clients/Logout", "POST");
        await CheckAsync(api, handler, new LogoutOperation(new()), "/Clients/Logout", "POST");
        await CheckAsync(api, handler, new MeOperation(new()), "/Clients/Me", "GET");
        await CheckExplorerMenuAsync();
        await CheckAsync(api, handler, new ClientMoodTypesOperation(new()), "/Clients/ClientMoodTypes", "GET");
        Ensure((await api.SendRequestAsync(new ClientMoodTypesOperation(new()))).IsFromCache,
            "Reopening the mood catalog uses the authenticated SDK cache.");
        var moodPreviews = await CheckAsync(api, handler,
            new ClientMoodPreviewsOperation(new() { MediaPublicIds = [OtherId, Id, OtherId] }),
            "/Clients/ClientMoodPreviews", "GET", $"?MediaPublicIds={PublicId},{OtherPublicId}",
            responseJson: $$$"""{"content":{"images":{"{{{PublicId}}}":"AQID"} } }""");
        Ensure(moodPreviews.Images[Id].SequenceEqual(new byte[] { 1, 2, 3 }), "Preview bytes deserialize with generated JSON metadata.");
        var repeatedPreviews = await api.SendRequestAsync(new ClientMoodPreviewsOperation(new() { MediaPublicIds = [Id, OtherId] }));
        Ensure(repeatedPreviews.IsFromCache && repeatedPreviews.Content?.Images[Id].Length == 3,
            "Reordered preview IDs reuse the same SDK cache entry.");
        await CheckAsync(api, handler, new ClientMoodOperation(new() { ClientMoodTypePublicId = Id }), "/Clients/ClientMood", "POST");
        await CheckAsync(api, handler, new ClientProfileOperation(new() { ClientPublicId = Id }), "/Clients/ClientProfile", "GET", $"?ClientPublicId={PublicId}");
        await CheckAsync(api, handler, new FollowingActivitiesOperation(new() { Scope = "music", Cursor = "next", PageSize = 4 }), "/Clients/FollowingActivities", "POST");
        var person = await CheckAsync(api, handler, new PersonProfileOperation(new() { PersonPublicId = Id }),
            "/Persons/PersonProfile", "GET", $"?PersonPublicId={PublicId}",
            responseJson: $$$"""{"content":{"personPublicId":"{{{PublicId}}}","followingCount":null,"coverMediaPublicId":"{{{OtherPublicId}}}"}}""");
        Ensure(person.PersonPublicId == Id && person.FollowingCount is null && person.CoverMediaPublicId == OtherId,
            "Artist identity, nullable count and cover contract");
        Ensure(person.ModelYawInDegrees is null, "Missing artist model yaw preserves the client default.");
        var artistPose = await CheckAsync(api, handler, new PersonProfileOperation(new() { PersonPublicId = OtherId }),
            "/Persons/PersonProfile", "GET", $"?PersonPublicId={OtherPublicId}",
            responseJson: $$$"""{"content":{"personPublicId":"{{{OtherPublicId}}}","modelMediaPublicId":"{{{PublicId}}}","modelYawInDegrees":180}}""");
        Ensure(artistPose.ModelMediaPublicId == Id && artistPose.ModelYawInDegrees == 180,
            "Artist model media and configured yaw deserialize without reflection.");
        var featuredPeople = await CheckAsync(api, handler, new FeaturedPersonsOperation(new() { TypeCode = "music" }),
            "/Persons/FeaturedPersons", "GET", "?TypeCode=music",
            responseJson: $$$"""{"content":{"persons":[{"personPublicId":"{{{PublicId}}}","sortOrder":1,"monthlyListenersCount":3,"dailyPlays":[0,2],"latestMusics":[{"publicId":"{{{OtherPublicId}}}","title":"Song","duration":"00:03:15"}]}]}}""");
        Ensure(featuredPeople.Persons[0].PersonPublicId == Id && featuredPeople.Persons[0].DailyPlays.SequenceEqual([0, 2])
            && featuredPeople.Persons[0].LatestMusics[0].Duration == TimeSpan.FromSeconds(195),
            "Featured person identity, activities and latest tracks deserialize without reflection.");
        var artistTracks = await CheckAsync(api, handler, new PersonMusicsOperation(new() { PersonPublicId = Id, BeforeMusicPublicId = OtherId }),
            "/Persons/PersonMusics", "GET", $"?PersonPublicId={PublicId}&BeforeMusicPublicId={OtherPublicId}",
            responseJson: $$$"""{"content":{"nextBeforeMusicPublicId":"{{{OtherPublicId}}}","musics":[{"publicId":"{{{PublicId}}}","title":"Song","contributors":[{"firstName":"Test"}]}]}}""");
        Ensure(artistTracks.Musics[0].Contributors[0].FirstName == "Test" && artistTracks.NextBeforeMusicPublicId == OtherId,
            "Artist track cursor and nested credit");
        await CheckAsync(api, handler, new PersonFollowOperation(new() { PersonPublicId = Id, Following = false }),
            "/Persons/PersonFollow", "POST", bodyCheck: body =>
                Ensure(body.GetProperty("personPublicId").GetGuid() == Id && !body.GetProperty("following").GetBoolean(), "Explicit unfollow body."));
        await CheckAsync(api, handler, new MediaOperation(new() { MediaPublicId = Id }), "/Medias/Media", "GET", $"?MediaPublicId={PublicId}");
        await CheckAsync(api, handler, new PeerMediaManifestOperation(new() { MediaPublicId = Id }), "/Medias/PeerManifest", "GET", $"?MediaPublicId={PublicId}");

        await CheckAsync(api, handler, new MusicOperation(new() { MusicPublicId = Id }), "/Musics/Music", "GET", $"?MusicPublicId={PublicId}");
        await CheckAsync(api, handler, new MusicFileOperation(new() { MusicPublicId = Id }), "/Musics/MusicFile", "GET", $"?MusicPublicId={PublicId}");
        await CheckAsync(api, handler, new MusicStemMixOperation(new() { MusicPublicId = Id }), "/Musics/MusicStemMix", "GET", $"?MusicPublicId={PublicId}");
        await CheckAsync(api, handler, new MusicFileWaveformOperation(new() { MusicFilePublicId = Id }), "/Musics/MusicFileWaveform", "GET", $"?MusicFilePublicId={PublicId}");
        handler.CacheUntil = DateTimeOffset.UtcNow.AddMinutes(5);
        var structureOperation = new MusicFileStructuresOperation(new() { MusicFilePublicId = Id });
        var structures = await CheckAsync(api, handler, structureOperation,
            "/Musics/MusicFileStructures", "GET", $"?MusicFilePublicId={PublicId}",
            responseJson: $$$"""{"content":{"musicFilePublicId":"{{{PublicId}}}","segments":[{"typePublicId":"{{{OtherPublicId}}}","title":"chorus","persianTitle":"ترجیع‌بند","accentColorHex":"#E770BB","startTimeInMilliseconds":68520,"endTimeInMilliseconds":89250}]}}""");
        Ensure(structures.MusicFilePublicId == Id && structures.Segments is
            [{ TypePublicId: var tagId, Title: "chorus", PersianTitle: "ترجیع‌بند", AccentColorHex: "#E770BB",
                StartTimeInMilliseconds: 68520, EndTimeInMilliseconds: 89250 }] && tagId == OtherId,
            "Track structures deserialize the catalog type, localized title, color and exact times.");
        var structureCalls = handler.CallCount;
        var cachedStructures = await api.SendRequestAsync(structureOperation);
        Ensure(cachedStructures.IsFromCache && cachedStructures.Content?.Segments[0].Title == "chorus" &&
            handler.CallCount == structureCalls, "Track structures reuse a successful, server-deadlined cache response.");
        handler.CacheUntil = null;
        var suggest = new MusicSuggestionOperation(new() { ExcludeMusicPublicId = Id });
        var draw = await CheckAsync(api, handler, suggest, "/Musics/MusicSuggestion", "GET", $"?ExcludeMusicPublicId={PublicId}",
            responseJson: $$$"""{"content":{"musicPublicId":"{{{OtherId:D}}}","audioMediaPublicId":"{{{PublicId}}}","title":"Fixture","duration":"00:03:18","waveform":[0.2,0.8]}}""");
        Ensure(draw.MusicPublicId == OtherId && draw.AudioMediaPublicId == Id && draw.Duration == TimeSpan.FromSeconds(198)
            && draw.Waveform is [0.2f, 0.8f], "The generated suggestion contract lost playback or compact waveform data.");
        await CheckAsync(api, handler, suggest, "/Musics/MusicSuggestion", "GET", $"?ExcludeMusicPublicId={PublicId}");
        await CheckAsync(api, handler, new MusicSuggestionOperation(new()), "/Musics/MusicSuggestion", "GET");
        await CheckAsync(api, handler, new MusicLyricOperation(new() { MusicPublicId = Id }), "/Musics/MusicLyric", "GET", $"?MusicPublicId={PublicId}");
        var lyricLanguages = await CheckAsync(api, handler, new MusicLyricOperation(new() { MusicPublicId = Id }), "/Musics/MusicLyric", "GET", $"?MusicPublicId={PublicId}",
            responseJson: $$"""{"content":{"originalMusicLyricPublicId":"{{PublicId}}","musicLyricLanguages":[]},"error":null}""");
        Ensure(lyricLanguages.OriginalMusicLyricPublicId == Id, "The original lyric identity did not round-trip.");

        var lyric = await CheckAsync(api, handler, new MusicLyricLineOperation(new() { MusicLyricPublicId = Id }), "/Musics/MusicLyricLine", "GET", $"?MusicLyricPublicId={PublicId}",
            responseJson: """{"content":{"MusicLyricLines":[{"text":"سلام دنیا","startTimeInMilliseconds":1000,"MusicLyricLineWords":[{"Text":"سلام","StartTimeInMilliseconds":1100,"endTimeInMilliseconds":1500}]}]},"error":null}""");
        Ensure(lyric.MusicLyricLines[0].MusicLyricLineWords[0].Text == "سلام" && lyric.MusicLyricLines[0].MusicLyricLineWords[0].EndTimeInMilliseconds == 1500, "Nested lyric response/case-insensitive JSON failed.");
        await CheckAsync(api, handler, new MusicContributorsOperation(new() { MusicPublicId = Id }), "/Musics/MusicContributors", "GET", $"?MusicPublicId={PublicId}");
        var albumOperation = new MusicAlbumMusicsOperation(new() { MusicPublicId = Id });
        var artistOperation = new MusicContributorMusicsOperation(new() { MusicPublicId = Id });
        const string card = """{"content":{"musics":[{"title":"Fixture","durationSeconds":193.5,"genreTitle":"Pop","persianGenreTitle":"پاپ","contributors":[{"isVocal":true}]}]}}""";
        var albumCards = await CheckAsync(api, handler, albumOperation, "/Musics/MusicAlbumMusics", "GET", $"?MusicPublicId={PublicId}", responseJson: card);
        var artistCards = await CheckAsync(api, handler, artistOperation, "/Musics/MusicContributorMusics", "GET", $"?MusicPublicId={PublicId}", responseJson: card);
        Ensure(albumCards.Musics.Single() is { DurationSeconds: 193.5, GenreTitle: "Pop", PersianGenreTitle: "پاپ" } &&
            artistCards.Musics.Single().Contributors is [{ IsVocal: true }], "Both rails deserialize the additive discovery card metadata.");
        var legacy = await CheckAsync(api, handler, new MusicAlbumMusicsOperation(new() { MusicPublicId = OtherId }),
            "/Musics/MusicAlbumMusics", "GET", $"?MusicPublicId={OtherPublicId}",
            responseJson: """{"content":{"musics":[{"title":"Legacy"}]}}""");
        Ensure(legacy.Musics.Single() is { DurationSeconds: null, GenreTitle: null },
            "Legacy servers still yield valid related track cards.");
        await CheckAsync(api, handler, new MusicGenreTypesOperation(new()), "/Musics/MusicGenreTypes", "GET");
        await CheckAsync(api, handler, new MusicCommentsOperation(new() { MusicPublicId = Id }), "/Musics/MusicComments", "GET", $"?MusicPublicId={PublicId}");
        await CheckAsync(api, handler, new MusicCommentsOperation(new() { MusicPublicId = Id, MusicCommentPublicId = OtherId }), "/Musics/MusicComments", "GET", $"?MusicPublicId={PublicId}&MusicCommentPublicId={OtherPublicId}");
        await CheckAsync(api, handler, new MusicCommentCreateOperation(new() { MusicPublicId = Id, Text = "نظر آزمایشی", Timestamp = TimeSpan.FromSeconds(12.5) }), "/Musics/MusicCommentCreate", "POST",
            bodyCheck: body => Ensure(body.GetProperty("timestamp").GetString() == "00:00:12.5000000" && body.GetProperty("text").GetString() == "نظر آزمایشی", "Comment text/timestamp serialization failed."));
        var page = await CheckAsync(api, handler, new MusicCommentsOperation(new()
        {
            MusicPublicId = Id, ParentMusicCommentPublicId = OtherId, After = Id, PageSize = 24, Sort = "dislikes"
        }), "/Musics/MusicComments", "GET", $"?MusicPublicId={PublicId}&ParentMusicCommentPublicId={OtherPublicId}&After={PublicId}&PageSize=24&Sort=dislikes",
            responseJson: $$$"""{"content":{"next":"{{{OtherPublicId}}}","musicComments":[{"publicId":"{{{PublicId}}}","text":"Reply","platform":"Windows","myVote":-1,"tags":[{"type":"music-video","publicId":"{{{OtherPublicId}}}","label":"Video","navigationPublicId":"{{{PublicId}}}"}]}]}}""");
        Ensure(page.Next == OtherId && page.MusicComments.Single() is { Platform: "Windows", MyVote: -1, Tags: [{ NavigationPublicId: var trackId }] } &&
            trackId == Id, "Discussion page and typed video link round trip.");
        await CheckAsync(api, handler, new MusicCommentCreateOperation(new()
        {
            MusicPublicId = Id, Text = "Reply", ParentMusicCommentPublicId = OtherId, Tags = [new("person", Id)]
        }), "/Musics/MusicCommentCreate", "POST",
            bodyCheck: body => Ensure(body.GetProperty("parentMusicCommentPublicId").GetGuid() == OtherId &&
                body.GetProperty("tags")[0].GetProperty("publicId").GetGuid() == Id, "Reply parent and typed tag serialization."));
        var vote = await CheckAsync(api, handler, new MusicCommentVoteOperation(new()
        {
            MusicPublicId = Id, MusicCommentPublicId = OtherId, Vote = -1
        }), "/Musics/MusicCommentVote", "POST",
            bodyCheck: body => Ensure(body.GetProperty("vote").GetInt32() == -1, "Desired dislike serialization."),
            responseJson: """{"content":{"likes":2,"dislikes":1,"myVote":-1}}""");
        Ensure(vote is { Likes: 2, Dislikes: 1, MyVote: -1 }, "Vote counts round trip.");
        await CheckAsync(api, handler, new MusicCommentTagSearchOperation(new() { Type = "client", Query = "Ali & Co" }),
            "/Musics/MusicCommentTagSearch", "GET", "?Type=client&Query=Ali%20%26%20Co");
        await CheckAsync(api, handler, new MusicReactionsOperation(new() { MusicPublicId = Id }), "/Musics/MusicReactions", "GET", $"?MusicPublicId={PublicId}");
        await CheckAsync(api, handler, new MusicReactionTypesOperation(new()), "/Musics/MusicReactionTypes", "GET");
        await CheckAsync(api, handler, new MusicReactionOperation(new() { MusicPublicId = Id, MusicReactionTypePublicId = OtherId, Reacted = true }), "/Musics/MusicReaction", "POST");
        await CheckAsync(api, handler, new MusicLikeOperation(new() { MusicPublicId = Id, Liked = true }), "/Musics/MusicLike", "POST");
        await CheckAsync(api, handler, new MusicViewOperation(new() { MusicPublicId = Id }), "/Musics/MusicView", "POST");
        await CheckAsync(api, handler, new MusicPlayOperation(new() { MusicPublicId = Id, PlaybackPublicId = OtherId }), "/Musics/MusicPlay", "POST");
        await CheckAsync(api, handler, new MusicFeaturesOperation(new() { Limit = 12 }), "/Musics/MusicFeatures", "POST");
        await CheckAsync(api, handler, new MusicPlaylistsOperation(new() { MusicPublicId = Id }), "/Musics/MusicPlaylists", "POST");
        await CheckAsync(api, handler, new MusicLibraryOperation(new() { PageSize = 5, Cursor = "next" }), "/Musics/MusicLibrary", "POST");
        await CheckAsync(api, handler, new MusicPlaylistDetailsOperation(new() { MusicPlaylistPublicId = Id, PageSize = 30 }), "/Musics/MusicPlaylistDetails", "POST");
        await CheckAsync(api, handler, new MusicPlaylistCreateOperation(new() { MusicPublicId = Id, Title = "آهنگ‌های من" }), "/Musics/MusicPlaylistCreate", "POST");
        await CheckAsync(api, handler, new MusicPlaylistMembershipOperation(new() { MusicPublicId = Id, MusicPlaylistPublicIds = [OtherId] }), "/Musics/MusicPlaylistMembership", "POST",
            bodyCheck: body => Ensure(body.GetProperty("musicPlaylistPublicIds")[0].GetGuid() == OtherId, "Playlist ID collection serialization failed."));

        await CheckAsync(api, handler, new StoriesOperation(), "/Stories/Stories", "GET");
        await CheckAsync(api, handler, new MusicStoriesOperation(new() { MusicPublicId = Id }), "/Stories/MusicStories", "GET", $"?MusicPublicId={PublicId}");
        await CheckAsync(api, handler, new StoryDetailsOperation(new() { StoryPublicId = Id }), "/Stories/StoryDetails", "GET", $"?StoryPublicId={PublicId}");
        await CheckAsync(api, handler, new StoryViewOperation(new() { StoryPublicId = Id }), "/Stories/StoryView", "POST");
        await CheckAsync(api, handler, new StoryLikeOperation(new() { StoryPublicId = Id, Liked = true }), "/Stories/StoryLike", "POST");
        await CheckAsync(api, handler, new StoryCreateOperation(new()
        {
            ContentMediaPublicId = Id,
            StoryContentTypePublicId = OtherId,
            Title = "استوری",
            ExpireDateTime = null,
            Widgets = [new StoryWidgetCreateRequest { MusicPublicId = Id, X = .25f, Y = .75f, Rotation = -15.5f, ZIndex = 2 }]
        }), "/Stories/StoryCreate", "POST", bodyCheck: body =>
        {
            Ensure(body.GetProperty("expireDateTime").ValueKind == JsonValueKind.Null, "Nullable story expiration changed.");
            var widget = body.GetProperty("widgets")[0];
            Ensure(widget.GetProperty("musicPublicId").GetGuid() == Id && widget.GetProperty("rotation").GetSingle() == -15.5f, "Nested story widget serialization failed.");
        });

        const string query = "آهنگ + 100% & mix/?";
        handler.Expect("/Search/Global", "GET", "?Query=" + Uri.EscapeDataString(query), authorized: true,
            """
            {"ItemType":"music","PublicId":"0195dd3c-9a3e-7c4a-8c6f-2e9c0f6b1a72","Title":"آهنگ"}
            {"itemType":"client","publicId":"0195dd3c-9a3e-7c4a-8c6f-2e9c0f6b1a73","username":"sample"}
            """);
        var count = 0;
        await foreach (var item in api.SendStreamRequestAsync(new GlobalSearchOperation(new() { Query = query })))
        {
            Ensure(item.PublicId == (count == 0 ? Id : OtherId), "Streaming search item/case-insensitive JSON failed.");
            count++;
        }
        Ensure(count == 2, "Streaming search lost a result.");
        await CheckDeviceSessionsAsync(api, handler);
        Console.WriteLine("PASS: all checked built-in operations (including artist profile, tracks and follow); GET routing, auth, request/response metadata, nested JSON, logout repeat and streamed search with reflection disabled.");
    }

    private static async Task CheckExplorerMenuAsync()
    {
        const string path = "/Clients/WindowsExplorerMenu";
        const string persian = """{"content":{"items":[{"key":"music","title":"موسیقی","route":"mizon://music","logo":"music"}]}}""";
        const string english = """{"content":{"items":[{"key":"music","title":"Music","route":"mizon://music","logo":"music"}]}}""";
        using var handler = new OperationHandler { CacheUntil = DateTimeOffset.UtcNow.AddSeconds(30) };
        using var http = new HttpClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var language = "fa-IR";
        using var api = new MizonApi(http, cache, ownsHttpClient: false, () => language);
        api.SetToken("explorer-menu-fixture-a");

        var operation = new WindowsExplorerMenuOperation();
        var menu = await CheckAsync(api, handler, operation, path, "GET", responseJson: persian);
        var hit = await api.SendRequestAsync(operation);
        Ensure(menu.Items is [{ Key: "music", Title: "موسیقی", Route: "mizon://music", Logo: "music" }]
            && hit.IsFromCache && handler.CallCount == 1, "Explorer menu requires generated metadata and caches only fresh replies.");
        language = "en-US";
        Ensure((await CheckAsync(api, handler, operation, path, "GET", responseJson: english)).Items[0].Title == "Music",
            "A language change must not reuse the Explorer cache.");
        api.SetToken("explorer-menu-fixture-b");
        handler.CacheUntil = null;
        Ensure((await CheckAsync(api, handler, operation, path, "GET", responseJson: """{"content":{"items":[]}}""")).Items.Length == 0,
            "An account change must not reuse the Explorer menu cache.");
        await CheckAsync(api, handler, operation, path, "GET");
        Console.WriteLine("PASS: Explorer menu contract, required cache deadline, language and session partitioning.");
    }

    private static async Task CheckDeviceSessionsAsync(MizonApi api, OperationHandler handler)
    {
        var operation = new ClientSessionsOperation(new());
        var content = await CheckAsync(api, handler, operation, "/Clients/Sessions", "GET",
            responseJson: $$$"""{"content":{"inactivityDays":90,"sessions":[{"sessionPublicId":"{{{PublicId}}}","platform":"Windows","appVersion":"1.0","osVersion":"11","deviceName":"Fixture","deviceModel":"Desktop","createdAtUtc":"2026-11-22T12:00:00Z","lastActiveAtUtc":"2026-11-23T18:30:00Z","isCurrent":true,"isOnline":true,"isUnconfirmed":true}]}}""");
        Ensure(content is { InactivityDays: 90, Sessions: [{ IsCurrent: true, IsOnline: true, IsUnconfirmed: true }] },
            "Generated device session DTO lost status.");
        await CheckAsync(api, handler, operation, "/Clients/Sessions", "GET",
            responseJson: """{"content":{"inactivityDays":0,"sessions":[]}}""");
        var confirm = await CheckAsync(api, handler, new ConfirmSessionOperation(new() { SessionPublicId = Id }),
            "/Clients/ConfirmSession", "POST", responseJson: """{"content":{"confirmed":true}}""",
            bodyCheck: body => Ensure(body.GetProperty("sessionPublicId").GetGuid() == Id, "Incorrect confirmation target."));
        Ensure(confirm.Confirmed, "Confirmation result was lost.");

        SessionRevokedEventArgs? notice = null;
        api.SessionRevoked += (_, signal) => notice = signal;
        handler.Expect("/Clients/Sessions", "GET", "", authorized: true, "");
        handler.Status = HttpStatusCode.Unauthorized;
        await api.SendRequestAsync(operation);
        Ensure(notice is null, "Ordinary 401 triggered a revocation.");
        handler.Revoked = true;
        handler.BeforeResponse = () => api.SetToken("replacement-token");
        await api.SendRequestAsync(operation);
        Ensure(notice is null, "Response from a previous sign-in revoked the replacement session.");
        handler.BeforeResponse = null;
        await api.SendRequestAsync(operation);
        Ensure(notice is not null && api.IsCurrentSession(notice), "Current signed-in session did not receive the revocation marker.");
        api.SetToken("another-token");
        Ensure(!api.IsCurrentSession(notice!), "Queued notice remained current after a token change.");
        Console.WriteLine("PASS: device sessions use generated JSON without caching. The 401 marker applies only to the request's sign-in.");
    }

    private static async Task<TResponse> CheckAsync<TRequest, TResponse>(MizonApi api, OperationHandler handler,
        MizonApiRequest<TRequest, TResponse> operation, string path, string method, string query = "", bool authorized = true,
        string? responseJson = null, Action<JsonElement>? bodyCheck = null)
        where TRequest : IApiRequest where TResponse : IApiResponse
    {
        var calls = handler.CallCount;
        handler.Expect(path, method, query, authorized, responseJson ?? (calls % 2 == 0 ? "{\"Content\":{},\"Error\":null}" : "{\"content\":{},\"error\":null}"), bodyCheck);
        var response = await api.SendRequestAsync(operation);
        Ensure(response.IsSuccess && response.Content is not null, $"{path} failed: {response.Error?.Title}: {response.Error?.Details}");
        Ensure(handler.CallCount == calls + 1, $"{path} did not reach the transport (unexpected cache hit).");
        return response.Content!;
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class OperationHandler : HttpMessageHandler
    {
        private string _path = string.Empty;
        private string _method = string.Empty;
        private string _query = string.Empty;
        private string _response = string.Empty;
        private bool _authorized;
        private Action<JsonElement>? _bodyCheck;
        public int CallCount { get; private set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public bool Revoked { get; set; }
        public DateTimeOffset? CacheUntil { get; set; }
        public Action? BeforeResponse { get; set; }

        public void Expect(string path, string method, string query, bool authorized, string response, Action<JsonElement>? bodyCheck = null)
            => (_path, _method, _query, _authorized, _response, _bodyCheck) = (path, method, query, authorized, response, bodyCheck);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            Ensure(request.RequestUri?.AbsolutePath == _path, $"Wrong route: {request.RequestUri} (expected {_path}).");
            Ensure(request.RequestUri?.Query == _query, $"Wrong query for {_path}: {request.RequestUri?.Query} (expected {_query}).");
            Ensure(request.Method.Method == _method, $"Wrong HTTP method for {_path}.");
            Ensure((request.Headers.Authorization is not null) == _authorized, $"Wrong authentication policy for {_path}.");

            if (_method == "POST")
            {
                Ensure(request.Content is not null, $"Missing request body for {_path}.");
                await using var bodyStream = await request.Content!.ReadAsStreamAsync(cancellationToken);
                using var gzip = request.Content.Headers.ContentEncoding.Contains("gzip") ? new GZipStream(bodyStream, CompressionMode.Decompress, leaveOpen: true) : null;
                using var document = await JsonDocument.ParseAsync(gzip is null ? bodyStream : gzip, cancellationToken: cancellationToken);
                var content = document.RootElement.GetProperty("content");
                Ensure(content.ValueKind == JsonValueKind.Object, $"Missing request content object for {_path}.");
                _bodyCheck?.Invoke(content);
            }

            BeforeResponse?.Invoke();
            var response = new HttpResponseMessage(Status)
            {
                Content = new StringContent(_response, Encoding.UTF8, _path == "/Search/Global" ? "application/x-ndjson" : "application/json")
            };
            if (Revoked) response.Headers.Add("Mizon-Session-Revoked", "1");
            if (CacheUntil is { } deadline)
                response.Headers.Add("Mizon-Cache-Until", deadline.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
            return response;
        }
    }
}
