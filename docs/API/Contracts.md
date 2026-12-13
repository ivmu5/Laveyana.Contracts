# Contracts v0 — proposed wire/API reference

Candidate package version: 0.26.12.2. Contract versions are independent of package versions.

## Identity and dispatch

OperationKey is a readonly record struct with Id and Version. The default value is invalid. The existing constructor accepts nonempty lowercase ASCII segments (a-z, 0-9, hyphen), separated by dots, up to 160 characters; a positive Int32 version is required. A single segment remains accepted for scaffold compatibility. Targets use the same grammar, max 128 characters. Registry conversion remains external.

Wire key: {"id":"lavpulse.playback.volume.set","version":1}. Kind is numeric: Command=1, Query=2, Event=3, Stream=4. Unknown=0 is not a valid advertised operation kind. No CLR names on the wire.

Catalog lookup is exact (key, kind). Same key with different kind collides; another version is a separate key. Common target is selected explicitly by the caller. Target acceptance validates syntax and equality only, not installation or peer trust.

## Official definitions (not runtime registration)

All request and result types are in Laveyana.Contracts. Every entry is version 1. JSON examples are compact UTF-8 payloads, not IPC envelopes.

| ID | Kind | Target | Request DTO | Result DTO |
|---|---|---|---|---|
| laveyana.common.ping | 1 | explicit | PingRequest | PingResult |
| lavpulse.playback.volume.set | 1 | com.laveyana.lavpulse | SetVolumeRequest | SetVolumeResult |
| laveyana.common.capabilities.get | 2 | explicit | GetCapabilitiesRequest | GetCapabilitiesResult |
| laveyana.common.information.get | 2 | explicit | GetInformationRequest | GetInformationResult |
| laveyana.common.health.get | 2 | explicit | GetHealthRequest | GetHealthResult |
| lavosc.modules.get | 2 | com.laveyana.lavosc | GetModulesRequest | GetModulesResult |
| lavhub.applications.get | 2 | com.laveyana.lavhub | GetApplicationsRequest | GetApplicationsResult |

Ping request/result and all query requests: {}. Volume request: {"volume":0.75}; result: {"actualVolume":0.75}. Finite normalized ratio in [0,1]. Existing v1 is preserved; master/deck meaning remains unconfirmed. Do not bind it until agreed. No retry hint for volume.

Capabilities: {"operations":[{"key":{"id":"laveyana.common.ping","version":1},"kind":1}]}. At most 4096 unique keys; a key cannot claim several kinds. Multiple explicit versions may coexist. Each entry must be valid; unknown valid keys are excluded from intersection, not interpreted.

Information: {"componentId":"com.laveyana.lavosc","displayName":"LavOSC","version":"1.26.12.1"}. The ID is display information only; IPC must compare it with authenticated recipient if used. Display name max 128, version max 64 UTF-16 code units, nonblank, no control characters. Version is opaque application version, not contract negotiation.

Health: {"state":1}. Unknown=0, Healthy=1, Degraded=2, Unavailable=3. Self-reported coarse state, not a trust or authorization decision. No exception messages or paths.

Modules: {"modules":[{"moduleId":"wheel","displayName":"Wheel","enabled":true,"hasError":false}]}. At most 256 entries, ordinal unique opaque IDs; ID/name max 128, nonblank, no control characters. Enabled is configured state, not active output. Valid named modules only; exclude invalid extension entries or return an appropriate failure. No client addresses or raw exception messages.

Applications: {"applications":[{"componentId":"com.laveyana.lavpulse","displayName":"LavPulse","state":2,"installedVersion":"1.26.12.1"}]}. At most 256 distinct component IDs, name max 128, installed version max 64. InstallationState: Unknown=0, NotInstalled=1, Installed=2, Invalid=3. InstalledVersion required and nonblank for Installed, null/omitted otherwise. No executable paths, repositories, hashes, or network activity. Mapping AppSpec to Registry identity must be explicit.

