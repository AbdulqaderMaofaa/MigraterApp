namespace Migrix.Application.DTOs;

public sealed record ProgressInfo
{
    public string Stage { get; init; } = string.Empty;
    public int Current { get; init; }
    public int Total { get; init; }
    public double Percentage => Total > 0 ? Math.Round((double)Current / Total * 100, 1) : 0;
    public string? StatusMessage { get; init; }
    public TimeSpan? Elapsed { get; init; }
    public TimeSpan? EstimatedRemaining { get; init; }
}
