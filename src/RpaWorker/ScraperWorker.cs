using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RpaWorker.Infrastructure;
using RpaWorker.Services;

namespace RpaWorker;

public class ScraperWorkerOptions
{
    public int IntervalSeconds { get; set; } = 300; // 5 min default
}

public class ScraperWorker : BackgroundService
{
    private readonly IExchangeRateScraper _scraper;
    private readonly IExchangeRateRepository _repository;
    private readonly ILogger<ScraperWorker> _logger;
    private readonly TimeSpan _interval;

    public ScraperWorker(
        IExchangeRateScraper scraper,
        IExchangeRateRepository repository,
        IOptions<ScraperWorkerOptions> options,
        ILogger<ScraperWorker> logger)
    {
        _scraper = scraper;
        _repository = repository;
        _logger = logger;
        _interval = TimeSpan.FromSeconds(options.Value.IntervalSeconds);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ScraperWorker started. Interval: {Interval}s", _interval.TotalSeconds);

        // Run immediately on startup, then on schedule.
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunScrapeAsync(stoppingToken);
            await Task.Delay(_interval, stoppingToken).ContinueWith(_ => { }); // swallow cancellation
        }

        _logger.LogInformation("ScraperWorker stopping.");
    }

    private async Task RunScrapeAsync(CancellationToken ct)
    {
        try
        {
            var rates = await _scraper.ScrapeAsync(ct);

            if (rates.Count == 0)
            {
                _logger.LogWarning("Scrape returned no data. Skipping DB write.");
                return;
            }

            await _repository.SaveAsync(rates, ct);
        }
        catch (OperationCanceledException)
        {
            // Graceful shutdown — expected.
        }
        catch (Exception ex)
        {
            // Log and continue — the worker should not crash on a single failed cycle.
            _logger.LogError(ex, "Unhandled error during scrape cycle.");
        }
    }
}
