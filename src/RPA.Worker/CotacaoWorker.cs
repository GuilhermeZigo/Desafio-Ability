using Microsoft.EntityFrameworkCore;
using RPA.Worker.Data;
using RPA.Worker.Models;
using RPA.Worker.Services;

namespace RPA.Worker;

public class CotacaoWorker(
    IServiceScopeFactory scopeFactory,
    IBcbCotacaoService bcbService,
    IConfiguration config,
    ILogger<CotacaoWorker> logger) : BackgroundService
{
    private static readonly string[] MoedasMonitoradas = ["USD", "EUR", "GBP"];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Garante que o banco existe antes de começar
        await AplicarMigracoesAsync();

        var intervaloMinutos = config.GetValue("Worker:IntervaloMinutos", 30);
        logger.LogInformation("Worker iniciado. Intervalo: {Intervalo} minutos", intervaloMinutos);

        while (!stoppingToken.IsCancellationRequested)
        {
            await ColetarCotacoesAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(intervaloMinutos), stoppingToken);
        }
    }

    private async Task ColetarCotacoesAsync(CancellationToken ct)
    {
        logger.LogInformation("Iniciando coleta de cotações em {Hora}", DateTime.UtcNow);

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CotacaoDbContext>();

        foreach (var moeda in MoedasMonitoradas)
        {
            if (ct.IsCancellationRequested) break;

            try
            {
                var dadosBcb = await bcbService.BuscarUltimaCotacaoAsync(moeda, ct);
                if (dadosBcb is null) continue;

                var cotacao = new Cotacao
                {
                    Moeda        = moeda,
                    CompraReal   = dadosBcb.CotacaoCompra,
                    VendaReal    = dadosBcb.CotacaoVenda,
                    DataCotacao  = DateTime.Parse(dadosBcb.DataHoraCotacao),
                    ColetadoEm   = DateTime.UtcNow
                };

                // Evita duplicatas — mesma moeda + mesma data de cotação
                var jaExiste = await db.Cotacoes.AnyAsync(
                    c => c.Moeda == cotacao.Moeda && c.DataCotacao == cotacao.DataCotacao, ct);

                if (!jaExiste)
                {
                    db.Cotacoes.Add(cotacao);
                    await db.SaveChangesAsync(ct);
                    logger.LogInformation("Cotação {Moeda} salva com sucesso", moeda);
                }
                else
                {
                    logger.LogDebug("Cotação {Moeda} para {Data} já existe, ignorando", moeda, cotacao.DataCotacao);
                }
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // Loga e continua para a próxima moeda — falha isolada não para o worker
                logger.LogError(ex, "Falha ao coletar cotação para {Moeda}", moeda);
            }
        }

        logger.LogInformation("Coleta finalizada");
    }

    private async Task AplicarMigracoesAsync()
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CotacaoDbContext>();
        await db.Database.MigrateAsync();
        logger.LogInformation("Banco de dados pronto");
    }
}
