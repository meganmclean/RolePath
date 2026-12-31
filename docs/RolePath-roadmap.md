# RolePath — Audit, Spec Gap Check and Roadmap

**Baseline:** spec v1.3 and `main` @ `9ccf0d9` ("Milestone 2.6 – Job Application UI"), reviewed 30 Nov 2026.
**Revised:** 10 Dec 2026 for **spec v1.4** (scope revision). Part 2 shows the v1.4 outcome of each gap decision; Part 3 is the revised plan with estimates.
**Legend:** 🔴 Essential (bug, spec violation or will hurt a later milestone) · 🟡 Should fix (spec gap, low effort) · ⚪ Optional / nit

---

## Scope revision (10 Dec 2026)

**Budget:** about 40 focused hours (4 h/day for 1.5 weeks). The plan in Part 3 is about **35.5 h**, leaving **about 4.5 h of buffer**.

**Principles agreed:**

- Keep the architecture (two hosts, delegated tokens, API-only data access) and all four remaining feature areas: workflow, Kanban, interviews and follow-ups, dashboard.
- Make every remaining feature thinner; cut breadth, not quality.
- Test each behaviour once, at the lowest layer that can prove it (Part 3, "Testing").
- Stop security hardening at what's built; the rest is future work (spec §14).

**Decisions (10 Dec 2026):**

| # | Decision |
| --- | --- |
| S1 | Reopen is an ordinary transition (terminal → Applied or Interviewing). No reopen endpoint, command, validator, dialog or required reason. |
| S2 | When a status change needs `AppliedOn` and none is stored, the server sets it to the user's today (the request may supply one). |
| S3 | Archived applications may change status; the UI hides the status menu for them. No `application_archived` error. |
| S4 | Two status `409` codes only: `invalid_status_transition`, `concurrency_conflict`. |
| S5 | Optimistic concurrency stays on applications, including status changes. Interviews and follow-ups are last-write-wins. |
| S6 | Interview status is set on the edit form; no interview status endpoint or transition rules. |
| S7 | Follow-ups page kept (Overdue, Due today, Upcoming 14 days). The dashboard shows follow-up **counts** linking to it, not a second list. |
| S8 | Kanban: dedicated board endpoint, no column cap, dialog only for moves into a terminal status. |
| S9 | Deferred (spec §14): deployment, `kid` rotation, revalidation tuning, host-level Web→API test, rate/request limits, health checks, trace-id UI, board live region/focus return, CSV export. |
| S10 | Added: GitHub Actions build and test; Development seed data (demo account). |
| S11 | Timebox: each step gets 1.5× its estimate. If it overruns, stop and decide what to cut. First to go if the buffer runs out: the Upcoming section of the Follow-ups page, then seed data. |

---

## Part 1 — Audit of Milestones 1 & 2

All 🔴 and 🟡 findings below were closed in steps 2.7–2.10 (Milestone 2 complete), except B12, which is deferred (spec §14). Kept for reference.

### 1.1 Correctness bugs

| # | Sev | Finding | Where | Why it matters |
| --- | --- | --- | --- | --- |
| A1 | 🔴 | `UpdateJobApplicationCommandValidator` inherits `AbstractValidator<T>` and only checks `Version`, not `JobApplicationDetailsCommandValidator<T>`. **PUT /applications/{id} has no field validation.** SQLite doesn't enforce `HasMaxLength`, so a 50,000-char note, a `SalaryMin > SalaryMax` or `JobUrl = "javascript:…"` will persist. | `Application/JobApplications/Validation/UpdateJobApplicationCommandValidator.cs` | FR-09, SEC-04. Your only unit test for it checks `Version`, so the gap is hidden. |
| A2 | 🔴 | `CompanyService.UpdateAsync` **throws** `CompanyNotFoundException`, but the interface returns `CompanyResponse?`, the endpoint checks `is null`, and two integration tests assert `BeNull()`. Those tests should currently fail. The exception's message also says *"The job application cannot be created…"*, and that text goes back to the client as `detail` on a company update. | `Infrastructure/Services/CompanyService.cs`, `CompanyServiceTests.cs` | You have a broken contract and a misleading error. Pick **one** "not found" convention for all services (see A9). |
| A3 | 🔴 | `IsDuplicateCompanyNameViolation` exists but is never called. Two concurrent creates (a double-click) both pass `EnsureUniqueNameAsync`, the unique index rejects the second, and the caller gets a **500**. | `CompanyService.CreateAsync/UpdateAsync` | You already wrote the guard; it needs wiring around `SaveChangesAsync`. |
| A4 | 🔴 | `JobApplicationService.UpdateAsync` doesn't catch `DbUpdateConcurrencyException`. The manual `Version` comparison only catches *stale reads*. Two writers racing between load and save still produce a 500. | `JobApplicationService.UpdateAsync` | §5.3 rule 7 / §8.5. `ChangeStatusAsync` (Milestone 3) will hit the same issue. |
| A5 | 🔴 | In Web `Program.cs`, `UseExceptionHandler("/Error")` and `UseHsts()` sit inside `if (IsDevelopment())`. The condition is **inverted**: production gets no friendly error page and no HSTS. | `src/RolePath.Web/Program.cs` | SEC-05, SEC-06. |
| A6 | 🔴 | On `JobApplicationDetails`, `ArchiveAsync`/`RestoreAsync` call the API client directly instead of going through `ApiCallRunner`. Any 401, 404 or network error becomes an unhandled exception and **kills the circuit**. | `Pages/JobApplications/JobApplicationDetails.razor.cs` | FR-12. Milestone 3 status actions on this page will copy the pattern. |
| A7 | 🟡 | `JobApplicationQueryValidator` caps `PageNumber` at 50, so a user with more than 1,000 applications at 20 per page can't reach later pages. `PageSize` allows 1–100, but the spec says sizes are **20 and 50**. | `JobApplicationQueryValidator.cs` | FR-04. |
| A8 | 🟡 | `JobApplicationSortBy.Status` exists but silently falls through to `UpdatedAt`. If you implement it, remember that status is stored as a **string**, so `ORDER BY` would sort alphabetically, not in lifecycle order. | `JobApplicationService.ApplySorting` | Either remove the enum value or sort by lifecycle order deliberately. |
| A9 | ⚪ | Mixed "not found" conventions: `Get` returns null, `Delete` returns a bool, `Update`/`Archive` throw. | Both services | **Decided (1 Dec 2026):** queries return null when absent; commands throw domain exceptions, which `GlobalExceptionHandler` translates centrally into Problem Details. |
| A10 | ⚪ | `Console.WriteLine` validator dump left in API `Program.cs`. Catching `DbUpdateConcurrencyException` in `CreateAsync` has no effect. `ICompanyService` is registered twice (API and Infrastructure). | API `Program.cs`, DI | Housekeeping. |

