using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CryptoTracker.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueSymbolIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Coins_Symbol",
                table: "Coins",
                column: "Symbol",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Coins_Symbol",
                table: "Coins");
        }
    }
}
