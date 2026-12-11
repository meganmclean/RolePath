using RolePath.Domain.Enums;

namespace RolePath.Application.JobApplications.Commands;

public record ChangeJobApplicationStatusCommand(
    ApplicationStatus Status,
    DateOnly? AppliedOn,
    Guid Version,
    string? Note);