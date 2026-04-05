using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using RpaWorker.Models;

namespace RpaWorker.Services;

public interface IExchangeRateScraper
{
    Task<IReadOnlyList<ExchangeRate>> ScrapeAsync(CancellationToken ct = default);
}

/// <summary>
/// Scrapes exchange rates from the Banco Central do Brasil public page.
/// URL: https://www.bcb.gov.br/estabilidadefinanceira/fechamentodolar
/// Falls back gracefully to an empty list on parse errors, letting Polly handle HTTP failures.
/// </summary>
public class BcbExchangeRateScraper : IExchangeRateScraper
{
    // BCB publishes a simple JSON endpoint — more reliable than HTML scraping.
    // Using the PTAX closing rates API.
    private const string ApiUrl =
        "https://economia.awesomeapi.com.br/json/last/USD-BRL,EUR-BRL,GBP-BRL,JPY-BRL,ARS-BRL,BTC-BRL";

    private readonly HttpClient _http;
    private readonly ILogger<BcbExchangeRateScraper> _logger;

    public BcbExchangeRateScraper(HttpClient http, ILogger<BcbExchangeRateScraper> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ExchangeRate>> ScrapeAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Starting exchange rate scrape from AwesomeAPI...");

        var json = await _http.GetStringAsync(ApiUrl, ct);

        return ParseRates(json);
    }

    private IReadOnlyList<ExchangeRate> ParseRates(string json)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var root = doc.RootElement;

            var rates = new List<ExchangeRate>();
            var capturedAt = DateTime.UtcNow;

            foreach (var prop in root.EnumerateObject())
            {
                var obj = prop.Value;

                var code = obj.GetProperty("code").GetString() ?? "";
                var name = obj.GetProperty("name").GetString() ?? "";
                var bid  = decimal.Parse(obj.GetProperty("bid").GetString() ?? "0",
                               System.Globalization.CultureInfo.InvariantCulture);
                var ask  = decimal.Parse(obj.GetProperty("ask").GetString() ?? "0",
                               System.Globalization.CultureInfo.InvariantCulture);

                rates.Add(new ExchangeRate(code, name, bid, ask, capturedAt));
            }

            _logger.LogInformation("Parsed {Count} rates successfully.", rates.Count);
            return rates;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse exchange rate response. Returning empty list.");
            return [];
        }
    }
}
