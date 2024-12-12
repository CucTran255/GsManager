using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20241212hoanganhupdateDepartFormosa : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ManagerSeniors",
                table: "DepartFormosa",
                type: "nvarchar(21)",
                maxLength: 21,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Managers",
                table: "DepartFormosa",
                type: "nvarchar(55)",
                maxLength: 55,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ManagerSeniors",
                table: "DepartFormosa");

            migrationBuilder.DropColumn(
                name: "Managers",
                table: "DepartFormosa");
        }
    }
}
