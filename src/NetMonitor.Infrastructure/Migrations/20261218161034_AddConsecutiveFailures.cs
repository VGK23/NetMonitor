using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetMonitor.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConsecutiveFailures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
            name: "ConsecutiveFailures",
            table: "Devices",
            type: "int",
            nullable: false,
            defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
