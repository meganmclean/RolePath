# RolePath

A job application tracker for managing opportunities, recruitment stages, interviews and follow-ups.

## Migrations

Run from solution root:

```bash
dotnet ef migrations add InitialCreate --project src/RolePath.Infrastructure --startup-project src/RolePath.Api --context ApplicationDbContext --output-dir Persistence/Migrations
```

RolePath.Api is the designated application for database migration management for now.

```bash
dotnet ef database update --project src/RolePath.Infrastructure --startup-project src/RolePath.Api
```

## Known Limitations

- Account deletion isn't available in v1, because removing a user's business data must go through the API (§3.4).

```bash
claude --resume d69c9c0f-b0c2-47a3-b8d9-278b61c2ff6a
```


AddEditInterviewDetails

InterviewType - MudSelect
ScheduledDateUtc - MudDatePicker
ScheduledDateUtc - MudTimeTicker
DurationMinutes - MudNumericField
Interviewer - MudTextField
LocationOrMeetingUrl - MudTextField
InterviewStatus - MudSelect
Notes - MudTextField