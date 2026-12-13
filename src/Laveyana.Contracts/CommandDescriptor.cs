namespace Laveyana.Contracts;

/// <summary>Metadata, not a handler, permission grant or capability advertisement.</summary>
public sealed class CommandDescriptor<TRequest, TResult> : OperationDescriptor<TRequest, TResult>
{
    public CommandDescriptor(OperationKey key, string name)
        : this(key, new OperationMetadata(name)) { }

    public CommandDescriptor(OperationKey key, OperationMetadata metadata,
        Action<TRequest>? validateRequest = null, Action<TResult>? validateResult = null)
        : base(key, OperationKind.Command, metadata, validateRequest, validateResult) { }
}

public sealed class QueryDescriptor<TRequest, TResult> : OperationDescriptor<TRequest, TResult>
{
    public QueryDescriptor(OperationKey key, OperationMetadata metadata,
        Action<TRequest>? validateRequest = null, Action<TResult>? validateResult = null)
        : base(key, OperationKind.Query, metadata, validateRequest, validateResult) { }
}

public sealed class EventDescriptor<TSubscription, TItem> : OperationDescriptor<TSubscription, SequencedItem<TItem>>
{
    public EventDescriptor(OperationKey key, OperationMetadata metadata,
        Action<TSubscription>? validateSubscription = null, Action<TItem>? validateItem = null)
        : base(key, OperationKind.Event, metadata, validateSubscription,
            item => item.Validate(key.Version, validateItem)) { }
}

public sealed class StreamDescriptor<TSubscription, TItem> : OperationDescriptor<TSubscription, SequencedItem<TItem>>
{
    public StreamDescriptor(OperationKey key, OperationMetadata metadata,
        Action<TSubscription>? validateSubscription = null, Action<TItem>? validateItem = null)
        : base(key, OperationKind.Stream, metadata, validateSubscription,
            item => item.Validate(key.Version, validateItem)) { }
}

public abstract class OperationDescriptor
{
    public OperationKey Key { get; }
    public string Name => Metadata.Name;
    public OperationKind Kind { get; }
    public OperationMetadata Metadata { get; }

    private protected OperationDescriptor(OperationKey key, OperationKind kind, OperationMetadata metadata)
    {
        if (!key.IsValid) throw new ArgumentException("Invalid operation key.", nameof(key));
        if (kind is not (OperationKind.Command or OperationKind.Query or OperationKind.Event or OperationKind.Stream))
            throw new ArgumentOutOfRangeException(nameof(kind));
        ArgumentNullException.ThrowIfNull(metadata);
        Key = key;
        Kind = kind;
        Metadata = metadata;
    }

    public bool AcceptsTarget(string target) => WireIdentifier.IsValid(target, 128)
        && (Metadata.TargetComponentId is null || Metadata.TargetComponentId == target);
}

public abstract class OperationDescriptor<TRequest, TResult> : OperationDescriptor
{
    private readonly Action<TRequest>? _validateRequest;
    private readonly Action<TResult>? _validateResult;

    private protected OperationDescriptor(OperationKey key, OperationKind kind, OperationMetadata metadata,
        Action<TRequest>? validateRequest, Action<TResult>? validateResult)
        : base(key, kind, metadata)
    {
        _validateRequest = validateRequest;
        _validateResult = validateResult;
    }

    public void ValidateRequest(TRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        _validateRequest?.Invoke(request);
    }

    public void ValidateResult(TResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        _validateResult?.Invoke(result);
    }
}
