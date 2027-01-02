using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CouponBook.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateProviderLocationAndAccountRestrictions : Migration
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

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Providers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MapLink",
                table: "Providers",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_ProviderId",
                table: "ProviderUsers",
                column: "ProviderId",
                unique: true);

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

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "MapLink",
                table: "Providers");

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
