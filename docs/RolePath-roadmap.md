# RolePath — Audit, Spec Gap Check and Roadmap

**Baseline:** spec v1.3 and `main` @ `9ccf0d9` ("Milestone 2.6 – Job Application UI"), reviewed 30 Nov 2026.
**Legend:** 🔴 Essential (bug, spec violation or will hurt a later milestone) · 🟡 Should fix (spec gap, low effort) · ⚪ Optional / nit

---

## Part 1 — Audit of Milestones 1 & 2

### 1.1 Correctness bugs

| # | Sev | Finding | Where | Why it matters |
|---|---|---|---|---|
| A1 | 🔴 | `UpdateJobApplicationCommandValidator` inherits `AbstractValidator<T>` and only checks `Version`, not `JobApplicationDetailsCommandValidator<T>`. **PUT /applications/{id} has no field validation.** SQLite doesn't enforce `HasMaxLength`, so a 50,000-char note, a `SalaryMin > SalaryMax` or `JobUrl = "javascript:…"` will persist. | `Application/JobApplications/Validation/UpdateJobApplicationCommandValidator.cs` | FR-09, SEC-04. Your only unit test for it checks `Version`, so the gap is hidden. |
| A2 | 🔴 | `CompanyService.UpdateAsync` **throws** `CompanyNotFoundException`, but the interface returns `CompanyResponse?`, the endpoint checks `is null`, and two integration tests assert `BeNull()`. Those tests should currently fail. The exception's message also says *"The job application cannot be created…"*, and that text goes back to the client as `detail` on a company update. | `Infrastructure/Services/CompanyService.cs`, `CompanyServiceTests.cs` | You have a broken contract and a misleading error. Pick **one** "not found" convention for all services (see A9). |
| A3 | 🔴 | `IsDuplicateCompanyNameViolation` exists but is never called. Two concurrent creates (a double-click) both pass `EnsureUniqueNameAsync`, the unique index rejects the second, and the caller gets a **500**. | `CompanyService.CreateAsync/UpdateAsync` | You already wrote the guard; it needs wiring around `SaveChangesAsync`. |
| A4 | 🔴 | `JobApplicationService.UpdateAsync` doesn't catch `DbUpdateConcurrencyException`. The manual `Version` comparison only catches *stale reads*. Two writers racing between load and save still produce a 500. | `JobApplicationService.UpdateAsync` | §5.3 rule 7 / §8.5. `ChangeStatusAsync` (Milestone 3) will hit the same issue. |
| A5 | 🔴 | In Web `Program.cs`, `UseExceptionHandler("/Error")` and `UseHsts()` sit inside `if (IsDevelopment())`. The condition is **inverted**: production gets no friendly error page and no HSTS. | `src/RolePath.Web/Program.cs` | SEC-05, SEC-06. |
| A6 | 🔴 | On `JobApplicationDetails`, `ArchiveAsync`/`RestoreAsync` call the API client directly instead of going through `ApiCallRunner`. Any 401, 404 or network error becomes an unhandled exception and **kills the circuit**. | `Pages/JobApplications/JobApplicationDetails.razor.cs` | FR-12. Milestone 3 status actions on this page will copy the pattern. |
| A7 | 🟡 | `JobApplicationQueryValidator` caps `PageNumber` at 50, so a user with more than 1,000 applications at 20 per page can't reach later pages. `PageSize` allows 1–100, but the spec says sizes are **20 and 50**. | `JobApplicationQueryValidator.cs` | FR-04. |
| A8 | 🟡 | `JobApplicationSortBy.Status` exists but silently falls through to `UpdatedAt`. If you implement it, remember that status is stored as a **string**, so `ORDER BY` would sort alphabetically, not in lifecycle order. | `JobApplicationService.ApplySorting` | Either remove the enum value or sort by lifecycle order deliberately. |
| A9 | ⚪ | Mixed "not found" conventions: `Get` returns null, `Delete` returns a bool, `Update`/`Archive` throw. | Both services | **Decided (1 Dec 2026):** queries return null when absent; commands throw domain exceptions, which `GlobalExceptionHandler` translates centrally into Problem Details. Applied in both services; endpoints and tests still to be confirmed. |
| A10 | ⚪ | `Console.WriteLine` validator dump left in API `Program.cs`. Catching `DbUpdateConcurrencyException` in `CreateAsync` has no effect. `ICompanyService` is registered twice (API and Infrastructure). | API `Program.cs`, DI | Housekeeping. |

### 1.2 Architecture and spec-conformance gaps

