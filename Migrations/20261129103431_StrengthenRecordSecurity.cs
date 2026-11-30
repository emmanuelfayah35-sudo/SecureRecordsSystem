using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureRecordsSystem.Migrations
{
    /// <inheritdoc />
    public partial class StrengthenRecordSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "CreatedByUserId",
                table: "Records",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Records_CreatedByUserId",
                table: "Records",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Records_RecordNumber",
                table: "Records",
                column: "RecordNumber",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Records_AspNetUsers_CreatedByUserId",
                table: "Records",
                column: "CreatedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Records_AspNetUsers_CreatedByUserId",
                table: "Records");

            migrationBuilder.DropIndex(
                name: "IX_Records_CreatedByUserId",
                table: "Records");

            migrationBuilder.DropIndex(
                name: "IX_Records_RecordNumber",
                table: "Records");

            migrationBuilder.AlterColumn<string>(
                name: "CreatedByUserId",
                table: "Records",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);
        }
    }
}
