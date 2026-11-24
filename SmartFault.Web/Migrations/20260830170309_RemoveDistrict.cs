using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFault.Web.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDistrict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Faults_Districts_DistrictId",
                table: "Faults");

            migrationBuilder.DropForeignKey(
                name: "FK_PlannedOutages_Districts_DistrictId",
                table: "PlannedOutages");

            migrationBuilder.DropTable(
                name: "Districts");

            migrationBuilder.DropIndex(
                name: "IX_PlannedOutages_DistrictId",
                table: "PlannedOutages");

            migrationBuilder.DropIndex(
                name: "IX_Faults_DistrictId",
                table: "Faults");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "Faults");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "PlannedOutages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "Faults",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Districts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Districts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlannedOutages_DistrictId",
                table: "PlannedOutages",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Faults_DistrictId",
                table: "Faults",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Districts_Name",
                table: "Districts",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Faults_Districts_DistrictId",
                table: "Faults",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_PlannedOutages_Districts_DistrictId",
                table: "PlannedOutages",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
