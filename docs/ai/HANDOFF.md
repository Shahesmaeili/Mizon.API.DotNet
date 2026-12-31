# SDK handoff

## Direct Messenger — 2026-12-31

See [authenticated conversations and calls](tasks/2026-12-31-direct-messenger.md).

## Track voice renditions — 2026-12-16

See the [voice rendition handoff](tasks/2026-12-16-track-voice-renditions.md).


## Track playlist insights — 2026-12-13

MusicPlaylistInsightsOperation reads the viewer-scoped playlist count and latest
track addition, with up to five ordered items in Recent. The SDK cache is bounded by the server deadline and playlist,
relationship and music content dependencies.

## Timed music file structure — 2026-12-09

MusicFileStructuresOperation supplies the Windows waveform's source-derived
sections with bilingual tags and catalog colors. See the
[SDK contract and cache policy](tasks/2026-12-09-music-file-structures.md).

## Acoustic song recognition — 2026-12-09

`MizonSocket.RecognizeMusicAsync` uses the existing authenticated SignalR
connection for duplex fingerprint batches and live ranked track snapshots.
See the [SDK contract](tasks/2026-12-09-audio-recognition.md).

## Media and track read optimization — 2026-12-09

Concurrent identical Media, MusicFile, Music, MusicComments, MusicViewHistory
and MusicStemMix reads wait for a single cacheable reply within the same cache
scope. Waiters keep their own cancellation. Noncacheable responses are fetched
independently. Media and MusicFile use a 60-second SDK cap and MusicStemMix uses
a two-minute cap, all bounded by the server deadline. When media metadata says
`peerManifestLookupAllowed` is false, the downloader skips peer lookups for
cold downloads and cached media. Older servers omitting the hint keep the
existing behavior. The matching server cache policy and field were published in `d974369`.

## Windows Explorer context menu

WindowsExplorerMenuOperation retrieves an ordered, localized list of
key/title/route/logo entries for the authenticated account. SDK cache entries
are isolated by session and language and expire within 45 seconds, capped by
the server deadline. The response uses source-generated JSON.

## ARM64 consumers — 2026-12-08

Both production packages remain AnyCPU. The Visual Studio ARM64 configuration
and a Windows ARM64 NativeAOT SDK diagnostics publish were verified. The same
diagnostics passed on the x64 NativeAOT executable with dynamic code and JSON
reflection disabled. A Linux ARM64 consumer publish and the Windows ARM64
benchmarks build also completed. ARM64 execution requires a suitable host.

The existing album and singer GET operations now deserialize optional
discovery card metadata for WinUI, including duration, localized genre
and performer public IDs. Album cards stay in SDK memory up to 2 minutes
and singer cards up to 1 minute. Story lists use 15 seconds and details use
8 seconds. These reads require a server cache deadline and vary by session,
device, language and request. Music views and plays leave album and singer
cards cached. Music likes invalidate both. Story views and creation refresh
the private lists and details. Story likes only invalidate details.

## Independent track insight reads — 2026-12-05

The typed view-history, comment, listening and pulse GET operations have
separate generated response types and cache policies. Only view history
accepts a period. Local view and play writes invalidate their respective
new analytics domains as well as the existing counter domain.

## Track views — 2026-12-04

The typed MusicViewTrend GET exposes hourly, daily and monthly buckets for
the selected period, with view, play and comment totals. The SDK caches it
for up to 15 seconds within the server deadline. View, play and comment
writes invalidate the cached read. The SDK diagnostics check period
separation, generated JSON and write invalidation.

## Random music suggestion — 2026-12-02

`MusicSuggestionOperation` returns one random song with a compact waveform
and optionally excludes the previous choice. See the
[wire contract and verification](tasks/2026-12-02-random-music-suggestion.md).

## Safe read cache — 2026-11-28

Operations opt in to local read caching by endpoint. The SDK honors the
server's absolute deadline and invalidates dependent domains after local
mutations. See the [required API review](API.md) for the cache matrix and
freshness behavior.

## Mood preview batches — 2026-11-28

`ClientMoodPreviewsOperation` sends up to 32 deduplicated, sorted preview
IDs. The typed response contains image bytes keyed by media ID. Catalog
and preview reads use the existing per-session SDK cache for 30 minutes.
The Windows picker uses the batch operation while the selected animated
emoji continues to use the shared media downloader.

Source-generated wire contracts, repeated catalog reads and canonical
preview cache keys passed isolated diagnostics in managed and NativeAOT
win-x64 builds.

## Account presence watch

The .NET socket can read and watch the authenticated account’s combined active-window state through
`WatchAccountPresenceAsync`, `AccountPresence` and `AccountPresenceChanged`.
See the [contract and checks](tasks/2026-11-25-dotnet-account-presence.md).

## Track comment discussion — 2026-11-20

The SDK exposes bounded discussion pages, replies, typed tags and votes in the
existing music operations and source-generated JSON. See the
[contract and checks](tasks/2026-11-20-music-comment-discussion.md).

## Main-window profile presence — 2026-11-11