| # | Sev | Finding | Spec ref |
|---|---|---|---|
| B1 | 🔴 | **Web calls `AddInfrastructure()`**, which registers `CompanyService` and the business `DbContext` path in the Web container. The spec says *"No alternative direct-to-DbContext data path may exist in Web"*. Today a component could `[Inject] ICompanyService` and it would work. | §3.3, §3.4 |
| B2 | 🔴 | **Enums serialise as numbers.** There is no `JsonStringEnumConverter` on the API (`ConfigureHttpJsonOptions`) or on the Web client's JSON options. The spec's contract rule says enums are strings. Fix this before Milestone 3, while only your own client consumes the API. Change both sides together. | §6.1 Contract rules |
| B3 | 🔴 | **UTC isn't preserved.** SQLite returns `DateTime` with `Kind = Unspecified`, so timestamps serialise without a `Z`, and anything that calls `.ToLocalTime()` will be wrong. This is harmless today but **breaks interviews in Milestone 5**. The fix is a model-wide convention (`ConfigureConventions` + a UTC `ValueConverter`), not per-property. | §6.1, §4.6 "display in user's local time" |
| B4 | 🔴 | **"Today" means server local time** (`DateTime.Today` in the validator and service). The spec repeatedly says *the user's* local date. On a UTC server, a Perth user applying at 7 am would get a "future date" error. Resolve together with Gap G1 below, and inject `TimeProvider` so it can be tested. | §4.4, §4.7, §6 FR-08 |
| B5 | 🟡 | Indexes don't match §8.3. You're missing `(UserId, UpdatedAtUtc)`, `(UserId, IsArchived)`, `(UserId, CompanyId)` (you have `(CompanyId, UpdatedAtUtc)` instead), `ApplicationStatusHistory (JobApplicationId, ChangedAtUtc)` and `FollowUp (JobApplicationId, DueOn)`. `Interview` has `ScheduledStartUtc` alone instead of `(JobApplicationId, ScheduledStartUtc)`. One migration fixes all of them. | §8.3 |
| B6 | 🟡 | **FR-02 company search is missing.** `GET /companies` has no `search` parameter and no `OrderBy`, so the result order is non-deterministic. | FR-02, §6.1 |
| B7 | 🟡 | `GlobalExceptionHandler` writes JSON directly instead of using `IProblemDetailsService`, so its responses carry no `traceId`, unlike the framework-generated 500s. That gives you two Problem Details shapes. | SEC-06, §6.1 Error contract |
| B8 | 🟡 | `JwtOptions.LifetimeMinutes` (Web) isn't validated on start. A value of `0` makes every call fail with 401, and `60` breaks the spec's limit of five minutes or less. | §3.5 step 3 |
| B9 | 🟡 | The committed `appsettings.json` has an absolute `D:/dev/...` connection string and `Cache=Shared`. That breaks clone-and-run and makes SQLite multi-process contention worse. Move to a relative path, set a `Default Timeout` (busy timeout) and drop shared cache. | §2 Hosting, M7 exit |
| B10 | 🟡 | The scaffolded **Identity `DeletePersonalData` page** will fail: the `Restrict` FKs from Companies/JobApplications to `AspNetUsers` block the delete, and Web *may not* delete business data itself. Hide the page for v1 or make it a deliberate API use case. | §8.4, §3.4 |
| B11 | ⚪ | Swashbuckle is used. The spec names *ASP.NET Core OpenAPI* (`Microsoft.AspNetCore.OpenApi`, `MapOpenApi`). Endpoints also lack `.WithSummary()` and `.ProducesProblem(401)`. Fine to leave until Milestone 7. | §2, FR-11 |
| B12 | ⚪ | API health uses `MapGet("/health")`. The Web host has no health check. Use `AddHealthChecks`/`MapHealthChecks` on both hosts (Milestone 7). | §2 Hosting |
| B13 | ⚪ | Domain entities have non-nullable `string`s without `required` or initialisers, which causes nullable warnings. `JobApplicationDetails` loads in `OnInitializedAsync`, so it won't reload if only the `Id` route parameter changes; use `OnParametersSetAsync`. | — |

### 1.3 Test gaps (Milestone 2 scope)

- **Component (bUnit):** `AddEditJobApplicationDialogTests` and `DeleteJobApplicationsDialogTests` are empty. `JobApplicationDetails` and `CompanyDetails` have no tests. The priorities are: form validation, *API validation errors mapped to fields without losing input*, the 409 concurrency message, and archive/restore failure (after A6).
- **API (`RolePath.Api.Tests`), per §11.3:**
  - Creating or updating an application with **another user's `companyId`** returns 404 (this is only covered at service level today).
  - Sending `"status"` / `"userId"` in a PUT body is ignored (proves "no status or ownership field via generic update").
  - Invalid PUT input returns a validation problem **and leaves the DB row unchanged**. This would have caught A1.
  - DELETE application returns 204, and 404 cross-user. Restore returns 200.
  - List endpoint pagination and user scoping over HTTP.
- **Unit:** the update validator tests need the full details rule set once A1 is fixed. Shared rules can be covered with one `[Theory]` run against both validators.

### 1.4 Already good (no change needed)

The token service, the `ValidAlgorithms` pin, `MapInboundClaims = false`, the `sub` check in `OnTokenValidated`, per-request bearer headers (no singleton header), `ApiCallRunner`/`ApiResponseHandler` error mapping, the Mapperly ignore lists, `AsNoTracking` projections and the deterministic `ThenBy(Id)` paging tie-breaker are all solid. Leave them alone.

---

## Part 2 — Spec gap check (Milestones 3–7)

Each gap has a **recommended default** so you can decide quickly and move on. Record the decisions in the spec (v1.4) once made.

### Cross-cutting