### 1.2 Architecture and spec-conformance gaps

| # | Sev | Finding | Spec ref |
| --- | --- | --- | --- |
| B1 | 🔴 | **Web calls `AddInfrastructure()`**, which registers `CompanyService` and the business `DbContext` path in the Web container. | §3.3, §3.4 |
| B2 | 🔴 | **Enums serialise as numbers.** No `JsonStringEnumConverter` on the API or the Web client. | §6.1 Contract rules |
| B3 | 🔴 | **UTC isn't preserved.** SQLite returns `DateTime` with `Kind = Unspecified`. Fix with a model-wide convention. | §6.1, §4.6 |
| B4 | 🔴 | **"Today" means server local time.** Resolved by 3.1 (user time zone and `IUserClock`). | §4.4, §4.7, FR-08 |
| B5 | 🟡 | Indexes don't match §8.3. | §8.3 |
| B6 | 🟡 | **FR-02 company search is missing.** | FR-02, §6.1 |
| B7 | 🟡 | `GlobalExceptionHandler` writes JSON directly instead of using `IProblemDetailsService`, so its responses carry no `traceId`. | SEC-06 |
| B8 | 🟡 | `JwtOptions.LifetimeMinutes` (Web) isn't validated on start. | §3.5 step 3 |
| B9 | 🟡 | Committed `appsettings.json` has an absolute `D:/dev/...` connection string and `Cache=Shared`. | §2 Hosting |
| B10 | 🟡 | The scaffolded **Identity `DeletePersonalData` page** will fail against the `Restrict` FKs. Removed in 2.9a. | §8.4, §3.4 |
| B11 | ⚪ | Swashbuckle instead of ASP.NET Core OpenAPI. `AddOpenApi` adopted in 2.9a. | §2, FR-11 |
| B12 | ⚪ | Health checks on both hosts. **Deferred** (spec §14). | §2 Hosting |
| B13 | ⚪ | Non-nullable `string`s without `required` or initialisers; `JobApplicationDetails` loads in `OnInitializedAsync` rather than `OnParametersSetAsync`. Fix if touched in 3.6. | — |

### 1.3 Already good (no change needed)

The token service, the `ValidAlgorithms` pin, `MapInboundClaims = false`, the `sub` check in `OnTokenValidated`, per-request bearer headers (no singleton header), `ApiCallRunner`/`ApiResponseHandler` error mapping, the Mapperly ignore lists, `AsNoTracking` projections and the deterministic `ThenBy(Id)` paging tie-breaker are all solid. Leave them alone.

---

## Part 2 — Spec gap decisions (G1–G30) and their v1.4 outcome

