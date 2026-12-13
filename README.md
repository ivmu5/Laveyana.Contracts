# Laveyana.Contracts

English | [Русский](README.ru.md)

Transport-independent typed operation contracts for the Laveyana ecosystem. .NET 10, MIT, no external package dependencies.

## Status

Wave 1 candidate. Seven typed contract definitions, not seven implemented IPC handlers. Other operations remain in a separate roadmap. No transport, authentication, authorization, handler registry or application integration is provided.

## Quick start

```csharp
using Laveyana.Contracts;

var operation = KnownCommands.LavPulse.SetVolume;
byte[] payload = ContractJson.WriteRequest(operation, new SetVolumeRequest(0.75));
SetVolumeRequest request = ContractJson.ReadRequest(operation, payload);

var catalog = OperationCatalog.Known;
bool found = catalog.TryGet(operation.Key, operation.Kind, out var descriptor);
bool validTarget = operation.AcceptsTarget("com.laveyana.lavpulse");
```

This validates a proposed DTO locally; it does not change player volume. The application adapter must confirm whether this operation addresses a master or deck volume before advertising it.

## Features

- Exact versioned keys and typed command/query/event/stream descriptors.
- Immutable catalog and separate custom definitions with collision detection.
- UI-neutral metadata and explicit typed validation.
- Bounded UTF-8 JSON, stable field names and compatibility fixtures.
- Exact capability intersection; no automatic version fallback.

See [wire and API contract](docs/API/Contracts.md) and [integration handoff](docs/integration/HANDOFF.md).

## Build and checks

Requires the .NET 10 SDK. Existing Windows/Linux CI builds, runs the dependency-free console checks and packs artifacts. It does not publish to NuGet.org.

```sh
dotnet restore Laveyana.Contracts.slnx
dotnet build Laveyana.Contracts.slnx -c Release --no-restore
dotnet run --project tests/Laveyana.Contracts.Checks -c Release --no-build
dotnet pack src/Laveyana.Contracts -c Release --no-build -o artifacts/packages
```

## License

[MIT](LICENSE). The license covers this library, not the end-user applications.
