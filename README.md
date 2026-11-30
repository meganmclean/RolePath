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

API User ID: 441f4b55-ceea-446f-ab2c-5c3ff0e467a5

With the archive and restore service methods, endpoints and integration tests completed, we're ready to move on to **Milestone 2.6 — Job Application Blazor UI**.

Before starting, I'd commit the archive/restore work separately from Milestone 2.5.

## **Milestone 2.6 — Job Application UI**

The goal is to let authenticated users manage their job applications through Blazor, using the existing REST API.

Here's the implementation sequence I'd recommend:

**2.6.1 — Typed API client**

Implement `IJobApplicationApiClient` and `JobApplicationApiClient`, following the established Company API client pattern. Support CRUD, pagination, archive and restore, including Problem Details handling.

**2.6.2 — Application list**

Build a MudBlazor application list with search, filtering, sorting, server-side pagination, navigation and loading/empty/error states.

**2.6.3 — Create and edit forms**

Build a reusable form with FluentValidation feedback, company selection, employment details, optional salary information and unsaved-change handling.

**2.6.4 — Application details**

Display application information and provide edit, delete, archive and restore actions. Handle concurrency conflicts appropriately.

**2.6.5 — Focused component tests**

Add a small number of bUnit tests for important UI behaviour, particularly validation feedback, error handling and destructive-action confirmation.

### **What we're not implementing yet**

Status transitions, recruitment history timelines, interviews and the Kanban board belong to later milestones. The UI can display the current application status but shouldn't offer status changes yet.

Great. That means **Milestone 2.6 is functionally complete**, with only the bUnit tests remaining.

Given the integration tests we've already written, I'd keep the component testing focused on UI behaviour rather than repeating service or API tests.

### **2.6.5 — Recommended bUnit tests**

| Priority | Test                                            | Purpose                                                                                    |
| -------- | ----------------------------------------------- | ------------------------------------------------------------------------------------------ |
| 1        | `Cancel_WithUnsavedChanges_ShowsConfirmation`   | Verifies that cancelling an edited form prompts the user before discarding changes         |
| 2        | `Submit_WithValidationErrors_DisplaysErrors`    | Verifies that invalid form input produces visible validation feedback                      |
| 3        | `Save_WhenConcurrencyConflict_PreservesForm`    | Verifies that a `409 Conflict` displays an appropriate error without discarding user input |
| 4        | `Delete_WhenCancelled_DoesNotDeleteApplication` | Verifies that cancelling a deletion leaves the application untouched                       |

1. Opening the form and immediately cancelling closes it without prompting.
2. Modifying a field and cancelling displays the confirmation.
3. Choosing **Keep editing** preserves the form and its changes.
4. Choosing **Discard changes** closes the form.

### Details View Tests

#### Job Application Details Tests

`WhenApplicationLoads_DisplaysDetails`
`WhenEditClicked_OpensDialogWithApplication`
`WhenDeleteSucceeds_NavigatesToApplications`
`WhenArchiveSucceeds_UpdatesApplicationState`
`WhenRestoreSucceeds_UpdatesApplicationState`
`WhenApplicationNotFound_DisplaysNotFound`
`WhenLoadingFails_DisplaysErrorAndAllowsRetry`

#### Company Details Tests

`WhenCompanyLoads_DisplaysDetails`
`WhenEditClicked_OpensDialogWithCompany`
`WhenDeleteSucceeds_NavigatesToCompanies`
`WhenViewApplicationsClicked_NavigatesWithCompanyId`
`WhenCompanyNotFound_DisplaysNotFound`
`WhenLoadingFails_DisplaysErrorAndAllowsRetry`