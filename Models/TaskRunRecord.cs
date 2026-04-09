namespace RYT.Models;

/// <summary>Records how one task slot was spent during the session.</summary>
public record TaskRunRecord(
    string TaskName,
    TimeSpan Allocated,
    TimeSpan Actual,
    bool WasSkipped
);
