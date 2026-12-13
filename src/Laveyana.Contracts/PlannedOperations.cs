namespace Laveyana.Contracts;

/// <summary>Roadmap names only. Not wire keys, callable descriptors or capability advertisements.</summary>
public sealed record PlannedOperation(string Name, OperationKind Kind, string? TargetComponentId, string OpenQuestion);

public static class PlannedOperations
{
    public static IReadOnlyList<PlannedOperation> All { get; } = Array.AsReadOnly<PlannedOperation>(
    [
        new("GetInformation", OperationKind.Query, null, "Identity fields and privacy"),
        new("GetHealth", OperationKind.Query, null, "Health model and redaction"),
        new("PrepareUpdate", OperationKind.Command, null, "Quiescence and update lease"),
        new("Shutdown", OperationKind.Command, null, "Shutdown confirmation and completion"),
        new("GetReports", OperationKind.Query, null, "Opaque report IDs and paging"),
        new("ExportReport", OperationKind.Stream, null, "Bounded report transfer and cancellation"),
        new("Play", OperationKind.Command, "com.laveyana.lavpulse", "Deck or global playback context"),
        new("Pause", OperationKind.Command, "com.laveyana.lavpulse", "Deck or global playback context"),
        new("Next", OperationKind.Command, "com.laveyana.lavpulse", "Queue versus deck semantics"),
        new("Previous", OperationKind.Command, "com.laveyana.lavpulse", "Restart versus previous track"),
        new("Seek", OperationKind.Command, "com.laveyana.lavpulse", "Deck, time unit and range"),
        new("GetPlaybackState", OperationKind.Query, "com.laveyana.lavpulse", "Snapshot and deck identity"),
        new("GetQueue", OperationKind.Query, "com.laveyana.lavpulse", "Track IDs, revisions and paging"),
        new("AddTrack", OperationKind.Command, "com.laveyana.lavpulse", "Track identity and insertion position"),
        new("GetModules", OperationKind.Query, "com.laveyana.lavosc", "Stable module IDs and state"),
        new("GetClients", OperationKind.Query, "com.laveyana.lavosc", "Client privacy and paging"),
        new("GetStatistics", OperationKind.Query, "com.laveyana.lavosc", "Counter units and sampling"),
        new("EnableModule", OperationKind.Command, "com.laveyana.lavosc", "Registration lifecycle and failures"),
        new("DisableModule", OperationKind.Command, "com.laveyana.lavosc", "Registration lifecycle and failures"),
        new("GetApplications", OperationKind.Query, "com.laveyana.lavhub", "Registry IDs and installation state"),
        new("Launch", OperationKind.Command, "com.laveyana.lavhub", "Installation identity and process outcome"),
        new("CheckUpdates", OperationKind.Query, "com.laveyana.lavhub", "Local cache versus optional network access"),
        new("Install", OperationKind.Command, "com.laveyana.lavhub", "Package provenance and confirmation"),
        new("Update", OperationKind.Command, "com.laveyana.lavhub", "Package provenance and quiescence"),
        new("GetUsage", OperationKind.Query, null, "Resource units and attribution"),
        new("RequestBudget", OperationKind.Command, null, "Resource lease ownership and limits"),
        new("ReleaseBudget", OperationKind.Command, null, "Lease lifetime and idempotence"),
        new("StateChanged", OperationKind.Event, null, "State schema, subscription and resync")
    ]);
}
