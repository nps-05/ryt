namespace RYT.Models;

/// <summary>Snapshot generated when the user ends a session.</summary>
public record SessionSummary(
    int CompletedCycles,
    int PartialTasksDone,
    TimeSpan TotalElapsed,
    IReadOnlyList<TaskRunRecord> Records
);
