namespace RolePath.Web.Routing;

public static class AppRoutes
{
    public const string Dashboard = "/dashboard";

    public const string Companies = "/companies";
    public const string CompanyDetails = "/companies/{id:guid}";

    public const string Applications = "/applications";
    public const string ApplicationDetails = "/applications/{id:guid}";
    public const string ApplicationsBoard = "/applications/board";

    public const string FollowUps = "/follow-ups";

    public static string Company(Guid id) => $"{Companies}/{id}";

    public static string Application(Guid id) => $"{Applications}/{id}";
    public static string ApplicationsForCompany(Guid companyId) => $"{Applications}?companyId={companyId}";
}