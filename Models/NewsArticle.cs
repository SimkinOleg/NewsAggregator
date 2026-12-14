namespace NewsAggregator.Models;

/// <summary>Новостная статья, полученная из RSS/Atom-ленты.</summary>
public sealed class NewsArticle
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTimeOffset PublishedAt { get; set; }
    public Category Category { get; set; } = new();
    public NewsSource Source { get; set; } = new();
}
