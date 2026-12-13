using System.Text.Json.Serialization;

namespace Laveyana.Contracts;

// Contract definitions only. Applications explicitly register and advertise handlers.
public sealed record PingRequest;
public sealed record PingResult;
public sealed record SetVolumeRequest([property: JsonPropertyName("volume"), JsonRequired] double Volume);
public sealed record SetVolumeResult([property: JsonPropertyName("actualVolume"), JsonRequired] double ActualVolume);

public static class KnownCommands
{
    public static class Common
    {
        public static CommandDescriptor<PingRequest, PingResult> Ping { get; } =
            new(new("laveyana.common.ping", 1), new OperationMetadata("Ping",
                description: "Test responsiveness of the selected component.", category: "common",
                risk: OperationRisk.Low, isIdempotent: true, maxRequestBytes: 1024, maxResultBytes: 1024,
                nameResourceKey: "contracts.common.ping.name", descriptionResourceKey: "contracts.common.ping.description"));
    }

    public static class LavPulse
    {
        public static CommandDescriptor<SetVolumeRequest, SetVolumeResult> SetVolume { get; } =
            new(new("lavpulse.playback.volume.set", 1), new OperationMetadata("Set volume",
                description: "Proposed normalized playback volume; application binding pending.", category: "playback",
                targetComponentId: "com.laveyana.lavpulse", risk: OperationRisk.Moderate,
                maxRequestBytes: 1024, maxResultBytes: 1024,
                requestFields: [new("volume", FieldKind.Number, minimum: 0, maximum: 1, unit: "ratio")],
                resultFields: [new("actualVolume", FieldKind.Number, minimum: 0, maximum: 1, unit: "ratio")],
                nameResourceKey: "contracts.lavpulse.volume.set.name",
                descriptionResourceKey: "contracts.lavpulse.volume.set.description"),
                request => CheckVolume(request.Volume), result => CheckVolume(result.ActualVolume));

        private static void CheckVolume(double value)
        {
            if (!double.IsFinite(value) || value is < 0 or > 1)
                throw new ArgumentOutOfRangeException(nameof(value), "Volume must be finite and in [0,1].");
        }
    }
}
