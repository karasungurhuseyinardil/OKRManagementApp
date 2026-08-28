using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OkrManagement.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSecurityStamp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SecurityStamp",
                table: "Users",
                type: "TEXT",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // Rows that existed before this column would otherwise all share the
            // empty stamp, which would make one user's password change look like a
            // revocation for everyone else.
            migrationBuilder.Sql(
                @"UPDATE ""Users"" SET ""SecurityStamp"" = lower(hex(randomblob(16))) WHERE ""SecurityStamp"" = '';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SecurityStamp",
                table: "Users");
        }
    }
}
