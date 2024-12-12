using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20241008hoanganhupdatecemsfactorydirectschiefs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Chiefs",
                table: "CemsFactories",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Directs",
                table: "CemsFactories",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Chiefs",
                table: "CemsFactories");

            migrationBuilder.DropColumn(
                name: "Directs",
                table: "CemsFactories");
        }
    }
}
