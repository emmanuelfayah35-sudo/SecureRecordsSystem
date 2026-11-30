using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureRecordsSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddRecordNumberSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "RecordNumberSequence");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "RecordNumberSequence");
        }
    }
}
