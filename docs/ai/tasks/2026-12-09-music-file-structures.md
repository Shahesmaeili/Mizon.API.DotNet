# SDK track structure contract — 2026-12-09

- Status: complete
- Owner: Codex
- Base: 8a0d32c
- Branch: codex/arezoomeh-structure
- Ownership: MusicFileStructures operation, typed request/response, playback
  JSON context, endpoint constant and operation diagnostics.
- Dependencies: the Mizon.Server.API GET /Musics/MusicFileStructures route
  and Mizon.Database AddMusicFileStructures migration.

The authenticated GET takes one nonempty MusicFilePublicId and returns ordered
segments with the associated type PublicId, English tag, Persian title, hex
color and integer start/end milliseconds. Valid empty timelines retain their
file identity. Source-generated serialization handles both envelopes. The SDK
cache varies by request, session and language, expires in at most two minutes
and honors the absolute deadline returned by the server.

Validation: targeted SDK operation diagnostics passed with C# JSON reflection
disabled, covering the route, headers, localized nested fields, timestamps,
color and a verified cache hit. The broad SDK suite also reached the socket
checks, where an existing window presence race stopped the subsequent tests.
