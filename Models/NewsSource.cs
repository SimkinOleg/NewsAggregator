namespace NewsAggregator.Models;

/// <summary>RSS-лента или издатель, из которого получена статья.</summary>
public sealed class NewsSource
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string CategoryHint { get; set; } = string.Empty;
}