| # | Gap / ambiguity | Recommended default |
|---|---|---|
| G1 | **How does the API know the user's local date/time zone?** It's needed for `AppliedOn ≤ today`, overdue/due-today, "past 30 days" and interview display. The API doesn't read Identity. | **Revised 2 Dec 2026:** store an IANA `TimeZoneId` on `ApplicationUser` (pre-filled from the browser at registration, editable on the Account page). A custom `IUserClaimsPrincipalFactory` adds it as a `zoneinfo` claim to the Identity cookie; Web uses it for display and copies it into the delegated token; the API reads it through an `IUserClock` (TimeZone + Today) built on `TimeProvider`, falling back to a configured default zone. (Replaces browser detection via JS interop, which isn't available until after first render, so the first API calls of each circuit would use the fallback.) |
| G2 | Service signatures in §7 (`CreateAsync(command, userId)`) omit `applicationId` for interviews/follow-ups, and history has no service method at all. | Treat §7 as indicative. Pass `applicationId` explicitly from the route, and add `GetStatusHistoryAsync`. |
| G3 | Do child changes (interview/follow-up) touch the parent's `UpdatedAtUtc`/`Version`? | **No.** Bumping `Version` would make an open edit form stale for no reason. Keep the aggregates independent. |
| G4 | No concurrency token on `Interview`/`FollowUp`. | Accept last-write-wins for v1 and document it as a known limitation. |
| G5 | What can you do to an **archived** application? (Status change, add an interview, complete a follow-up?) | Allow edits to child records; **reject status changes** with `409 application_archived`, since the board only shows active applications. Exclude archived applications from dashboard figures and outstanding follow-ups. |

### Milestone 3 — Workflow

| # | Gap | Recommended default |
|---|---|---|
| G6 | Where does `AppliedOn` come from when moving Interested → Applied (especially via Kanban)? | Add an optional `AppliedOn` to the status and reopen commands. If the application has no date and the target requires one, return a validation problem on `appliedOn`. The UI prompts with a date picker that defaults to the user's today. |
| G7 | Same-status change: 200 no-op or error? | **200, unchanged**, with no history row and **no version bump**. |
| G8 | Interested → Withdrawn → Reopen: targets are only Applied/Interviewing, but the application was never applied for. | Reopen requires `AppliedOn` if none is stored. Don't allow reopening to Interested (spec is explicit). |
| G9 | Is a note allowed on ordinary status changes? Is the reopen reason stored as the history `Note`? | Optional note (≤1,000 characters) on changes. The reason is required (1–1,000 characters) on reopen and stored as `Note`. |
| G10 | "Consistent tie-breaker when timestamps are equal": `Guid.NewGuid()` ids are random, so ordering by `Id` isn't chronological. | Generate history ids with `Guid.CreateVersion7()` (time-ordered) and order by `ChangedAtUtc`, then `Id`. |
| G11 | Should the client know which transitions are allowed (for menus and drop targets) without duplicating rules? | The server returns `allowedNextStatuses` (and `canReopen`) on the application response, computed from the domain rules. The UI only *displays* it. |
| G12 | Status precedence: what if a request is both stale *and* an invalid transition? | Order: ownership (404) → validation (400) → version (409 `concurrency_conflict`) → archived (409) → transition (409 `invalid_status_transition`). Stale data wins because the client's view is wrong anyway. |

### Milestone 4 — Kanban

| # | Gap | Recommended default |
|---|---|---|
| G13 | There's no board endpoint, the list is paged and `PageSize` maxes at 100. | Add `GET /applications/board`, returning slim cards grouped by status for non-archived applications. Cap terminal columns (e.g. 25 most recently updated) and add a "view all" link to the filtered list. Document it as a deliberate addition to §6.1. |
| G14 | "A relevant date" on cards is undefined. | Interested: created. Applied/Interviewing/Offered: `AppliedOn`. Terminal: last status change (`UpdatedAtUtc` is close enough). |
| G15 | A drop that needs extra input (AppliedOn, reopen reason, confirmation for terminal moves). | Open a dialog. **Cancel = roll back** the optimistic move. Confirm before moving into Accepted/Rejected/Withdrawn. |
| G16 | Order within a column. | `UpdatedAtUtc` descending, with no manual reordering in v1. |

### Milestone 5 — Interviews and follow-ups

| # | Gap | Recommended default |
|---|---|---|
| G17 | "A completed interview cannot be marked Scheduled without an explicit edit" is vague. | Status endpoint matrix: Scheduled → Completed or Cancelled; Cancelled → Scheduled (reschedule); Completed → Scheduled allowed only via the status endpoint (that *is* the explicit action); Completed ↔ Cancelled rejected (409 `invalid_interview_transition`). PUT never changes status. |
| G18 | Can an interview be marked Completed if it's in the future? | Reject it (409) because it's almost certainly a mistake; historical entry still works because past dates are allowed. Optional. |
| G19 | `LocationOrMeetingUrl` can be an address *or* a URL. | Store it as free text. Render it as a link **only** if it parses as absolute http/https (SEC-04). |
| G20 | API date contract for `ScheduledStart`: the client submits a local time. | Web converts local → UTC using the user's zone. The API accepts UTC ISO 8601 only and rejects non-UTC offsets or kinds. Watch out for DST gaps and overlaps (Perth has no DST, but other users might). |
| G21 | `GET /follow-ups/outstanding` shape: one list or groups? Paged? Includes far-future items? | Return three groups (`overdue`, `dueToday`, `upcoming`), each with application id, job title and company name. Not paged. Upcoming limited to the next 14 days. Exclude archived applications (G5). |
| G22 | Should completing an already completed follow-up overwrite `CompletedAtUtc`? | **No.** Idempotent means the original timestamp is kept and the call returns 200. |
| G23 | Should follow-ups on terminal applications count as outstanding? | Yes. Users still send thank-you notes after a rejection. |

### Milestone 6 — Dashboard

