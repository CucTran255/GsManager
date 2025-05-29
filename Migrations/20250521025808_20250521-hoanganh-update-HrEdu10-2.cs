using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20250521hoanganhupdateHrEdu102 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EXDEPT_ID",
                table: "HrEdu10s");

            migrationBuilder.DropColumn(
                name: "Flag",
                table: "HrEdu10s");

            migrationBuilder.DropColumn(
                name: "EXDEPT_ID",
                table: "HrEdu10Details");

            migrationBuilder.AlterColumn<string>(
                name: "Subject",
                table: "HrEdu10s",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NameVi",
                table: "HrEdu10Details",
                type: "nvarchar(max)",
                maxLength: 4024,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1024)",
                oldMaxLength: 1024,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NameTw",
                table: "HrEdu10Details",
                type: "nvarchar(2500)",
                maxLength: 2500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Subject",
                table: "HrEdu10s",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EXDEPT_ID",
                table: "HrEdu10s",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Flag",
                table: "HrEdu10s",
                type: "nvarchar(1)",
                maxLength: 1,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NameVi",
                table: "HrEdu10Details",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldMaxLength: 4024,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NameTw",
                table: "HrEdu10Details",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2500)",
                oldMaxLength: 2500,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EXDEPT_ID",
                table: "HrEdu10Details",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);
        }
    }
}
