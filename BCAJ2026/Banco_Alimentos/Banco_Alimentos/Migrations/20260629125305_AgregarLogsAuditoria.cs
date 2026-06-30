using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Banco_Alimentos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarLogsAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LogsAuditoria",
                columns: table => new
                {
                    Id_LogAuditoria = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Id_Cuenta = table.Column<int>(type: "int", nullable: true),
                    DniUsuario = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true),
                    NombreUsuario = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Modulo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Entidad = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    EntidadId = table.Column<int>(type: "int", nullable: true),
                    DireccionIp = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Navegador = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LogsAuditoria", x => x.Id_LogAuditoria);
                    table.ForeignKey(
                        name: "FK_LogsAuditoria_Cuentas_Id_Cuenta",
                        column: x => x.Id_Cuenta,
                        principalTable: "Cuentas",
                        principalColumn: "Id_Cuenta",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LogsAuditoria_Id_Cuenta",
                table: "LogsAuditoria",
                column: "Id_Cuenta");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LogsAuditoria");
        }
    }
}
