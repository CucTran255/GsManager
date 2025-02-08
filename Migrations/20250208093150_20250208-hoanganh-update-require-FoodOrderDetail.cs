using Microsoft.EntityFrameworkCore.Migrations;

namespace GsManager.Migrations
{
    public partial class _20250208hoanganhupdaterequireFoodOrderDetail : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FoodOrderDetails_FoodOrders_OrderCode",
                table: "FoodOrderDetails");

            migrationBuilder.AlterColumn<string>(
                name: "OrderCode",
                table: "FoodOrderDetails",
                type: "nvarchar(18)",
                maxLength: 18,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(18)",
                oldMaxLength: 18,
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_FoodOrderDetails_FoodOrders_OrderCode",
                table: "FoodOrderDetails",
                column: "OrderCode",
                principalTable: "FoodOrders",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FoodOrderDetails_FoodOrders_OrderCode",
                table: "FoodOrderDetails");

            migrationBuilder.AlterColumn<string>(
                name: "OrderCode",
                table: "FoodOrderDetails",
                type: "nvarchar(18)",
                maxLength: 18,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(18)",
                oldMaxLength: 18);

            migrationBuilder.AddForeignKey(
                name: "FK_FoodOrderDetails_FoodOrders_OrderCode",
                table: "FoodOrderDetails",
                column: "OrderCode",
                principalTable: "FoodOrders",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
