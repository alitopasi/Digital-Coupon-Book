using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CouponBook.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase2Complete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_UserId",
                table: "ProviderUsers");

            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "Vouchers",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
    ALTER TABLE "ProviderUsers"
    ALTER COLUMN "Type" DROP DEFAULT;

    ALTER TABLE "ProviderUsers"
    ALTER COLUMN "Type" TYPE integer
    USING (
        CASE
            WHEN trim("Type") ~ '^\d+$' THEN trim("Type")::integer
            ELSE 0
        END
    );

    ALTER TABLE "ProviderUsers"
    ALTER COLUMN "Type" SET DEFAULT 0;

    ALTER TABLE "ProviderUsers"
    ALTER COLUMN "Type" SET NOT NULL;
    """);

            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "Providers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "PromoCodes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "Categories",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "Books",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "AppContents",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_AdminId",
                table: "Vouchers",
                column: "AdminId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_UserId_ProviderId",
                table: "ProviderUsers",
                columns: new[] { "UserId", "ProviderId" });

            migrationBuilder.CreateIndex(
                name: "IX_Providers_AdminId",
                table: "Providers",
                column: "AdminId");

            migrationBuilder.CreateIndex(
                name: "IX_PromoCodes_AdminId",
                table: "PromoCodes",
                column: "AdminId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_AdminId",
                table: "Categories",
                column: "AdminId");

            migrationBuilder.CreateIndex(
                name: "IX_Books_AdminId",
                table: "Books",
                column: "AdminId");

            migrationBuilder.CreateIndex(
                name: "IX_AppContents_AdminId",
                table: "AppContents",
                column: "AdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_AppContents_Admins_AdminId",
                table: "AppContents",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Books_Admins_AdminId",
                table: "Books",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_Admins_AdminId",
                table: "Categories",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_PromoCodes_Admins_AdminId",
                table: "PromoCodes",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Providers_Admins_AdminId",
                table: "Providers",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Vouchers_Admins_AdminId",
                table: "Vouchers",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AppContents_Admins_AdminId",
                table: "AppContents");

            migrationBuilder.DropForeignKey(
                name: "FK_Books_Admins_AdminId",
                table: "Books");

            migrationBuilder.DropForeignKey(
                name: "FK_Categories_Admins_AdminId",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_PromoCodes_Admins_AdminId",
                table: "PromoCodes");

            migrationBuilder.DropForeignKey(
                name: "FK_Providers_Admins_AdminId",
                table: "Providers");

            migrationBuilder.DropForeignKey(
                name: "FK_Vouchers_Admins_AdminId",
                table: "Vouchers");

            migrationBuilder.DropIndex(
                name: "IX_Vouchers_AdminId",
                table: "Vouchers");

            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_UserId_ProviderId",
                table: "ProviderUsers");

            migrationBuilder.DropIndex(
                name: "IX_Providers_AdminId",
                table: "Providers");

            migrationBuilder.DropIndex(
                name: "IX_PromoCodes_AdminId",
                table: "PromoCodes");

            migrationBuilder.DropIndex(
                name: "IX_Categories_AdminId",
                table: "Categories");

            migrationBuilder.DropIndex(
                name: "IX_Books_AdminId",
                table: "Books");

            migrationBuilder.DropIndex(
                name: "IX_AppContents_AdminId",
                table: "AppContents");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "Vouchers");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "PromoCodes");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "AppContents");

            migrationBuilder.AlterColumn<string>(
                name: "Type",
                table: "ProviderUsers",
                type: "text",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_UserId",
                table: "ProviderUsers",
                column: "UserId",
                unique: true);
        }
    }
}
