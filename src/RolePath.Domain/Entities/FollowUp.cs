namespace RolePath.Domain.Entities;

public class FollowUp
{
    public Guid Id { get; set; }
    
    public Guid JobApplicationId { get; set; }

    public JobApplication JobApplication { get; set; } = null!;
    
    public string Title { get; set; }
    
    public string? Description { get; set; }
    
    public DateOnly DueOn { get; set; }
    
    public DateTime? CompletedAtUtc { get; set; }
    
    public DateTime CreatedAtUtc { get; set; }
    
    public DateTime UpdatedAtUtc { get; set; }
}