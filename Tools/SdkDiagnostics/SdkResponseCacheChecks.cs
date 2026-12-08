using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Mizon.API;
using Mizon.API.Client.Operations.Clients;
using Mizon.API.Client.Operations.Media;
using Mizon.API.Client.Operations.Musics;
using Mizon.API.Client.Requests.Media;
using Mizon.API.Client.Operations.Stories;

internal static class SdkResponseCacheChecks
{
    private static readonly Guid Id = Guid.Parse("2c1b71f9-bec2-4f9b-a856-18291ac10001");

    public static async Task RunAsync()
    {
        using var transport = new CacheHandler();
        using var http = new HttpClient(transport);
        using var memory = new MemoryCache(new MemoryCacheOptions());
        using var api = new MizonApi(http, memory);
        api.SetToken("sdk-cache-fixture");

        var library = new MusicLibraryOperation(new() { PageSize = 3 });
        var firstLibrary = await api.SendRequestAsync(library);
        Require(firstLibrary is { IsSuccess: true, IsFromCache: false }, "first library request reaches the server");
        Require((await api.SendRequestAsync(library)).IsFromCache, "explicit read-only POST caches");
        Require(transport.LibraryEncoding is null && transport.LibraryRequests == 1, "small read-only POST is sent as directly cacheable JSON");
        Require(!(await api.SendRequestAsync(new MusicLibraryOperation(new() { PageSize = 4 }))).IsFromCache,
            "different paging JSON cannot hit the same cache key");
        Require(await IsMoodCachedAsync(), "catalog reads are cached");
        var write = new MusicPlaylistCreateOperation(new() { MusicPublicId = Id, Title = "fixture" });
        Require((await api.SendRequestAsync(write)).IsSuccess, "write request succeeds");
        Require(!(await api.SendRequestAsync(library)).IsFromCache, "playlist writes invalidate library reads");
        Require(await IsMoodCachedAsync(), "playlist writes preserve unrelated mood cache entries");

        // A response from before the mutation may still finish successfully,
        // but must never become the cached result for post-mutation reads.
        var anotherPage = new MusicLibraryOperation(new() { PageSize = 5 });
        transport.PauseLibraryRead = true;
        var racing = api.SendRequestAsync(anotherPage).AsTask();
        await transport.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
        transport.FailWrite = true;
        try
        {
            Require(!(await api.SendRequestAsync(write)).IsSuccess, "failed reply may follow a committed write");
        }
        finally
        {
            transport.ReleaseRead.TrySetResult();
        }
        Require((await racing).IsSuccess, "the earlier request naturally completes");
        Require(!(await api.SendRequestAsync(anotherPage)).IsFromCache, "the old in-flight response cannot refill the new generation");
        Require((await api.SendRequestAsync(anotherPage)).IsFromCache, "a post-mutation response may populate the new generation");

        var media = new MediaOperation(new MediaRequest { MediaPublicId = Id });
        transport.MediaDeadline = null;
        Require(!(await api.SendRequestAsync(media)).IsFromCache && !(await api.SendRequestAsync(media)).IsFromCache,
            "a response without a server deadline cannot cache possible signed media metadata");
        transport.MediaDeadline = DateTimeOffset.UtcNow.AddMilliseconds(700);
        Require(!(await api.SendRequestAsync(media)).IsFromCache && (await api.SendRequestAsync(media)).IsFromCache,
            "an explicit deadline enables the Mizon SDK cache on an otherwise private response");
        await Task.Delay(transport.MediaDeadline.Value - DateTimeOffset.UtcNow + TimeSpan.FromMilliseconds(40));
        Require(!(await api.SendRequestAsync(media)).IsFromCache && !(await api.SendRequestAsync(media)).IsFromCache,
            "an expired server response never extends the deadline locally");

        var me = new MeOperation(new());
        Require(!(await api.SendRequestAsync(me)).IsFromCache && !(await api.SendRequestAsync(me)).IsFromCache,
            "session bootstrap can still check the server on every request");
        Require(transport.Writes == 2, "writes are always sent");
        var daily = new MusicViewTrendOperation(new() { MusicPublicId = Id, Period = "daily" });
        var yearly = new MusicViewTrendOperation(new() { MusicPublicId = Id, Period = "yearly" });
        var trend = await api.SendRequestAsync(daily);
        Require(trend is { IsFromCache: false, Content: { Period: "daily", Total: 3, Plays: 8, Comments: 1, Buckets: [{ Views: 3 }] } },
            "trend dates, counts and buckets deserialize without reflection");
        Require((await api.SendRequestAsync(daily)).IsFromCache && !(await api.SendRequestAsync(yearly)).IsFromCache,
            "the SDK caches a trend and separates periods");
        await api.SendRequestAsync(new MusicPlayOperation(new() { MusicPublicId = Id, PlaybackPublicId = Guid.NewGuid() }));
        Require(!(await api.SendRequestAsync(daily)).IsFromCache, "plays invalidate cached trends");
        await api.SendRequestAsync(new MusicViewOperation(new() { MusicPublicId = Id }));
        Require(!(await api.SendRequestAsync(daily)).IsFromCache, "views invalidate cached trends");
        var history = new MusicViewHistoryOperation(new() { MusicPublicId = Id, Period = "daily" });
        var annual = new MusicViewHistoryOperation(new() { MusicPublicId = Id, Period = "yearly" });
        var comments = new MusicCommentInsightsOperation(new() { MusicPublicId = Id });
        var listening = new MusicListeningInsightsOperation(new() { MusicPublicId = Id });
        var pulse = new MusicPulseInsightsOperation(new() { MusicPublicId = Id });
        Require((await api.SendRequestAsync(history)).Content is { Total: 3, Period: "daily" } &&
            (await api.SendRequestAsync(annual)).Content is { Period: "yearly" } &&
            (await api.SendRequestAsync(comments)).Content is { Total: 6, Replies: 3, Timed: 1 } &&
            (await api.SendRequestAsync(listening)).Content is { Plays: 8, Listeners: 5 } &&
            (await api.SendRequestAsync(pulse)).Content is { SampleCount: 0, AverageBpm: null },
            "each card deserializes its own bounded response");
        await api.SendRequestAsync(new MusicPlayOperation(new() { MusicPublicId = Id, PlaybackPublicId = Guid.NewGuid() }));
        Require(!(await api.SendRequestAsync(listening)).IsFromCache && (await api.SendRequestAsync(history)).IsFromCache &&
            (await api.SendRequestAsync(comments)).IsFromCache && (await api.SendRequestAsync(pulse)).IsFromCache,
            "a play invalidates only the listening insight");
        await api.SendRequestAsync(new MusicViewOperation(new() { MusicPublicId = Id }));
        Require(!(await api.SendRequestAsync(history)).IsFromCache && !(await api.SendRequestAsync(annual)).IsFromCache &&
            (await api.SendRequestAsync(listening)).IsFromCache && (await api.SendRequestAsync(comments)).IsFromCache,
            "a view invalidates view periods while comments and plays stay cached");
        Console.WriteLine("PASS SDK read caching: typed GET/POST, domain invalidation, in-flight races, deadline and fresh auth.");
        await TrackReadsAsync();
        await CoalescedMediaAsync();

        async Task<bool> IsMoodCachedAsync()
        {
            var mood = new ClientMoodTypesOperation(new());
            await api.SendRequestAsync(mood);
            return (await api.SendRequestAsync(mood)).IsFromCache && transport.MoodRequests == 1;
        }
    }

