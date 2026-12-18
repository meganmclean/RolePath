# RolePath — Working Notes and Handover

**Written:** 8 Dec 2026, at the end of Milestone 2 (`main` @ `5339c01`, PR #25). **Updated:** 18 Dec 2026 (4.2 complete, PR #41; packages, PR #42).
**Purpose:** decisions and working agreements from chat that aren't recorded elsewhere. Read with the roadmap and the two review docs.

---

## 1. Where things are

| Doc | Use it for |
| --- | --- |
| `docs/RolePath-specification.md` | Requirements (the source of truth for behaviour). **v1.4** (10 Dec 2026) has a change log at the top and the deferred items in §14. |
| `docs/RolePath-roadmap.md` | Plan of record: scope revision decisions (S1–S11), audit findings (A/B), spec gap decisions (G1–G30) with their v1.4 outcome, step-by-step roadmap with estimates and status. |
| `docs/RolePath-error-handling-review.md` | Exception hierarchy, error codes, Web error mapping (complete). |
| `docs/RolePath-test-infrastructure-review.md` | Test helpers; **Part 5 lists the conventions every new test follows.** |
| GitHub `meganmclean/rolepath` | The code. Reviews fetch the PR and compare it with `main`. The `docs/` folder is the plan of record (from Milestone 4, work moves to Claude Code; a copy may also sit in the claude.ai project). |

## 2. Current state

- **Milestones 1–2 complete.**
- **3.1 complete:** 3.1a (PRs #28–#30) captures and carries the zone; 3.1b (merged 10 Dec 2026) adds `UserClock` in both hosts and uses it for the `AppliedOn` rule.
- **Scope revised (10 Dec 2026)** to fit about 40 focused hours: spec v1.4, roadmap decisions S1–S11. Plan about 35.5 h, buffer about 4.5 h.
- **3.2 complete** (PR #32): transition table and `JobApplicationDateRules` in `Domain/Rules`.
- **3.3 complete** (PR #33): status command with `AppliedOn`, its validator, shared `NotInTheFuture` rule, computed `AllowedNextStatuses`, `StatusHistoryEntryResponse`; Reopen removed.
- **3.4 complete** (PR #34): status change and history in the service and API; `TimeProvider` injected into both services.
- **3.5 complete** (PR #35): workflow integration and API tests.
- **3.6 complete** (PR #36): status menu, `ChangeStatusDialog`, `StatusTimeline`, user-local times on the details page. **Milestone 3 complete.**
- **4.1 complete** (PR #39): `GET /applications/board`.
- **4.2 complete** (PR #41): `/applications/board` with drag-and-drop and a per-card "Move to…" menu sharing one `MoveAsync`; `BoardCard`; `GetRelevantDate` + `ToUserDate`. The sidebar's dead "Interviews", "Follow-ups" and "Application Status Histories" links were removed (Follow-ups returns with 5.x).
- **Package updates** (PR #42): the NU1902/NU1903 vulnerabilities fixed (Identity 11.0.1; `Microsoft.Bcl.Cryptography` 11.0.1 referenced directly in Web and Api because IdentityModel 8.25.0 still resolves 10.0.2, so remove it once IdentityModel depends on a patched version); all Microsoft 11.0.x packages moved to 11.0.1 together (updating one alone gave an NU1605 downgrade error); MudBlazor 9.16. SDK 11.0.101 / runtime 11.0.1 installed system-wide.
- **Board fix** (after #42): a card moved via the menu stayed disabled; `SetMoving` now refreshes the zones (4.2 D1).
- **Next step:** clear the existing build warnings (CS8618, CS8602, CS8974, CS0649 `dialogErrorBoundary`, BL0013), one kind per commit. Then 4.3 board tests.

### 4.2 decisions (17–18 Dec 2026)

- **D1 — Cards are immutable records, replaced in the list.** The optimistic move replaces the card with `card with { Status = target }`; rollback puts the original record back (the old record is the snapshot); success merges the server's `JobApplicationResponse` (`with { Status, AppliedOn, UpdatedAtUtc, Version }`), and `AllowedNextStatuses` recomputes. One private helper replaces a card by `Id` (records compare by value, so look up by key) and calls `_container.Refresh()`. **The page keeps one `readonly List<BoardCardResponse>` and changes it in place** (index assignment, `Sort`, `Clear` + `AddRange` on reload): `Refresh()` re-renders the zones from the container's *current* `Items`, and a new list only reaches the container on the page's next render, while the zones (string parameters only) are skipped on that render, so assigning a new list leaves the cards one move behind (found in 4.2). **The same applies to `_moving`:** `BoardCard`'s `Disabled` and the container's `ItemDisabled` are rendered by the zones, so `SetMoving(id, isMoving)` updates the set and calls `Refresh()`; without it a card moved via the menu stayed faded and disabled, because the last zone render happened while it was still in `_moving` (fixed after 4.2). `MudDropContainer` only reads `Status` through `ItemsSelector`, so it works with records; make the optimistic replacement **before the first `await`**, or the card snaps back to its old column while the call runs. Rejected: a mutable view model (a mapping class plus manual snapshot/restore); no optimistic update (the card would jump back and forth, and the roadmap requires an optimistic move).
- **D2 — The page owns the cards and the single `MoveAsync(card, target)`;** `BoardCard` is display-only and raises `OnMoveRequested`. The drop handler and the card's "Move to…" menu both call `MoveAsync`. Same rule as 3.6 D3: whoever owns the state changes it. Rejected: the card calling the API (the drop event belongs to the container, so drag would need a second path, and a card can't move itself between columns or roll back); a separate `BoardState` class (one user; revisit only if the page gets unwieldy).
- **D3 — A failed move always rolls back;** on either 409 (`concurrency_conflict`, `invalid_status_transition`) or a 404 (`job_application_not_found`: deleted in another tab) the board also reloads (one GET), so `Version` and `AllowedNextStatuses` are current again and deleted cards disappear. `mapError` gives `concurrency_conflict` board wording ("…The board has been refreshed."), a context-specific override of the catalogue message. Rejected: catalogue message only (it says "Reload", but the board has no reload action, and the stale `Version` fails again); reloading just the affected card (more merge code; misses other cards changed elsewhere).
- **D4 — Board moves show a snackbar on failure only (refines the 3.6 feedback rule).** The card visibly moving is the success feedback, so a success snackbar repeats it and stacks up when triaging several cards. The rule's intent, that every user action gives feedback, still holds. Rejected: a success snackbar as on the details page.
- **D5 — Dropping on the card's own column is allowed and does nothing.** `CanDrop` accepts the card's current column or one of its `AllowedNextStatuses`; `MoveAsync` returns early when the target equals the current status. Rejected: `CanDrop` from `AllowedNextStatuses` only (MudBlazor marks the starting column invalid while dragging); accepting every column and letting the API reject it (a wasted round trip and an error for something the UI can prevent; ignores G11).
- **D6 — Feedback while a move is in flight (18 Dec 2026).** An indeterminate `MudProgressLinear` sits *over* the top edge of the board (`position: absolute` in a `position: relative` wrapper, `visibility` from `_moving.Count > 0`), and the moving card fades (`opacity: 0.5; cursor: progress` as an inline `Style` on `BoardCard`'s `MudPaper`). Needed because with the API down a move takes seconds to fail (Windows retries a refused `localhost` connection for about 2 s per address). `MoveAsync` calls `StateHasChanged()` after `_moving.Add`: Blazor re-renders a handler's component at its **first** incomplete `await` and when it finishes, not at later `await`s, so after the terminal dialog nothing showed the busy state. Rejected: switching `_state` to `Loading` (the container lives in the `Loaded` case, so the board was destroyed mid-move and a failed reload's `Error` was overwritten); a `MudOverlay` (blocks every card, undoing per-card disabling); Bootstrap's `opacity-50` (Bootstrap is only loaded as a template leftover); scoped CSS (isolation doesn't reach elements rendered by a child component such as `MudPaper`).
- **D7 — Non-terminal moves send `AppliedOn: null, Note: null` (18 Dec 2026).** In `ChangeStatusAsync`, `null` `AppliedOn` means "keep, or default to today when required" (`command.AppliedOn ?? application.AppliedOn ?? _clock.Today`, S2) and the note goes only on the new history row, so nothing is overwritten. (In `UpdateAsync` a `null` `AppliedOn` means "remove", hence `applied_on_cannot_be_removed`: check what `null` means per command.) `GetMoveDetailsAsync` returns a `ChangeStatusDialogResult` for every move (empty for non-terminal, the dialog's answer for terminal, `null` when cancelled), so `MoveAsync` has one path. Known difference from the details page: a board move to a non-terminal status records no note. Rejected: the dialog on every drag (slows triage; the roadmap limits it to terminal targets).
- **D8 — `ConcurrencyMessage` is a `public const` on the page (18 Dec 2026),** so 4.3 tests refer to it instead of copying the text. Rejected for now: `InternalsVisibleTo` (one constant in an application project nothing else references; reconsider if several members become public only for tests); a shared message class (worth it only with more board messages).

### 4.1 decisions (15–16 Dec 2026)

- **D1 — The board card picks its own relevant date (refines G14).** `BoardCardResponse` carries `CreatedAtUtc`, `AppliedOn` and `UpdatedAtUtc`; `BoardCard` (Web) chooses by status (Interested → created, Applied/Interviewing/Offered → `AppliedOn`, terminal → updated) and converts the UTC values with `Clock.ToUserTime` (4.2 added `ToUserDate` for this; terminal is checked with `ApplicationStatusTransitions.IsTerminal` **before** `AppliedOn`, not with `JobApplicationDateRules.RequiresAppliedOn`, which also covers Accepted and Rejected). The G14 rule is unchanged, only applied in Web. Reason: which date to show and how is a display concern, and Web already has the user's zone and the conversion helper; the API keeps returning stored values like every other query. Rejected: one server-computed `DateOnly RelevantOn` (a post-query, time-zone-converting step in the service that no other query has).
- **D2 — Board cards are projected with Mapperly (16 Dec 2026).** A private `ToBoardCard` element mapping holds the configuration (`[MapperRequiredMapping(RequiredMappingStrategy.Target)]`, `MapProperty` for `ApplicationStatus → Status` and `Company.Name`, `MapperIgnoreTarget` for the computed `AllowedNextStatuses`); the public `ProjectToBoardCard` reuses it. `Target` reports only unmapped card fields, not the entity's unused properties, so a slim response needs no `MapperIgnoreSource` list. Mapping by name removes the risk of swapping same-type positional arguments (`CreatedAtUtc`/`UpdatedAtUtc`, `Id`/`Version`). Mapperly reports get-only computed properties as unmapped targets (RMG012): ignore them by name, don't suppress the diagnostic. Rejected: a hand-written `Select` (shorter, but positional).

### 3.6 decisions (12 Dec 2026)

- **D1 — `ChangeStatusDialog` is an input dialog.** It confirms the target status and collects the optional note (and date, D2), then returns a `ChangeStatusDialogResult(string? Note, DateOnly? AppliedOn)`. The caller makes the API call: `JobApplicationDetails` now, `ApplicationsBoard`'s single move method in 4.2. **Rule:** an *action dialog* calls the API and shows its own errors when it is the whole operation and has one caller (add/edit and delete dialogs); an *input dialog* returns data when the caller owns the state and more than one caller uses it (like `ShowMessageBox`). A callback parameter was rejected: the board would report failures twice.
- **D2 — Ask for `AppliedOn` when it's first needed.** The dialog shows an "Applied on" picker (default and max: `Clock.Today`) only when `JobApplicationDateRules.RequiresAppliedOn(TargetStatus) && CurrentAppliedOn is null`. Otherwise it sends `null` and the stored date stays; S2 still defaults non-dialog board moves to today. Not shown on every change, so a stored date can't be overwritten by accident.
- **D3 — Detail-page sections load their own data (13 Dec 2026).** `StatusTimeline` takes `ApplicationId` and `Version` and loads its history in `OnParametersSetAsync` only when either changed; it owns its `_history` and `_error`, so a failed history load affects only that card. The page renders `<StatusTimeline ApplicationId=… Version=… />` and has no history code: a status change replaces `Application`, the new `Version` flows down and the timeline reloads (edits reload it too; one cheap `GET`). Reason: SRP, the page coordinates the application (load, header, archive/restore/edit/delete, status menu); each section owns its own data. The status menu stays in the page because it changes the application the page owns. **Same pattern for `InterviewList` and `FollowUpList` in 5.3.**
- **Edit dialog has no Applied on field** (the model only round-trips it), so a date can't be corrected after it's set. Not done in 3.6; in 7.1.
- **Feedback rule:** user actions (status change, archive, restore) get a snackbar on success and failure; data loads (timeline, page) show errors inline where the data would be, with "Try again", and nothing on success.
- **Routes:** `AppRoutes` holds Blazor page routes only. API routes stay private in each API client (`ApplicationsRoute`, `ItemRoute(id)`, `ActionRoute(id, action)`).

### 3.4 decisions (11–12 Dec 2026)

- **Exception base class follows the client's recovery path**, not whether it "is a rule": `InvalidStatusTransitionException` is a `ConflictException` (409; the request is fine but clashes with stored state). Concrete exceptions own their code; their constructors take only what varies (`from`, `to`).
- **`invalid_status_transition` Web message has no reload prompt;** the details page refetches instead (3.6).
- **`TestTime`** (Integration.Tests/Infrastructure): static fixed `Now`/`NowUtc`/`Today`, instance `Provider`/`Clock`; composed as a field (`private readonly TestTime _time = new();`) with a one-line `CreateService` per test class, not a base class. Timestamp assertions are exact (`.Be(TestTime.NowUtc)`).
- **No Swagger UI** (built-in `AddOpenApi` only) and no manual token route: the API only accepts Web-signed delegated tokens. End-to-end checks are API tests through `RolePathApiFactory`, not manual calls.

## 3. Decisions made in chat

- **Scope revision (10 Dec 2026):** keep the two hosts and delegated tokens (removing the API project would cost 6–10 h and lose the Minimal API showcase; the per-feature API cost is 2–4 h in total). Keep all four remaining feature areas but thinner. Full list in the roadmap (S1–S11) and the spec change log.
- **Timebox per step:** 1.5× the roadmap estimate. If a step overruns, stop and decide what to cut instead of pushing on. First to go: the Upcoming section of the Follow-ups page, then seed data.
- **UI text is sentence case** ("Add company", "Work arrangement"). Partly applied: three job application dialog labels changed in PR #25; dialog titles and buttons ("Add Job Application", "Add Company", "Save changes") are still Title Case. Finish in 7.1 and update the tests that assert on that text.
- **Test-only JSON options mirror the API** (`TestJsonOptions` in `Tests.Shared`, `allowIntegerValues: false`). The API's `ConfigureHttpJsonOptions` has a comment pointing to it; change both together.
- **Unit wire-format tests** in `JobApplicationApiClientTests` use literal JSON (`HttpResponses.RawJson`) on purpose. Don't convert them to `Json<T>`.
- **Test renames** (`Subject_Condition_Result`, no "Should") apply going forward; rename an existing class when editing it substantially. Don't retrofit otherwise. Validator results are `Passes`/`Fails`; boundary theories with `expectedValid` are named for the limit (`JobUrl_AtMaximumLength_PassesUpTo2048`).

### 3.3 decisions (11 Dec 2026)

- **`AllowedNextStatuses` is a computed property on the response** (`=> ApplicationStatusTransitions.AllowedNext(Status)` in the record body), not an `init` property filled after loading. One line covers every response (list, details, create, update, status change); Mapperly and the projections don't change; the JSON still carries `allowedNextStatuses`. Trade-off: Web ignores the JSON value on deserialisation and recomputes it from `Status` with the same Domain table, identical while both hosts are deployed from the same code. The board card (4.1) uses the same one-liner.
- **Shared date rule:** `DateValidationRules.NotInTheFuture(clock)` (Application/Common/Validation) is the one place for "not later than the user's today" (lambda + `{PropertyName}` message); the details and status-change validators both use it.
- **Reopen removed (S1):** `ReopenApplicationCommand` and `ReopenAsync` deleted.

### 3.1 time zone decisions (9 Dec 2026)

- **D1 — Web has its own `IUserClock`.** The job application validators run in Web too (`AddEditJobApplicationDialog`), so both hosts need a clock. `IHttpContextAccessor` isn't used in Web because it isn't valid in interactive circuits (§3.5).
- **D1 refined (10 Dec 2026) — one clock, a zone source per host.** `UserClock` (Application) implements `IUserClock` once, composed from `TimeProvider`, `IUserTimeZoneSource` and `IOptions<UserClockOptions>`; it resolves the zone with `UserTimeZones.ResolveOrDefault` and converts `GetUtcNow()` to the user's date. Only the source differs: API `HttpContextUserTimeZoneSource` (reads `zoneinfo` from `HttpContext.User`); Web `CircuitUserTimeZoneSource`, set once per circuit by `UserTimeZoneCircuitHandler` (`OnCircuitOpenedAsync`). Composition instead of a base class, tested once. Registered by `AddUserClock<TSource>()` in Application. The Web source also serves local-time display (3.6, 5.3).
- **D2 — Configured fallback zone.** `UserClock:DefaultTimeZoneId`, checked with `ValidateOnStart` (appsettings: `Australia/Perth`). Bad *configuration* fails fast at startup; bad *user data* (missing, stale or unknown zone ids) falls back silently and never throws.
- **D3 — IANA ids only** (`Australia/Perth`), for the stored `TimeZoneId`, the cookie claim and the token claim. The Account page converts Windows ids from `GetSystemTimeZones()` with `TryConvertWindowsIdToIanaId`.

### Patterns settled in 3.1a (10 Dec 2026)

- **Static SSR forms that pre-fill from the database:** capture `var isFirstLoad = Input is null;` *before* `Input ??= new InputModel();` and pre-fill only when it's true. `??=` alone breaks for a value the user clears (an empty select posts back as `null`, and `??=` restores the stored value).
- **Scripts on static SSR pages:** use a custom element (`customElements.define`, `connectedCallback`) so the code runs after enhanced navigation too. Example: `Account/Shared/BrowserTimeZone.razor(.js)`.
- **Hidden fields are user input:** validate on the server (`UserTimeZones.TryResolve`) and fall back silently when the user can't see the field (Register); show an error when they chose the value (Profile).
- **Adding a parameter to an interface method:** prefer a required nullable parameter (`string? timeZoneId`) over an optional one, so the compiler finds every caller and each states its value.

## 4. Test lessons not in Part 5

- **Test each behaviour once, at the lowest layer that proves it** (scope revision, 10 Dec 2026). About 4–8 tests per step; the roadmap's "Testing" table lists the must-haves and what to skip.
- **Prove a test can fail.** Temporarily break the behaviour (remove a rule, change a base class) and check the test goes red. Several M2 tests passed for the wrong reason.
- **Before asserting absence, assert presence.** `NotContain`/`BeEmpty`/`BeNull` also pass when the thing was never there, so first assert the starting state (e.g. the "Archived" chip is shown before restoring).
- **Read the failure message.** `ContainSingle(predicate)` prints the collection it searched; check what was actually there (e.g. a snackbar with a different message) before concluding nothing was.
- **Arrange and assert the same failure.** `HttpRequestException` → `ApiErrorMessages.ConnectionFailed`; an `ApiException` 500 without a trace id → the component's own failure message.
- **Assert the problem `code`, not just the status**, when two failures share a status (`company_not_found` vs `job_application_not_found`; `invalid_status_transition` vs `concurrency_conflict`).
- **Don't seed states the system can't produce** (e.g. a user's application pointing at another user's company).
- **Builders set timestamps to `UtcNow`.** When asserting a timestamp changed, set a past value before seeding and compare with that, not with a `now` captured in the test.
- **`ValidCreate()`/`ValidUpdate()` with no arguments are validator-only** (random `CompanyId`/`Version`). Elsewhere use `ValidCreate(company.Id)` / `UpdateFor(entity)`.
- **Use builder parameters, not `with`, for values the builder exposes** (`JobApplicationResponses.Create(isArchived: true)`), and pass values the test depends on even when they match the default (`CompanyResponses.Create(name: "Lego")`).
- **Requests:** item routes are `{route}/{id}`; a wrong method or path gives 405, not 404.
- **Assert values, not objects.** `TryGetClaim` gives a `Claim`; compare `claim.Value`, and assert the Try method's `bool` instead of a separate null check (`jwt.TryGetClaim(type, out var claim).Should().BeTrue()`). Use `out _` when only presence matters.
- **One rule per test, even when copying a test.** Don't repeat another test's checks (signature, subject) in a new one; after removing code from a test, tidy what's left (`async` without `await`, names like `privateRsa` with no public key).
- **"Every item" assertions need `NotBeEmpty()` first**; uniqueness checks project to the key first (`Select(o => o.Id).Should().OnlyHaveUniqueItems()`), because records compare all properties.
- **Compare with computed expectations, not machine-specific numbers** (`HaveCount(TimeZoneOptions.All.Count)`); OS zone lists differ between Windows and Linux. Don't use `UTC`/`Etc/UTC` in tests or config: `Etc/UTC` doesn't resolve on Windows.
- **`Arg.Any` means "not this test's concern".** Use exact values in the test that *is* about an argument, so dropping it is caught.
- **Shared test setup:** xUnit creates a new class instance per test, so substitutes as instance fields plus small helpers (`CreateFactoryFor(params Claim[])` → `CreateFactory(identity)`) are safe and remove per-test boilerplate.
- **A test whose arrange matches the baseline builder adds nothing.** `ValidChangeStatus()` already has `AppliedOn`/`Note` null, so "when null, passes" tests only repeat `Command_WhenValid_Passes` (3.3). Boundary theories need only the limit and limit + 1.
- **Relative dates come from the clock under test** (`_clock.Today.AddDays(1)`), not a separate static field or the real clock.
- **Race scenarios must build the service on the context they're given** (`CreateService` method group or `ctx => CreateService(ctx)`); `_ => CreateService(context)` skips the interceptor, and `ActAsync`'s `HasRun` check fails.
- **Integration tests share one `DbContext` with the service:** read results back with `AsNoTracking()` (or clear the tracker), or a tracked query returns the object the service modified and "persisted" assertions pass without a save.
- **API tests' fallback zone is `Europe/London`** (`RolePathApiFactory`), not Perth: a client without `timeZoneId` gets London's today. Keep tests that aren't about dates free of dates (`ChangeStatusFor` leaves `AppliedOn` null).
- **A computed response property can't be asserted on a deserialised result** (`AllowedNextStatuses` is recomputed from `Status`); proving it is in the JSON needs the raw body.
- **When a status code surprises you, read the problem body** (`ReadValidationProblemAsync()` → `Errors`) before guessing.
- **Time-display tests use a zone that is neither the dev machine's (Perth) nor CI's (UTC)** (`America/New_York` via a second `IUserClock` registration), so server-time formatting fails everywhere.
- **Choose UTC times that fall on a different date in the test zone** (`02:00 UTC` is the previous evening in New York), so a missing conversion fails; midnight shifts the date unexpectedly and midday hides a missing conversion (`BoardCardDatesTests`, 4.2). Leave a comment saying why, so nobody "simplifies" the times.
- **Lambdas in `Arg.Is` that read from an `await using` context:** copy the value to a local first (`var today = context.Clock.Today;`) instead of suppressing "captured variable is disposed".
- **Named arguments for bare literals** (`GenerateToken(userId, timeZoneId: null)`).
- **bUnit / MudBlazor:**
  - Copy the component's `T` exactly from the markup for `Field<TComponent, TValue>` (`decimal?` ≠ `decimal`; enums here aren't nullable).
  - `GetState(x => x.…)` only works for `[Parameter]` properties (`Value`, `Label`); read component-set state from `Instance` (`ValidationErrors`, `Text`).
  - Form dialog save buttons are disabled until something changes, so a test must edit a field first, or a "nothing was sent" test passes trivially.
  - A click whose handler awaits a message box **or dialog** must not be awaited until it's answered (the test hangs: bUnit's `ClickAsync` completes when the handler does). Start the click, answer the dialog, then await the click: `OpenMenuItemAsync` returns the item unclicked for this (`JobApplicationDetailsTests.ChangeStatusViaDialogAsync`).
  - Stub `CompanyApiClient.GetAllAsync` in job application dialog tests (`StubCompanies`).
  - **Menus:** render `MudPopoverProvider` before the page; menu items appear in the provider, not the page (`.mud-menu-item`). Use `MenuTestExtensions.ChooseMenuItemAsync(popoverProvider, menuLabel, item)`; menus need an `AriaLabel` (`"Application actions"`, `"Change status"`). Use `RenderDialogProvider()` (not `Render<MudDialogProvider>()`).
  - **Snackbars:** assert on `context.Services.GetRequiredService<ISnackbar>().ShownSnackbars` (`Message` and `Severity`); no `MudSnackbarProvider` needed.

## 5. Workflow

- One branch per roadmap step, created from the latest `main` (`git switch main && git pull` first). PRs are squash-merged, so never reuse or branch from a merged branch: its old commits reappear in the next PR (3.3 was cut from the 3.2 branch; it only merged cleanly because nothing had changed since the squash).
- Run `git status` before pushing: untracked files (a new `.csproj`, a moved file) broke clean builds twice.
- Mention production changes, and unrelated tidy-ups, in the PR description when they ride along in a test PR.
- After each merged step, update the roadmap status.
- **Migrations:** only migrations that exist solely on your branch may be removed and regenerated; merged ones are fixed forward with a new migration. Check with `git diff --name-status origin/main -- '*Migrations*'` (only `A` lines are yours) before and after. Rename a property *before* its migration is applied anywhere; regenerate generated files, never edit them. A mixed local database ("duplicate column") is fixed by deleting the dev database.
- **Test classes are named `<ClassUnderTest>Tests`.** Besides consistency, a test class with the same name as the class it tests hides it (`JobApplicationDateRules.RequiresAppliedOn` resolved to the test class in 3.2).
- **Check what a copied template can't:** compare a copied endpoint's route with the spec's endpoint table (3.4 mapped `POST {id}` instead of `{id}/status`); check both sides of a comparison come from different sources (`fromStatus == application.ApplicationStatus` was always true); `nameof` in copied attributes must name the mapping's own types (4.1: `nameof(JobApplicationResponse.Status)` on the board mapping compiled, because `nameof` yields only the member name).
- **Run all test suites before every push, including small refactors** (3.6: switching the client to `AppRoutes` broke every URL; an existing client test would have caught it). Check `git diff` for changes you didn't mean (a field duplicated while adding scaffolding).
- **Reuse a rule only if it answers the same question.** `RequiresAppliedOn` ("must this status have a date?") looked like "which date does the card show?" but also covers Accepted and Rejected, so terminal cards showed "Applied" (4.2; it passed review). A pure function with a rule like this gets a small theory test.
- **Commit as soon as something goes green,** even as "wip": PRs are squash-merged, so small commits cost nothing on `main`, and a rollback becomes `git reflog` instead of a rewrite (an uncommitted test file was lost in 4.2).
- **Blazor: restart after structural Razor changes.** Hot reload can keep the old render tree when markup is wrapped or moved (the 4.2 progress bar "didn't render" until a full restart). "Address already in use" on start means an earlier instance is still running (a leftover `dotnet watch` or debug session): stop it, or `Stop-Process -Id <pid>`.
- **Run your IDE's reformat before committing** (`if (` spacing came up three times in 3.1a).
- **No trailing comma after the last entry** of collection, dictionary and object initialisers (style choice, 11 Dec 2026). Reviews don't flag it.
