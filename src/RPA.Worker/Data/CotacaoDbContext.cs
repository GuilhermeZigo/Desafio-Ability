using Microsoft.EntityFrameworkCore;
using RPA.Worker.Models;

namespace RPA.Worker.Data;

public class CotacaoDbContext(DbContextOptions<CotacaoDbContext> options) : DbContext(options)
{
    public DbSet<Cotacao> Cotacoes => Set<Cotacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cotacao>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Moeda).HasMaxLength(10).IsRequired();
            e.Property(c => c.CompraReal).HasColumnType("decimal(18,4)");
            e.Property(c => c.VendaReal).HasColumnType("decimal(18,4)");
            e.HasIndex(c => c.DataCotacao);
        });
    }
}
