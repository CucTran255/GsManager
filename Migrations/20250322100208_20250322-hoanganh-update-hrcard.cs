using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20250322hoanganhupdatehrcard : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Seen",
                table: "HrCards");

            migrationBuilder.AddColumn<string>(
                name: "HrSeen",
                table: "HrCards",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumber",
                table: "HrCards",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HrSeen",
                table: "HrCards");

            migrationBuilder.DropColumn(
                name: "PhoneNumber",
                table: "HrCards");

            migrationBuilder.AddColumn<bool>(
                name: "Seen",
                table: "HrCards",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
