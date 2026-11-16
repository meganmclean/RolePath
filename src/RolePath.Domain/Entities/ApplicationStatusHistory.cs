using RolePath.Domain.Enums;

namespace RolePath.Domain.Entities;

public class ApplicationStatusHistory
{
    public Guid Id { get; set; }

    public Guid JobApplicationId { get; set; }

    public JobApplication JobApplication { get; set; } = null!;
    
    public ApplicationStatus? FromStatus { get; set; }
    
    public ApplicationStatus ToStatus { get; set; }
    
    public DateTime ChangedAtUtc { get; set; }
    
    public string? Note { get; set; }
}