using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20240918hoanganhcems : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CemsCheckTemps",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    NameVi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NameTw = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Order = table.Column<int>(type: "int", nullable: false),
                    ParentCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CemsCheckTemps", x => x.Code);
                    table.ForeignKey(
                        name: "FK_CemsCheckTemps_CemsCheckTemps_ParentCode",
                        column: x => x.ParentCode,
                        principalTable: "CemsCheckTemps",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CemsFactories",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    NameVi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NameTw = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Order = table.Column<int>(type: "int", nullable: false),
                    ParentCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CemsFactories", x => x.Code);
                    table.ForeignKey(
                        name: "FK_CemsFactories_CemsFactories_ParentCode",
                        column: x => x.ParentCode,
                        principalTable: "CemsFactories",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CemsChecks",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(18)", maxLength: 18, nullable: false),
                    Creator = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CreatorName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Checker = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    CheckerName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Approver = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ApproverName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CheckDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ParentCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    ChildrenCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CemsChecks", x => x.Code);
                    table.ForeignKey(
                        name: "FK_CemsChecks_CemsFactories_ChildrenCode",
                        column: x => x.ChildrenCode,
                        principalTable: "CemsFactories",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CemsChecks_CemsFactories_ParentCode",
                        column: x => x.ParentCode,
                        principalTable: "CemsFactories",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CemsCheckLists",
                columns: table => new
                {
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    CemsCheckCode = table.Column<string>(type: "nvarchar(18)", maxLength: 18, nullable: true),
                    CemsType = table.Column<byte>(type: "tinyint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ProblemSolve = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Images = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ParentCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    ChildrenCode = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CemsCheckLists", x => x.Code);
                    table.ForeignKey(
                        name: "FK_CemsCheckLists_CemsChecks_CemsCheckCode",
                        column: x => x.CemsCheckCode,
                        principalTable: "CemsChecks",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CemsCheckLists_CemsCheckTemps_ChildrenCode",
                        column: x => x.ChildrenCode,
                        principalTable: "CemsCheckTemps",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CemsCheckLists_CemsCheckTemps_ParentCode",
                        column: x => x.ParentCode,
                        principalTable: "CemsCheckTemps",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CemsCheckLists_CemsCheckCode",
                table: "CemsCheckLists",
                column: "CemsCheckCode");

            migrationBuilder.CreateIndex(
                name: "IX_CemsCheckLists_ChildrenCode",
                table: "CemsCheckLists",
                column: "ChildrenCode");

            migrationBuilder.CreateIndex(
                name: "IX_CemsCheckLists_ParentCode",
                table: "CemsCheckLists",
                column: "ParentCode");

            migrationBuilder.CreateIndex(
                name: "IX_CemsChecks_ChildrenCode",
                table: "CemsChecks",
                column: "ChildrenCode");

            migrationBuilder.CreateIndex(
                name: "IX_CemsChecks_ParentCode",
                table: "CemsChecks",
                column: "ParentCode");

            migrationBuilder.CreateIndex(
                name: "IX_CemsCheckTemps_ParentCode",
                table: "CemsCheckTemps",
                column: "ParentCode");

            migrationBuilder.CreateIndex(
                name: "IX_CemsFactories_ParentCode",
                table: "CemsFactories",
                column: "ParentCode");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CemsCheckLists");

            migrationBuilder.DropTable(
                name: "CemsChecks");

            migrationBuilder.DropTable(
                name: "CemsCheckTemps");

            migrationBuilder.DropTable(
                name: "CemsFactories");
        }
    }
}