    private static async Task CoalescedMediaAsync()
    {
        using var transport = new CacheHandler { PauseMediaRead = true, MediaDeadline = DateTimeOffset.UtcNow.AddMinutes(1) };
        using var http = new HttpClient(transport);
        using var memory = new MemoryCache(new MemoryCacheOptions());
        using var api = new MizonApi(http, memory);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        api.SetToken("synthetic-session-coalescing");
        var media = new MediaOperation(new() { MediaPublicId = Id });
        var first = api.SendRequestAsync(media, stop.Token).AsTask();
        await transport.ReadStarted.Task.WaitAsync(stop.Token);
        var pending = Enumerable.Range(0, 15).Select(_ => api.SendRequestAsync(media, stop.Token).AsTask()).ToArray();
        using var abandoned = new CancellationTokenSource();
        var cancelled = api.SendRequestAsync(media, abandoned.Token).AsTask();
        abandoned.Cancel();
        Require((await cancelled.WaitAsync(stop.Token)).Error?.Code == 105, "a queued cancellation does not cancel the active reader");

        var independent = new MediaOperation(new() { MediaPublicId = Guid.NewGuid() });
        Require((await api.SendRequestAsync(independent, stop.Token)).IsSuccess && transport.MediaRequests == 2,
            "a different media key reads while the first key is held");
        transport.ReleaseRead.TrySetResult();
        var responses = await Task.WhenAll(pending.Prepend(first));
        Require(responses.All(item => item.IsSuccess) && responses.Count(item => item.IsFromCache) == 15
            && transport.MediaRequests == 2, "sixteen duplicate cold reads send one HTTP request for their key");

        transport.MediaDeadline = null;
        var signed = new MediaOperation(new() { MediaPublicId = Guid.NewGuid() });
        var uncached = await Task.WhenAll(api.SendRequestAsync(signed, stop.Token).AsTask(),
            api.SendRequestAsync(signed, stop.Token).AsTask());
        Require(uncached.All(item => item is { IsSuccess: true, IsFromCache: false }) && transport.MediaRequests == 4,
            "a noncacheable reply is never reused by waiters");

        using var cancelledProducerTransport = new CacheHandler
        {
            PauseMediaRead = true,
            MediaDeadline = DateTimeOffset.UtcNow.AddMinutes(1)
        };
        using var cancelledProducerHttp = new HttpClient(cancelledProducerTransport);
        using var otherApi = new MizonApi(cancelledProducerHttp, memory);
        using var producerCancellation = new CancellationTokenSource();
        otherApi.SetToken("synthetic-other-session");
        var producer = otherApi.SendRequestAsync(media, producerCancellation.Token).AsTask();
        await cancelledProducerTransport.ReadStarted.Task.WaitAsync(stop.Token);
        var survivor = otherApi.SendRequestAsync(media, stop.Token).AsTask();
        producerCancellation.Cancel();
        Require((await producer).Error?.Code == 105 && (await survivor).IsSuccess && cancelledProducerTransport.MediaRequests == 2,
            "a cancelled producer hands the key to another reader instead of poisoning it");
        Console.WriteLine("PASS SDK cold media burst: 16 reads -> 1 HTTP request, plus cancellation, distinct keys and no-store handling.");
    }

