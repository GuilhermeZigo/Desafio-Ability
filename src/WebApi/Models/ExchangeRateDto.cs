namespace WebApi.Models;

public record ExchangeRateDto(
    long Id,
    string CurrencyCode,
    string CurrencyName,
    decimal BuyRate,
    decimal SellRate,
    DateTime CapturedAt
);
