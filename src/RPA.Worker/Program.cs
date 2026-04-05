using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using RPA.Worker;
using RPA.Worker.Data;
using RPA.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

// --- Banco de dados (SQLite em volume compartilhado) ---
var dbPath = builder.Configuration.GetValue("Database:Path", "/data/cotacoes.db");
builder.Services.AddDbContext<CotacaoDbContext>(opt =>
    opt.UseSqlite($"Data Source={dbPath}"));

// --- HTTP com retry policy via Polly (resiliência de rede) ---
builder.Services.AddHttpClient<IBcbCotacaoService, BcbCotacaoService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
})
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(
        retryCount: 3,
        sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
        onRetry: (outcome, delay, attempt, _) =>
        {
            Console.WriteLine($"[Retry {attempt}] Aguardando {delay.TotalSeconds}s após: {outcome.Exception?.Message}");
        }));

// --- Worker (Background Service) ---
builder.Services.AddHostedService<CotacaoWorker>();

// --- Inicializar banco de dados ANTES de iniciar o host ---
var services = builder.Services.BuildServiceProvider();
using (var scope = services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CotacaoDbContext>();
    try
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            const string createTableSql = @"
                CREATE TABLE IF NOT EXISTS Cotacoes (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Moeda TEXT NOT NULL,
                    CompraReal REAL NOT NULL,
                    VendaReal REAL NOT NULL,
                    DataCotacao TEXT NOT NULL,
                    ColetadoEm TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS IX_Cotacoes_DataCotacao ON Cotacoes(DataCotacao);
            ";
            
            await db.Database.ExecuteSqlRawAsync(createTableSql);
            Console.WriteLine("✓ Worker: Tabelas criadas com sucesso");
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Worker: Erro ao criar tabelas: {ex.Message}");
    }
}

var host = builder.Build();
host.Run();
