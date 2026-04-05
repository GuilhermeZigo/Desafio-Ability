using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Polly;
using Polly.Extensions.Http;
using RpaWorker;
using RpaWorker.Infrastructure;
using RpaWorker.Services;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        // Options
        services.Configure<ScraperWorkerOptions>(
            ctx.Configuration.GetSection("ScraperWorker"));

        // Polly retry policy: 3 retries with exponential backoff + jitter
        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt =>
                    TimeSpan.FromSeconds(Math.Pow(2, attempt))
                    + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 500)),
                onRetry: (outcome, delay, attempt, _) =>
                {
                    Console.WriteLine(
                        $"[Polly] Retry {attempt} after {delay.TotalSeconds:F1}s. " +
                        $"Reason: {outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString()}");
                });

        // Circuit breaker: open after 5 consecutive failures, reset after 30s
        var circuitBreaker = HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30));

        services.AddHttpClient<IExchangeRateScraper, BcbExchangeRateScraper>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (RpaWorker/1.0; +github.com/seu-usuario/desafio-tecnico)");
        })
        .AddPolicyHandler(retryPolicy)
        .AddPolicyHandler(circuitBreaker);

        // Infrastructure
        services.AddSingleton<IExchangeRateRepository, SqliteExchangeRateRepository>();

        // Background service
        services.AddHostedService<ScraperWorker>();
    })
    .Build();

await host.RunAsync();
