using RolePath.Domain.Enums;

namespace RolePath.Domain.Entities;

public class Interview
{
    public Guid Id { get; set; }
    
    public Guid JobApplicationId { get; set; }

    public JobApplication JobApplication { get; set; } = null!;
    
    public InterviewType InterviewType { get; set; }
    
    public DateTime ScheduledStartUtc { get; set; }
    
    public int? DurationMinutes { get; set; }
    
    public string? Interviewer { get; set; }
    
    public string? LocationOrMeetingUrl { get; set; }
    
    public InterviewStatus Status { get; set; }
    
    public string? Notes { get; set; }
    
    public DateTime CreatedAtUtc { get; set; }
    
    public DateTime UpdatedAtUtc { get; set; }
}