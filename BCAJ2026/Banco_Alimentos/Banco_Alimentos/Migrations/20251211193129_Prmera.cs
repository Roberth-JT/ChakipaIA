using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Banco_Alimentos.Migrations
{
    /// <inheritdoc />
    public partial class Prmera : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CategoriasAli",
                columns: table => new
                {
                    ID_Categoria = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre_Categoria = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriasAli", x => x.ID_Categoria);
                });

            migrationBuilder.CreateTable(
                name: "Cuentas",
                columns: table => new
                {
                    Id_Cuenta = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DNI_Cuenta = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    NombreUsu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PassUsu = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cuentas", x => x.Id_Cuenta);
                });

            migrationBuilder.CreateTable(
                name: "Empadronados",
                columns: table => new
                {
                    Id_Empadronado = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nombre_Empadro = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    apellido_Empadro = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DNI_Empadro = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    cantiperso_Empadro = table.Column<int>(type: "int", nullable: false),
                    fechaNaci_Empadro = table.Column<DateTime>(type: "datetime2", nullable: true),
                    fechaemp_Empadro = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empadronados", x => x.Id_Empadronado);
                });

            migrationBuilder.CreateTable(
                name: "Alimentos",
                columns: table => new
                {
                    Id_Alimento = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreAlimento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Peso = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Vencimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ID_Categoria = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alimentos", x => x.Id_Alimento);
                    table.ForeignKey(
                        name: "FK_Alimentos_CategoriasAli_ID_Categoria",
                        column: x => x.ID_Categoria,
                        principalTable: "CategoriasAli",
                        principalColumn: "ID_Categoria",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SalidasAlimentos",
                columns: table => new
                {
                    Id_Salida = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FechaHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Id_Cuenta = table.Column<int>(type: "int", nullable: false),
                    CuentaId_Cuenta = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalidasAlimentos", x => x.Id_Salida);
                    table.ForeignKey(
                        name: "FK_SalidasAlimentos_Cuentas_CuentaId_Cuenta",
                        column: x => x.CuentaId_Cuenta,
                        principalTable: "Cuentas",
                        principalColumn: "Id_Cuenta",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Entregas",
                columns: table => new
                {
                    Id_Entre = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fecha_Entre = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Id_Empadronados = table.Column<int>(type: "int", nullable: false),
                    EmpadronadosId_Empadronado = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entregas", x => x.Id_Entre);
                    table.ForeignKey(
                        name: "FK_Entregas_Empadronados_EmpadronadosId_Empadronado",
                        column: x => x.EmpadronadosId_Empadronado,
                        principalTable: "Empadronados",
                        principalColumn: "Id_Empadronado");
                    table.ForeignKey(
                        name: "FK_Entregas_Empadronados_Id_Empadronados",
                        column: x => x.Id_Empadronados,
                        principalTable: "Empadronados",
                        principalColumn: "Id_Empadronado",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DetalleSalidas",
                columns: table => new
                {
                    Id_DetalleSalida = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Id_Salida = table.Column<int>(type: "int", nullable: false),
                    Id_Alimento = table.Column<int>(type: "int", nullable: false),
                    Peso = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Id_Entre = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DetalleSalidas", x => x.Id_DetalleSalida);
                    table.ForeignKey(
                        name: "FK_DetalleSalidas_Alimentos_Id_Alimento",
                        column: x => x.Id_Alimento,
                        principalTable: "Alimentos",
                        principalColumn: "Id_Alimento",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DetalleSalidas_Entregas_Id_Entre",
                        column: x => x.Id_Entre,
                        principalTable: "Entregas",
                        principalColumn: "Id_Entre",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DetalleSalidas_SalidasAlimentos_Id_Salida",
                        column: x => x.Id_Salida,
                        principalTable: "SalidasAlimentos",
                        principalColumn: "Id_Salida",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alimentos_ID_Categoria",
                table: "Alimentos",
                column: "ID_Categoria");

            migrationBuilder.CreateIndex(
                name: "IX_DetalleSalidas_Id_Alimento",
                table: "DetalleSalidas",
                column: "Id_Alimento");

            migrationBuilder.CreateIndex(
                name: "IX_DetalleSalidas_Id_Entre",
                table: "DetalleSalidas",
                column: "Id_Entre");

            migrationBuilder.CreateIndex(
                name: "IX_DetalleSalidas_Id_Salida",
                table: "DetalleSalidas",
                column: "Id_Salida");

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_EmpadronadosId_Empadronado",
                table: "Entregas",
                column: "EmpadronadosId_Empadronado");

            migrationBuilder.CreateIndex(
                name: "IX_Entregas_Id_Empadronados",
                table: "Entregas",
                column: "Id_Empadronados");

            migrationBuilder.CreateIndex(
                name: "IX_SalidasAlimentos_CuentaId_Cuenta",
                table: "SalidasAlimentos",
                column: "CuentaId_Cuenta");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DetalleSalidas");

            migrationBuilder.DropTable(
                name: "Alimentos");

            migrationBuilder.DropTable(
                name: "Entregas");

            migrationBuilder.DropTable(
                name: "SalidasAlimentos");

            migrationBuilder.DropTable(
                name: "CategoriasAli");

            migrationBuilder.DropTable(
                name: "Empadronados");

            migrationBuilder.DropTable(
                name: "Cuentas");
        }
    }
}
