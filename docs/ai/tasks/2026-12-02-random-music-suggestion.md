# Typed random music suggestion

- Status: complete
- Owner: Codex
- Date: 2026-12-02
- Repository and work branch: Mizon.API.DotNet, `codex/random-music-suggestion-sdk`
- Base commit: `06de6dc4dd203cb17a12ee4b42f96afd6fc17bd1`
- Scope: typed music operation, wire DTOs and SDK diagnostics.

## Request and acceptance criteria

Expose the server's random music draw to Windows with the music and media IDs,
localized title and genre, credited artists, duration and bounded waveform.

## Implementation and decisions

The authenticated GET uses source-generated JSON. Omitting the previous song ID
keeps the query empty. Every draw reaches the server. Cover and audio use the
existing media contracts.

## Validation

Managed and NativeAOT win-x64 SDK diagnostics passed. They cover wire
conversion, absent and present exclusion IDs, and repeated uncached draws
using a synthetic HTTP transport.

## Handoff

Requires the server's `GET /Musics/MusicSuggestion` and supplies the Windows
popup and Music Home MCP work.

## Publication

Target branch: `main`. Server dependency:
[b77da79](https://github.com/Shahesmaeili/Mizon.Server.API/commit/b77da79691dfb1c13d42bfa1d3701552361e43f7).
