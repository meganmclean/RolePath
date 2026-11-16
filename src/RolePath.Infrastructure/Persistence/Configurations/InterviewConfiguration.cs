using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RolePath.Domain.Entities;

namespace RolePath.Infrastructure.Persistence.Configurations;

public class InterviewConfiguration : IEntityTypeConfiguration<Interview>
{
    public void Configure(EntityTypeBuilder<Interview> builder)
    {
        builder.ToTable("Interviews", table =>
        {
            table.HasCheckConstraint(
                "CK_Interviews_DurationMinutes",
                "DurationMinutes BETWEEN 1 AND 480");
        });
        
        builder.HasKey(interview => interview.Id);

        builder.Property(interview => interview.InterviewType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(interview => interview.ScheduledStartUtc)
            .IsRequired();

        builder.Property(interview => interview.DurationMinutes)
            .IsRequired(false);
        
        builder.Property(interview => interview.Interviewer)
            .HasMaxLength(200);
        
        builder.Property(interview => interview.LocationOrMeetingUrl)
            .HasMaxLength(2048);

        builder.Property(interview => interview.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(interview => interview.Notes)
            .HasMaxLength(5000);
        
        builder.Property(interview => interview.CreatedAtUtc)
            .IsRequired();
        
        builder.Property(interview => interview.UpdatedAtUtc)
            .IsRequired();
        
        builder.HasOne(interview => interview.JobApplication)
            .WithMany(application => application.Interviews)
            .HasForeignKey(interview => interview.JobApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Support for querying scheduled interviews
        builder.HasIndex(interview => interview.ScheduledStartUtc);
    }
}