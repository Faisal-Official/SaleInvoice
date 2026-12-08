using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalesInvoice.Migrations
{
    /// <inheritdoc />
    public partial class AddStockInCreatedByUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StockIns_CreatedByUserId",
                table: "StockIns",
                column: "CreatedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockIns_Users_CreatedByUserId",
                table: "StockIns",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockIns_Users_CreatedByUserId",
                table: "StockIns");

            migrationBuilder.DropIndex(
                name: "IX_StockIns_CreatedByUserId",
                table: "StockIns");
        }
    }
}
