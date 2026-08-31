using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OkrManagement.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchNormalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedSearch",
                table: "Users",
                type: "TEXT",
                maxLength: 512,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Departments",
                type: "TEXT",
                maxLength: 150,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NormalizedSearch",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Departments");
        }
    }
}
