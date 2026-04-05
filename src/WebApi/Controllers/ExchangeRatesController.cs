using Microsoft.AspNetCore.Mvc;
using WebApi.Infrastructure;
using WebApi.Models;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ExchangeRatesController : ControllerBase
{
    private readonly IExchangeRateReadRepository _repository;

    public ExchangeRatesController(IExchangeRateReadRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Returns the latest captured rate for each currency.</summary>
    [HttpGet("latest")]
    [ProducesResponseType<IReadOnlyList<ExchangeRateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLatest(CancellationToken ct)
    {
        var rates = await _repository.GetLatestAsync(ct);
        return Ok(rates);
    }

    /// <summary>Returns the historical rates for a specific currency code (e.g. USD).</summary>
    [HttpGet("{code}/history")]
    [ProducesResponseType<IReadOnlyList<ExchangeRateDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetHistory(
        string code,
        [FromQuery] int limit = 10,
        CancellationToken ct = default)
    {
        if (limit is < 1 or > 100)
            return BadRequest("limit must be between 1 and 100.");

        var rates = await _repository.GetByCurrencyAsync(code, limit, ct);
        return Ok(rates);
    }

    /// <summary>Health check.</summary>
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
}
