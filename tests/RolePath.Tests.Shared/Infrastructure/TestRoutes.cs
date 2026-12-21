namespace RolePath.Tests.Shared.Infrastructure;

public static class TestRoutes
{
    public const string Companies = "/api/v1/companies";
    public const string JobApplications = "/api/v1/applications";
    public const string OutstandingFollowUps = "/api/v1/follow-ups/outstanding";

    public static string Interviews(Guid applicationId) => $"{JobApplications}/{applicationId}/interviews";
    public static string FollowUps(Guid applicationId) => $"{JobApplications}/{applicationId}/follow-ups";
}