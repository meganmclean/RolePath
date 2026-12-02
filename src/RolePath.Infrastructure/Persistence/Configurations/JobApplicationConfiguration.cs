using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RolePath.Domain.Entities;
using RolePath.Domain.Enums;
using RolePath.Infrastructure.Identity;

namespace RolePath.Infrastructure.Persistence.Configurations;

public class JobApplicationConfiguration : IEntityTypeConfiguration<JobApplication>
{
    public void Configure(EntityTypeBuilder<JobApplication> builder)
    {
        builder.ToTable("JobApplications");

        builder.HasKey(application => application.Id);

        builder.Property(application => application.UserId)
            .IsRequired();

        builder.Property(application => application.CompanyId)
            .IsRequired();

        builder.Property(application => application.JobTitle)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(application => application.JobUrl)
            .HasMaxLength(2048);

        builder.Property(application => application.Location)
            .HasMaxLength(200);

        builder.Property(application => application.WorkArrangement)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(WorkArrangement.Unspecified);

        builder.Property(application => application.EmploymentType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(EmploymentType.Unspecified);

        builder.Property(application => application.ApplicationStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(ApplicationStatus.Interested);

        builder.Property(application => application.SalaryMin)
            .HasPrecision(18, 2);

        builder.Property(application => application.SalaryMax)
            .HasPrecision(18, 2);

        builder.Property(application => application.SalaryCurrency)
            .HasMaxLength(3);

        builder.Property(application => application.SalaryPeriod)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(application => application.Notes)
            .HasMaxLength(10000);

        builder.Property(application => application.IsArchived)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(application => application.CreatedAtUtc)
            .IsRequired();

        builder.Property(application => application.UpdatedAtUtc)
            .IsRequired();

        builder.Property(application => application.Version)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(application => application.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(application => application.Company)
            .WithMany(company => company.JobApplications)
            .HasForeignKey(application => application.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Support filtering applications by recruitment status
        builder.HasIndex(application => new { application.UserId, application.ApplicationStatus });

        // Retrieve applications sorted by most recently updated
        builder.HasIndex(application => new { application.UserId, application.UpdatedAtUtc });
        
        builder.HasIndex(application => new { application.UserId, application.IsArchived });
        
        builder.HasIndex(application => new { application.UserId, application.CompanyId });
    }
}