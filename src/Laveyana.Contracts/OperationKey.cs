namespace Laveyana.Contracts;

public enum OperationKind { Unknown = 0, Command, Query, Event, Stream }

/// <summary>Versioned wire identifier; independent of CLR type names.</summary>
public readonly record struct OperationKey
{
    public string Id { get; }
    public int Version { get; }

    public OperationKey(string id, int version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 160 || id.Split('.').Any(part => part.Length == 0 ||
            !part.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-')))
            throw new ArgumentException("Invalid operation identifier.", nameof(id));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(version);
        Id = id;
        Version = version;
    }

    public bool IsValid => !string.IsNullOrEmpty(Id) && Version > 0;
    public override string ToString() => $"{Id}@{Version}";
}
