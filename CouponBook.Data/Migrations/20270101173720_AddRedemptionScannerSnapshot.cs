using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CouponBook.Data.Migrations
{
    public partial class AddRedemptionScannerSnapshot : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ScannerNameSnapshot",
                table: "Redemptions",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScannerUserIdSnapshot",
                table: "Redemptions",
                type: "integer",
                nullable: true);

            // Populate existing redemption scanner information

            migrationBuilder.Sql("""
                UPDATE "Redemptions" AS r
                SET
                    "ScannerUserIdSnapshot" = u."Id",
                    "ScannerNameSnapshot" = u."FullName"
                FROM "ProviderUsers" AS pu
                INNER JOIN "Users" AS u
                    ON u."Id" = pu."UserId"
                WHERE r."ProviderUserId" = pu."Id"
                  AND r."ProviderId" = pu."ProviderId"
                  AND r."ScannerUserIdSnapshot" IS NULL
                  AND r."ScannerNameSnapshot" IS NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScannerNameSnapshot",
                table: "Redemptions");

            migrationBuilder.DropColumn(
                name: "ScannerUserIdSnapshot",
                table: "Redemptions");
        }
    }
}