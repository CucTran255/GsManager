using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20250517hoanganhupdateHrEdu10 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HrEdu10s",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EXDEPT_ID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Flag = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    Subject = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DocId = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    Creator = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CreatorName = table.Column<string>(type: "nvarchar(55)", maxLength: 55, nullable: true),
                    Signer = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SignerName = table.Column<string>(type: "nvarchar(55)", maxLength: 55, nullable: true),
                    Members = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SentDeparts = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrEdu10s", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "HrEdu10Details",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(22)", maxLength: 22, nullable: false),
                    EXDEPT_ID = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    Order = table.Column<int>(type: "int", nullable: false),
                    NameVi = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    NameTw = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    HrEdu10Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrEdu10Details", x => x.Code);
                    table.ForeignKey(
                        name: "FK_HrEdu10Details_HrEdu10s_HrEdu10Code",
                        column: x => x.HrEdu10Code,
                        principalTable: "HrEdu10s",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrEdu10Details_HrEdu10Code",
                table: "HrEdu10Details",
                column: "HrEdu10Code");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrEdu10Details");

            migrationBuilder.DropTable(
                name: "HrEdu10s");
        }
    }
}
