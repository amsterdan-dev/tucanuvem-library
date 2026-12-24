using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Resma.Web.Migrations
{
    /// <inheritdoc />
    public partial class Decisao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Aprovada",
                table: "Fichas",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Evento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Empresa = table.Column<string>(type: "text", nullable: false),
                    Ficha = table.Column<int>(type: "integer", nullable: false),
                    Revisao = table.Column<int>(type: "integer", nullable: false),
                    Autor = table.Column<string>(type: "text", nullable: false),
                    Em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Acao = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Evento", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recibo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Empresa = table.Column<string>(type: "text", nullable: false),
                    Ficha = table.Column<int>(type: "integer", nullable: false),
                    Revisao = table.Column<int>(type: "integer", nullable: false),
                    Documento = table.Column<Guid>(type: "uuid", nullable: false),
                    Chave = table.Column<Guid>(type: "uuid", nullable: false),
                    Autor = table.Column<string>(type: "text", nullable: false),
                    Em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Total = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recibo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recibo_Documento_Documento",
                        column: x => x.Documento,
                        principalTable: "Documento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recibo_Documento",
                table: "Recibo",
                column: "Documento");

            migrationBuilder.CreateIndex(
                name: "IX_Recibo_Empresa_Autor_Chave",
                table: "Recibo",
                columns: new[] { "Empresa", "Autor", "Chave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Recibo_Empresa_Ficha",
                table: "Recibo",
                columns: new[] { "Empresa", "Ficha" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Evento");

            migrationBuilder.DropTable(
                name: "Recibo");

            migrationBuilder.DropColumn(
                name: "Aprovada",
                table: "Fichas");
        }
    }
}
