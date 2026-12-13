using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

/// <summary>Exact immutable catalog. A catalog entry is never proof of a registered handler.</summary>
public sealed class OperationCatalog
{
    private readonly Dictionary<OperationKey, OperationDescriptor> _byKey = new();
    public IReadOnlyList<OperationDescriptor> Official { get; }
    public IReadOnlyList<OperationDescriptor> Custom { get; }

    public OperationCatalog(IEnumerable<OperationDescriptor> official, IEnumerable<OperationDescriptor>? custom = null)
    {
        ArgumentNullException.ThrowIfNull(official);
        Official = Array.AsReadOnly(official.ToArray());
        Custom = Array.AsReadOnly((custom ?? []).ToArray());
        foreach (var descriptor in Official.Concat(Custom))
        {
            ArgumentNullException.ThrowIfNull(descriptor);
            if (!_byKey.TryAdd(descriptor.Key, descriptor))
                throw new ArgumentException("Duplicate operation key: " + descriptor.Key);
        }
    }

    public static OperationCatalog Known { get; } = new([KnownCommands.Common.Ping, KnownCommands.LavPulse.SetVolume, KnownQueries.Common.GetCapabilities,
        KnownQueries.Common.GetInformation, KnownQueries.Common.GetHealth,
        KnownQueries.LavOSC.GetModules, KnownQueries.LavHub.GetApplications]);

    public bool TryGet(OperationKey key, OperationKind kind, [NotNullWhen(true)] out OperationDescriptor? descriptor)
    {
        if (_byKey.TryGetValue(key, out var found) && found.Kind == kind)
        { descriptor = found; return true; }
        descriptor = null;
        return false;
    }

    /// <summary>
    /// Resolve a request/response definition by exact key and target. Kind is derived from the
    /// trusted local catalog, not from peer claims. This is not a handler registration or permission check.
    /// </summary>
    public bool TryResolveRequest(OperationKey key, string target,
        [NotNullWhen(true)] out OperationDescriptor? descriptor)
    {
        if (_byKey.TryGetValue(key, out var found) &&
            found.Kind is (OperationKind.Command or OperationKind.Query) &&
            found.AcceptsTarget(target))
        {
            descriptor = found;
            return true;
        }

        descriptor = null;
        return false;
    }

    public OperationCatalog WithCustom(IEnumerable<OperationDescriptor> custom)
    {
        ArgumentNullException.ThrowIfNull(custom);
        return new(Official, Custom.Concat(custom));
    }
}

public sealed record OperationCapability(
    [property: JsonPropertyName("key"), JsonRequired] OperationKey Key,
    [property: JsonPropertyName("kind"), JsonRequired] OperationKind Kind)
{
    [JsonIgnore]
    public bool IsValid => Key.IsValid && Kind is OperationKind.Command or OperationKind.Query or OperationKind.Event or OperationKind.Stream;
}

/// <summary>Exact intersection only. Input capabilities must come from an authenticated session and actual handler registrations.</summary>
public static class CapabilityNegotiation
{
    public const int MaxOperations = 4096;

    public static IReadOnlyList<OperationDescriptor> Intersect(OperationCatalog catalog, string target,
        IEnumerable<OperationCapability> registeredOrSupportedLocally, IEnumerable<OperationCapability> advertisedByPeer)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (!WireIdentifier.IsValid(target, 128)) throw new ArgumentException("Invalid target.", nameof(target));
        var local = Snapshot(registeredOrSupportedLocally);
        var peer = Snapshot(advertisedByPeer);
        var result = new List<OperationDescriptor>();
        foreach (var capability in local.Values)
            if (peer.TryGetValue(capability.Key, out var remote) && remote.Kind == capability.Kind && catalog.TryGet(capability.Key, capability.Kind, out var descriptor) &&
                descriptor!.AcceptsTarget(target)) result.Add(descriptor);
        return Array.AsReadOnly(result.OrderBy(d => d.Key.Id, StringComparer.Ordinal).ThenBy(d => d.Key.Version).ToArray());
    }

    public static void ValidateAdvertisement(IEnumerable<OperationCapability> source) => _ = Snapshot(source);

    private static Dictionary<OperationKey, OperationCapability> Snapshot(IEnumerable<OperationCapability> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var set = new Dictionary<OperationKey, OperationCapability>();
        int count = 0;
        foreach (var entry in source)
        {
            if (++count > MaxOperations || entry is null || !entry.IsValid || !set.TryAdd(entry.Key, entry))
                throw new ArgumentException("Invalid, duplicate or excessive capabilities.");
        }
        return set;
    }
}
