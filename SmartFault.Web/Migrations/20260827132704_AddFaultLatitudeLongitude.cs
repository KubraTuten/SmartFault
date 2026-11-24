using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFault.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddFaultLatitudeLongitude : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Faults",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Faults",
                type: "float",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Fault_Latitude",
                table: "Faults",
                sql: "[Latitude] IS NULL OR ([Latitude] >= -90 AND [Latitude] <= 90)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Fault_Longitude",
                table: "Faults",
                sql: "[Longitude] IS NULL OR ([Longitude] >= -180 AND [Longitude] <= 180)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Fault_Latitude",
                table: "Faults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Fault_Longitude",
                table: "Faults");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Faults");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Faults");
        }
    }
}
