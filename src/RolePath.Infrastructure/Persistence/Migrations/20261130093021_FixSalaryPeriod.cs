using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RolePath.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261130093021_FixSalaryPeriod : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "SalaryPeriod",
            table: "JobApplications",
            type: "TEXT",
            maxLength: 20,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "TEXT",
            oldMaxLength: 20);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "SalaryPeriod",
            table: "JobApplications",
            type: "TEXT",
            maxLength: 20,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "TEXT",
            oldMaxLength: 20,
            oldNullable: true);
    }
}
