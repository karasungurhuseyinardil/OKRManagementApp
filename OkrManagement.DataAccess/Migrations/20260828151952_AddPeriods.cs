using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OkrManagement.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddPeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PeriodId",
                table: "OkrObjectives",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PeriodId",
                table: "CompanyObjectives",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Periods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsCurrent = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Periods", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OkrObjectives_PeriodId",
                table: "OkrObjectives",
                column: "PeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyObjectives_PeriodId",
                table: "CompanyObjectives",
                column: "PeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_Periods_Name",
                table: "Periods",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CompanyObjectives_Periods_PeriodId",
                table: "CompanyObjectives",
                column: "PeriodId",
                principalTable: "Periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_OkrObjectives_Periods_PeriodId",
                table: "OkrObjectives",
                column: "PeriodId",
                principalTable: "Periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompanyObjectives_Periods_PeriodId",
                table: "CompanyObjectives");

            migrationBuilder.DropForeignKey(
                name: "FK_OkrObjectives_Periods_PeriodId",
                table: "OkrObjectives");

            migrationBuilder.DropTable(
                name: "Periods");

            migrationBuilder.DropIndex(
                name: "IX_OkrObjectives_PeriodId",
                table: "OkrObjectives");

            migrationBuilder.DropIndex(
                name: "IX_CompanyObjectives_PeriodId",
                table: "CompanyObjectives");

            migrationBuilder.DropColumn(
                name: "PeriodId",
                table: "OkrObjectives");

            migrationBuilder.DropColumn(
                name: "PeriodId",
                table: "CompanyObjectives");
        }
    }
}
