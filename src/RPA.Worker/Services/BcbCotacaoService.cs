using System.Text.Json;
using RPA.Worker.Models;

namespace RPA.Worker.Services;

public interface IBcbCotacaoService
{
    Task<BcbCotacao?> BuscarUltimaCotacaoAsync(string moeda, CancellationToken ct);
}

public class BcbCotacaoService(HttpClient httpClient, ILogger<BcbCotacaoService> logger) : IBcbCotacaoService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // API pública do Banco Central — sem auth, sem scraping frágil
    private const string UrlTemplate =
        "https://olinda.bcb.gov.br/olinda/servico/PTAX/versao/v1/odata/" +
        "CotacaoMoedaDia(moeda=@moeda,dataCotacao=@dataCotacao)" +
        "?@moeda='{0}'&@dataCotacao='{1}'&$format=json&$select=cotacaoCompra,cotacaoVenda,dataHoraCotacao";

    public async Task<BcbCotacao?> BuscarUltimaCotacaoAsync(string moeda, CancellationToken ct)
    {
        // Tenta hoje e, se vazio (fim de semana/feriado), volta até 5 dias
        for (int diasAtras = 0; diasAtras <= 5; diasAtras++)
        {
            var data = DateTime.UtcNow.AddHours(-3).AddDays(-diasAtras); // horário de Brasília
            var dataFormatada = data.ToString("MM-dd-yyyy");
            var url = string.Format(UrlTemplate, moeda, dataFormatada);

            try
            {
                logger.LogInformation("Buscando cotação {Moeda} para {Data}", moeda, dataFormatada);

                var resposta = await httpClient.GetStringAsync(url, ct);
                var bcbResponse = JsonSerializer.Deserialize<BcbResponse>(resposta, JsonOptions);

                var cotacao = bcbResponse?.Value?.FirstOrDefault();
                if (cotacao is not null)
                {
                    logger.LogInformation("Cotação encontrada: Compra={Compra}, Venda={Venda}", cotacao.CotacaoCompra, cotacao.CotacaoVenda);
                    return cotacao;
                }

                logger.LogWarning("Nenhuma cotação para {Data}, tentando dia anterior...", dataFormatada);
            }
            catch (HttpRequestException ex)
            {
                logger.LogError(ex, "Erro de rede ao buscar cotação do BCB");
                throw; // deixa o retry policy do Polly agir (configurado no Program.cs)
            }
            catch (TaskCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro inesperado ao processar resposta do BCB");
                return null;
            }
        }

        logger.LogWarning("Não foi possível obter cotação nos últimos 5 dias úteis para {Moeda}", moeda);
        return null;
    }
}
