using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20251210hoanganhcreatemnentryalerts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MnEntryAlerts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PSDAT = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CO = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    DP = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    EMPID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CONT1 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CONT2 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CONT3 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CONT4 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CONT5 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TIME = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    FLAG = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MnEntryAlerts", x => x.Id);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MnEntryAlerts");
        }
    }
}
