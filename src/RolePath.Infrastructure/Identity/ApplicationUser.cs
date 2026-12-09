using Microsoft.AspNetCore.Identity;

namespace RolePath.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }

    public string? TimeZone { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}