using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20240823hoanganhaddfooddaybyfoodaytype : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "FoodDayType",
                table: "FoodDays",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FoodDayType",
                table: "FoodDays");
        }
    }
}
