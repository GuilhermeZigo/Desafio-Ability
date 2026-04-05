namespace RPA.Worker.Models;

public class Cotacao
{
    public int Id { get; set; }
    public string Moeda { get; set; } = string.Empty;
    public decimal CompraReal { get; set; }
    public decimal VendaReal { get; set; }
    public DateTime DataCotacao { get; set; }
    public DateTime ColetadoEm { get; set; } = DateTime.UtcNow;
}
