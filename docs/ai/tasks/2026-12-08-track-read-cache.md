# 2026-12-08 Track and story read cache

- Status: complete
- Owner: Codex
- Repository: Mizon.API.DotNet, codex/track-read-cache
- Base: 68c1961
- Related: Mizon.Server.API track read cache
- Ownership: typed album, singer and story cache policies, cache domains and SDK diagnostics

## Request and acceptance criteria

Keep album, artist and story reads cached in both the API and the client. A view or play should preserve catalog cards. A change to likes or story state must refresh the dependent reads.

## Implementation and decisions

Album cards use a two-minute maximum and singer cards use one minute. Story lists use 15 seconds and details use eight seconds. The client never extends the server deadline. Serialized contracts and callers are unchanged.

## Validation

| Command / environment | Result | Limits |
| --- | --- | --- |
| SdkDiagnostics Release and --cache-only | Passed | Synthetic HTTP fixtures |
| SdkDiagnostics win-x64 NativeAOT with --cache-only | Passed | No UI or real account |

## Handoff and publication

The Windows app uses these operations through the existing SDK project reference. The server cache matrix documents the matching deadlines and invalidation. Publish to main without a NuGet package release.
