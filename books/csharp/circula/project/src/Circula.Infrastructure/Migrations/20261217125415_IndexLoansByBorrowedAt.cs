using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Circula.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IndexLoansByBorrowedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_loans_borrowed_at",
                table: "loans",
                column: "borrowed_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_loans_borrowed_at",
                table: "loans");
        }
    }
}
