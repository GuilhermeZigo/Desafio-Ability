using Microsoft.Data.Sqlite;
using WebApi.Models;

namespace WebApi.Infrastructure;

public interface IExchangeRateReadRepository
{
    Task<IReadOnlyList<ExchangeRateDto>> GetLatestAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ExchangeRateDto>> GetByCurrencyAsync(string code, int limit, CancellationToken ct = default);
}

public class SqliteExchangeRateReadRepository : IExchangeRateReadRepository
{
    private readonly string _connectionString;

    public SqliteExchangeRateReadRepository(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("Sqlite")
            ?? "Data Source=/data/exchange.db";
    }

    public async Task<IReadOnlyList<ExchangeRateDto>> GetLatestAsync(CancellationToken ct = default)
    {
        // Returns the single most recent record per currency
        const string sql = """
            SELECT e.Id, e.CurrencyCode, e.CurrencyName, e.BuyRate, e.SellRate, e.CapturedAt
            FROM ExchangeRates e
            INNER JOIN (
                SELECT CurrencyCode, MAX(CapturedAt) AS MaxDate
                FROM ExchangeRates
                GROUP BY CurrencyCode
            ) latest ON e.CurrencyCode = latest.CurrencyCode AND e.CapturedAt = latest.MaxDate
            ORDER BY e.CurrencyCode;
        """;

        return await QueryAsync(sql, ct: ct);
    }

    public async Task<IReadOnlyList<ExchangeRateDto>> GetByCurrencyAsync(
        string code, int limit, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, CurrencyCode, CurrencyName, BuyRate, SellRate, CapturedAt
            FROM ExchangeRates
            WHERE CurrencyCode = $code
            ORDER BY CapturedAt DESC
            LIMIT $limit;
        """;

        return await QueryAsync(sql, cmd =>
        {
            cmd.Parameters.AddWithValue("$code", code.ToUpperInvariant());
            cmd.Parameters.AddWithValue("$limit", limit);
        }, ct);
    }

    private async Task<IReadOnlyList<ExchangeRateDto>> QueryAsync(
        string sql,
        Action<SqliteCommand>? parameterize = null,
        CancellationToken ct = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        parameterize?.Invoke(cmd);

        await using var reader = await cmd.ExecuteReaderAsync(ct);

        var results = new List<ExchangeRateDto>();
        while (await reader.ReadAsync(ct))
        {
            results.Add(new ExchangeRateDto(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetDecimal(4),
                DateTime.Parse(reader.GetString(5), null,
                    System.Globalization.DateTimeStyles.RoundtripKind)
            ));
        }

        return results;
    }
}
