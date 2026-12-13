using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

public enum OperationKind { Unknown = 0, Command = 1, Query = 2, Event = 3, Stream = 4 }

/// <summary>Versioned wire identifier; independent of CLR type names.</summary>
[JsonConverter(typeof(OperationKeyJsonConverter))]
public readonly record struct OperationKey
{
    [JsonPropertyName("id")]
    public string Id { get; }
    [JsonPropertyName("version")]
    public int Version { get; }

    public OperationKey(string id, int version)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!WireIdentifier.IsValid(id, 160))
            throw new ArgumentException("Invalid operation identifier.", nameof(id));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        Id = id;
        Version = version;
    }

    [JsonIgnore]
    public bool IsValid => WireIdentifier.IsValid(Id, 160) && Version > 0;
    public override string ToString() => FormattableString.Invariant($"{Id}@{Version}");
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

public sealed class OperationKeyJsonConverter : JsonConverter<OperationKey>
{
    public override OperationKey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        if (document.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Invalid operation key.");
        string? id = null;
        int version = 0;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in document.RootElement.EnumerateObject())
        {
            if (!seen.Add(field.Name) || field.Name is "$type" or "$id" or "$ref" or "$values")
                throw new JsonException("Duplicate or reserved operation key field.");
            if (field.NameEquals("id"))
            {
                if (field.Value.ValueKind != JsonValueKind.String) throw new JsonException("Invalid id.");
                id = field.Value.GetString();
            }
            else if (field.NameEquals("version"))
            {
                if (field.Value.ValueKind != JsonValueKind.Number || !field.Value.TryGetInt32(out version))
                    throw new JsonException("Invalid version.");
            }
        }
        if (!WireIdentifier.IsValid(id, 160) || version <= 0) throw new JsonException("Invalid operation key.");
        return new OperationKey(id!, version);
    }

    public override void Write(Utf8JsonWriter writer, OperationKey value, JsonSerializerOptions options)
    {
        if (!value.IsValid) throw new JsonException("Invalid operation key.");
        writer.WriteStartObject();
        writer.WriteString("id", value.Id);
        writer.WriteNumber("version", value.Version);
        writer.WriteEndObject();
    }
}
