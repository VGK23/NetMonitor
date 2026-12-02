using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetMonitor.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameIdAddressToIpAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Devices_DeviceGroup_GroupId",
                table: "Devices");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DeviceGroup",
                table: "DeviceGroup");

            migrationBuilder.RenameTable(
                name: "DeviceGroup",
                newName: "DeviceGroups");

            migrationBuilder.RenameColumn(
                name: "IdAddress",
                table: "Devices",
                newName: "IpAddress");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DeviceGroups",
                table: "DeviceGroups",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Devices_DeviceGroups_GroupId",
                table: "Devices",
                column: "GroupId",
                principalTable: "DeviceGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Devices_DeviceGroups_GroupId",
                table: "Devices");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DeviceGroups",
                table: "DeviceGroups");

            migrationBuilder.RenameTable(
                name: "DeviceGroups",
                newName: "DeviceGroup");

            migrationBuilder.RenameColumn(
                name: "IpAddress",
                table: "Devices",
                newName: "IdAddress");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DeviceGroup",
                table: "DeviceGroup",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Devices_DeviceGroup_GroupId",
                table: "Devices",
                column: "GroupId",
                principalTable: "DeviceGroup",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
