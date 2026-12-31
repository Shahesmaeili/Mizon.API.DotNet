# Direct Messenger | 2026-12-31

## Scope and decisions
MizonSocket now exposes typed direct conversations and call events over the shared authenticated hub.
The transport generation must match the currently signed-in account. Caller cancellation and socket teardown
end pending invocations. The caller owns the explicit send retry ID. No HTTP endpoints or cached transcripts.

## Dependencies and checks
Database cec591a and Server API aaafe98. The Windows shell and its taskbar companion consume this contract.
The Release SdkDiagnostics --presence-only loopback verifies message echo in Persian, inbox and history JSON,
commands, a full 18,000-byte packet, cancellation and self-send rejection. Signal the held presence request
after the test response has actually been captured, so readers cannot race its release.

## Remaining verification
Local synthetic transport does not measure camera quality or WAN performance.
Cross-platform clients must match the SignalR DTOs and the versioned media envelope.
