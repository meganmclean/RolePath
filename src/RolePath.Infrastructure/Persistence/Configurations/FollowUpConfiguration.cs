using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Persistence.Configurations;

public class FollowUpConfiguration : IEntityTypeConfiguration<FollowUp>
{
    public void Configure(EntityTypeBuilder<FollowUp> builder)
    {
        builder.ToTable("FollowUps");

        builder.HasKey(followUp => followUp.Id);

        builder.Property(followUp => followUp.Title)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(followUp => followUp.Description)
            .HasMaxLength(2000);

        builder.Property(followUp => followUp.DueOn)
            .IsRequired();

        builder.Property(followUp => followUp.CompletedAtUtc)
            .IsRequired(false);

        builder.Property(followUp => followUp.CreatedAtUtc)
            .IsRequired();

        builder.Property(followUp => followUp.UpdatedAtUtc)
            .IsRequired();

        builder.HasOne(followUp => followUp.JobApplication)
            .WithMany(jobApplication => jobApplication.FollowUps)
            .HasForeignKey(followUp => followUp.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasIndex(followUp => new { followUp.JobApplicationId, followUp.DueOn });
    }
}