namespace Laveyana.Contracts;

public enum OperationRisk { Unspecified = 0, Low = 1, Moderate = 2, High = 3 }
public enum FieldKind { Boolean = 1, Integer = 2, Number = 3, String = 4, Enum = 5, Object = 6, Array = 7 }

/// <summary>UI-neutral field hints. These do not replace typed validation or authorization.</summary>
public sealed class FieldSchema
{
    public string Id { get; }
    public FieldKind Kind { get; }
    public bool Required { get; }
    public double? Minimum { get; }
    public double? Maximum { get; }
    public string? Unit { get; }
    public int? MaxLength { get; }
    public IReadOnlyList<string> EnumValues { get; }

    public FieldSchema(string id, FieldKind kind, bool required = true, double? minimum = null,
        double? maximum = null, string? unit = null, int? maxLength = null, IEnumerable<string>? enumValues = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 128 || id[0] is not (>= 'a' and <= 'z') ||
            !id.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_') || !Enum.IsDefined(kind)) throw new ArgumentException("Invalid field schema.");
        if ((minimum is double min && !double.IsFinite(min)) ||
            (maximum is double max && !double.IsFinite(max)) ||
            (minimum.HasValue && maximum.HasValue && minimum.Value > maximum.Value) || maxLength is <= 0)
            throw new ArgumentException("Invalid field limits.");
        if ((minimum.HasValue || maximum.HasValue) && kind is not (FieldKind.Integer or FieldKind.Number))
            throw new ArgumentException("Numeric limits require numeric fields.");
        if (maxLength.HasValue && kind is not (FieldKind.String or FieldKind.Array))
            throw new ArgumentException("Length limits require a string or array.");
        var values = (enumValues ?? []).ToArray();
        if (values.Any(string.IsNullOrWhiteSpace) || values.Distinct(StringComparer.Ordinal).Count() != values.Length ||
            (kind == FieldKind.Enum) != (values.Length > 0)) throw new ArgumentException("Invalid enum values.");
        Id = id; Kind = kind; Required = required; Minimum = minimum; Maximum = maximum;
        Unit = unit; MaxLength = maxLength; EnumValues = Array.AsReadOnly(values);
    }
}

public sealed class OperationMetadata
{
    public string Name { get; }
    public string? NameResourceKey { get; }
    public string? DescriptionResourceKey { get; }
    public string Description { get; }
    public string Category { get; }
    public string? TargetComponentId { get; }
    public OperationRisk Risk { get; }
    public bool IsIdempotent { get; }
    public bool ConfirmationSuggested { get; }
    public TimeSpan? TimeoutHint { get; }
    public int MaxRequestBytes { get; }
    public int MaxResultBytes { get; }
    public IReadOnlyList<FieldSchema> RequestFields { get; }
    public IReadOnlyList<FieldSchema> ResultFields { get; }

    public OperationMetadata(string name, string description = "", string category = "custom",
        string? targetComponentId = null, OperationRisk risk = OperationRisk.Unspecified,
        bool isIdempotent = false, bool confirmationSuggested = false, TimeSpan? timeoutHint = null,
        int maxRequestBytes = 65536, int maxResultBytes = 65536,
        IEnumerable<FieldSchema>? requestFields = null, IEnumerable<FieldSchema>? resultFields = null,
        string? nameResourceKey = null, string? descriptionResourceKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentNullException.ThrowIfNull(description);
        if (targetComponentId is not null && !WireIdentifier.IsValid(targetComponentId, 128))
            throw new ArgumentException("Invalid target.", nameof(targetComponentId));
        if (!Enum.IsDefined(risk) || (timeoutHint.HasValue && timeoutHint.Value <= TimeSpan.Zero))
            throw new ArgumentException("Invalid operation hints.");
        if (maxRequestBytes is <= 0 or > ContractJson.AbsoluteMaxBytes ||
            maxResultBytes is <= 0 or > ContractJson.AbsoluteMaxBytes)
            throw new ArgumentOutOfRangeException(nameof(maxRequestBytes));
        Name = name; Description = description; Category = category; TargetComponentId = targetComponentId;
        Risk = risk; IsIdempotent = isIdempotent; ConfirmationSuggested = confirmationSuggested;
        TimeoutHint = timeoutHint; MaxRequestBytes = maxRequestBytes; MaxResultBytes = maxResultBytes;
        RequestFields = Snapshot(requestFields); ResultFields = Snapshot(resultFields);
        NameResourceKey = nameResourceKey; DescriptionResourceKey = descriptionResourceKey;
    }

    private static IReadOnlyList<FieldSchema> Snapshot(IEnumerable<FieldSchema>? fields)
    {
        var items = (fields ?? []).ToArray();
        if (items.Any(f => f is null) || items.Select(f => f.Id).Distinct(StringComparer.Ordinal).Count() != items.Length)
            throw new ArgumentException("Duplicate or null field.");
        return Array.AsReadOnly(items);
    }
}
