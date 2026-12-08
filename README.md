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

## Unit Tests

`JobApplicationDateRules`.`RequiresAppliedOn` - a [Theory] over the statuses, true for Applied through Rejected and false for Interested and Withdrawn.

**2.6.5 — Focused component tests**

Add a small number of bUnit tests for important UI behaviour, particularly validation feedback, error handling and destructive-action confirmation.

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