| # | Gap | Recommended default |
|---|---|---|
| G24 | "Total active applications": not archived, or not archived *and* non-terminal? | Not archived **and** non-terminal. Label it "In progress". |
| G25 | "Submitted in past 30 days": by `AppliedOn` or by the history entry to Applied? Inclusive? | By `AppliedOn` in `[today−29, today]` in the user's zone (30 days inclusive), excluding archived. |
| G26 | "Upcoming interviews": a count or a list? What window? | Count plus the next 5, `Status = Scheduled` and start ≥ now, next 14 days. |
| G27 | Applications by status: include zero counts? | Yes. Return every status with zero-fill done in memory after a single `GroupBy` query. |

### Milestone 7 — Finalisation

| # | Gap | Recommended default |
|---|---|---|
| G28 | "Sign-out prevents further authorised Web API calls": other open circuits stay authenticated until `IdentityRevalidatingAuthenticationStateProvider` revalidates (default 30 min). | Shorten the revalidation interval and make sure sign-out updates the security stamp. State the bounded window in the README. |
| G29 | Key rotation "with overlapping valid verification keys". | Add a `kid` to tokens. The API accepts a *list* of public keys (`IssuerSigningKeys`). Document the procedure, but don't automate it. |
| G30 | Correlation IDs across Web → API. | `HttpClient` already propagates W3C `traceparent`. Put `traceId` in every Problem Details and show "Reference: …" on Web error UI. |

---

## Part 3 — Granular roadmap

Build order runs top to bottom, and each step leaves the solution green. **Goal**, **Files** (C = create, T = touch) and **Watch out** are listed for each step.

### Milestone 2 close-out (do this first; about 1–2 sessions)

**2.7 Correctness fixes**
- **Goal:** Close A1–A7 and A10 so Milestone 3 builds on a correct base.
- **Files:** T `UpdateJobApplicationCommandValidator`, T `CompanyService`, T `ICompanyService`, T `JobApplicationService.UpdateAsync`, T `JobApplicationQueryValidator`, T Web `Program.cs`, T `JobApplicationDetails.razor.cs`, T API `Program.cs`, T `CompanyServiceTests`.
- **Watch out:** After A1, the update validator inherits the base validator *and* adds the `Version` rule. Check that FluentValidation DI scanning still registers exactly one `IValidator<UpdateJobApplicationCommand>`. Settle the A9 convention before touching A2.

**2.8 Contract and persistence hardening**
- **Goal:** B1–B5 and B8–B9: string enums, UTC round-trip, spec indexes, injectable clock, and Web no longer able to reach business services.
- **Files:** T `Infrastructure/DependencyInjection.cs` (split into identity-only vs business registration), T Web/API `DependencyInjection.cs`, T `ApplicationDbContext` (`ConfigureConventions`), T entity configurations, C new migration, T `ApiClientBase` (shared `JsonSerializerOptions`), T Web `JwtOptions` validation, T `appsettings*.json`.
- **Watch out:** Changing enum serialisation affects *both* directions; run the Web component tests and API tests together. After adding the UTC converter, check that existing rows read back as `Kind.Utc`. Review the generated migration: SQLite index changes are cheap, but EF may rebuild tables for some changes.

**2.9 Company search and sort (FR-02)**
- **Goal:** `GET /companies?search=` with case-insensitive matching on `NormalisedName` and ordering by name.
- **Files:** T `CompanyEndpoints`, T `ICompanyService`/`CompanyService`, T `ICompanyApiClient`/`CompanyApiClient`, T `Companies.razor(.cs)`.
- **Watch out:** Search against `NormalisedName` (already upper-cased) so it uses the index-friendly column, and normalise the search term the same way. Debounce the search box in the UI.

