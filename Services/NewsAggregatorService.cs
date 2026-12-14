using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NewsAggregator.Models;

namespace NewsAggregator.Services;

/// <summary>
/// Получает новости из RSS/Atom-лент, удаляет дубликаты и хранит актуальную ленту в памяти.
/// </summary>
public sealed class NewsAggregatorService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NewsAggregatorService> _logger;
    private readonly List<NewsSource> _feedSources;
    private readonly ConcurrentDictionary<string, NewsArticle> _articles = new();
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private DateTimeOffset? _lastUpdatedAt;

    public event Action? NewsUpdated;

    public NewsAggregatorService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<NewsAggregatorService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _feedSources = configuration.GetSection("News:Sources").Get<List<NewsSource>>() ?? new();
    }

    public int FeedSourceCount => _feedSources.Count;
    public DateTimeOffset? LastUpdatedAt => _lastUpdatedAt;
    public IReadOnlyList<NewsArticle> GetArticles() =>
        _articles.Values.OrderByDescending(article => article.PublishedAt).ToList();

    public IReadOnlyList<NewsSource> GetSources() =>
        _articles.Values
            .Select(article => article.Source)
            .GroupBy(source => source.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(source => source.Name)
            .ToList();

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            using var client = _httpClientFactory.CreateClient("NewsFeeds");
            var tasks = _feedSources.Select(source => LoadFeedAsync(client, source, cancellationToken));
            var feedResults = await Task.WhenAll(tasks);
            var addedOrUpdated = 0;

            foreach (var feedArticles in feedResults)
            {
                foreach (var article in feedArticles)
                {
                    _articles[article.Id] = article;
                    addedOrUpdated++;
                }
            }

            // Ограничиваем размер локального хранилища свежими 500 материалами.
            var oldArticles = _articles.Values
                .OrderByDescending(article => article.PublishedAt)
                .Skip(500)
                .Select(article => article.Id)
                .ToArray();

            foreach (var id in oldArticles)
                _articles.TryRemove(id, out _);

            _lastUpdatedAt = DateTimeOffset.Now;
            _logger.LogInformation("Обновление новостей завершено. Получено материалов: {Count}", addedOrUpdated);
            NewsUpdated?.Invoke();
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async Task<IReadOnlyList<NewsArticle>> LoadFeedAsync(
        HttpClient client,
        NewsSource feedSource,
        CancellationToken cancellationToken)
    {
        try
        {
            var xml = await client.GetStringAsync(feedSource.Url, cancellationToken);
            return ParseFeed(xml, feedSource);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Не удалось загрузить RSS-ленту {Source}", feedSource.Name);
            return Array.Empty<NewsArticle>();
        }
    }

    private static IReadOnlyList<NewsArticle> ParseFeed(string xml, NewsSource feedSource)
    {
        var document = XDocument.Parse(xml);
        var entries = document.Descendants()
            .Where(element => element.Name.LocalName is "item" or "entry");
        var result = new List<NewsArticle>();

        foreach (var entry in entries)
        {
            var title = CleanText(ReadElement(entry, "title"));
            if (string.IsNullOrWhiteSpace(title))
                continue;

            var summary = CleanText(
                ReadElement(entry, "description") ??
                ReadElement(entry, "summary") ??
                ReadElement(entry, "content") ?? string.Empty);

            var url = ReadLink(entry);
            var publisher = ReadPublisher(entry, feedSource);
            var publishedAt = ReadPublishedAt(entry);
            var stableKey = !string.IsNullOrWhiteSpace(url)
                ? url
                : $"{feedSource.Id}|{title}|{publishedAt:yyyyMMddHHmm}";

            result.Add(new NewsArticle
            {
                Id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stableKey))),
                Title = title,
                Summary = summary,
                Url = url,
                PublishedAt = publishedAt,
                Source = publisher,
                Category = CategoryCatalog.Classify(title, summary, feedSource.CategoryHint)
            });
        }

        return result;
    }

    private static string? ReadElement(XElement parent, string localName) =>
        parent.Elements().FirstOrDefault(element => element.Name.LocalName == localName)?.Value;

    private static string ReadLink(XElement entry)
    {
        var linkElement = entry.Elements().FirstOrDefault(element => element.Name.LocalName == "link");
        if (linkElement is null)
            return string.Empty;

        var href = linkElement.Attribute("href")?.Value;
        return !string.IsNullOrWhiteSpace(href) ? href : linkElement.Value.Trim();
    }

    private static NewsSource ReadPublisher(XElement entry, NewsSource fallback)
    {
        var sourceElement = entry.Elements().FirstOrDefault(element => element.Name.LocalName == "source");
        var name = sourceElement?.Value.Trim();
        if (string.IsNullOrWhiteSpace(name))
            return fallback;

        var url = sourceElement?.Attribute("url")?.Value ?? string.Empty;
        var id = !string.IsNullOrWhiteSpace(url) ? url : name.ToLowerInvariant();
        return new NewsSource { Id = id, Name = name, Url = url };
    }

    private static DateTimeOffset ReadPublishedAt(XElement entry)
    {
        var value = new[] { "pubDate", "published", "updated", "date" }
            .Select(name => ReadElement(entry, name))
            .FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate));

        return DateTimeOffset.TryParse(value, out var date)
            ? date
            : DateTimeOffset.UtcNow;
    }

    private static string CleanText(string value)
    {
        var withoutHtml = Regex.Replace(value, "<[^>]+>", " ");
        return WebUtility.HtmlDecode(withoutHtml)
            .Replace('\u00a0', ' ')
            .Trim();
    }
}
