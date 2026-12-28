using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waffar.Migrations;

/// <inheritdoc />
public partial class _20261228001623_AddDeliveryMethodToOrders : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DeliveryMethod",
            table: "Orders",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DeliveryMethod",
            table: "Orders");
    }
}
