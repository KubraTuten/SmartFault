using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFault.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddFaultPhotoSourceAndUploader : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "FaultPhotos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Reporter");

            migrationBuilder.AddColumn<int>(
                name: "UploadedByUserId",
                table: "FaultPhotos",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                table: "FaultPhotos");

            migrationBuilder.DropColumn(
                name: "UploadedByUserId",
                table: "FaultPhotos");
        }
    }
}
