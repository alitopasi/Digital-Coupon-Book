using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CouponBook.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminActivityLogRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdminId",
                table: "ActivityLogs",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_AdminId",
                table: "ActivityLogs",
                column: "AdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_ActivityLogs_Admins_AdminId",
                table: "ActivityLogs",
                column: "AdminId",
                principalTable: "Admins",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActivityLogs_Admins_AdminId",
                table: "ActivityLogs");

            migrationBuilder.DropIndex(
                name: "IX_ActivityLogs_AdminId",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "AdminId",
                table: "ActivityLogs");
        }
    }
}
