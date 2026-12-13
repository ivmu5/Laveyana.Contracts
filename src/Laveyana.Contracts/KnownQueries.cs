using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

public sealed record GetCapabilitiesRequest;
public sealed record GetCapabilitiesResult(
    [property: JsonPropertyName("operations"), JsonRequired] OperationCapability[] Operations);

public static class KnownQueries
{
    public static class Common
    {
        public static QueryDescriptor<GetCapabilitiesRequest, GetCapabilitiesResult> GetCapabilities { get; } =
            new(new("laveyana.common.capabilities.get", 1), new OperationMetadata("Get capabilities",
                description: "Return explicitly registered operation versions for this authenticated recipient.",
                category: "common", risk: OperationRisk.Low, isIdempotent: true,
                maxRequestBytes: 1024, maxResultBytes: ContractJson.AbsoluteMaxBytes,
                resultFields: [new("operations", FieldKind.Array, maxLength: CapabilityNegotiation.MaxOperations)],
                nameResourceKey: "contracts.common.capabilities.get.name",
                descriptionResourceKey: "contracts.common.capabilities.get.description"),
                validateResult: result => CapabilityNegotiation.ValidateAdvertisement(result.Operations));
    }
}
