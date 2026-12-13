namespace Laveyana.Contracts;

// Proposed examples. Applications must explicitly register and advertise handlers.
public sealed record PingRequest;
public sealed record PingResult;
public sealed record SetVolumeRequest(double Volume);
public sealed record SetVolumeResult(double ActualVolume);

public static class KnownCommands
{
    public static class Common
    {
        public static CommandDescriptor<PingRequest, PingResult> Ping { get; } =
            new(new("laveyana.common.ping", 1), "Ping");
    }

    public static class LavPulse
    {
        public static CommandDescriptor<SetVolumeRequest, SetVolumeResult> SetVolume { get; } =
            new(new("lavpulse.playback.volume.set", 1), "Set volume");
    }
}
