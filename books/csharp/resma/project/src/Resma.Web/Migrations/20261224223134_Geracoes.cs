using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Resma.Web.Migrations
{
    /// <inheritdoc />
    public partial class Geracoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Ativa",
                columns: table => new
                {
                    Empresa = table.Column<string>(type: "text", nullable: false),
                    Geracao = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ativa", x => x.Empresa);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ativa");
        }
    }
}
