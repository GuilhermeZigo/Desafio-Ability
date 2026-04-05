using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RpaWorker.Models;

namespace RpaWorker.Infrastructure;

public interface IExchangeRateRepository
{
    Task SaveAsync(IEnumerable<ExchangeRate> rates, CancellationToken ct = default);
}

public class SqliteExchangeRateRepository : IExchangeRateRepository
{
    private readonly string _connectionString;
    private readonly ILogger<SqliteExchangeRateRepository> _logger;

    public SqliteExchangeRateRepository(IConfiguration config, ILogger<SqliteExchangeRateRepository> logger)
    {
        _connectionString = config.GetConnectionString("Sqlite")
            ?? "Data Source=/data/exchange.db";
        _logger = logger;
        EnsureSchema();
    }

    private void EnsureSchema()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS ExchangeRates (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                CurrencyCode TEXT NOT NULL,
                CurrencyName TEXT NOT NULL,
                BuyRate      REAL NOT NULL,
                SellRate     REAL NOT NULL,
                CapturedAt   TEXT NOT NULL
            );
        """;
        cmd.ExecuteNonQuery();
        _logger.LogInformation("Schema verified.");
    }

    public async Task SaveAsync(IEnumerable<ExchangeRate> rates, CancellationToken ct = default)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var tx = await conn.BeginTransactionAsync(ct);

        foreach (var rate in rates)
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = (SqliteTransaction)tx;
            cmd.CommandText = """
                INSERT INTO ExchangeRates (CurrencyCode, CurrencyName, BuyRate, SellRate, CapturedAt)
                VALUES ($code, $name, $buy, $sell, $capturedAt);
            """;
            cmd.Parameters.AddWithValue("$code", rate.CurrencyCode);
            cmd.Parameters.AddWithValue("$name", rate.CurrencyName);
            cmd.Parameters.AddWithValue("$buy", rate.BuyRate);
            cmd.Parameters.AddWithValue("$sell", rate.SellRate);
            cmd.Parameters.AddWithValue("$capturedAt", rate.CapturedAt.ToString("o"));
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
        _logger.LogInformation("Saved {Count} exchange rates to DB.", rates.Count());
    }
}
