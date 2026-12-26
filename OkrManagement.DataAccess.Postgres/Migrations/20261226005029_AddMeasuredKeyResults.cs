using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OkrManagement.DataAccess.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddMeasuredKeyResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CurrentValue",
                table: "KeyResults",
                type: "numeric(16,4)",
                precision: 16,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StartValue",
                table: "KeyResults",
                type: "numeric(16,4)",
                precision: 16,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TargetValue",
                table: "KeyResults",
                type: "numeric(16,4)",
                precision: 16,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "KeyResults",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Value",
                table: "KeyResultTransactions",
                type: "numeric(16,4)",
                precision: 16,
                scale: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentValue",
                table: "KeyResults");

            migrationBuilder.DropColumn(
                name: "StartValue",
                table: "KeyResults");

            migrationBuilder.DropColumn(
                name: "TargetValue",
                table: "KeyResults");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "KeyResults");

            migrationBuilder.DropColumn(
                name: "Value",
                table: "KeyResultTransactions");
        }
    }
}
