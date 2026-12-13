# Laveyana.Contracts

English | [Русский](README.ru.md)

Transport-independent typed operation contracts for application-to-application interaction.

## Status

Initial scaffold, not production-ready. No MAUI, network services or other Laveyana packages required. Cross-library dependencies will be added after API agreement. Build and execution of checks are not yet verified.

Versioned operation keys, operation kinds and generic request/response descriptors. Ping and SetVolume are illustrative proposed contracts, not evidence that any application implements them.

## Build and checks

Requires the .NET 10 SDK. Checks are a dependency-free console project; a nonzero exit code indicates failure. GitHub Actions builds on Windows and Linux, runs checks and retains NuGet packages as artifacts. Publishing to NuGet.org is not enabled.

```sh
dotnet restore Laveyana.Contracts.slnx
dotnet build Laveyana.Contracts.slnx -c Release --no-restore
dotnet run --project tests/Laveyana.Contracts.Checks -c Release --no-build
dotnet pack src/Laveyana.Contracts -c Release --no-build -o artifacts/packages
```

## API example

```csharp
using Laveyana.Contracts;

var command = KnownCommands.LavPulse.SetVolume;
var request = new SetVolumeRequest(0.75);
Console.WriteLine(command.Key);
```

## Structure

```text
src/Laveyana.Contracts/
tests/Laveyana.Contracts.Checks/
.github/workflows/verify.yml
Directory.Build.props
Laveyana.Contracts.slnx
```

## Next steps

Agree on stable operation identifiers, wire schemas, validation and compatibility rules. Add typed query/event/stream descriptors and a runtime capability negotiation contract. Integrate Registry IDs after coordinated package publication.

## License

[MIT](LICENSE). This license applies to this library, not the end-user applications.
