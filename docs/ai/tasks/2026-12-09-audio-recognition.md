# Duplex acoustic recognition in the .NET SDK

- Status: complete
- Owner: Codex
- Date: 2026-12-09
- Repository: Mizon.API.DotNet
- Base: ae1004a
- Owned areas: audio landmark extraction, authenticated SignalR recognition stream and transport checks

## Contract

`MizonSocket.RecognizeMusicAsync` opens one SignalR invocation on the
existing authenticated connection. The upload contains only numbered batches
of unsigned 34-bit landmarks and relative 20 ms frames. Recording and audio
permission remain in the platform client. Playback data, raw samples and
audio files are absent from this transport.

Algorithm version 1 takes consecutive 12 kHz mono samples. It uses Hann windows,
an in-place radix-2 FFT and triplets of spectral landmarks. The server indexer
builds against the identical source file. Any incompatible change to
normalization, hashes or timing requires updating the protocol version and
rebuilding the index before enabling that client.

Replies contain a status and a complete ranked snapshot. More than one match
can arrive before upload ends. Track IDs are stable across reordering.
Cancelling or leaving the enumeration stops its upload. Searching across
authentication generations is rejected. Results bypass the SDK GET cache.

## Validation

The socket diagnostics exchange both directions over WebSocket with
source-generated JSON, hold the second upload until two candidates arrive,
and check final snapshots. The server repository separately tests the same
SignalR wire contract with a SQL-backed catalog and a native-decoded recording.
