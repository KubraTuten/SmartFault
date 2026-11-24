using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFault.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkOrderAssignmentAndStates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedOn",
                table: "WorkOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HoldNote",
                table: "WorkOrders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HoldReason",
                table: "WorkOrders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OnHoldSince",
                table: "WorkOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreHoldStatus",
                table: "WorkOrders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedOn",
                table: "WorkOrders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionNote",
                table: "WorkOrders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "WorkOrders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkOrderAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkOrderId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Team = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: true),
                    Role = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AssignedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EndNote = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrderAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrderAssignments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_WorkOrderAssignments_WorkOrders_WorkOrderId",
                        column: x => x.WorkOrderId,
                        principalTable: "WorkOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderAssignments_EmployeeId",
                table: "WorkOrderAssignments",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderAssignments_SinglePrimary",
                table: "WorkOrderAssignments",
                column: "WorkOrderId",
                unique: true,
                filter: "[EndedOn] IS NULL AND [Role] = 'Primary'");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrderAssignments_WorkOrderId_Team",
                table: "WorkOrderAssignments",
                columns: new[] { "WorkOrderId", "Team" },
                unique: true,
                filter: "[EndedOn] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkOrderAssignments");

            migrationBuilder.DropColumn(
                name: "AcceptedOn",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "HoldNote",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "HoldReason",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "OnHoldSince",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "PreHoldStatus",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "RejectedOn",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "RejectionNote",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "WorkOrders");
        }
    }
}