    private static async Task TrackReadsAsync()
    {
        using var transport = new CacheHandler();
        using var http = new HttpClient(transport);
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var language = "en-US";
        using var api = new MizonApi(http, memory, ownsHttpClient: false, languageProvider: () => language);
        api.SetToken("track-cache-account");
        var album = new MusicAlbumMusicsOperation(new() { MusicPublicId = Id });
        var artist = new MusicContributorMusicsOperation(new() { MusicPublicId = Id });
        var list = new StoriesOperation();
        var rail = new MusicStoriesOperation(new() { MusicPublicId = Id });
        var detail = new StoryDetailsOperation(new() { StoryPublicId = Id });
        Require(!(await api.SendRequestAsync(rail)).IsFromCache && !(await api.SendRequestAsync(rail)).IsFromCache
            && !(await api.SendRequestAsync(album)).IsFromCache && !(await api.SendRequestAsync(album)).IsFromCache,
            "track catalogs and stories respect a server bypass without a deadline");

        transport.TrackDeadline = DateTimeOffset.UtcNow.AddMinutes(3);
        await api.SendRequestAsync(album);
        await api.SendRequestAsync(artist);
        await api.SendRequestAsync(list);
        await api.SendRequestAsync(rail);
        await api.SendRequestAsync(detail);
        Require((await api.SendRequestAsync(album)).IsFromCache && (await api.SendRequestAsync(artist)).IsFromCache
            && (await api.SendRequestAsync(list)).IsFromCache && (await api.SendRequestAsync(rail)).IsFromCache
            && (await api.SendRequestAsync(detail)).IsFromCache, "each repeated track or story read hits local memory");

        await api.SendRequestAsync(new MusicViewOperation(new() { MusicPublicId = Id }));
        await api.SendRequestAsync(new MusicPlayOperation(new() { MusicPublicId = Id, PlaybackPublicId = Guid.NewGuid() }));
        Require((await api.SendRequestAsync(album)).IsFromCache && (await api.SendRequestAsync(artist)).IsFromCache,
            "track view and play writes preserve album and artist entries");
        await api.SendRequestAsync(new MusicLikeOperation(new() { MusicPublicId = Id, Liked = true }));
        Require(!(await api.SendRequestAsync(album)).IsFromCache && !(await api.SendRequestAsync(artist)).IsFromCache
            && (await api.SendRequestAsync(rail)).IsFromCache, "a music like invalidates both catalog lists without touching stories");

        await api.SendRequestAsync(new StoryLikeOperation(new() { StoryPublicId = Id, Liked = true }));
        Require((await api.SendRequestAsync(rail)).IsFromCache && (await api.SendRequestAsync(list)).IsFromCache
            && !(await api.SendRequestAsync(detail)).IsFromCache, "a story like changes details without invalidating either list");
        await api.SendRequestAsync(new StoryViewOperation(new() { StoryPublicId = Id }));
        Require(!(await api.SendRequestAsync(rail)).IsFromCache && !(await api.SendRequestAsync(list)).IsFromCache
            && !(await api.SendRequestAsync(detail)).IsFromCache, "viewing a story invalidates the client's list flags and details");
        await api.SendRequestAsync(new StoryCreateOperation(new() { ContentMediaPublicId = Id, StoryContentTypePublicId = Id }));
        Require(!(await api.SendRequestAsync(rail)).IsFromCache && !(await api.SendRequestAsync(list)).IsFromCache,
            "creating a story invalidates both story lists");

        language = "fa-IR";
        Require(!(await api.SendRequestAsync(rail)).IsFromCache, "the story cache separates languages");
        api.SetToken("another-track-cache-account");
        Require(!(await api.SendRequestAsync(rail)).IsFromCache && (await api.SendRequestAsync(rail)).IsFromCache,
            "the story cache separates authenticated sessions");
        transport.TrackDeadline = DateTimeOffset.UtcNow.AddSeconds(-1);
        var other = new MusicStoriesOperation(new() { MusicPublicId = Guid.NewGuid() });
        Require(!(await api.SendRequestAsync(other)).IsFromCache && !(await api.SendRequestAsync(other)).IsFromCache,
            "entries are keyed by track and an expired deadline never repopulates memory");
        Console.WriteLine("PASS SDK track reads: catalog hits survive opening tracks, scoped dependencies, session separation and absolute deadlines.");
    }

