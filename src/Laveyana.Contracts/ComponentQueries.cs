using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

public sealed record GetInformationRequest;
public sealed record GetInformationResult(
    [property: JsonPropertyName("componentId"), JsonRequired] string ComponentId,
    [property: JsonPropertyName("displayName"), JsonRequired] string DisplayName,
    [property: JsonPropertyName("version"), JsonRequired] string Version);

public enum HealthState { Unknown = 0, Healthy = 1, Degraded = 2, Unavailable = 3 }
public sealed record GetHealthRequest;
public sealed record GetHealthResult(
    [property: JsonPropertyName("state"), JsonRequired] HealthState State);

public sealed record GetModulesRequest;
public sealed record ModuleSummary(
    [property: JsonPropertyName("moduleId"), JsonRequired] string ModuleId,
    [property: JsonPropertyName("displayName"), JsonRequired] string DisplayName,
    [property: JsonPropertyName("enabled"), JsonRequired] bool Enabled,
    [property: JsonPropertyName("hasError"), JsonRequired] bool HasError);
public sealed record GetModulesResult(
    [property: JsonPropertyName("modules"), JsonRequired] ModuleSummary[] Modules);

public enum InstallationState { Unknown = 0, NotInstalled = 1, Installed = 2, Invalid = 3 }
public sealed record GetApplicationsRequest;
public sealed record ApplicationSummary(
    [property: JsonPropertyName("componentId"), JsonRequired] string ComponentId,
    [property: JsonPropertyName("displayName"), JsonRequired] string DisplayName,
    [property: JsonPropertyName("state"), JsonRequired] InstallationState State,
    [property: JsonPropertyName("installedVersion")] string? InstalledVersion = null);
public sealed record GetApplicationsResult(
    [property: JsonPropertyName("applications"), JsonRequired] ApplicationSummary[] Applications);

internal static class ComponentQueryValidation
{
    internal const int MaxEntries = 256;
    internal static void Text(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength || value.Any(char.IsControl))
            throw new ArgumentException("Invalid bounded text.");
    }
    internal static void Component(string value)
    {
        if (!WireIdentifier.IsValid(value, 128)) throw new ArgumentException("Invalid component identifier.");
    }
    internal static void Information(GetInformationResult result)
    {
        Component(result.ComponentId);
        Text(result.DisplayName, 128);
        Text(result.Version, 64);
    }
    internal static void Health(GetHealthResult result)
    {
        if (!Enum.IsDefined(result.State)) throw new ArgumentException("Invalid health state.");
    }
    internal static void Modules(GetModulesResult result)
    {
        ArgumentNullException.ThrowIfNull(result.Modules);
        if (result.Modules.Length > MaxEntries) throw new ArgumentException("Too many modules.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in result.Modules)
        {
            ArgumentNullException.ThrowIfNull(item);
            Text(item.ModuleId, 128);
            Text(item.DisplayName, 128);
            if (!ids.Add(item.ModuleId)) throw new ArgumentException("Duplicate module identifier.");
        }
    }
    internal static void Applications(GetApplicationsResult result)
    {
        ArgumentNullException.ThrowIfNull(result.Applications);
        if (result.Applications.Length > MaxEntries) throw new ArgumentException("Too many applications.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in result.Applications)
        {
            ArgumentNullException.ThrowIfNull(item);
            Component(item.ComponentId);
            Text(item.DisplayName, 128);
            if (!ids.Add(item.ComponentId) || !Enum.IsDefined(item.State))
                throw new ArgumentException("Duplicate component or invalid installation state.");
            if (item.State == InstallationState.Installed)
                Text(item.InstalledVersion!, 64);
            else if (item.InstalledVersion is not null)
                throw new ArgumentException("Version is only valid for an installed application.");
        }
    }
}
