using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RolePath.Domain.Entities;
using RolePath.Infrastructure.Identity;

namespace RolePath.Infrastructure.Persistence.Configurations;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");
        
        builder.HasKey(companies => companies.Id);
        
        builder.Property(company => company.UserId)
            .IsRequired();

        builder.Property(company => company.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(company => company.NormalisedName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(company => company.WebsiteUrl)
            .HasMaxLength(2048);

        builder.Property(company => company.Location)
            .HasMaxLength(200);
        
        builder.Property(company => company.Notes)
            .HasMaxLength(2000);

        builder.Property(company => company.CreatedAtUtc)
            .IsRequired();
        
        builder.Property(company => company.UpdatedAtUtc)
            .IsRequired();
        
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(company => company.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasIndex(company => new
        {
            company.UserId,
            company.NormalisedName
        })
        .IsUnique();
    }
}