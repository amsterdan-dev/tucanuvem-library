using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Estoque.Migrations
{
    /// <inheritdoc />
    public partial class PorPeca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_withdrawals_part_id",
                table: "withdrawals");

            migrationBuilder.CreateIndex(
                name: "ix_part_history",
                table: "withdrawals",
                columns: new[] { "part_id", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_part_history",
                table: "withdrawals");

            migrationBuilder.CreateIndex(
                name: "IX_withdrawals_part_id",
                table: "withdrawals",
                column: "part_id");
        }
    }
}
