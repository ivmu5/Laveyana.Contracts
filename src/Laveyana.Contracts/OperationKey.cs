using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

public enum OperationKind { Unknown = 0, Command = 1, Query = 2, Event = 3, Stream = 4 }

/// <summary>Versioned wire identifier; independent of CLR type names.</summary>
public readonly record struct OperationKey
{
    [JsonPropertyName("id")]
    public string Id { get; }
    [JsonPropertyName("version")]
    public int Version { get; }

    [JsonConstructor]
    public OperationKey(string id, int version)
    {
        if (!WireIdentifier.IsValid(id, 160))
            throw new ArgumentException("Invalid operation identifier.", nameof(id));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        Id = id;
        Version = version;
    }

    [JsonIgnore]
    public bool IsValid => WireIdentifier.IsValid(Id, 160) && Version > 0;
    public override string ToString() => $"{Id}@{Version}";
}

internal static class WireIdentifier
{
    internal static bool IsValid(string? id, int maxLength)
    {
        if (string.IsNullOrEmpty(id) || id.Length > maxLength) return false;
        bool segment = false;
        foreach (char c in id)
        {
            if (c == '.')
            {
                if (!segment) return false;
                segment = false;
            }
            else if (c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-') segment = true;
            else return false;
        }
        return segment;
    }
}
