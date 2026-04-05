using System.Text.Json.Serialization;

namespace RPA.Worker.Models;

public record BcbResponse(
    [property: JsonPropertyName("value")] List<BcbCotacao> Value
);

public record BcbCotacao(
    [property: JsonPropertyName("cotacaoCompra")] decimal CotacaoCompra,
    [property: JsonPropertyName("cotacaoVenda")] decimal CotacaoVenda,
    [property: JsonPropertyName("dataHoraCotacao")] string DataHoraCotacao
);