The existing MizonSocket now exposes SetWindowPresenceAsync, nullable WindowPresence
and WindowPresenceChanged. It remembers latest focus without auto-starting another
socket, rejects stale/foreign acknowledgements, restores current intent on reconnect
and invalidates state on stop/sign-out/disposal. See the [contract and checks](tasks/2026-11-11-profile-window-presence.md).
Matching server and Windows changes are part of the coordinated presence task.

Snapshot reviewed on 2026-11-10. This is shared development context, not a lock or proof that another assistant has read it. Use [COLLABORATION.md](COLLABORATION.md) for ownership, branches, integration and delivery.

## Current implementation

- Two .NET 11 libraries: `Mizon.API` is transport/session/cache/SignalR; `Mizon.API.Client` is typed operations, DTOs, generated metadata and media download/cache.
- SDK selection is pinned to `11.0.100` with patch roll-forward. SignalR.Client, Extensions.Caching.Memory and Extensions.Http use stable `11.0.0`. Package IDs and the existing project/package version `1.1.6` are unchanged; no NuGet package was published.
- `Tools/SdkBenchmarks` measures production cached GET, small/large JSON transport and the actual global-search NDJSON operation with synthetic in-memory HTTP responses. It is separate from the functional diagnostic suite.
- The working tree includes typed profile, registration, mood, following-activity, music-feature/library/playlist-detail and playback-related operations in addition to the existing catalog, story and search operations. Their backend implementations live in the server repository.
- Search uses incremental JSON streaming through `SendStreamRequestAsync`. Media has progressive and complete-file download entry points; consumers should choose the appropriate existing method.
- Library projects declare AOT compatibility. Per-domain serialization contexts and `Tools/SdkDiagnostics` support reflection-disabled and native checks.
- MCP remains hosted by the Windows app/companion. Its implemented domains are authentication, appearance, declared navigation and taskbar pinning; this is not blanket exposure of all music or profile data.
- Public `mizon://welcome` navigation was removed in the Windows repository. Welcome remains an internal session-validation page and has dedicated authentication diagnostics there. The SDK has no reason to invent that deep link.

## Delivery policy

The user requests a precise commit and push after every completed implementation task. Future assistants must follow this from [AGENTS.md](../../AGENTS.md), stage only their scoped changes by default, and preserve other work. The current broader publication task is handled by the coordinating agent across repositories; this handoff does not assert a commit SHA or successful push before it is verified.

Use separate worktrees for simultaneous Codex/Claude/other work. Coordinate changes to `Endpoints.cs`, shared DTOs, serialization contexts, `MizonApi`, and `MizonSocket` because they can affect multiple clients. Record corresponding server/Windows branches or commits when a feature spans repositories.

## Verification evidence and limits

The 2026-11-10 .NET 11 migration passed the full isolated SDK diagnostic suite on
both the original .NET 10 baseline and .NET 11 candidate. A real .NET 11 `win-x64`
NativeAOT diagnostic publish also completed and its executable passed the same
transport, operations, media and loopback SignalR checks. Neither test path submits
real accounts, uses a real backend, changes app consent or writes database data.

Benchmark fixtures were verified on both runtimes. Before/after timing is a separate
serialized cross-repository run coordinated by the root task; see
[the migration task note](tasks/2026-11-10-net11-sdk.md). Do not treat one diagnostic
allocation printout as a comparative benchmark or claim a total application RAM
reduction. No visual or real-server UI checks were run by this SDK task.

`PERFORMANCE.md` records earlier SDK verification dated 2026-11-08, including native diagnostics and benchmark methodology. It must be read as historical evidence with its stated limits; the earlier publication-only documentation task did **not** rerun those historical benchmarks or real API/database operations.

The executable diagnostic suite and commands are in [PROJECT.md](PROJECT.md). The coordinating publication task should record its own build/test results separately. Do not infer that every current uncommitted change or every other platform client is verified by the earlier performance report.

## Verified peer-assisted media — 2026-11-21

The optional peer source adds verified media pieces without changing the origin
fallback for ordinary callers. See [wire contract and checks](tasks/2026-11-21-verified-peer-media.md).

## Next assistant checklist

1. Read `AGENTS.md`, the collaboration guide, this handoff and the affected source; check the actual branch/worktree status and incoming changes.
2. Identify whether the task changes wire contracts, caching, streaming semantics, ownership or observable MCP behavior.
3. Coordinate the matching server and Windows changes before publishing a breaking contract.
4. Run the relevant diagnostics with synthetic data and propagate cancellation/disposal correctly.
5. Update this handoff or a task note with scope, files, dependencies, exact checks, limitations and unfinished work; commit and push the task's changes and verify the remote ref.

Do not put credentials, runtime tokens, local approval stores, personal query traces or build outputs into handoff notes. Git synchronization and explicit file ownership provide coordination; Markdown alone does not make separate AI sessions aware of each other in real time.

Track details now deserialize optional active MusicVideo media and cover identifiers through the existing generated GET Music contract. The matching server and schema changes are needed to populate them.