## Serialization and compatibility

Use ContractJson.ReadRequest/ReadResult and WriteRequest/WriteResult with the exact typed descriptor. These invoke typed validation. Low-level Serialize/Deserialize do not validate application semantics.

Case-sensitive camelCase, explicit JSON names for official DTOs, strict number handling, maximum depth 32, no comments/trailing commas, no duplicate JSON names or reserved $type/$id/$ref/$values anywhere in a payload. Unknown ordinary fields are ignored for additive compatibility; required fields must be present. New optional fields must have safe defaults. A breaking schema or meaning change needs a new contract version. Nonfinite numeric values, undefined enum values and semantic invalidity are rejected by applicable DTO validators. Custom DTO authors must supply their own semantic/enum validation and use trusted statically registered types; arbitrary user-specified CLR types, custom converter loading and reference handling are unsupported.

Global cap 1 MiB; each descriptor can set a lower bound. Ping, Volume, health and query request cap 1024 bytes; information result 4096; module/application result 262144; capabilities result 1 MiB. Transport framing and aggregate/rate limits remain IPC responsibilities. The stream write limit bounds bytes written, not every temporary allocation of System.Text.Json.

## Descriptor API

CommandDescriptor<TRequest,TResult> and QueryDescriptor<TRequest,TResult> inherit OperationDescriptor<TRequest,TResult>. They expose Key, Kind, Name, Metadata, AcceptsTarget, ValidateRequest, ValidateResult. The original command constructor (OperationKey, string) remains available.

EventDescriptor<TSubscription,TItem> and StreamDescriptor<TSubscription,TItem> use SequencedItem<TItem> as result. Wire fields sequence (Int64 >=0), version (exact descriptor version), item (required nonnull). Per-subscription sequence starts at zero; IPC checks continuity and handles gaps, cancellation, unsubscribe and bounded delivery. The library only validates individual items; it does not implement subscription lifecycle or guarantee replay/exactly-once.

OperationMetadata: localized resource-key hints and fallback name/description, category, target, risk, confirmation suggestion, idempotency, timeout hint, max request/result bytes, immutable RequestFields/ResultFields. FieldSchema: stable ASCII lower-initial field ID, FieldKind, Required, numeric bounds, unit, length, enum value hints. Enum hints for numeric wire enums are decimal strings, not JSON string values. These are UI hints, not a complete nested JSON Schema or authorization policy. Complex arrays/objects require a typed viewer/adapter. Risk and confirmation hints grant no access.

OperationCatalog.Known is the built-in catalog; WithCustom creates a new catalog and rejects key collisions. Do not treat entries as handlers. CapabilityNegotiation.Intersect(catalog,target,local,peer) returns a sorted read-only exact intersection. Inputs must be bound to the authenticated session and actual handler registrations by IPC. DTO arrays are mutable snapshots: callers must not mutate during validation/serialization and must not share untrusted mutable instances across trust boundaries.

## Deferred

PlannedOperations.All lists non-callable names and open semantic questions, with no wire keys assigned. No audio PCM stream. IPC defines envelope, safe status/error mapping, framing, subscriptions and authenticated negotiation.

### Request/response lookup

OperationCatalog.TryResolveRequest(key, target, out descriptor) resolves only Command or Query definitions, with exact key and matching explicit target; event/stream keys are rejected. The result is static metadata. The receiver must independently require an actual registered handler and negotiated version, validate request data and authorize before dispatch. The nullable output is annotated NotNullWhen(true). See [boundary review](../integration/Boundary-Review.md) for current IPC mismatches.

R08: ContractJson rejects invalid UTF-8 and invalid escaped Unicode in ignored ordinary fields as well as known fields. The validation applies to the bounded codec, not arbitrary direct JsonSerializer use. Diagnostic micro-measurements in checks report allocations and timing without a timing-based pass/fail threshold.
