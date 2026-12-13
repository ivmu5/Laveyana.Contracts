using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

/// <summary>Bounded UTF-8 DTO codec. Deserialization is not authorization.</summary>
public static class ContractJson
{
    public const int AbsoluteMaxBytes = 1024 * 1024;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        MaxDepth = 32,
        RespectRequiredConstructorParameters = true
    };

    public static T Deserialize<T>(ReadOnlySpan<byte> utf8, int maxBytes)
    {
        CheckLimit(maxBytes);
        if (utf8.Length == 0 || utf8.Length > maxBytes) throw new JsonException("Invalid payload size.");
        CheckJson(utf8);
        return JsonSerializer.Deserialize<T>(utf8, Options) ?? throw new JsonException("Null payload.");
    }

    private static void CheckJson(ReadOnlySpan<byte> utf8)
    {
        // Unknown fields are still part of the wire payload; reject malformed UTF-8 even
        // when the serializer would skip the corresponding field.
        try { _ = StrictUtf8.GetCharCount(utf8); }
        catch (DecoderFallbackException ex) { throw new JsonException("Invalid UTF-8 payload.", ex); }
        var reader = new Utf8JsonReader(utf8, new JsonReaderOptions { MaxDepth = 32 });
        var objects = new Stack<HashSet<string>>();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.StartObject) objects.Push(new(StringComparer.Ordinal));
            else if (reader.TokenType == JsonTokenType.EndObject) objects.Pop();
            else if (reader.TokenType == JsonTokenType.PropertyName)
            {
                var name = ReadString(ref reader)!;
                if (name is "$type" or "$id" or "$ref" or "$values" || !objects.Peek().Add(name))
                    throw new JsonException("Reserved or duplicate property.");
            }
            else if (reader.TokenType == JsonTokenType.String && reader.ValueIsEscaped)
                _ = ReadString(ref reader); // Validate escaped Unicode even in skipped fields.
        }
    }

    private static string? ReadString(ref Utf8JsonReader reader)
    {
        try { return reader.GetString(); }
        catch (InvalidOperationException ex) { throw new JsonException("Invalid JSON string.", ex); }
    }

    public static byte[] Serialize<T>(T value, int maxBytes)
    {
        CheckLimit(maxBytes);
        ArgumentNullException.ThrowIfNull(value);
        // Cap output during serialization rather than allocating an unbounded byte array.
        using var buffer = new LimitedBuffer(maxBytes);
        JsonSerializer.Serialize(buffer, value, Options);
        var result = buffer.ToArray();
        CheckJson(result);
        return result;
    }

    public static TRequest ReadRequest<TRequest, TResult>(OperationDescriptor<TRequest, TResult> descriptor, ReadOnlySpan<byte> utf8)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        var value = Deserialize<TRequest>(utf8, descriptor.Metadata.MaxRequestBytes);
        descriptor.ValidateRequest(value);
        return value;
    }

    public static TResult ReadResult<TRequest, TResult>(OperationDescriptor<TRequest, TResult> descriptor, ReadOnlySpan<byte> utf8)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        var value = Deserialize<TResult>(utf8, descriptor.Metadata.MaxResultBytes);
        descriptor.ValidateResult(value);
        return value;
    }

    public static byte[] WriteRequest<TRequest, TResult>(OperationDescriptor<TRequest, TResult> descriptor, TRequest value)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        descriptor.ValidateRequest(value);
        return Serialize(value, descriptor.Metadata.MaxRequestBytes);
    }

    public static byte[] WriteResult<TRequest, TResult>(OperationDescriptor<TRequest, TResult> descriptor, TResult value)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        descriptor.ValidateResult(value);
        return Serialize(value, descriptor.Metadata.MaxResultBytes);
    }

    private static void CheckLimit(int maxBytes)
    {
        if (maxBytes is <= 0 or > AbsoluteMaxBytes) throw new ArgumentOutOfRangeException(nameof(maxBytes));
    }

    private sealed class LimitedBuffer(int limit) : MemoryStream
    {
        private void Check(int count)
        {
            if (count > limit - Position) throw new JsonException("Payload too large.");
        }
        public override void Write(byte[] buffer, int offset, int count) { Check(count); base.Write(buffer, offset, count); }
        public override void Write(ReadOnlySpan<byte> buffer) { Check(buffer.Length); base.Write(buffer); }
        public override void WriteByte(byte value) { Check(1); base.WriteByte(value); }
    }
}
