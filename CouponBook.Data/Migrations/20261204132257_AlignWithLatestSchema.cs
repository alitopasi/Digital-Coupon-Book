using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CouponBook.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlignWithLatestSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Users_UserId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_ProviderUsers_Branches_ProviderId_BranchId",
                table: "ProviderUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_Redemptions_Branches_BranchId",
                table: "Redemptions");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.Sql("""
    UPDATE "Redemptions" AS r
    SET "BranchId" = b."ProviderId"
    FROM "Branches" AS b
    WHERE r."BranchId" = b."Id";
    """);

            migrationBuilder.DropTable(
                name: "Branches");

            migrationBuilder.DropTable(
                name: "PromoCodeUsages");

            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_ProviderId_BranchId",
                table: "ProviderUsers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PromoCodeBooks",
                table: "PromoCodeBooks");

            migrationBuilder.DropIndex(
                name: "IX_Payments_Provider_ProviderTxnId",
                table: "Payments");


            migrationBuilder.DropColumn(
                name: "BranchId",
                table: "ProviderUsers");

            migrationBuilder.RenameColumn(
                name: "Status",
                table: "WhatsAppMessages",
                newName: "DeliveryStatus");

            migrationBuilder.RenameColumn(
                name: "BranchId",
                table: "Redemptions",
                newName: "ProviderId");

            migrationBuilder.RenameIndex(
                name: "IX_Redemptions_BranchId",
                table: "Redemptions",
                newName: "IX_Redemptions_ProviderId");

            migrationBuilder.RenameColumn(
                 name: "ProviderTxnId",
                 table: "Payments",
                 newName: "GatewayReference");

            migrationBuilder.AddColumn<int>(
                name: "BookId",
                table: "WhatsAppMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SentAt",
                table: "WhatsAppMessages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VoucherId",
                table: "WhatsAppMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
    name: "Status",
    table: "Users",
    type: "text",
    nullable: false,
    defaultValue: "Active");

            migrationBuilder.Sql("""
    UPDATE "Users"
    SET "Status" = 'Blocked'
    WHERE "IsBlocked" = TRUE;
    """);

            migrationBuilder.DropColumn(
                name: "IsBlocked",
                table: "Users");

            migrationBuilder.AddColumn<decimal>(
                name: "TotalSavings",
                table: "Users",
                type: "numeric(10,3)",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
    name: "Status",
    table: "Redemptions",
    type: "text",
    nullable: false,
    defaultValue: "Used");

            migrationBuilder.Sql("""
    UPDATE "Redemptions"
    SET "Status" = 'Reversed'
    WHERE "ReversedAt" IS NOT NULL;
    """);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ProviderUsers",
                type: "text",
                nullable: false,
                defaultValue: "Branch");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "PromoCodeBooks",
                type: "integer",
                nullable: false,
                defaultValue: 0)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddColumn<string>(
                name: "RefundReason",
                table: "Payments",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                table: "Notifications",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "Channel",
                table: "Notifications",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ProviderUserId",
                table: "Notifications",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SentAt",
                table: "Notifications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Notifications",
                type: "text",
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.AddColumn<string>(
                name: "DescriptionSnapshot",
                table: "CustomerVouchers",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DiscountTypeSnapshot",
                table: "CustomerVouchers",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountValueSnapshot",
                table: "CustomerVouchers",
                type: "numeric(10,3)",
                precision: 10,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalFaceValue",
                table: "Books",
                type: "numeric(10,3)",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddPrimaryKey(
                name: "PK_PromoCodeBooks",
                table: "PromoCodeBooks",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "ActivityLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ActorId = table.Column<int>(type: "integer", nullable: true),
                    ActorType = table.Column<string>(type: "text", nullable: false),
                    Action = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EntityId = table.Column<string>(type: "text", nullable: false),
                    Result = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: true),
                    MetadataJson = table.Column<string>(type: "text", nullable: true),
                    Ip = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Admins",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Email = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Admins", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppContents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContentType = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Body = table.Column<string>(type: "text", nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppContents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppMessages_BookId",
                table: "WhatsAppMessages",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppMessages_VoucherId",
                table: "WhatsAppMessages",
                column: "VoucherId");

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_ProviderId",
                table: "ProviderUsers",
                column: "ProviderId");

            migrationBuilder.CreateIndex(
                name: "IX_PromoCodeBooks_PromoCodeId_BookId",
                table: "PromoCodeBooks",
                columns: new[] { "PromoCodeId", "BookId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_Provider_GatewayReference",
                table: "Payments",
                columns: new[] { "Provider", "GatewayReference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ProviderUserId",
                table: "Notifications",
                column: "ProviderUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Admins_Email",
                table: "Admins",
                column: "Email",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_ProviderUsers_ProviderUserId",
                table: "Notifications",
                column: "ProviderUserId",
                principalTable: "ProviderUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Users_UserId",
                table: "Notifications",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Redemptions_Providers_ProviderId",
                table: "Redemptions",
                column: "ProviderId",
                principalTable: "Providers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WhatsAppMessages_Books_BookId",
                table: "WhatsAppMessages",
                column: "BookId",
                principalTable: "Books",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_WhatsAppMessages_Vouchers_VoucherId",
                table: "WhatsAppMessages",
                column: "VoucherId",
                principalTable: "Vouchers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_ProviderUsers_ProviderUserId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Users_UserId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Redemptions_Providers_ProviderId",
                table: "Redemptions");

            migrationBuilder.DropForeignKey(
                name: "FK_WhatsAppMessages_Books_BookId",
                table: "WhatsAppMessages");

            migrationBuilder.DropForeignKey(
                name: "FK_WhatsAppMessages_Vouchers_VoucherId",
                table: "WhatsAppMessages");

            migrationBuilder.DropTable(
                name: "ActivityLogs");

            migrationBuilder.DropTable(
                name: "Admins");

            migrationBuilder.DropTable(
                name: "AppContents");

            migrationBuilder.DropIndex(
                name: "IX_WhatsAppMessages_BookId",
                table: "WhatsAppMessages");

            migrationBuilder.DropIndex(
                name: "IX_WhatsAppMessages_VoucherId",
                table: "WhatsAppMessages");

            migrationBuilder.DropIndex(
                name: "IX_ProviderUsers_ProviderId",
                table: "ProviderUsers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_PromoCodeBooks",
                table: "PromoCodeBooks");

            migrationBuilder.DropIndex(
                name: "IX_PromoCodeBooks_PromoCodeId_BookId",
                table: "PromoCodeBooks");

            migrationBuilder.DropIndex(
                name: "IX_Payments_Provider_GatewayReference",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_ProviderUserId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "BookId",
                table: "WhatsAppMessages");

            migrationBuilder.DropColumn(
                name: "SentAt",
                table: "WhatsAppMessages");

            migrationBuilder.DropColumn(
                name: "VoucherId",
                table: "WhatsAppMessages");

            migrationBuilder.DropColumn(
                name: "TotalSavings",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Redemptions");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ProviderUsers");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "PromoCodeBooks");

            migrationBuilder.DropColumn(
                name: "RefundReason",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Channel",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "ProviderUserId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "SentAt",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "DescriptionSnapshot",
                table: "CustomerVouchers");

            migrationBuilder.DropColumn(
                name: "DiscountTypeSnapshot",
                table: "CustomerVouchers");

            migrationBuilder.DropColumn(
                name: "DiscountValueSnapshot",
                table: "CustomerVouchers");

            migrationBuilder.DropColumn(
                name: "TotalFaceValue",
                table: "Books");

            migrationBuilder.RenameColumn(
                name: "DeliveryStatus",
                table: "WhatsAppMessages",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "ProviderId",
                table: "Redemptions",
                newName: "BranchId");

            migrationBuilder.RenameIndex(
                name: "IX_Redemptions_ProviderId",
                table: "Redemptions",
                newName: "IX_Redemptions_BranchId");

            migrationBuilder.RenameColumn(
                name: "GatewayReference",
                table: "Payments",
                newName: "ProviderTxnId");

            migrationBuilder.AddColumn<bool>(
                name: "IsBlocked",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
    UPDATE "Users"
    SET "IsBlocked" = TRUE
    WHERE "Status" = 'Blocked';
    """);

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Users");

            migrationBuilder.AddColumn<int>(
                name: "BranchId",
                table: "ProviderUsers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "UserId",
                table: "Notifications",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_PromoCodeBooks",
                table: "PromoCodeBooks",
                columns: new[] { "PromoCodeId", "BookId" });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: true),
                    Action = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EntityId = table.Column<string>(type: "text", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Ip = table.Column<string>(type: "text", nullable: true),
                    MetadataJson = table.Column<string>(type: "text", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: true),
                    Result = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Branches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProviderId = table.Column<int>(type: "integer", nullable: false),
                    Address = table.Column<string>(type: "text", nullable: false),
                    Latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Phone = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    WorkingHours = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Branches", x => x.Id);
                    table.UniqueConstraint("AK_Branches_ProviderId_Id", x => new { x.ProviderId, x.Id });
                    table.ForeignKey(
                        name: "FK_Branches_Providers_ProviderId",
                        column: x => x.ProviderId,
                        principalTable: "Providers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PromoCodeUsages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OrderId = table.Column<int>(type: "integer", nullable: false),
                    PromoCodeId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: false),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromoCodeUsages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PromoCodeUsages_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PromoCodeUsages_PromoCodes_PromoCodeId",
                        column: x => x.PromoCodeId,
                        principalTable: "PromoCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PromoCodeUsages_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderUsers_ProviderId_BranchId",
                table: "ProviderUsers",
                columns: new[] { "ProviderId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_Payments_Provider_ProviderTxnId",
                table: "Payments",
                columns: new[] { "Provider", "ProviderTxnId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PromoCodeUsages_OrderId",
                table: "PromoCodeUsages",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PromoCodeUsages_PromoCodeId",
                table: "PromoCodeUsages",
                column: "PromoCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_PromoCodeUsages_UserId",
                table: "PromoCodeUsages",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Users_UserId",
                table: "Notifications",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProviderUsers_Branches_ProviderId_BranchId",
                table: "ProviderUsers",
                columns: new[] { "ProviderId", "BranchId" },
                principalTable: "Branches",
                principalColumns: new[] { "ProviderId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Redemptions_Branches_BranchId",
                table: "Redemptions",
                column: "BranchId",
                principalTable: "Branches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
