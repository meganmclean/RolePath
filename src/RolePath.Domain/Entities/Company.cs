namespace RolePath.Domain.Entities;

public class Company
{
    public Guid Id { get; set; }

    public required string UserId { get; set; }

    public required string Name { get; set; }

    public required string NormalisedName { get; set; }

    public string? WebsiteUrl { get; set; }

    public string? Location { get; set; }

    public string? Notes { get; set; }

    public ICollection<JobApplication> JobApplications { get; set; } = new List<JobApplication>();

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}