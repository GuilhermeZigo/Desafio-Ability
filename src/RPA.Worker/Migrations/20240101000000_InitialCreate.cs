using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RPA.Worker.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Cotacoes",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Moeda = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                CompraReal = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                VendaReal = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                DataCotacao = table.Column<DateTime>(type: "TEXT", nullable: false),
                ColetadoEm = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cotacoes", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Cotacoes_DataCotacao",
            table: "Cotacoes",
            column: "DataCotacao");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Cotacoes");
    }
}
