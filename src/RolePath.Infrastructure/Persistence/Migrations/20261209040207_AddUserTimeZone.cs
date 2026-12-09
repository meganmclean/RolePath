using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RolePath.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209040207_AddUserTimeZone : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TimeZoneId",
            table: "AspNetUsers",
            type: "TEXT",
            maxLength: 100,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TimeZoneId",
            table: "AspNetUsers");
    }
}
