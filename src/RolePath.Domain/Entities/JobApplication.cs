using RolePath.Domain.Enums;

namespace RolePath.Domain.Entities;

public class JobApplication
{
    public Guid Id { get; set; }

    public string UserId { get; set; }

    public Guid CompanyId { get; set; }

    public Company Company { get; set; } = null!;
    
    public string JobTitle { get; set; }

    public string? JobUrl { get; set; }

    public string? Location { get; set; }

    public WorkArrangement WorkArrangement { get; set; }

    public EmploymentType EmploymentType { get; set; }

    public ApplicationStatus ApplicationStatus { get; set; }

    public DateOnly? AppliedOn { get; set; }

    public decimal? SalaryMin { get; set; }
    
    public decimal? SalaryMax { get; set; }
    
    public string? SalaryCurrency { get; set; }
    
    public SalaryPeriod SalaryPeriod { get; set; }
    
    public string? Notes { get; set; }
    
    public bool IsArchived { get; set; }
    
    public DateTime CreatedAtUtc { get; set; }
    
    public DateTime UpdatedAtUtc { get; set; }
    
    public Guid Version { get; set; }

    public ICollection<ApplicationStatusHistory> StatusHistory { get; set; } = new List<ApplicationStatusHistory>();
    public ICollection<Interview> Interviews { get; set; } = new List<Interview>();
    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();
}