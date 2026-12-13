# Laveyana.Contracts — Wave 1 handoff

## Provenance and status

- Base master: e6cf1e5bdfa9f58015d06160b65098c197e38523.
- Candidate: 0.26.12.2 (unchanged for this continuation).
- Implementation commits: 1eb1524d5bb06f4b34ebbf1d5f8593eccf925454; 9f58a2c04be15b7d3be8723f42052b99142793a5; 4585857bf66e7ccd2c2cd769c2a8f90ed15897aa. Pin the final PR head, not a floating branch, for integration.
- .NET 10, nullable enabled, no package or MAUI dependencies. Existing MIT license.
- Earlier CI runs 49101430394 and 49101710960 succeeded on Windows/Linux including pack. Subsequent commits require their own CI. Do not infer final HEAD status from earlier runs.
- No merge, release or NuGet publication authorized. Local/CI artifacts only.

## Exact integration surface

See [Contracts.md](../API/Contracts.md) for all IDs, DTOs, kinds, JSON, limits and compatibility decisions. All official descriptors live in KnownCommands and KnownQueries. The catalog is static metadata, never runtime capability evidence.

Registry: convert a valid canonical ComponentId into its exact wire string; use canonical Registry validation in the adapter. Contracts intentionally has no duplicated ComponentId public type.

Authorization: use OperationKey.Id, Version, OperationDescriptor.Kind, authenticated sender/recipient and validated request scope. RequestFields.Id matches the official JSON names (e.g. volume), but policy must evaluate actual validated DTO values. Default/unknown keys and mismatches fail closed. No rights inherited across versions. Metadata risk/confirmation is advice only. Do not trust a sender ID from DTO or UI.

IPC: exact catalog lookup plus recipient target validation; validate typed input before policy evaluation and dispatch. Only handler-registered versions actually supported by the recipient may be advertised. Filter disclosure according to policy. Use CapabilityNegotiation.Intersect after authentication. Incompatible operations return Unsupported through IPC's status mapping. Invalid payloads (JsonException or ArgumentException) are rejected with bounded safe errors; don't relay exception messages. Do not dispatch on parse failure. No retry of non-idempotent operations, no implicit fallback.

Illustrative registration/call shape (application-defined transport ports, not a library transport API):

```csharp
var descriptor = KnownCommands.LavPulse.SetVolume;
var payload = ContractJson.WriteRequest(descriptor, new SetVolumeRequest(0.75));
// IPC must bind descriptor and payload to an authenticated target and enforce policy.
// The application adapter invokes its actual handler only after all checks.
```

For custom definitions, use OperationCatalog.Known.WithCustom([...]) with distinct operation keys. Maintain a separate runtime handler registry. Do not allow arbitrary peer-supplied schemas/types to create trusted custom descriptors.

LavHub console: render trusted local descriptor metadata; field hints are not a full recursive schema. Unknown complex values require explicit typed editors/viewers. Confirmations must bind the exact validated request and be checked by Authorization. Escape all labels and text in UI. Do not render arbitrary peer-supplied metadata as executable controls.

Events/streams: descriptor supports typed subscription and sequenced result items only. IPC owns subscribe/unsubscribe, sequence continuity, stream IDs, backpressure, permission revocation and cleanup. No default PCM streaming.

## Application source review and blockers

Read-only review of the following source snapshots; no other repository was modified.

| App | Snapshot | Evidence and mapping |
|---|---|---|
| LavPulse | efb62c1cd3083dff96f961befb9a00d9d5d7bdf9 | samples/LavPulse/Tracks/Queue/PlaybackQueue.cs: ordered TrackFile references, detached current track, next/previous, AddRange. Stable external track IDs, deck context and queue revision not established. SetVolume remains proposed, not advertised until master/deck mapping agreed. |
| LavOSC | 3c34ff7f6d73fa2232622a9b8f5a2107406e08da | src/LavOSC/ModuleEntry.cs and OscReceiverPage.Modules.cs: Name, Title, IsEnabled, HasError; built-ins wheel/pedals, ordinal extension names, invalid entries, toggle lifecycle dependent on listener. Read-only GetModules maps valid entries. Explicit enable/disable remains planned until lifecycle and failure semantics agreed. |
| LavHub | 58f3de1022eec4709552a274d851e17df788477b | src/LavHub/Installer.cs: AppSpec catalog, ReadInstallation, release lookup, install with digest and confirmation. GetApplications maps local state using explicit Registry IDs, not paths. CheckUpdates, Launch, Install, Update remain planned. Network operations not implied by read-only query. |

