namespace NewsAggregator.Services;

/// <summary>Фоновая задача, обновляющая новостные ленты по расписанию.</summary>
public sealed class NewsRefreshWorker : BackgroundService
{
    private readonly NewsAggregatorService _newsService;
    private readonly ILogger<NewsRefreshWorker> _logger;
    private readonly TimeSpan _refreshInterval;

    public NewsRefreshWorker(
        NewsAggregatorService newsService,
        IConfiguration configuration,
        ILogger<NewsRefreshWorker> logger)
    {
        _newsService = newsService;
        _logger = logger;
        var minutes = Math.Clamp(configuration.GetValue("News:RefreshIntervalMinutes", 5), 1, 60);
        _refreshInterval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RefreshSafelyAsync(stoppingToken);

        using var timer = new PeriodicTimer(_refreshInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RefreshSafelyAsync(stoppingToken);
    }

    private async Task RefreshSafelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _newsService.RefreshAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Приложение останавливается.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Ошибка фонового обновления новостей");
        }
    }
}
