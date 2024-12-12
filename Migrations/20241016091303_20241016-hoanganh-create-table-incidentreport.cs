using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20241016hoanganhcreatetableincidentreport : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IncidentRpChecks",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(18)", maxLength: 18, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Handler = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    HandlerName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DateOfForm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DateOfOccurrence = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Creator = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CreatorName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ContactPerson = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ContactPersonName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IssueDes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ResolutionDes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Processor = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ProcessorName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    FormSerial = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IssueCate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ImpactScope = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    UrgencyLevel = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    Extension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    HandlingStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SourceOfIssue = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    DateComplete = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DepartCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    DepartName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Images = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidentRpChecks", x => x.Code);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IncidentRpChecks");
        }
    }
}
