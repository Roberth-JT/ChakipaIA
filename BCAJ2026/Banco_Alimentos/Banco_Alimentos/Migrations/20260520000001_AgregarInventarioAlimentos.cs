using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Banco_Alimentos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarInventarioAlimentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Calorias",
                table: "Alimentos",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "EsInventario",
                table: "Alimentos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Unidad",
                table: "Alimentos",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Calorias",
                table: "Alimentos");

            migrationBuilder.DropColumn(
                name: "EsInventario",
                table: "Alimentos");

            migrationBuilder.DropColumn(
                name: "Unidad",
                table: "Alimentos");
        }
    }
}
