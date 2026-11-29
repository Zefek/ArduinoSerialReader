using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TemperatureSensorArduinoReader.Migrations;

/// <inheritdoc />
public partial class _20261129210323_Room_Resend : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "Resend",
            table: "Rooms",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "ResendChannel",
            table: "Rooms",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ResendSensorId",
            table: "Rooms",
            type: "integer",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Resend",
            table: "Rooms");

        migrationBuilder.DropColumn(
            name: "ResendChannel",
            table: "Rooms");

        migrationBuilder.DropColumn(
            name: "ResendSensorId",
            table: "Rooms");
    }
}
