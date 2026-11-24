using System.Net.Http.Headers;

namespace RolePath.Api.Tests.Infrastructure;

public static class AuthenticatedTestClient
{
    public static HttpClient Create(RolePathApiFactory factory, string userId)
    {
        var client = factory.CreateClient();

        var token = TestTokenGenerator.Generate(factory.CreateSigningCredentials(), userId);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }
}