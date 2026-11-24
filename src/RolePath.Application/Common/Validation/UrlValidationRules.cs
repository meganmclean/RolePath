namespace RolePath.Application.Common.Validation;

internal static class UrlValidationRules
{
    public static bool BeAnAbsoluteHttpOrHttpsUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp
                   || uri.Scheme == Uri.UriSchemeHttps);
    }
}