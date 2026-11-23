using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Commands;

public record ChangeJobApplicationStatusCommand(ApplicationStatus Status, Guid Version, string? Note);