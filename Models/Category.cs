namespace NewsAggregator.Models;

/// <summary>Категория, к которой относится новостная статья.</summary>
public sealed class Category
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string[] Keywords { get; set; } = Array.Empty<string>();
}
