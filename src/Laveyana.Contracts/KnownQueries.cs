using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

public sealed record GetCapabilitiesRequest;
public sealed record GetCapabilitiesResult(
    [property: JsonPropertyName("operations"), JsonRequired] OperationCapability[] Operations);

public static class KnownQueries
{
    public static class Common
    {
        public static QueryDescriptor<GetInformationRequest, GetInformationResult> GetInformation { get; } =
            new(new("laveyana.common.information.get", 1), new OperationMetadata("Get information",
                description: "Non-authoritative component display information.", category: "common",
                risk: OperationRisk.Low, isIdempotent: true, maxRequestBytes: 1024, maxResultBytes: 4096,
                resultFields: [new("componentId", FieldKind.String, maxLength: 128),
                    new("displayName", FieldKind.String, maxLength: 128),
                    new("version", FieldKind.String, maxLength: 64)]),
                validateResult: ComponentQueryValidation.Information);

        public static QueryDescriptor<GetHealthRequest, GetHealthResult> GetHealth { get; } =
            new(new("laveyana.common.health.get", 1), new OperationMetadata("Get health",
                description: "Application-reported coarse health state, not a trust decision.", category: "common",
                risk: OperationRisk.Low, isIdempotent: true, maxRequestBytes: 1024, maxResultBytes: 1024,
                resultFields: [new("state", FieldKind.Enum, enumValues: ["0", "1", "2", "3"])]),
                validateResult: ComponentQueryValidation.Health);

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

    public static class LavOSC
    {
        public static QueryDescriptor<GetModulesRequest, GetModulesResult> GetModules { get; } =
            new(new("lavosc.modules.get", 1), new OperationMetadata("Get modules",
                description: "Snapshot of valid named modules; enabled means configured enabled, not active output.",
                category: "modules", targetComponentId: "com.laveyana.lavosc", risk: OperationRisk.Low,
                isIdempotent: true, maxRequestBytes: 1024, maxResultBytes: 262144,
                resultFields: [new("modules", FieldKind.Array, maxLength: ComponentQueryValidation.MaxEntries)]),
                validateResult: ComponentQueryValidation.Modules);
    }

    public static class LavHub
    {
        public static QueryDescriptor<GetApplicationsRequest, GetApplicationsResult> GetApplications { get; } =
            new(new("lavhub.applications.get", 1), new OperationMetadata("Get applications",
                description: "Local catalog and installation snapshot without paths or network access.",
                category: "applications", targetComponentId: "com.laveyana.lavhub", risk: OperationRisk.Low,
                isIdempotent: true, maxRequestBytes: 1024, maxResultBytes: 262144,
                resultFields: [new("applications", FieldKind.Array, maxLength: ComponentQueryValidation.MaxEntries)]),
                validateResult: ComponentQueryValidation.Applications);
    }
}
