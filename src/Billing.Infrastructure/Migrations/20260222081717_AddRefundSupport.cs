using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRefundSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OriginalTransactionId",
                table: "LedgerEntries",
                type: "varchar(100)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "LedgerEntries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_OriginalTransactionId",
                table: "LedgerEntries",
                column: "OriginalTransactionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LedgerEntries_OriginalTransactionId",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "OriginalTransactionId",
                table: "LedgerEntries");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "LedgerEntries");
        }
    }
}
