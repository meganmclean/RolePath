namespace RolePath.Web.Routing;

public static class AppRoutes
{
    public const string Dashboard = "/dashboard";
    
    public const string Companies = "/companies";
    public const string CompanyDetails = "/companies/{id:guid}";
    
    public const string Applications = "/applications";
    public const string ApplicationDetails = "/applications/{id:guid}";

    public static string Company(Guid id) => $"{Companies}/{id}";
    
    public static string Application(Guid id) => $"{Applications}/{id}";
    public static string ApplicationsForCompany(Guid companyId) => $"{Applications}?companyId={companyId}";
    public static string ChangeApplicationStatus(Guid applicationId) => $"{Applications}/{applicationId}/status";
    public static string GetApplicationStatusHistory(Guid applicationId) => $"{Applications}/{applicationId}/history";
    public static string ArchiveApplication(Guid applicationId) => $"{Applications}/{applicationId}/archive";
    public static string RestoreApplication(Guid applicationId) => $"{Applications}/{applicationId}/restore";
}