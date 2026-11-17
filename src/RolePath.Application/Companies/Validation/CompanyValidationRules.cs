using FluentValidation;

namespace RolePath.Application.Companies.Validation;

internal static class CompanyValidationRules
{
   public static bool BeAnAbsoluteHttpOrHttpsUrl(string? url)
   {
      return Uri.TryCreate(url, UriKind.Absolute, out var uri)
             && (uri.Scheme == Uri.UriSchemeHttp
                 || uri.Scheme == Uri.UriSchemeHttps);
   }
}