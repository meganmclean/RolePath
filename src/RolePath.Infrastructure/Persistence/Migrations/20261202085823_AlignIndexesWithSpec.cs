using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RolePath.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261202085823_AlignIndexesWithSpec : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_JobApplications_CompanyId_UpdatedAtUtc",
            table: "JobApplications");

        migrationBuilder.DropIndex(
            name: "IX_Interviews_JobApplicationId",
            table: "Interviews");

        migrationBuilder.DropIndex(
            name: "IX_Interviews_ScheduledStartUtc",
            table: "Interviews");

        migrationBuilder.DropIndex(
            name: "IX_FollowUps_JobApplicationId",
            table: "FollowUps");

        migrationBuilder.DropIndex(
            name: "IX_ApplicationStatusHistories_JobApplicationId",
            table: "ApplicationStatusHistories");

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_CompanyId",
            table: "JobApplications",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_UserId_CompanyId",
            table: "JobApplications",
            columns: new[] { "UserId", "CompanyId" });

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_UserId_IsArchived",
            table: "JobApplications",
            columns: new[] { "UserId", "IsArchived" });

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_UserId_UpdatedAtUtc",
            table: "JobApplications",
            columns: new[] { "UserId", "UpdatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_Interviews_JobApplicationId_ScheduledStartUtc",
            table: "Interviews",
            columns: new[] { "JobApplicationId", "ScheduledStartUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_FollowUps_JobApplicationId_DueOn",
            table: "FollowUps",
            columns: new[] { "JobApplicationId", "DueOn" });

        migrationBuilder.CreateIndex(
            name: "IX_ApplicationStatusHistories_JobApplicationId_ChangedAtUtc",
            table: "ApplicationStatusHistories",
            columns: new[] { "JobApplicationId", "ChangedAtUtc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_JobApplications_CompanyId",
            table: "JobApplications");

        migrationBuilder.DropIndex(
            name: "IX_JobApplications_UserId_CompanyId",
            table: "JobApplications");

        migrationBuilder.DropIndex(
            name: "IX_JobApplications_UserId_IsArchived",
            table: "JobApplications");

        migrationBuilder.DropIndex(
            name: "IX_JobApplications_UserId_UpdatedAtUtc",
            table: "JobApplications");

        migrationBuilder.DropIndex(
            name: "IX_Interviews_JobApplicationId_ScheduledStartUtc",
            table: "Interviews");

        migrationBuilder.DropIndex(
            name: "IX_FollowUps_JobApplicationId_DueOn",
            table: "FollowUps");

        migrationBuilder.DropIndex(
            name: "IX_ApplicationStatusHistories_JobApplicationId_ChangedAtUtc",
            table: "ApplicationStatusHistories");

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_CompanyId_UpdatedAtUtc",
            table: "JobApplications",
            columns: new[] { "CompanyId", "UpdatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_Interviews_JobApplicationId",
            table: "Interviews",
            column: "JobApplicationId");

        migrationBuilder.CreateIndex(
            name: "IX_Interviews_ScheduledStartUtc",
            table: "Interviews",
            column: "ScheduledStartUtc");

        migrationBuilder.CreateIndex(
            name: "IX_FollowUps_JobApplicationId",
            table: "FollowUps",
            column: "JobApplicationId");

        migrationBuilder.CreateIndex(
            name: "IX_ApplicationStatusHistories_JobApplicationId",
            table: "ApplicationStatusHistories",
            column: "JobApplicationId");
    }
}
