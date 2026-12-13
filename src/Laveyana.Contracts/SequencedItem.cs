using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

/// <summary>Per-subscription sequence, starting at zero; not a replay or delivery guarantee.</summary>
public sealed record SequencedItem<T>(
    [property: JsonPropertyName("sequence"), JsonRequired] long Sequence,
    [property: JsonPropertyName("version"), JsonRequired] int Version,
    [property: JsonPropertyName("item"), JsonRequired] T Item)
{
    internal void Validate(int version, Action<T>? validateItem)
    {
        if (Sequence < 0 || Version != version) throw new ArgumentException("Invalid sequence or version.");
        ArgumentNullException.ThrowIfNull(Item);
        validateItem?.Invoke(Item);
    }
}
