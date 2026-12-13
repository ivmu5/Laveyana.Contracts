# Cross-library boundary review — 2026-12-13

Proposed decisions for first-wave integration; not a claim that other PRs already implement them. Exact reviewed revisions are in HANDOFF.md.

| ID | Mismatch | Proposed resolution | Status |
|---|---|---|---|
| INT-001 | Registry/Contracts accept ASCII hyphens; Authorization/IPC/Security interim grammar uses alphanumeric segments | Preserve scaffold compatibility in Contracts/Registry. Use only lowercase ASCII alphanumeric dot-separated nonempty segments at the current integration boundary. Coordinate grammar across owners before enabling custom hyphenated IDs. Never rewrite identifiers. | Open cross-library |
| INT-002 | IPC golden raw Ping uses null, typed Ping request/result require {} | Typed IPC must send {} for Ping in both directions. Null is not a typed empty DTO. Keep the existing raw fixture as raw transport only; add a separate typed fixture to IPC. | Open IPC integration |
| INT-003 | IPC request envelope lacks operation kind | Derive Command/Query from trusted local exact key/target descriptor and handler registry; no peer kind guessing. Catalog.TryResolveRequest rejects Event/Stream in ordinary request dispatch. Subscription envelopes require separate agreement. | Contracts API available; IPC adapter open |
| INT-004 | IPC default frame 256 KiB, hard cap 1 MiB; some DTO limits equal/exceed usable payload budget | Enforce both descriptor and negotiated frame limits, including JSON envelope overhead. Reject oversized messages; no silent truncation. Negotiate bounded paging/streaming separately before large results are advertised. | Open IPC integration |
| INT-005 | Security production NO-GO, authoritative trust and TLS adapter absent | Keep production trusted IPC blocked; use only isolated tests with disposable credentials. No plaintext fallback, default allow or fake identity. | Critical open |

For policy evaluation, construct PermissionRequest from actual authenticated context plus the exact validated typed request. Normalize using trusted DTO fields, not unknown peer JSON properties. Copy/own JsonElement data before authorization; do not mutate request after approval. Map PermissionOperationKind by name; never assume enum numeric alignment. Confirmations and revocation remain Authorization/IPC responsibilities.

The current seven official operation identifiers and known component targets contain no hyphens, so INT-001 does not block their spelling. Candidate package sizes, policy parameters, authentication and real process behavior still need executable integration tests across pinned revisions. No other repository was changed.
