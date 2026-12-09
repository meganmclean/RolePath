# RolePath — Working Notes and Handover

**Written:** 8 Dec 2026, at the end of Milestone 2 (`main` @ `5339c01`, PR #25). **Updated:** 9 Dec 2026 (`main` @ `80ca285`, PR #26; 3.1 decisions D1–D3).
**Purpose:** decisions and working agreements from chat that aren't recorded elsewhere. Read with the roadmap and the two review docs.

---

## 1. Where things are

| Doc | Use it for |
|---|---|
| `RolePath-specification.md` | Requirements (the source of truth for behaviour). |
| `claude/RolePath-roadmap.md` | Plan of record: audit findings (A/B), spec gap decisions (G1–G30), step-by-step roadmap with status. |
| `claude/RolePath-error-handling-review.md` | Exception hierarchy, error codes, Web error mapping (complete). |
| `claude/RolePath-test-infrastructure-review.md` | Test helpers; **Part 5 lists the conventions every new test follows.** |
| GitHub `meganmclean/rolepath` | The code. Reviews fetch the PR and compare it with `main`. The `docs/` copies in the repo can lag behind the project docs; the project docs are the plan of record. |

## 2. Current state

- **Milestone 2 complete** (2.7–2.10, plus 2.9a error handling and 2.9b test infrastructure). The 2.10 carry-over (details page archive/restore tests, duplicate load test) merged in PR #26.
- **Next step:** 3.1 user time zone and clock, as two PRs (3.1a zone captured and carried, 3.1b zone used). `AppliedOn ≤ today` still uses `DateTime.Today` in `JobApplicationDetailsCommandValidator`.

## 3. Decisions made in chat

- **UI text is sentence case** ("Add company", "Work arrangement"). Partly applied: three job application dialog labels changed in PR #25; dialog titles and buttons ("Add Job Application", "Add Company", "Save changes") are still Title Case. Finish as its own commit and update the tests that assert on that text.
- **Test-only JSON options mirror the API** (`TestJsonOptions` in `Tests.Shared`, `allowIntegerValues: false`). The API's `ConfigureHttpJsonOptions` has a comment pointing to it; change both together.
- **Unit wire-format tests** in `JobApplicationApiClientTests` use literal JSON (`HttpResponses.RawJson`) on purpose. Don't convert them to `Json<T>`.
- **Test renames** (`Subject_Condition_Result`, no "Should") apply going forward; rename an existing class when editing it substantially. Validator results are `Passes`/`Fails`; boundary theories with `expectedValid` are named for the limit (`JobUrl_AtMaximumLength_PassesUpTo2048`).

### 3.1 time zone decisions (9 Dec 2026)

- **D1 — Web has its own `IUserClock`.** The job application validators run in Web too (`AddEditJobApplicationDialog`), so both hosts need a clock. Web: a scoped `UserTimeZoneState`, filled by a `CircuitHandler` (`OnCircuitOpenedAsync`) from `AuthenticationStateProvider`; `CircuitUserClock` reads it and uses the fallback until it's set. API: `HttpUserClock` reads the `zoneinfo` claim from `HttpContext.User`. `IHttpContextAccessor` isn't used in Web because it isn't valid in interactive circuits (§3.5). The same Web zone state will serve display formatting in 3.10 and 5.7.
- **D2 — Configured fallback zone.** `UserClock:DefaultTimeZoneId`, checked with `ValidateOnStart` (appsettings: `Australia/Perth`). Bad *configuration* fails fast at startup; bad *user data* (missing, stale or unknown zone ids) falls back silently and never throws.
- **D3 — IANA ids only** (`Australia/Perth`), for the stored `TimeZoneId`, the cookie claim and the token claim. The Account page converts Windows ids from `GetSystemTimeZones()` with `TryConvertWindowsIdToIanaId`.

## 4. Test lessons not in Part 5

- **Prove a test can fail.** Temporarily break the behaviour (remove a rule, change a base class) and check the test goes red. Several M2 tests passed for the wrong reason.
- **Before asserting absence, assert presence.** `NotContain`/`BeEmpty`/`BeNull` also pass when the thing was never there, so first assert the starting state (e.g. the "Archived" chip is shown before restoring).
- **Read the failure message.** `ContainSingle(predicate)` prints the collection it searched; check what was actually there (e.g. a snackbar with a different message) before concluding nothing was.
- **Arrange and assert the same failure.** `HttpRequestException` → `ApiErrorMessages.ConnectionFailed`; an `ApiException` 500 without a trace id → the component's own failure message.
- **Assert the problem `code`, not just the status**, when two failures share a status (`company_not_found` vs `job_application_not_found`).
- **Don't seed states the system can't produce** (e.g. a user's application pointing at another user's company).
- **Builders set timestamps to `UtcNow`.** When asserting a timestamp changed, set a past value before seeding and compare with that, not with a `now` captured in the test.
- **`ValidCreate()`/`ValidUpdate()` with no arguments are validator-only** (random `CompanyId`/`Version`). Elsewhere use `ValidCreate(company.Id)` / `UpdateFor(entity)`.
- **Use builder parameters, not `with`, for values the builder exposes** (`JobApplicationResponses.Create(isArchived: true)`), and pass values the test depends on even when they match the default (`CompanyResponses.Create(name: "Lego")`).
- **Requests:** item routes are `{route}/{id}`; a wrong method or path gives 405, not 404.
- **bUnit / MudBlazor:**
  - Copy the component's `T` exactly from the markup for `Field<TComponent, TValue>` (`decimal?` ≠ `decimal`; enums here aren't nullable).
  - `GetState(x => x.…)` only works for `[Parameter]` properties (`Value`, `Label`); read component-set state from `Instance` (`ValidationErrors`, `Text`).
  - Form dialog save buttons are disabled until something changes, so a test must edit a field first, or a "nothing was sent" test passes trivially.
  - A click whose handler awaits a message box must not be awaited until the message box is answered.
  - Stub `CompanyApiClient.GetAllAsync` in job application dialog tests (`StubCompanies`).
  - **Menus:** render `MudPopoverProvider` before the page; menu items appear in the provider, not the page (`.mud-menu-item`). `JobApplicationDetailsTests.ChooseActionAsync` is the pattern; extract it to `Infrastructure/` when a third class needs it (3.9's status menu is the second).
  - **Snackbars:** assert on `context.Services.GetRequiredService<ISnackbar>().ShownSnackbars` (`Message` and `Severity`); no `MudSnackbarProvider` needed.

## 5. Workflow

- One branch per roadmap step, created from the latest `main`. PRs are squash-merged, so never reuse a merged branch (its old commits reappear in the next PR).
- Run `git status` before pushing: untracked files (a new `.csproj`, a moved file) broke clean builds twice.
- Mention production changes, and unrelated tidy-ups, in the PR description when they ride along in a test PR.
- After each merged step, update the roadmap status.
