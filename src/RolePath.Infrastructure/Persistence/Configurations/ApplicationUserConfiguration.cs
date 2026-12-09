using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RolePath.Infrastructure.Identity;

namespace RolePath.Infrastructure.Persistence.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasIndex(user => user.NormalizedEmail)
            .HasDatabaseName("EmailIndex")
            .IsUnique();

        builder.Property(user => user.DisplayName)
            .HasMaxLength(150);

        builder.Property(user => user.TimeZoneId)
            .HasMaxLength(100);
        
        builder.Property(user => user.CreatedAtUtc)
            .IsRequired();
    }
}