Seven typed definitions; 24 planned names. Common information and coarse health semantics are proposed in this PR. No application handlers or cross-library integration tests have been implemented in this repository. Remaining roadmap questions appear in PlannedOperations.All. Resolve them with the responsible agents instead of silently assigning wire IDs.

## Verification and release gate

Console checks exercise exact IDs/versions/kinds, invalid/default key JSON, golden Ping/Volume/capabilities payloads, typed validation, limits, optional additions, custom collisions, immutable metadata/catalog, exact negotiation, wrong target, unknown enum, malformed JSON, concurrent read-only lookup/codec, query DTO round trips and invalid result states. No tests are intentionally skipped. CI is the build/pack environment; record results against the final PR head. No production transport, revocation, IPC performance, platform isolation or actual application handler behavior has been proven by these checks.

After coordinating Registry, Security, Authorization and IPC: pin exact SHAs, pack to a local feed, validate adapters and real multi-process behavior, then decide coordinated release. This candidate alone is not a production-ready IPC system.

## R07 — cross-library boundary review (2026-12-13)

Previous head 119acc3e4a1e5877c7e4a73216724556be19fcdd: push 49102010358 and PR 49102023092 completed successfully on Windows/Linux. R07 has new tests and requires its own CI.

Read-only comparison at exact snapshots (not a cross-library executable test):
- Registry PR 1 b40b7854a506dc79c7db1b8302c053a1b65e2337: ComponentId.TryParse / Value, string JSON, hyphens accepted.
- Authorization PR 1 08cacde98cfe58c723f57c5b6bd4a6939ef8611a: PermissionRequest separates operation ID/version/kind, immutable normalized JsonElement parameters, no production identity adapter. Map kind by name.
- IPC PR 1 7ad7a0908deb200c88fd60fd6148daad59d5dcd8: frame proposal and raw transport only.
- Security PR 35 671c69f1c7bda227c658053447577f221d097e31: explicit production NO-GO, no compatible TLS credential provider or durable authoritative trust.

See [integration boundary review](Boundary-Review.md) for INT-001–005. No production trust bypass or changes in those repositories. R07 adds request-only exact definition resolution and isolated package consumer CI using the existing checks. Package version unchanged; distinguish builds by commit and artifact SHA-256. No publication.

## R08 — reliability and allocation review

R07 head c2fe04f722033fd255979b8f2ec698872a27f2d1: push 49102254299 and PR 49102258012 passed Windows/Linux, including isolated package consumer. R08 requires its own CI.

- Strict UTF-8 validation now also covers ignored additive fields. Escaped string values and property names are decoded for Unicode validity; malformed strings become JsonException. Existing golden wire bytes unchanged.
- Capability snapshots use one dictionary keyed by OperationKey instead of a key set plus capability set; exact kind, duplicate rejection and ordering retained. This removes one collection per snapshot; measured speedup is not claimed without a controlled baseline.
- OperationKey null argument exception restored and ToString made invariant.
- Negative cases include malformed UTF-8, surrogate sequences, escaped duplicate nested names, reserved nested metadata, excess depth, multiple roots and maximum capability counts. Diagnostic timing/allocation measurements for volume encode/decode and maximum capability validation are emitted by checks; not timing-sensitive CI gates or production latency guarantees.
- Additional UTF-8 scanning has a CPU cost. Custom DTOs still need trusted validators. No cross-process, TLS or authorization adapter is provided.
- Version remains 0.26.12.2, no publish/merge.
