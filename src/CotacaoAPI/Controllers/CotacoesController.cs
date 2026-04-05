using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CotacaoAPI.Data;
using CotacaoAPI.Models;

namespace CotacaoAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CotacoesController(CotacaoDbContext db) : ControllerBase
{
    /// <summary>
    /// Retorna todas as cotações, com filtro opcional por moeda.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<Cotacao>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? moeda,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanhoPagina = 20,
        CancellationToken ct = default)
    {
        if (pagina < 1 || tamanhoPagina is < 1 or > 100)
            return BadRequest("Parâmetros de paginação inválidos.");

        var query = db.Cotacoes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(moeda))
            query = query.Where(c => c.Moeda == moeda.ToUpper());

        var total = await query.CountAsync(ct);
        var itens = await query
            .OrderByDescending(c => c.DataCotacao)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(ct);

        Response.Headers.Append("X-Total-Count", total.ToString());
        return Ok(itens);
    }

    /// <summary>
    /// Retorna a cotação mais recente de cada moeda monitorada.
    /// </summary>
    [HttpGet("latest")]
    [ProducesResponseType<IEnumerable<Cotacao>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLatest(CancellationToken ct)
    {
        // Última cotação por moeda
        var latest = await db.Cotacoes
            .AsNoTracking()
            .GroupBy(c => c.Moeda)
            .Select(g => g.OrderByDescending(c => c.DataCotacao).First())
            .ToListAsync(ct);

        return Ok(latest);
    }

    /// <summary>
    /// Retorna a cotação mais recente de uma moeda específica.
    /// </summary>
    [HttpGet("{moeda}/latest")]
    [ProducesResponseType<Cotacao>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLatestByMoeda(string moeda, CancellationToken ct)
    {
        var cotacao = await db.Cotacoes
            .AsNoTracking()
            .Where(c => c.Moeda == moeda.ToUpper())
            .OrderByDescending(c => c.DataCotacao)
            .FirstOrDefaultAsync(ct);

        return cotacao is null ? NotFound($"Nenhuma cotação encontrada para {moeda.ToUpper()}.") : Ok(cotacao);
    }
}
