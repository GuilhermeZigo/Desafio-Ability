using CotacaoAPI.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// --- Banco de dados (mesmo SQLite compartilhado com o Worker via volume) ---
var dbPath = builder.Configuration.GetValue("Database:Path", "/data/cotacoes.db");
builder.Services.AddDbContext<CotacaoDbContext>(opt =>
    opt.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "Cotação API",
        Version     = "v1",
        Description = "Expõe cotações de moedas coletadas pelo RPA Worker via Banco Central do Brasil (PTAX)."
    });
});

// Health check básico
builder.Services.AddHealthChecks()
    .AddDbContextCheck<CotacaoDbContext>();

var app = builder.Build();

// --- Criar o banco e tabelas se não existirem ---
using (var scope = app.Services.CreateScope())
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
            Console.WriteLine("✓ API: Tabelas criadas com sucesso");
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ API: Erro ao criar tabelas: {ex.Message}");
    }
}

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Cotação API v1"));

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
