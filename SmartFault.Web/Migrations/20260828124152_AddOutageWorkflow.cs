using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFault.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddOutageWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Reason ve Window kaldırılıyor:
            //  - Window serbest metindi ("09:00 – 13:00") ve karşılaştırılamıyordu;
            //    yerine gerçek StartsOn/EndsOn geliyor (Date -> StartsOn olarak
            //    YENİDEN ADLANDIRILIYOR, veri korunur).
            //  - Reason'ın yerini PublicDescription (müşteriye görünen) ve
            //    InternalNote (yalnızca Operations) ikilisi alıyor.
            // Bu migration yazıldığında PlannedOutages tablosu BOŞTU (0 satır),
            // bu yüzden taşınacak veri yoktu ve hiçbir değer uydurulmadı.
            migrationBuilder.DropColumn(
                name: "Reason",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "Window",
                table: "PlannedOutages");

            migrationBuilder.RenameColumn(
                name: "Date",
                table: "PlannedOutages",
                newName: "StartsOn");

            migrationBuilder.AlterColumn<string>(
                name: "Area",
                table: "PlannedOutages",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "PlannedOutages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledOn",
                table: "PlannedOutages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "PlannedOutages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                table: "PlannedOutages",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "DistrictId",
                table: "PlannedOutages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EndsOn",
                table: "PlannedOutages",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "InternalNote",
                table: "PlannedOutages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublicDescription",
                table: "PlannedOutages",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "OutageAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OutageId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Team = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: true),
                    AssignedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndNote = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutageAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OutageAssignments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_OutageAssignments_PlannedOutages_OutageId",
                        column: x => x.OutageId,
                        principalTable: "PlannedOutages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlannedOutages_CreatedByUserId",
                table: "PlannedOutages",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PlannedOutages_DistrictId",
                table: "PlannedOutages",
                column: "DistrictId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PlannedOutage_Window",
                table: "PlannedOutages",
                sql: "[EndsOn] >= [StartsOn]");

            migrationBuilder.CreateIndex(
                name: "IX_OutageAssignments_EmployeeId",
                table: "OutageAssignments",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_OutageAssignments_OutageId_Team",
                table: "OutageAssignments",
                columns: new[] { "OutageId", "Team" },
                unique: true,
                filter: "[EndedOn] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_PlannedOutages_Districts_DistrictId",
                table: "PlannedOutages",
                column: "DistrictId",
                principalTable: "Districts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_PlannedOutages_Users_CreatedByUserId",
                table: "PlannedOutages",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlannedOutages_Districts_DistrictId",
                table: "PlannedOutages");

            migrationBuilder.DropForeignKey(
                name: "FK_PlannedOutages_Users_CreatedByUserId",
                table: "PlannedOutages");

            migrationBuilder.DropTable(
                name: "OutageAssignments");

            migrationBuilder.DropIndex(
                name: "IX_PlannedOutages_CreatedByUserId",
                table: "PlannedOutages");

            migrationBuilder.DropIndex(
                name: "IX_PlannedOutages_DistrictId",
                table: "PlannedOutages");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PlannedOutage_Window",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "CancelledOn",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "EndsOn",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "InternalNote",
                table: "PlannedOutages");

            migrationBuilder.DropColumn(
                name: "PublicDescription",
                table: "PlannedOutages");

            migrationBuilder.RenameColumn(
                name: "StartsOn",
                table: "PlannedOutages",
                newName: "Date");

            migrationBuilder.AlterColumn<string>(
                name: "Area",
                table: "PlannedOutages",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "PlannedOutages",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Window",
                table: "PlannedOutages",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
