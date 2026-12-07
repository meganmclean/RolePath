using RolePath.Application.Companies.Queries;

namespace RolePath.Component.Tests.TestData;

internal static class CompanyQueries
{
    public static CompanyQuery Default(string? search = null) => new(search);
}