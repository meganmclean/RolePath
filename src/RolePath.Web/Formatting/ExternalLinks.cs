using System.Diagnostics.CodeAnalysis;

namespace RolePath.Web.Formatting;

public static class ExternalLinks
{
    public static bool IsHttpUrl([NotNullWhen(true)] string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && uri.Scheme is "http" or "https";
    }
}