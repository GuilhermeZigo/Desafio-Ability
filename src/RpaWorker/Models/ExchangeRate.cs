namespace RpaWorker.Models;

public record ExchangeRate(
    string CurrencyCode,
    string CurrencyName,
    decimal BuyRate,
    decimal SellRate,
    DateTime CapturedAt
);
