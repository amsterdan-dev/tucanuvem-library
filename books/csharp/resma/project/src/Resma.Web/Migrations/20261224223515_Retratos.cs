using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Resma.Web.Migrations
{
    /// <inheritdoc />
    public partial class Retratos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Documento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Empresa = table.Column<string>(type: "text", nullable: false),
                    Ficha = table.Column<int>(type: "integer", nullable: false),
                    Revisao = table.Column<int>(type: "integer", nullable: false),
                    Autor = table.Column<string>(type: "text", nullable: false),
                    Em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Corpo = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Documento_Fichas_Empresa_Ficha",
                        columns: x => new { x.Empresa, x.Ficha },
                        principalTable: "Fichas",
                        principalColumns: new[] { "Empresa", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documento_Empresa_Ficha",
                table: "Documento",
                columns: new[] { "Empresa", "Ficha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Documento");
        }
    }
}