    private sealed class CacheHandler : HttpMessageHandler
    {
        private readonly ConcurrentDictionary<string, int> _requests = new(StringComparer.Ordinal);
        public int LibraryRequests => _requests.GetValueOrDefault("/Musics/MusicLibrary");
        public int MoodRequests => _requests.GetValueOrDefault("/Clients/ClientMoodTypes");
        public int MediaRequests => _requests.GetValueOrDefault("/Medias/Media");
        public int Writes => _requests.GetValueOrDefault("/Musics/MusicPlaylistCreate");
        public TaskCompletionSource ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReleaseRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool PauseLibraryRead { get; set; }
        public bool PauseMediaRead { get; set; }
        public bool FailWrite { get; set; }
        public string? LibraryEncoding { get; private set; }
        public DateTimeOffset? MediaDeadline { get; set; }
        public DateTimeOffset? TrackDeadline { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            _requests.AddOrUpdate(path, 1, static (_, current) => current + 1);
            if (path == "/Musics/MusicLibrary")
            {
                LibraryEncoding = request.Content?.Headers.ContentEncoding.SingleOrDefault();
                if (PauseLibraryRead)
                {
                    PauseLibraryRead = false;
                    ReadStarted.TrySetResult();
                    await ReleaseRead.Task.WaitAsync(cancellationToken);
                }
            }
            if (path == "/Medias/Media" && PauseMediaRead)
            {
                PauseMediaRead = false;
                ReadStarted.TrySetResult();
                await ReleaseRead.Task.WaitAsync(cancellationToken);
            }
            if (path == "/Musics/MusicPlaylistCreate" && FailWrite)
                throw new HttpRequestException("Synthetic lost response after write");

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"content":{}}""", Encoding.UTF8, "application/json"),
            };
            if (path == "/Medias/Media")
            {
                response.Headers.CacheControl = new CacheControlHeaderValue { Private = true, NoStore = true };
                if (MediaDeadline is { } deadline)
                    response.Headers.Add("Mizon-Cache-Until", deadline.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            }
            if (path is "/Musics/MusicAlbumMusics" or "/Musics/MusicContributorMusics" or "/Stories/Stories" or "/Stories/MusicStories" or "/Stories/StoryDetails")
            {
                response.Headers.CacheControl = new CacheControlHeaderValue { Private = true, NoStore = true };
                if (TrackDeadline is { } deadline)
                    response.Headers.Add("Mizon-Cache-Until", deadline.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            }
            if (path is "/Musics/MusicViewTrend" or "/Musics/MusicViewHistory")
            {
                var period = request.RequestUri.Query.EndsWith("yearly", StringComparison.Ordinal) ? "yearly" : "daily";
                response.Content.Dispose();
                response.Content = new StringContent($$$"""
                    {"content":{"period":"{{{period}}}","buckets":[{"startUtc":"2026-12-04T00:00:00Z","views":3}],"total":3,"plays":8,"comments":1,"asOfUtc":"2026-12-04T01:02:03Z"}}
                    """, Encoding.UTF8, "application/json");
                response.Headers.Add("Mizon-Cache-Until", DateTimeOffset.UtcNow.AddSeconds(30).ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            }
            else if (path is "/Musics/MusicCommentInsights" or "/Musics/MusicListeningInsights" or "/Musics/MusicPulseInsights")
            {
                var json = path switch
                {
                    "/Musics/MusicCommentInsights" => """{"content":{"total":6,"replies":3,"timed":1}}""",
                    "/Musics/MusicListeningInsights" => """{"content":{"plays":8,"listeners":5,"latestPlayUtc":"2026-12-04T01:00:00Z"}}""",
                    _ => """{"content":{"sampleCount":0,"averageBpm":null}}"""
                };
                response.Content.Dispose();
                response.Content = new StringContent(json, Encoding.UTF8, "application/json");
                response.Headers.Add("Mizon-Cache-Until", DateTimeOffset.UtcNow.AddSeconds(30).ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            }
            return response;
        }
    }

    private static void Require(bool condition, string check)
    {
        if (!condition) throw new InvalidOperationException("SDK cache: " + check);
    }
}
