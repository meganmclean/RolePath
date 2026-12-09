using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RolePath.Application.Common.Time;
using RolePath.Infrastructure.Identity;

namespace RolePath.Web.Authentication;

public class RolePathUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IdentityOptions _options;
    
    public RolePathUserClaimsPrincipalFactory(UserManager<ApplicationUser> userManager, IOptions<IdentityOptions> options) : base(userManager, options)
    {
        _userManager = userManager;
        _options = options.Value;
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        if(UserTimeZones.TryResolve(user.TimeZoneId, out var zone))
            identity.AddClaim(new Claim(UserTimeZones.ClaimType, zone.Id));
        
        return identity;
    }
}