using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFault.Web.Migrations
{
    /// <inheritdoc />
    public partial class DropFaultMapXMapY : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MapX",
                table: "Faults");

            migrationBuilder.DropColumn(
                name: "MapY",
                table: "Faults");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "MapX",
                table: "Faults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "MapY",
                table: "Faults",
                type: "float",
                nullable: false,
                defaultValue: 0.0);
        }
    }
}
