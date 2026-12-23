using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CouponBook.Data.Migrations
{
    /// <inheritdoc />
    public partial class OneManagerPerProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_ProviderId",
                table: "ProviderUsers");

            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_UserId_ProviderId",
                table: "ProviderUsers");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_ProviderId",
                table: "ProviderUsers",
                column: "ProviderId",
                unique: true,
                filter: "\"Status\" = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_UserId",
                table: "ProviderUsers",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_ProviderId",
                table: "ProviderUsers");

            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_UserId",
                table: "ProviderUsers");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_ProviderId",
                table: "ProviderUsers",
                column: "ProviderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_UserId_ProviderId",
                table: "ProviderUsers",
                columns: new[] { "UserId", "ProviderId" });
        }
    }
}
