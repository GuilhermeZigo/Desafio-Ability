using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RPA.Worker.Data;

#nullable disable

namespace RPA.Worker.Migrations;

[DbContext(typeof(CotacaoDbContext))]
partial class CotacaoDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder.HasAnnotation("ProductVersion", "8.0.11");

        modelBuilder.Entity("RPA.Worker.Models.Cotacao", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<decimal>("CompraReal").HasColumnType("decimal(18,4)");
            b.Property<DateTime>("ColetadoEm").HasColumnType("TEXT");
            b.Property<DateTime>("DataCotacao").HasColumnType("TEXT");
            b.Property<string>("Moeda").IsRequired().HasMaxLength(10).HasColumnType("TEXT");
            b.Property<decimal>("VendaReal").HasColumnType("decimal(18,4)");
            b.HasKey("Id");
            b.HasIndex("DataCotacao");
            b.ToTable("Cotacoes");
        });
#pragma warning restore 612, 618
    }
}
