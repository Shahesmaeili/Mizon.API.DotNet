# Required read cache review

Each SDK operation must declare whether its server route is an audited read
or a write. GETs are eligible only after that review. A read-only POST sets
`IsReadOnlyPost` explicitly and uses a small uncompressed JSON body. Choose
the client TTL for the feature, inside the server's freshness limit. Align
keys with session, device, language, query and body.

Use the
[server and SDK cache matrix](https://github.com/Shahesmaeili/Mizon.Server.API/blob/main/Mizon.Server.API/Caching/README.md)
for endpoint-specific durations. The SDK honors the original server
`Mizon-Cache-Until` deadline on a cached response. Time-bound data such as
story results, following activity, promotions and potentially signed media
requires that server deadline. Live session checks, manifests, writes and
streamed search take their normal network paths.

New writes must declare `InvalidatedCacheDomains` when they can change cached
results. This also protects against a lost response after commit. Avoid
replaying errors, null payloads or cookie-bearing responses. The platform's
download cache remains the byte storage path for media. No response policy
grants access to persist platform tokens or account data outside the active
SDK session.

Server-side validation is mandatory for new API input. Keep SDK constructors,
generated contracts, tests and cache dependency declarations in sync with
the matching server endpoint. Verify cache hit, missed key, invalidation,
expiry and concurrent requests with synthetic diagnostics. Preserve NativeAOT
and the measured .NET 11 Runtime Async opt-in in the two SDK libraries.
