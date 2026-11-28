# Runtime Async in the .NET SDK

- Owner: Codex
- Task: 2026-11-28-runtime-async
- Base: `60864aaeefe1fca0086268f9250e1a940cbba42d`
- Owned files: the transport and typed client project files and this task note.
- Companion repository: `Mizon.Server.API`, with an independent opt-in and no wire dependency.

Both SDK libraries enable `runtime-async=on` for .NET 11. Build with
`-p:UseRuntimeAsync=false` to opt out. Assembly metadata showed 16 Runtime
Async methods in the transport and 14 in the typed client (zero in each
baseline). Both managed and NativeAOT win-x64 SDK diagnostics passed
with reflection-based JSON disabled, including streaming, cancellation,
media resume, peer TLS, SignalR reconnect and presence cleanup.

Three process runs per mode on SDK 11.0.100 with nine samples per case
used synthetic in-memory transport. Small and large JSON reads allocated
72 fewer bytes per operation. Cached reads and NDJSON allocations were
essentially flat. Latency was mixed across workloads, and these fixtures
do not measure production SQL or media latency.
