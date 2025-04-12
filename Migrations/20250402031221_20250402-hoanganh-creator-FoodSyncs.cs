using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20250402hoanganhcreatorFoodSyncs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FoodSyncs",
                columns: table => new
                {
                    LogTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CardNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PsnName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CtrlNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CtrlName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Other = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    DateCreated = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Flag = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    TransferTime = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FoodSyncs", x => new { x.LogTime, x.CardNo });
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FoodSyncs");
        }
    }
}