**2.9a Error-handling refactor (added 3 Dec 2026)**
- **Goal:** Fix swallowed errors and poor messages before writing the remaining tests. See `claude/RolePath-error-handling-review.md`, steps EH.1–EH.7.
- **Status:** ✅ Complete (PRs #11–#18, 6 Dec 2026). Also delivered along the way: B6 company search (`CompanyQuery` + validator), B11 `AddOpenApi`, B10 `DeletePersonalData` removed, migrations regenerated with tests (`Migrations_ShouldCreateEveryTableInTheModel`, `…NoPendingModelChanges`), Identity schema version pinned via `AddIdentityStoreOptions`.

**2.9b Test infrastructure refactor (added 6 Dec 2026)**
- **Goal:** Align helpers across the four test projects before the test-heavy milestones. See `claude/RolePath-test-infrastructure-review.md`.
- **Status:** ✅ Complete (PRs #19–#24, 8 Dec 2026). Step 8 (test renames) applied going forward. The review's Part 5 lists the conventions new tests follow.

**2.10 Missing Milestone 2 tests**
- **Status:** ✅ Complete. PR #25 (8 Dec 2026): validator suites (A1 regression theory), API gaps (ownership via company, PUT ignores status/userId, invalid PUT leaves row unchanged, delete/restore, paging and scoping), `AddEditJobApplicationDialog` (8 new tests), generic `Field`/`SetFieldAsync` dialog helpers, `RolePathApiFactory.QueryAsync`. PR #26 (9 Dec 2026) closed the carry-over: `JobApplicationDetailsTests` archive/restore success and failure through `ApiCallRunner` (A6), the duplicate `WhenLoading_…` tests merged, and the class renamed to `Subject_Condition_Result`.
- **Goal:** Close the §1.3 gaps that are still open. Re-checked against `main` on 8 Dec 2026; the details pages and delete dialog are now covered by EH work.
- **Original scope (all delivered):**
  - **Unit (validators):** the details rules are only tested on Create (3 tests), and Update has just the `Version` test, so A1 has no regression test. Test the shared rules fully once, through `CreateJobApplicationCommandValidatorTests` (they live in the shared base validator, so one suite covers the code). For Update, add a small `[Theory]` proving it **inherits** the details rules (e.g. invalid URL, max < min, empty job title), which is the A1 regression test. Rules: company required, job title required/2–150, URL absolute http(s) (reject `javascript:`)/≤2048, location ≤200, enums `IsInEnum`, salary non-negative, max ≥ min, currency and period required with amounts.
  - **API (`JobApplicationEndpointTests`):** update with valid command → 200; create and update with **another user's `companyId`** → 404; PUT body with `status`/`userId` ignored; invalid PUT → 400 **and row unchanged**; delete → 204 and cross-user 404; restore → 200; list paging and user scoping over HTTP. Remove the duplicate page-size test (`GetPaged_WithInvalidPageSize_ReturnsValidationProblem` / `GetPaged_WhenPageSizeIsInvalid_Returns400`).
  - **Component:** `AddEditJobApplicationDialogTests` (2 tests) needs create/edit rendering, client-side validation blocking save, API field errors mapped with input kept, success closes with `Ok`. `JobApplicationDetailsTests`: archive/restore success and failure through `ApiCallRunner` (A6); check whether `WhenLoading_ShowsProgressThenDetails` and `WhenLoading_ShowsDetails` duplicate each other.
- **Watch out:** "Row unchanged" is checked through a fresh scope (`QueryAsync`-style helper if a third use appears). Avoid the `AppliedOn` future-date rule in validator tests until 3.1 replaces `DateTime.Today`, or use a date far in the future. New tests follow the review's Part 5 conventions.

### Milestone 3 — Recruitment workflow

**3.1 User time zone and clock**
- **Goal:** Resolve G1/B4. The user's zone travels as a `zoneinfo` claim from Identity to the delegated token; both hosts derive "today" from `TimeProvider` + that zone through `IUserClock`. Decisions D1–D3 (9 Dec 2026) are in the working notes.
- **Split into two PRs** (each leaves the solution green):
  - **3.1a Zone captured and carried:** shared rule and contract, `ApplicationUser.TimeZoneId` + migration, claims factory, Register/Account fields, token claim.
  - **3.1b Zone used:** API and Web clocks, validator, tests.
- **Files:**
  - Application: C `Common/Time/IUserClock` (`TimeZone`, `Today`), C `Common/Time/UserTimeZones` (pure: `ClaimType = "zoneinfo"`, `ResolveOrDefault(id, fallback)`), T `JobApplicationDetailsCommandValidator<T>` + Create/Update validators (constructor takes `IUserClock`).
  - Infrastructure: T `ApplicationUser` (+ `string? TimeZoneId`), T `ApplicationDbContext.OnModelCreating` (`HasMaxLength(100)`), C migration.
  - Web: C `Authentication/RolePathUserClaimsPrincipalFactory`, T DI (`AddClaimsPrincipalFactory`), T `Register.razor` (hidden field) + `App.razor` (fill-in script), T `Account/Pages/Manage/Index.razor` (zone select), T `IDelegatedTokenService`/`DelegatedTokenService` (`GenerateToken(userId, timeZoneId)`), T `AuthenticatedApiRequestFactory`, C `Time/UserTimeZoneState`, C `Time/CircuitUserClock`, C `Time/UserTimeZoneCircuitHandler` (D1).
  - Api: C `Time/HttpUserClock`, C `Configuration/UserClockOptions` (`DefaultTimeZoneId`, `ValidateOnStart`, D2), T DI (`AddHttpContextAccessor`, `TimeProvider.System`, scoped `IUserClock`).
  - Tests: T `ComponentTestContext` (stub `IUserClock`), T `TestTokenGenerator` (optional `timeZoneId`), T `RolePathApiFactory` (replaceable `TimeProvider`); add `Microsoft.Extensions.TimeProvider.Testing` to Unit and Api tests.
- **Watch out:**
  - **Web needs a clock too:** `AddEditJobApplicationDialog` validates with the same validators, so they can't be constructed in Web without an `IUserClock`. `IHttpContextAccessor` isn't valid in interactive circuits, hence the circuit handler (D1).
  - Use `LessThanOrEqualTo(_ => clock.Today)`, not `LessThanOrEqualTo(clock.Today)`, which captures the date when the validator is built (singleton validators would keep it).
  - Validators are scoped (`AddValidatorsFromAssembly…`); a singleton validator with a scoped clock fails scope validation in Development.
  - Don't use `TimeProvider.GetLocalNow()` (provider's zone, not the user's): convert `GetUtcNow()` with `TimeZoneInfo.ConvertTime`.
  - Store IANA ids only (D3). On Windows `GetSystemTimeZones()` returns Windows ids: check `HasIanaId`, convert with `TryConvertWindowsIdToIanaId`.
  - Inline scripts on the Register page don't run after enhanced navigation; fill `input[data-browser-timezone]` from `App.razor` on load and on `enhancedload`.
  - Never trust the browser value: check it on register, on account save and again in the API; fall back to the default zone, never throw. Fail fast only on bad *configuration* (D2).
  - Use `UserTimeZones.ClaimType` everywhere (cookie, token, API); `MapInboundClaims = false` keeps `zoneinfo` as-is.
  - Known limitations: existing cookies have no claim until the next sign-in (fallback); open circuits keep the old zone after an Account change until reload.
  - **Deferred:** `DateTime.UtcNow` → `TimeProvider` in services goes to 3.5; the two `.ToLocalTime()` calls in `JobApplicationDetails.razor` go to 3.10. Once 3.1 lands, the 2.10 note about avoiding the `AppliedOn` future-date rule in tests no longer applies.
- **Tests:** unit `UserTimeZones` (valid, null, garbage), `HttpUserClock` with `FakeTimeProvider` (23:30 UTC on 8 Dec is 9 Dec in Perth; missing claim → default), the `AppliedOn` rule with a stub clock (today passes, tomorrow fails), token claim present/absent; one API test (Perth claim + Perth's today → 201; no claim with a UTC fallback → 400). Skip unit-testing the claims factory (framework glue); cover it in the smoke test.

**3.2 Domain transition rules**
- **Goal:** A single source of truth for §5.2 in Domain: can-transition, is-terminal, reopen targets, allowed-next-statuses.
- **Files:** C `Domain/Rules/ApplicationStatusTransitions` (static, pure), C `UnitTests/Domain/ApplicationStatusTransitionsTests`.
- **Watch out:** Test all 7×7 pairs with a `[Theory]` + `MemberData` truth table rather than hand-picked cases. Same-status isn't a "transition" (G7). Terminal → anything is false here, because reopen is a separate rule.

**3.3 Commands, responses and validators**
- **Goal:** Finalise `ChangeJobApplicationStatusCommand` (+ optional `AppliedOn`) and `ReopenApplicationCommand` (target, reason, version, optional `AppliedOn`). Add `StatusHistoryEntryResponse`, and add `AllowedNextStatuses`/`CanReopen` to `JobApplicationResponse` (G11).
- **Files:** T both command records, C `ReopenApplicationCommandValidator`, C `ChangeJobApplicationStatusCommandValidator`, C `Responses/StatusHistoryEntryResponse`, T `JobApplicationResponse`, T `JobApplicationMapper`.
- **Watch out:** Mapperly can't project a computed `AllowedNextStatuses` inside `ProjectToResponse` (it's not SQL-translatable). Map it in memory after materialising, or use a separate method. Enum `IsInEnum()` still matters even with string enums.

**3.4 Error semantics**
- **Goal:** Distinct 409 codes (`invalid_status_transition`, `concurrency_conflict`, `application_archived`), with an AppliedOn failure returned as a field-level validation problem.
- **Files:** C `InvalidStatusTransitionException`, C `ApplicationArchivedException`, T `ApiErrorCodes`, T `GlobalExceptionHandler` (move to `IProblemDetailsService`, B7).
- **Watch out:** Never put `exception.Message` from unexpected exceptions in `detail`. Only your own domain exceptions with curated messages belong there.

**3.5 `ChangeStatusAsync`**
- **Goal:** Load the owned application, then check version, archived state, same-status no-op, transition and AppliedOn rule, then update status, `UpdatedAtUtc` and `Version`, and add exactly one history row — **all in one `SaveChangesAsync`**.
- **Files:** T `JobApplicationService`.
- **Watch out:** A single `SaveChangesAsync` is already a transaction, so you don't need an explicit one. Catch `DbUpdateConcurrencyException` (A4). Add the history row through the tracked collection or the DbSet, but not both. Use v7 Guids for history (G10) and one `TimeProvider` timestamp for both `UpdatedAtUtc` and `ChangedAtUtc`. The no-op path must not save.

**3.6 `ReopenAsync`**
- **Goal:** Terminal → Applied or Interviewing, with the reason stored as the history note.
- **Files:** T `JobApplicationService`.
- **Watch out:** Non-terminal input returns 409 `invalid_status_transition`. Handle the G8 AppliedOn requirement. Share private helpers with 3.5 (version check, history append) rather than copy-pasting.

**3.7 History query**
- **Goal:** `GetStatusHistoryAsync(applicationId, userId)` in chronological order.
- **Files:** T `IJobApplicationService` (uncomment and finalise), T `JobApplicationService`.
- **Watch out:** Verify ownership on the *parent*, and return 404 for non-owned. An empty list would leak existence. Project history directly to the response (no `Include`).

**3.8 Endpoints**
- **Goal:** `POST {id}/status`, `POST {id}/reopen`, `GET {id}/history`.
- **Files:** T `JobApplicationEndpoints`.
- **Watch out:** Return types like `Results<Ok<…>, NotFound, ValidationProblem>` (409 comes from the exception handler, so declare it with `.ProducesProblem(409)`). Add a `ValidationFilter<>` per command. These must be **action endpoints**: PUT stays status-free.

**3.9 Web client and reusable status-change UI**
- **Goal:** Client methods, plus a reusable `ChangeStatusDialog`/`ReopenDialog` (AppliedOn prompt, note, reason), used by the details page now and by Kanban in Milestone 4.
- **Files:** T `IJobApplicationApiClient`/`JobApplicationApiClient`, C `Components/JobApplications/ChangeStatusDialog.razor(.cs)`, C `ReopenApplicationDialog.razor(.cs)`, T `JobApplicationDetails.razor(.cs)`.
- **Watch out:** Drive the menu from `AllowedNextStatuses`; don't recompute the rules client-side. After success, replace the whole response so the new `Version` is used next time. On a 409 conflict, show "reload" guidance and offer a reload button. Run everything through `ApiCallRunner`.

**3.10 Status timeline**
- **Goal:** Chronological timeline on the details page, shown in local time.
- **Files:** C `Components/JobApplications/StatusTimeline.razor(.cs)` (MudTimeline), C Web `LocalTimeFormatter` (or a similar helper using the 3.1 zone), T `JobApplicationDetails` (also replace the two `.ToLocalTime()` calls for Created/Last updated, deferred from 3.1).
- **Watch out:** Show a null `FromStatus` as "Created". Refresh after status changes. Render the note as text, never `MarkupString`.

**3.11 Milestone 3 tests**
- **Goal:** §11.1–11.4 workflow coverage.
- **Files:** C/T unit tests (transitions, validators), integration (`JobApplicationServiceTests`), API (`JobApplicationEndpointTests`), bUnit (dialogs, timeline).
- **Watch out:** To *prove* atomicity, register a test `SaveChangesInterceptor` (or a `DbCommandInterceptor`) that throws on the history insert, then assert the status is unchanged. Assert **exactly one** new history row through the API. Use a `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) for deterministic dates.

### Milestone 4 — Kanban board

**4.1 Board query and endpoint (G13, G14)**
- **Goal:** `GET /applications/board` returns slim cards (id, company, title, status, relevant date, version, allowed next statuses, can-reopen).
- **Files:** C `Responses/BoardCardResponse`, C `Responses/BoardResponse`, T `IJobApplicationService`/service, T `JobApplicationEndpoints`.
- **Watch out:** One query with a projection, no `Include`. Apply the terminal-column cap per status. Excluding archived must be server-side.

**4.2 Board page shell**
- **Goal:** Route `/applications/board`, nav entry under Applications, and loading/empty/error states.
- **Files:** C `Pages/JobApplications/ApplicationsBoard.razor(.cs)`, T `NavMenu`/`Sidebar`, T `AppRoutes`, T API client.
- **Watch out:** Wire load cancellation to component disposal (`IAsyncDisposable` + `CancellationTokenSource`).

**4.3 Drag and drop with optimistic update and rollback**
- **Goal:** MudBlazor `MudDropContainer`/`MudDropZone`. Highlight only allowed zones, move optimistically, call the status/reopen API, and roll back on failure or dialog cancel.
- **Files:** T `ApplicationsBoard`, reuse the 3.9 dialogs, C a small board state class if the page gets busy (keep it UI-only).
- **Watch out:** Snapshot the card's previous status and position *before* mutating. Disable a card while its request is in flight to prevent double drops. A drop into the same column is a no-op. A terminal → non-terminal drop means reopen, so open the reason dialog. Update the card's `Version` from the response.

**4.4 Accessible alternative**
- **Goal:** A per-card "Move to…" `MudMenu` (keyboard operable) that calls the **same** handler as drop.
- **Files:** C `Components/JobApplications/BoardCard.razor(.cs)`, T `ApplicationsBoard`.
- **Watch out:** Meaningful `aria-label`s ("Move Senior Dev at Acme to Interviewing"). Announce the result through a polite live region or the snackbar. Return focus to the card after the move.

**4.5 Milestone 4 tests**
- **Goal:** bUnit: success moves the card, failure rolls back with an error, cancelling a dialog rolls back, and the accessible menu uses the same client call.
- **Files:** C `Component.Tests/.../ApplicationsBoardTests`, C a fake board client.
- **Watch out:** HTML5 drag events are awkward in bUnit. Test the behaviour through the accessible menu path, and keep the drop handler thin so the shared move logic is what gets covered.

### Milestone 5 — Interviews and follow-ups

**5.1 Interview contracts and validation**
- **Goal:** Create/Update commands (no status; created as Scheduled), `ChangeInterviewStatusCommand`, `InterviewResponse`, and validators (duration 1–480, string lengths, UTC start).
- **Files:** C `Application/Interviews/*` (commands, responses, validators, `IInterviewService`), C Domain `InterviewStatusTransitions` (G17).
- **Watch out:** Reject a `ScheduledStartUtc` whose kind or offset isn't UTC. Don't validate `LocationOrMeetingUrl` as a URL (G19).

**5.2 Interview service**
- **Goal:** CRUD and status changes, scoped by `applicationId` + `userId`.
- **Files:** C `Infrastructure/Services/InterviewService`, C mapper (Mapperly), T DI.
- **Watch out:** Every query filters `interview.JobApplicationId == applicationId && interview.JobApplication.UserId == userId`. An interview id under the *wrong* application id returns 404. List order: `ScheduledStartUtc`, then `CreatedAtUtc`. Return both upcoming and historical, and let the UI split them.

**5.3 Interview endpoints**
- **Goal:** The 6 routes in §6.1 as a nested group under `/applications/{id:guid}/interviews`.
- **Files:** C `Api/Endpoints/InterviewEndpoints`, T `Program.cs`, T `ApiErrorCodes`/handler.
- **Watch out:** `CreatedAtRoute` needs *both* route values (`id`, `interviewId`).

**5.4 Follow-up contracts, rules and service**
- **Goal:** Commands, responses, validators and the service including Complete (idempotent, G22), Reopen, and `GetOutstandingAsync` grouped by the user's local date (G21, G23).
- **Files:** C `Application/FollowUps/*`, C `Application/FollowUps/FollowUpDueRules` (pure: overdue/due-today given a local date), C `Infrastructure/Services/FollowUpService`.
- **Watch out:** Compute "today" once per request from the user context and clock, then compare `DateOnly` values in the query (EF Core translates `DateOnly` comparisons on SQLite fine). Avoid N+1 in Outstanding by projecting job title and company name in the same query. Order by `DueOn`, then `CreatedAtUtc`.

**5.5 Follow-up endpoints**
- **Goal:** The 7 nested routes + `GET /follow-ups/outstanding`.
- **Files:** C `Api/Endpoints/FollowUpEndpoints`.
- **Watch out:** `complete` and `reopen` are action endpoints that return the updated resource (200). Neither takes a body.

**5.6 Web API clients**
- **Goal:** `IInterviewsApiClient` and `IFollowUpsApiClient` on top of `ApiClientBase`.
- **Files:** C both clients and interfaces, T Web DI.

**5.7 Application details: interviews and follow-ups sections**
- **Goal:** Lists, plus add/edit dialogs, complete/cancel/reopen actions and snackbar feedback.
- **Files:** C `Components/Interviews/InterviewList`, C `AddEditInterviewDialog`, C `Components/FollowUps/FollowUpList`, C `AddEditFollowUpDialog`, T `JobApplicationDetails`.
- **Watch out:** Convert local date+time to UTC with the user's zone *in Web*, and convert back for display. Destructive actions need confirmation. Reuse `FormDialogBase` and the server error-mapping logic.

**5.8 Follow-ups page**
- **Goal:** The nav "Follow-ups" page with Overdue / Due today / Upcoming sections, inline complete, and a link to the application.
- **Files:** C `Pages/FollowUps/FollowUps.razor(.cs)`, T nav and routes.
- **Watch out:** After completing an item, refetch (or move it locally); don't leave it stuck in Overdue.

**5.9 Milestone 5 tests**
- **Goal:** Unit tests (due rules around date boundaries, interview transitions), integration (ownership via parent, cascade delete of interviews and follow-ups, idempotent complete), API (cross-user nested routes, mismatched parent/child ids, 201 + Location), and bUnit (follow-up completion feedback, dialog validation).
- **Watch out:** Seed dates *relative to the fake clock*, not `DateTime.Now`. Include a zone-boundary case: 23:30 UTC is already "tomorrow" in Perth.

### Milestone 6 — Dashboard

**6.1 Metric definitions and contract**
- **Goal:** Lock G24–G27 into `DashboardSummaryResponse` (counts, status breakdown, upcoming interview summaries, overdue follow-up summaries).
- **Files:** C `Application/Dashboard/DashboardSummaryResponse`, C `IDashboardService`.

**6.2 Dashboard service**
- **Goal:** Aggregates calculated from persisted data, one `GroupBy` for the status breakdown and small targeted queries for the rest.
- **Files:** C `Infrastructure/Services/DashboardService`.
- **Watch out:** Every query starts from `UserId == userId`. No materialising entities, only `CountAsync` and projections. Zero-fill statuses in memory. Use the same "today" and time-zone logic as follow-ups; reuse `FollowUpDueRules`, don't reimplement it.

**6.3 Endpoint, client and page**
- **Goal:** `GET /dashboard/summary`, `IDashboardApiClient`, and `Home.razor` turned into the dashboard (stat cards, status breakdown, upcoming and overdue lists with links).
- **Files:** C `Api/Endpoints/DashboardEndpoints`, C Web client, T `Pages/Home.razor(.cs)`.
- **Watch out:** The page must handle an empty account gracefully with a first-run prompt ("Add your first company").

**6.4 Milestone 6 tests**
- **Goal:** Integration tests with seeded edge data (day 29/30/31 boundary, archived excluded, terminal excluded from "in progress", another user's data ignored), plus API isolation and a bUnit render or empty state test.

### Milestone 7 — Finalisation

**7.1 Observability and errors:** `traceId` in all Problem Details, "Reference" shown in Web errors, health checks on both hosts (B12), and a check that tokens and notes never appear in logs.

**7.2 Security pass:** G28 revalidation and sign-out, hide or resolve `DeletePersonalData` (B10), login rate limiting if deployed, request size limits, `kid` + multi-key validation (G29), HSTS and HTTPS on both hops.

**7.3 Host-level Web → API test (§11.5):** Two `WebApplicationFactory`s. Point the Web's *real registered* typed clients at the API test server with `ConfigurePrimaryHttpMessageHandler(() => apiFactory.Server.CreateHandler())`. Assert the API sees the right `sub` for two users, and that a signed-out user's call is rejected.
- **Watch out:** You need a test authentication handler or a cookie sign-in flow on the Web factory, and test RSA key material generated at fixture start.

**7.4 UX and accessibility review:** Keyboard-only walkthrough, labels, focus after dialogs, mobile layout, consistent loading and empty states.

**7.5 Configuration and secrets:** A dev key-generation script, a user-secrets walkthrough, a relative DB path, and `dotnet ef database update` instructions. Switch to `MapOpenApi` with a UI if you take B11.

**7.6 README and demo:** Architecture diagram, run both hosts, migrations, keys, OpenAPI usage, tests, screenshots, known limitations (G4, G28), and a run through the §11.6 smoke checklist.

**7.7 (Optional) FR-10 CSV export:** Only after the definition of done is met.

---

### Suggested "good enough" checkpoints
- After **2.8**, freeze the contract (string enums, UTC, error codes). Changing it later costs you twice.
- Milestone 3 is the portfolio centrepiece (rules, atomicity, concurrency). Spend your test effort there.
- Milestones 4–6 can lean on Milestone 3 patterns. Resist new abstractions unless a third copy appears.