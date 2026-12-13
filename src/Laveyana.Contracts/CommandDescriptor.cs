namespace Laveyana.Contracts;

/// <summary>Metadata, not a handler, permission grant or capability advertisement.</summary>
public sealed class CommandDescriptor<TRequest, TResult>
{
    public OperationKey Key { get; }
    public string Name { get; }
    public OperationKind Kind => OperationKind.Command;

    public CommandDescriptor(OperationKey key, string name)
    {
        if (!key.IsValid) throw new ArgumentException("Invalid operation key.", nameof(key));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Key = key;
        Name = name;
    }
}