| # | Gap | Decision (v1.4) |
| --- | --- | --- |
| **Cross-cutting** | | |
| G1 | How the API knows the user's local date | ✅ Built (3.1): `ApplicationUser.TimeZoneId` → `zoneinfo` claim → delegated token → `IUserClock` in both hosts, configured fallback zone. Spec §4.8. |
| G2 | §7 signatures omit `applicationId`; no history method | Child methods take `applicationId` from the route; `GetStatusHistoryAsync` added. Spec §7. |
| G3 | Do child changes touch the parent's `UpdatedAtUtc`/`Version`? | No. |
| G4 | No concurrency token on interviews/follow-ups | Last-write-wins; known limitation (S5). |
| G5 | What can be done to an archived application? | **Changed (S3):** status changes allowed through the API; UI hides the status menu. Archived apps excluded from the board, dashboard and Follow-ups page. |
| **Milestone 3** | | |
| G6 | Where `AppliedOn` comes from on a status change | **Changed (S2):** optional on the command; server defaults it to the user's today when required and missing. |
| G7 | Same-status change | 200, unchanged, no history row, no version bump. |
| G8 | Reopening an application that was never applied for | **Superseded (S1):** reopen is an ordinary transition; S2 supplies `AppliedOn`. |
| G9 | Notes on status changes; reopen reason | **Changed (S1):** optional note (≤ 1,000) on every change; no required reason. |
| G10 | History tie-breaker | `Guid.CreateVersion7()` ids; order by `ChangedAtUtc`, then `Id`. |
| G11 | Client knowledge of allowed transitions | `allowedNextStatuses` on application responses and board cards (no `canReopen`). |
| G12 | Status precedence | **Simplified (S4):** natural order ownership → validation → version → transition; no dedicated tests for precedence. |
| **Milestone 4** | | |
| G13 | No board endpoint | `GET /applications/board`, flat slim cards, non-archived. **Changed (S8):** no terminal-column cap. |
| G14 | "Relevant date" on cards | Interested: created; Applied/Interviewing/Offered: `AppliedOn`; terminal: `UpdatedAtUtc`. |
| G15 | Drops needing extra input | **Changed (S8):** dialog only for moves into a terminal status (confirm + optional note); cancel rolls back. |
| G16 | Order within a column | `UpdatedAtUtc` descending, no manual reordering. |
| **Milestone 5** | | |
| G17 | Interview status rules | **Cut (S6):** status set on the edit form. |
| G18 | Completed interview in the future | **Cut.** |
| G19 | `LocationOrMeetingUrl` | Free text; a link only if absolute http/https. |
| G20 | Interview time contract | Web converts local → UTC with the user's zone; API accepts UTC only. **Simplified:** DST gaps/overlaps not handled (known limitation). |
| G21 | Outstanding follow-ups shape | Three groups (`overdue`, `dueToday`, `upcoming` 14 days) with application id, job title, company name; not paged; archived excluded. Used by the Follow-ups page (S7). |
| G22 | Completing a completed follow-up | Idempotent; original `CompletedAtUtc` kept; 200. |
| G23 | Follow-ups on terminal applications | Count as outstanding. |
| **Milestone 6** | | |
| G24 | "Total active applications" | Not archived and non-terminal; labelled "In progress". |
| G25 | "Submitted in past 30 days" | `AppliedOn` in `[today − 29, today]`, user's zone, archived excluded. |
| G26 | "Upcoming interviews" | Count plus the next 5 Scheduled, from now, next 14 days. |
| G27 | Zero counts by status | Included; zero-fill in memory after one `GroupBy`. |
| **Milestone 7** | | |
| G28 | Sign-out and other open circuits | **Deferred (S9):** documented as a known limitation. |
| G29 | Key rotation | **Deferred (S9):** manual procedure documented; no `kid`/multi-key. |
| G30 | Correlation ids | **Deferred (S9)** beyond what's already in Problem Details. |

---

## Part 3 — Revised roadmap

Build order runs top to bottom; each step leaves the solution green. Estimates are focused hours. **Files:** C = create, T = touch.

### Milestones 1–2 ✅ Complete

