using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Persistence.Configurations;

public class ApplicationStatusHistoryConfiguration : IEntityTypeConfiguration<ApplicationStatusHistory>
{
    public void Configure(EntityTypeBuilder<ApplicationStatusHistory> builder)
    {
        builder.ToTable("ApplicationStatusHistories");

        builder.HasKey(history => history.Id);

        builder.Property(history => history.JobApplicationId)
            .IsRequired();

        builder.Property(history => history.FromStatus)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(history => history.ToStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(history => history.ChangedAtUtc)
            .IsRequired();

        builder.Property(history => history.Note)
            .HasMaxLength(1000);

        builder.HasOne(history => history.JobApplication)
            .WithMany(application => application.StatusHistory)
            .HasForeignKey(history => history.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasIndex(history => new { history.JobApplicationId, history.ChangedAtUtc });
    }
}