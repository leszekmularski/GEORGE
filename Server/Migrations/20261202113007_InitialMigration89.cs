using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GEORGE.Server.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigration89 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OkuciaKategorie",
                columns: table => new
                {
                    RowId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nazwa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Kolejnosc = table.Column<int>(type: "int", nullable: false),
                    Aktywna = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OkuciaKategorie", x => x.RowId);
                });

            migrationBuilder.CreateTable(
                name: "OkuciaProducenci",
                columns: table => new
                {
                    RowId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nazwa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AdresWWW = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Aktywny = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OkuciaProducenci", x => x.RowId);
                });

            migrationBuilder.CreateTable(
                name: "OkuciaSystemy",
                columns: table => new
                {
                    RowId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RowIdProducenta = table.Column<int>(type: "int", nullable: false),
                    Nazwa = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Opis = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Aktywny = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OkuciaSystemy", x => x.RowId);
                    table.ForeignKey(
                        name: "FK_OkuciaSystemy_OkuciaProducenci_RowIdProducenta",
                        column: x => x.RowIdProducenta,
                        principalTable: "OkuciaProducenci",
                        principalColumn: "RowId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OkuciaElementy",
                columns: table => new
                {
                    RowId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RowIdSystemu = table.Column<int>(type: "int", nullable: false),
                    RowIdKategorii = table.Column<int>(type: "int", nullable: false),
                    Nazwa = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NumerKatalogowy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NumerSAP = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Opis = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Szerokosc = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Wysokosc = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Grubosc = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    PunktBazowyX = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    PunktBazowyY = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    SciezkaSVG = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SciezkaDXF = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SciezkaPNG = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ZrodloDanych = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Aktywny = table.Column<bool>(type: "bit", nullable: false),
                    DataDodania = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OkuciaElementy", x => x.RowId);
                    table.ForeignKey(
                        name: "FK_OkuciaElementy_OkuciaKategorie_RowIdKategorii",
                        column: x => x.RowIdKategorii,
                        principalTable: "OkuciaKategorie",
                        principalColumn: "RowId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OkuciaElementy_OkuciaSystemy_RowIdSystemu",
                        column: x => x.RowIdSystemu,
                        principalTable: "OkuciaSystemy",
                        principalColumn: "RowId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OkuciaElementy_RowIdKategorii",
                table: "OkuciaElementy",
                column: "RowIdKategorii");

            migrationBuilder.CreateIndex(
                name: "IX_OkuciaElementy_RowIdSystemu_NumerKatalogowy",
                table: "OkuciaElementy",
                columns: new[] { "RowIdSystemu", "NumerKatalogowy" });

            migrationBuilder.CreateIndex(
                name: "IX_OkuciaSystemy_RowIdProducenta",
                table: "OkuciaSystemy",
                column: "RowIdProducenta");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OkuciaElementy");

            migrationBuilder.DropTable(
                name: "OkuciaKategorie");

            migrationBuilder.DropTable(
                name: "OkuciaSystemy");

            migrationBuilder.DropTable(
                name: "OkuciaProducenci");
        }
    }
}