2.7 correctness fixes, 2.8 contract and persistence hardening, 2.9 company search, 2.9a error-handling refactor (PRs #11–#18), 2.9b test infrastructure (PRs #19–#24), 2.10 missing tests (PRs #25–#26).

### Milestone 3 — Recruitment workflow (about 9 h) ✅ Complete (15 Dec 2026)

**3.1 User time zone and clock ✅ Complete**
3.1a (PRs #28–#30): zone captured at registration, editable on the Profile page, `zoneinfo` on the cookie and in the delegated token. 3.1b (merged 10 Dec 2026): `UserClock` with a zone source per host, `AppliedOn` rule uses the clock, end-to-end API test. Decisions D1–D3 are in the working notes.

- Still deferred from 3.1: ~~`DateTime.UtcNow` → `TimeProvider` in services~~ (done in 3.4); ~~the two `.ToLocalTime()` calls in `JobApplicationDetails.razor`~~ (done in 3.6, `ToUserTime`).

**3.2 Transition table — 1 h ✅ Complete** (PR #32, 11 Dec 2026): `ApplicationStatusTransitions` (`AllowedNext`, `CanTransition`, `IsTerminal`) in `Domain/Rules`; `JobApplicationDateRules` moved there too; truth-table, terminal, order, unknown-status and `RequiresAppliedOn` tests.

- **Goal:** §5.2 in Domain as the single source of truth: `CanTransition(from, to)`, `IsTerminal(status)`, `AllowedNext(status)`. Terminal → Applied/Interviewing are ordinary entries (S1).
- **Files:** C `Domain/Rules/ApplicationStatusTransitions` (static, pure), C `UnitTests/Domain/ApplicationStatusTransitionsTests`.
- **Watch out:** One `[Theory]` truth table over all 7×7 pairs, generated from an explicit expected table (not from the code under test). Same status is not a transition (handled as a no-op in the service).

**3.3 Command and responses — 1.5 h ✅ Complete** (PR #33, 11 Dec 2026): `AppliedOn` on the status command, `ChangeJobApplicationStatusCommandValidator`, shared `DateValidationRules.NotInTheFuture`, computed `AllowedNextStatuses`, `StatusHistoryEntryResponse`; Reopen command and `ReopenAsync` removed; validator tests.

- **Goal:** `ChangeJobApplicationStatusCommand(Status, Version, Note?, AppliedOn?)` + validator (`IsInEnum`, note ≤ 1,000, `AppliedOn ≤ clock.Today`); `StatusHistoryEntryResponse`; `AllowedNextStatuses` on `JobApplicationResponse`.
- **Files:** T command record (+ `AppliedOn`), D `ReopenApplicationCommand` and `ReopenAsync` (S1), C `Common/Validation/DateValidationRules` (`NotInTheFuture(clock)`, also used by the details validator), C `ChangeJobApplicationStatusCommandValidator`, C `Responses/StatusHistoryEntryResponse`, T `JobApplicationResponse`, T `Tests.Shared` `JobApplicationCommands.ValidChangeStatus()`.
- **Watch out:** `AllowedNextStatuses` is a computed property on the response record (`=> ApplicationStatusTransitions.AllowedNext(Status)`; decided 11 Dec 2026, working notes), so no mapper or projection change. No transition check in the validator: that needs the stored status (service, 3.4).

**3.4 Service and endpoints — 2.5 h ✅ Complete** (PR #34, 12 Dec 2026): `ChangeStatusAsync` (shared `EnsureVersion`, no-op, transition check, `AppliedOn` default, v7 history id, one save), `GetStatusHistoryAsync` (null when not owned), `POST {id}/status`, `GET {id}/history`, `InvalidStatusTransitionException` + Web message; `TimeProvider` in both services; `TestTime` helper in integration tests; template `.http` file removed.

- **Goal:** `ChangeStatusAsync`: load owned application → version check → same-status no-op → `CanTransition` → default `AppliedOn` (S2) → update status, `UpdatedAtUtc`, `Version` → add one history row → one `SaveChangesAsync`. `GetStatusHistoryAsync` (owned parent, chronological). Endpoints `POST {id}/status` and `GET {id}/history`.
- **Files:** C `InvalidStatusTransitionException`, T `ApiErrorCodes`, T `GlobalExceptionHandler` (if needed), T `IJobApplicationService`/`JobApplicationService`, T `JobApplicationEndpoints`.
- **Watch out:** Extract the existing version-check + `DbUpdateConcurrencyException` handling into one private helper shared with Update/Archive/Restore. One `TimeProvider` timestamp for `UpdatedAtUtc` and `ChangedAtUtc`. v7 Guid for history ids. The no-op path must not save. History for a non-owned parent → 404, not an empty list. Declare `.ProducesProblem(409)`.

**3.5 Workflow tests — 1.5 h ✅ Complete** (PR #35, 12 Dec 2026): `ChangeStatusFor` builder; 7 integration tests (persistence and one history row, `AppliedOn` supplied/stored/today and Withdrawn, invalid/stale/no-op unchanged, history order); API: 200 with new version, distinct 409 codes, history cross-user 404, unauthenticated rows.

- **Integration:** status, exactly one history row and a new version persisted; `AppliedOn` defaulted only when missing; invalid transition and stale version leave the row unchanged; no-op saves nothing; history order.
- **API:** 200 on a valid change; the two 409 codes are distinct; history cross-user 404.

**3.6 Details page: status menu and timeline — 2.5 h ✅ Complete** (PRs #36–#37, 15 Dec 2026): client `ChangeStatusAsync`/`GetStatusHistoryAsync` (private `ItemRoute`/`ActionRoute`); `IUserClock.ToUserTime` extension; `ChangeStatusDialog` (input dialog, "Applied on" when first needed) and `ShowForResultAsync`; status menu with outcome handling; self-loading `StatusTimeline`; bUnit: success, conflict, timeline in the user's zone; `MenuTestExtensions` (`OpenMenuItemAsync`/`ChooseMenuItemAsync`). Edit-dialog "Applied on" field moved to 7.1.

- **Goal:** Client methods; a status menu driven by `AllowedNextStatuses` (hidden when archived, S3); a reusable `ChangeStatusDialog` (target status, optional note; reused by the board for terminal moves); `StatusTimeline` (MudTimeline) in the user's local time.
- **Files:** T `IJobApplicationApiClient`/`JobApplicationApiClient`, C `Components/JobApplications/ChangeStatusDialog.razor(.cs)`, C `Components/JobApplications/StatusTimeline.razor(.cs)`, C a local-time display helper using the user's zone, T `JobApplicationDetails.razor(.cs)`.
- **Watch out:** Replace the whole response after success so the new `Version` is used next. A 409 `concurrency_conflict` shows the reload message; a 409 `invalid_status_transition` refetches the application so the menu corrects itself (its `ApiErrorMessages` text has no reload prompt, decided 11 Dec 2026). Everything through `ApiCallRunner`. Null `FromStatus` shows "Created". Notes as text, never `MarkupString`. Extract `ChooseActionAsync` to test `Infrastructure/` (second menu user).
- **Decided (12 Dec 2026, working notes D1–D2):** `ChangeStatusDialog` is an input dialog returning `ChangeStatusDialogResult(Note, AppliedOn)`; the page (and later the board) calls the API. It shows an "Applied on" picker only when the target requires a date and none is stored.
- **Decided (13 Dec 2026, D3):** `StatusTimeline` loads its own history, keyed on `ApplicationId` and `Version` (reloads when the version changes); the page has no history code.
- **Optional (else 7.1):** "Applied on" field in `AddEditJobApplicationDialog` so a stored date can be corrected.
- **Tests (bUnit, 2–3):** status change success refreshes status and timeline; conflict message shown.

### Milestone 4 — Kanban board (about 6 h) ✅ Complete (18 Dec 2026)

**4.1 Board endpoint — 1 h ✅ Complete** (PR #39, 16 Dec 2026): `BoardCardResponse` (three stored dates, computed `AllowedNextStatuses`); `GetBoardAsync` (one query, Mapperly `ProjectToBoardCard` with `RequiredMappingStrategy.Target`); `GET /applications/board`; integration tests (archived excluded, user-scoped, ordering), API (200 with own cards, 401 row).

- **Goal:** `GET /applications/board` → `IReadOnlyList<BoardCardResponse>` (id, company name, job title, status, `CreatedAtUtc`, `AppliedOn`, `UpdatedAtUtc`, version, allowed next statuses) for non-archived applications, ordered by `UpdatedAtUtc` descending then `Id`.
- **Decided (15 Dec 2026, working notes 4.1 D1):** the card picks its relevant date (G14) in Web and converts with `ToUserTime`; the API sends the three stored values.
- **Files:** C `Responses/BoardCardResponse`, T service and endpoints.
- **Watch out:** One projected query, no `Include`; `AllowedNextStatuses` as a computed property, as on `JobApplicationResponse`. Archived excluded server-side.
- **Tests:** integration: archived excluded, user-scoped.
- **Decided (16 Dec 2026, working notes 4.1 D2):** Mapperly projection, not a hand-written `Select`.
- **Carried forward, done in PR #40:** the other-user test seeds an own card and asserts `Equal(ownId)` rather than `BeEmpty()` (assert presence before absence); the mapper's `nameof`s name their own types.

**4.2 Board page — 3.5 h ✅ Complete** (PR #41, 18 Dec 2026): `ApplicationsBoard` (seven columns, one in-place card list, `MoveAsync` shared by drag and the card menu, optimistic move with rollback, terminal dialog, reload on 409/404, progress bar and card fade while moving, load cancelled on dispose); `BoardCard`; `GetRelevantDate` + `ToUserDate` with a unit theory; client `GetBoardAsync`; "Board" nav link (dead nav links removed).

- **Goal:** `/applications/board` with seven `MudDropZone` columns, `CanDrop` from `AllowedNextStatuses`, optimistic move with rollback, `ChangeStatusDialog` only for terminal targets (cancel rolls back), and a per-card "Move to…" `MudMenu` calling the **same** move handler. Nav entry under Applications.
- **Files:** C `Pages/JobApplications/ApplicationsBoard.razor(.cs)`, C `Components/JobApplications/BoardCard.razor(.cs)`, T nav and routes.
- **Watch out:** Snapshot the card's status before mutating; disable a card while its request is in flight; a drop on the same column is a no-op; update the card's `Version` from the response. Keep the drop handler a one-line call into the shared move method. Cancel loading on dispose.
- **Decided (17 Dec 2026, working notes 4.2 D1–D5):** immutable cards replaced in the list (the original is the snapshot); the page owns `MoveAsync`, and `BoardCard` only raises `OnMoveRequested`; always roll back, and reload the board on either 409 or a 404; snackbar on failure only; a drop on the card's own column is allowed and does nothing.
- **Decided (18 Dec 2026, working notes 4.2 D6–D8):** a progress bar over the board and a faded card while a move is in flight (`StateHasChanged()` after marking it busy); non-terminal moves send no note or `AppliedOn` (null means "no change" in the status command), so they record no note; `ConcurrencyMessage` is a `public const` for the 4.3 tests (no `InternalsVisibleTo`).
- **Next:** before 4.3, packages (done, PR #42) and the existing build warnings (done; `TreatWarningsAsErrors` on, working notes W1–W5).

**4.3 Board tests — 1.5 h ✅ Complete** (PR #45, 18 Dec 2026): five bUnit tests through the card menu (move changes column; command carries the original version; unreachable API rolls back with an error; cancelling the terminal dialog rolls back without an API call; menu disabled in flight and enabled after); `data-status` on columns; `BoardCardResponses` builder; `OpenMenuItemAsync` lists the items present on a miss.

- **bUnit (via the menu path):** a move succeeds and the card changes column; a failed move rolls back with an error; cancelling the terminal confirmation rolls back; after a move (success or failure) the card's menu is enabled again (a card stayed disabled after 4.2, working notes 4.2 D1).
- **Decided (18 Dec 2026, working notes 4.3 D1–D3):** columns carry `data-status`; tests locate a card's column with `[data-status='…']`, not MudBlazor's markup. Moves are driven through the menu; drag-and-drop is checked manually (bUnit doesn't run MudBlazor's drag JS). The status command is asserted as a whole record.

### Milestone 5 — Interviews and follow-ups (about 11.5 h) ✅ Complete (31 Dec 2026)

**5.1 Interviews API — 2.5 h ✅ Complete** (PR #46, 19 Dec 2026): create/update commands and validators (UTC start, duration 1–480, lengths); `InterviewResponse`; `InterviewService` (ownership check first, then the interview under its parent; ordered by start then creation time); `InterviewMapper`; five endpoints under `/applications/{applicationId}/interviews`; `interview_not_found`; validator unit tests; API tests (401s, 201 + `Location`, cross-user and wrong-parent 404s, list 404 for a foreign application).

- **Goal:** Create/Update commands (Update includes `Status`; Create starts as Scheduled), validators (duration 1–480, lengths, `ScheduledStartUtc` must be UTC), `InterviewResponse`, `InterviewService`, five nested endpoints under `/applications/{id:guid}/interviews`.
- **Files:** C `Application/Interviews/*`, C `Infrastructure/Services/InterviewService`, C Mapperly mapper, C `Api/Endpoints/InterviewEndpoints`, T DI.
- **Watch out:** Every query filters on `JobApplicationId == applicationId && JobApplication.UserId == userId`; a child under the wrong parent → 404. `CreatedAtRoute` needs both route values. Order by `ScheduledStartUtc`, then `CreatedAtUtc`.
- **Tests:** API: 201 + `Location`; cross-user 404; wrong-parent 404. One validator test set.
- **Decided (18–19 Dec 2026, working notes 5.1 D1–D6):** list on a missing or foreign application → 404 `job_application_not_found`; item routes → `job_application_not_found` for the parent, `interview_not_found` for the interview (new code and exception); the service throws both and returns non-nullable results; validators on a generic base like the job application ones; interview changes don't touch the parent's `Version` or `UpdatedAtUtc`; the parent ID comes only from the route (`BaseRoute` includes `{applicationId:guid}`, no `JobApplicationId` in the commands); ties ordered by `CreatedAtUtc`.
- **Follow-up ✅ Done** (PR #47, 19 Dec 2026): the validator-only builders moved from `Tests.Shared` into `RolePath.UnitTests/TestData` as `internal` classes, `JobApplicationValidatorCommands` (`ValidCreate()`, `ValidUpdate()`, `ValidChangeStatus()`) and `InterviewValidatorCommands`, so other test projects can't use them. The `companyId` overloads, `UpdateFor` and `ChangeStatusFor` stay in the shared `JobApplicationCommands`.

**5.2 Follow-ups API — 3 h ✅ Complete** (PR #48, 21 Dec 2026): create/update commands on a shared validator base (title trimmed on save); `FollowUpDueGroup` and `FollowUpDueRules.Classify`; `FollowUpService` (shared `EnsureOwnedAsync`, idempotent complete/reopen, one-query outstanding grouped by the user's today); `FollowUpMapper` (outstanding projection with job title and company name); seven nested endpoints plus `GET /follow-ups/outstanding`; `follow_up_not_found`; unit, integration and API tests, plus the interview update/delete API tests carried forward from 5.1.

- **Goal:** Commands, validators, `FollowUpResponse`, `FollowUpDueRules` (pure: overdue / due today / upcoming given a local date), `FollowUpService` with complete (idempotent), reopen and `GetOutstandingAsync` (three groups, G21), seven nested endpoints plus `GET /follow-ups/outstanding`.
- **Files:** C `Application/FollowUps/*`, C `Infrastructure/Services/FollowUpService`, C `Api/Endpoints/FollowUpEndpoints`.
- **Watch out:** Compute today once per request from `IUserClock`; compare `DateOnly` in the query; project job title and company name in the same query (no N+1); exclude archived applications from outstanding.
- **Tests:** unit `FollowUpDueRules` boundaries (including 23:30 UTC → next day in Perth); integration: complete twice keeps the original timestamp, outstanding grouping and archived excluded, cascade delete of interviews and follow-ups with their application (one test); API: 201 + `Location`, cross-user and wrong-parent 404, outstanding user-scoped.
- **Decided (19 Dec 2026, working notes 5.2 D1–D5):** two commands on a shared validator base, as for interviews; the parent ownership check becomes one extension method shared with `InterviewService`; complete and reopen are idempotent no-ops (timestamps change only when the state does); outstanding is one query grouped in memory by `FollowUpDueRules.Classify`; today is read once per request. **Test change:** the 23:30 UTC → Perth boundary is already covered by `UserClockTests` (where today is computed; the pure rule only sees dates); the service gets an integration test that it uses the user's today, not the UTC date (`GetOutstanding_UsesUsersTodayNotUtcDate`).
- **Carried forward from 5.1 ✅ Done (PR #48):** API tests that interview writes reach the database: `Update_WithValidCommand_PersistsChanges` (PUT, then read the row back with `factory.QueryAsync`, as `Update_WithInvalidCommand_ReturnsBadRequestAndLeavesRowUnchanged` does) and `Delete_WhenOwned_RemovesInterview`. No current test fails if the update's load becomes `AsNoTracking()` (the response still shows the new values) or the `Remove` is dropped (still 204). Write the same pair for follow-ups. Ordering and "parent untouched" (5.1 D4, D6) stay untested: low risk.

**5.3 Details page sections — 3.5 h ✅ Complete** (PR #50, 27 Dec 2026): `IInterviewApiClient` / `IFollowUpApiClient`; `ToUtc` and `ExternalLinks.IsHttpUrl` helpers with unit tests; `AddEditInterviewDialog` (separate date and time pickers, each reporting its own error, including the daylight-saving gap; status in edit mode only); `InterviewList` + `InterviewCard` (local times, safe meeting links, delete with confirmation); `AddEditFollowUpDialog` (`DateOnly` due date, no conversion); `FollowUpList` + `FollowUpCard` (Pending then Completed, complete/reopen replaced in place, stateless completion toggle); both sections on the details page; bUnit tests for completion feedback (success and failure).

- **Goal:** `IInterviewsApiClient`, `IFollowUpsApiClient`; interview and follow-up sections on the details page with add/edit dialogs, delete confirmation, complete/reopen.
- **Files:** C both clients, C `Components/Interviews/InterviewList` + `AddEditInterviewDialog`, C `Components/FollowUps/FollowUpList` + `AddEditFollowUpDialog`, T `JobApplicationDetails`, T Web DI.
- **Watch out:** Each section loads its own data from the application id (pattern from 3.6 D3); the page only lays them out. Convert local date+time ↔ UTC with the user's zone in Web (one helper). Reuse `FormDialogBase` and the server error mapping. Location rendered as a link only if absolute http/https.
- **Tests (bUnit, 1):** follow-up completion feedback.
- **Decided (21 Dec 2026, working notes 5.3 D1–D5):** clients named `IInterviewApiClient` / `IFollowUpApiClient` (singular, like the existing clients; the spec's plural names aren't used); deletes confirm with a message box and the list calls the API; reload after add/edit/delete, replace in place after complete/reopen; follow-ups grouped Pending then Completed; plus unit tests for the local → UTC helper and safe links.
- **Decided during the step (22–27 Dec 2026, working notes 5.3 D6–D10):** per-picker validation for the combined start time; a stateless `MudIconButton` as the completion toggle; presentational cards with one callback per intent; not-found on a list action reloads the section; `ComponentTestContext` gives the details page's child sections empty defaults. **Test change:** a second bUnit test covers the failure path (error snackbar, follow-up still pending).
- **Known limitations (accepted):** editing an interview or follow-up that another session deleted shows "no longer exists", but the section isn't reloaded until its next load. Interviews and follow-ups are last-write-wins (§8.5).
- **Carried forward to 7.1:** see the 7.1 list (the repeated `CancelAsync`, `JobTitle` trimming).

**5.4 Follow-ups page — 2.5 h ✅ Complete** (PR #52, 31 Dec 2026): `/follow-ups` route and sidebar link; `IFollowUpApiClient.GetOutstandingAsync`; `OutstandingFollowUpItem` (title, due date, "N days overdue", job title linking to the application, company, stateless "Mark complete" button labelled with the title); `FollowUps` page (the API's three groups with counts and empty lines via one `RenderSection` template, "You're all caught up", heading kept above loading and error); complete removes the item locally with record `with`, refetches only on not-found; two bUnit tests (success removes the item without a refetch; unreachable API keeps both items).

- **Goal:** `/follow-ups` with Overdue, Due today and Upcoming sections, inline complete and a link to each application; nav entry.
- **Files:** C `Pages/FollowUps/FollowUps.razor(.cs)`, T nav and routes, T follow-ups client.
- **Watch out:** After completing, refetch (or remove locally) so the item doesn't stay in Overdue. If the buffer runs out, ship Overdue and Due today only (S11). Use a stateless control for the complete action, as in 5.3 (D7: a `MudCheckBox` stays ticked after a failed call); `FollowUpDueRules` already defines the groups, so the page doesn't classify anything itself.
- **Decided (27 Dec 2026, working notes 5.4 D1–D5):** show the API's three groups as they are; completing removes the item locally (refetch only on not-found); a simple item with a stateless "Mark complete" button and a link to the application, not `FollowUpCard`; snackbar on success and failure; all three sections always shown with counts and empty lines. **Tests:** none required (rules and query tested in 5.2, completion feedback in 5.3); if time allows, one bUnit test that completing an overdue item removes it and shows the snackbar.
- **Decided during the step (28–31 Dec 2026, working notes 5.4 D6–D7):** the three sections share one `RenderSection` template, and the page heading sits outside the loading/error switch; new code adopts established wording ("Follow-up completed", as in 5.3), and merged components aren't changed to match it. **Test change:** both optional tests written (success and API unreachable), each with two items so the test proves which one was removed; `OutstandingFollowUpResponses` builder. Sidebar "Job Applications" → "Job applications" (sentence case) rode along.
- **Known limitation (accepted):** the groups reflect the user's today at load time; a page left open past midnight is a day stale until reloaded.

### Milestone 6 — Dashboard (about 3 h)

**6.1 Summary, endpoint and page — 3 h**

- **Goal:** `DashboardSummaryResponse` (FR-08), `DashboardService`, `GET /dashboard/summary`, `IDashboardApiClient`, `Home.razor` as the dashboard: stat cards, status counts, next interviews, follow-up counts linking to `/follow-ups`, first-run prompt.
- **Watch out:** Every query starts from `UserId == userId`; `CountAsync` and projections only; one `GroupBy` for statuses, zero-filled in memory; reuse `FollowUpDueRules`.
- **Tests:** integration with seeded edge data (day 29/30 boundary, archived and terminal excluded, other user ignored); API isolation; bUnit empty state.
- **Decided (31 Dec 2026, working notes 6.1 D1–D8):** "outstanding" follow-ups means what `/follow-ups` shows, counted in memory with `FollowUpDueRules.Classify` over projected due dates; in progress derived from the zero-filled status counts (one `GroupBy`, a list in enum order); interviews use instants (Scheduled, now to now + 14 days), with a separate count and next-five query; an account is empty when it has no companies; several small queries, both clocks read once. **Tests (about 7):** integration for the 30-day boundary, status counts and in progress, the interview window and count vs five, follow-up counts matching the outstanding groups, and another user ignored; API 200 and 401 row; bUnit first-run prompt.

### Milestone 7 — Finalisation (about 6 h)

**7.1 Clean-up — 1 h:** "Applied on" field in the edit dialog if not done in 3.6; finish sentence case (and update tests that assert on text), hide passkey UI, remove the `JobApplicationSortBy.Status` value if still unused, update any `docs/` copies in the repo. From 5.2–5.3: move the discard-changes `CancelAsync` (copied in four dialogs) into `FormDialogBase`; trim `JobTitle` in `JobApplicationService` (follow-up titles already are); consider a shared base for `InterviewList`/`FollowUpList` only if a third section appears; optionally rename `TestFollowUp`'s `completedOn` to `completedAtUtc`.

**7.2 Developer experience — 2 h:** Development seed data (demo account with companies, applications across statuses, interviews and follow-ups; Development only); key provisioning steps with user secrets (or a small script); relative DB path and `dotnet ef database update` instructions; GitHub Actions workflow running build and all tests.

**7.3 UX pass — 1 h (timeboxed):** keyboard through the main flows, loading and empty states, board on a narrow screen.

**7.4 README and smoke test — 2 h:** architecture diagram, how to run both hosts, keys and migrations, tests, OpenAPI, screenshots, key decisions, known limitations, future work (spec §14); run the §11.5 smoke checklist.

### Testing: how much is enough

Test each behaviour once, at the lowest layer that can prove it; aim for about 4–8 tests per step. Keep "prove it can fail".

| Layer | Must have | Skip |
| --- | --- | --- |
| Unit | Transition truth table; `FollowUpDueRules` boundaries; one test set per new validator | Exhaustive length boundaries on child entities; mapping tests |
| Integration | Status change persistence and history; invalid/stale/no-op leave data unchanged; idempotent complete; cascade delete (one test); board and outstanding exclude archived; dashboard edge data | Atomicity interceptor test |
| API | Distinct 409 codes; per resource one 201 + `Location`, one cross-user 404, one wrong-parent 404; outstanding and dashboard scoped | Re-testing service behaviour over HTTP; more token-tampering tests; host-level Web→API test |
| bUnit | Details status change + conflict; board move, rollback, cancel; follow-up completion; dashboard empty state | One test per client method |

### Estimates summary

| Milestone | Hours |
| --- | --- |
| 3 Workflow (3.2–3.6) | 9 |
| 4 Kanban | 6 |
| 5 Interviews and follow-ups | 11.5 |
| 6 Dashboard | 3 |
| 7 Finalisation | 6 |
| **Total** | **35.5** (buffer about 4.5 of 40) |