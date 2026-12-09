using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RolePath.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209030008_AddUserTimeZoneId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "TimeZone",
            table: "AspNetUsers",
            newName: "TimeZoneId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "TimeZoneId",
            table: "AspNetUsers",
            newName: "TimeZone");
    }
}
