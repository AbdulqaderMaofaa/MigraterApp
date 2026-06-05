namespace Migrix.Wpf.ViewModels;

public sealed class RecentActivityItem
{
    public string TableName { get; init; } = string.Empty;
    public DateTime CompletedAt { get; init; }
    public string RecordsLabel { get; init; } = string.Empty;
    public string StatusLabel { get; init; } = string.Empty;
    public bool Success { get; init; }
}
