# RolePath — Test Infrastructure Review

**Baseline:** `main` @ `1be78f5` (EH.6, PR #18), reviewed 6 Dec 2026.
**Status:** ✅ Steps 1–7 complete (PRs #19–#24, 6–8 Dec 2026). Step 8 (test naming) applied going forward. See Part 5 for what was built and the conventions new tests should follow.
**Scope:** every helper in the four test projects, both infrastructure files and private helper methods inside test classes.
**Verdict:** The building blocks are good (`RaceScenario`, `ComponentTestContext`, `FakeHttpMessageHandler`, `ApiClientTestFactory`, the `ProblemDetails` extensions). The problems are **duplication between projects with drifting defaults**, **three naming conventions**, and **repeated arrange code** that Milestone 3 would multiply. Fix it now, before the workflow tests arrive.

Legend: 🔴 bug or correctness risk · 🟡 inconsistency worth fixing · 🟢 extraction opportunity

---

## Part 1 — Bugs and correctness risks

| # | Where | Problem | Fix |
|---|---|---|---|
| T1 🔴 | `Integration/Infrastructure/Persistence/RaceScenario.cs` | `public async ValueTask DisposeAsync() => _serviceContext.DisposeAsync();` is an `async` method whose body *returns* a `ValueTask` without awaiting it. The disposal isn't awaited (CA2012), so the service context may not be disposed when the test ends. | Drop `async`: `public ValueTask DisposeAsync() => _serviceContext.DisposeAsync();` |
| T2 🔴 | `Api/Infrastructure/RolePathApiFactory.InitialiseDatabaseAsync` | Still uses `EnsureCreatedAsync()`. Integration tests use `MigrateAsync()`. API tests therefore run against the **model's** schema, not the **migrations'**, which is the gap that hid the empty-migration bug. (It's currently masked because startup runs `MigrateAsync` in Development first.) | Use `MigrateAsync()`, so both projects build the schema the way production does. |
| T3 🟡 | `Integration/.../JobApplicationServiceTests.UpdateApplicationCommand` | Sets `Version = Guid.NewGuid()`, the same trap as the API stale-version test. Every caller has to remember `with { Version = … }`. | Replace with a builder that takes the seeded entity (Part 3, `JobApplicationCommands.UpdateFor`). |
| T4 🟡 | `Api/Helpers/TestDataFactory.CreateJobApplication` | Seeds `SalaryPeriod = Hourly` with no amounts. Production validation requires amounts and period together, so the seeded entity is in a state the API can't produce, and copying it into a command (`UpdateCommandFor`) yields an *invalid* command. | Default to no salary at all; let tests opt in. |
| T5 🟡 | Company builders | `NormalisedName` is computed by hand: `Trim().ToUpperInvariant()` (API) vs `ToUpperInvariant()` (Integration). If production normalisation changes (e.g. collapsing spaces), seeded data silently stops matching real data. | Call `CompanyNameNormaliser.Normalise(name)` in the builder. |
| T6 🟡 | `Component/.../DeleteCompanyDialogTests` | `ITestOutputHelper _output` and `_output.WriteLine(provider.Markup)` left over from debugging. | Remove. |

---

## Part 2 — Inconsistencies (pick one standard each)

### 2.1 Folder layout

| Project | Today |
|---|---|
| Api.Tests | `Helpers/TestDataFactory.cs` + `Infrastructure/*` |
| Integration.Tests | everything in `Infrastructure/`, plus **tests** in `Infrastructure/` (`SqliteTestDbContextFactoryTests`) and `Infrastructure/Persistence/` (`DateTimePersistenceTests`), while `MigrationTests` is in `Persistence/`; `RaceScenario` in a subfolder, its `BeforeSaveInterceptor` not |
| UnitTests | `Helpers/ValidationAssert.cs`, `Infrastructure/WebJwtOptionsFactory.cs`, command factories inside feature folders (`Application/Companies/CompanyCommandFactory.cs`), `ApiClientTestFactory`/`FakeHttpMessageHandler` inside `Web/ApiClients/` |
| Component.Tests | `Infrastructure/` only (fine) |

**Standard (every project):**

```text
<Project>/
├── <Feature folders>/          tests only, mirroring src
├── Infrastructure/             hosts, contexts, fakes, interceptors, scenario helpers, assertion extensions
└── TestData/                   builders for entities, commands and responses
```

Moves: `Api/Helpers/TestDataFactory` → `TestData/`; Integration `SqliteTestDbContextFactoryTests` and `DateTimePersistenceTests` → `Persistence/` (next to `MigrationTests`); `RaceScenario` → `Infrastructure/` (next to `BeforeSaveInterceptor`); UnitTests command factories → `TestData/`, `ValidationAssert` → `Infrastructure/`, `ApiClientTestFactory` + `FakeHttpMessageHandler` → `Infrastructure/`.

### 2.2 Builder naming

| Today | Where |
|---|---|
| `TestDataFactory.CreateTestUser/CreateCompany/CreateJobApplication` | Api |
| `UserTestData.Create`, `CompanyTestData.Create`, `JobApplicationTestData.Create` | Integration |
| `CompanyTestData.CreateResponse`, `ApplicationTestData.CreateResponse` | Component (same class name as Integration's, different type) |
| `CompanyCommandFactory.CreateValidCreateCommand`, `JobApplicationCommandFactory.CreateCommand` | Unit |
| private `CreateCommandFor`/`UpdateCommandFor` | Api test class |
| private `CreateApplicationCommand`/`UpdateApplicationCommand` | Integration test class |

**Standard:** one class per *thing being built*, named for it, with `Create…` methods:

| Builds | Class | Methods |
|---|---|---|
| entities | `UserTestData`, `CompanyTestData`, `JobApplicationTestData` | `Create(...)` |
| commands | `CompanyCommands`, `JobApplicationCommands` | `ValidCreate(...)`, `ValidUpdate(...)`, `UpdateFor(entity)` |
| responses (component tests) | `CompanyResponses`, `JobApplicationResponses` | `Create(...)` |

Use `JobApplication`, not `Application`, everywhere (matches the domain; "Application" collides with the layer name).

### 2.3 Visibility and modifiers

Mixed `public`/`internal`, and `TestDbContextOptions` is a non-static class with only static members. **Standard:** helpers `internal static class`; fixtures/contexts `internal sealed class` (or `public sealed` only where xUnit or bUnit requires public).

### 2.4 Test method naming

| Project | Dominant style |
|---|---|
| Integration | `GetByIdAsync_WhenCompanyDoesNotExist_ShouldReturnNull` |
| Api | mixed: `Update_WithStaleVersion_ReturnsConflict` and `CompanyEndpoints_WhenUnauthenticated_ShouldReturnUnauthorized` |
| Component | `WhenCompaniesExist_DisplaysCompanies` (no subject) |
| Unit | mixed |

**Standard:** `Subject_Condition_Result`, no "Should":
- services: `GetByIdAsync_WhenCompanyBelongsToAnotherUser_ReturnsNull`
- endpoints: `Update_WithStaleVersion_ReturnsConflict`
- components: subject is the interaction or render, e.g. `Save_WhenConcurrencyConflict_ShowsCatalogMessage`, `Load_WhenNotFound_RequestsNotFoundPage`

Rename with the IDE; it's mechanical. If you'd rather not rename 200 tests now, apply the standard to all **new** tests and rename a class whenever you edit it substantially.

### 2.5 Seeding

- Api: `DatabaseSeeder.SeedAsync(factory, context => { … })`.
- Integration: one seeder per entity (`UserTestSeeder`, `CompanyTestSeeder`, `JobApplicationTestSeeder`) **plus** a private `SeedApplicationsAsync` in `JobApplicationServiceTests`.

**Standard:** one generic seeding call per host, accepting entities:
- Integration: `await database.SeedAsync(user, company, application)` on `SqliteTestDbContextFactory` (adds each entity, saves once).
- Api: `await factory.SeedAsync(user, company, application)` on `RolePathApiFactory` (same shape; replaces `DatabaseSeeder`).

Entities come from the builders, so per-entity seeders become unnecessary.

### 2.6 Reading problem responses (Api)

`ReadFromJsonAsync<ProblemDetails>()` appears with and without `TestJsonOptions`, and `HttpValidationProblemDetails` the same. **Standard:** two extensions in `Infrastructure/HttpResponseTestExtensions.cs` that always use the right options:

```csharp
public static Task<ProblemDetails?> ReadProblemAsync(this HttpResponseMessage response)
public static Task<HttpValidationProblemDetails?> ReadValidationProblemAsync(this HttpResponseMessage response)
```

### 2.7 Component tests ignore the context's substitutes

`ComponentTestContext` provides `CompanyApiClient` and `ApplicationApiClient`, but the page tests create their own (`Substitute.For<ICompanyApiClient>()` 20 times) and register them again. Two substitutes for the same interface is exactly how the "configured one client, asserted on another" mistakes happened. **Standard:** always use `context.CompanyApiClient` / `context.ApplicationApiClient`. Also register the four validators the same way (instances, or types — not both styles).

---

## Part 3 — Extraction opportunities

### 3.1 🟢 A shared test library: `RolePath.Tests.Shared`

The same entities and commands are built in three projects with drifting defaults (T4, T5, titles "Software Developer" vs "Software Engineer", different timestamps). A small class library referenced by Unit, Integration and Api tests removes that:

```text
tests/RolePath.Tests.Shared/
└── TestData/
    ├── UserTestData.cs
    ├── CompanyTestData.cs
    ├── JobApplicationTestData.cs
    ├── CompanyCommands.cs
    └── JobApplicationCommands.cs
```

References `Domain`, `Application` and `Infrastructure` (for `ApplicationUser`). No test framework packages needed.

**Builder shape for Milestone 3** — optional parameters for what tests vary most, `with`/object initialisers for the rest:

```csharp
public static JobApplication Create(
    string userId,
    Guid companyId,
    string jobTitle = "Software Developer",
    ApplicationStatus status = ApplicationStatus.Interested,
    DateOnly? appliedOn = null,
    bool isArchived = false)
```

Status and `AppliedOn` are what nearly every Milestone 3 test will set; making them parameters avoids the "set properties after creating" pattern you used for the AppliedOn test. Consider validating in the builder that a status requiring a date has one (throw an `ArgumentException`), so tests can't seed impossible data by accident.

```csharp
public static UpdateJobApplicationCommand UpdateFor(JobApplication application)   // copies current values + Version
public static CreateJobApplicationCommand ValidCreate(Guid companyId)
```

`UpdateFor` replaces both `UpdateCommandFor` (Api) and `UpdateApplicationCommand` (Integration), and fixes T3. Milestone 3 adds `ChangeStatusFor(application, target)` and `ReopenFor(application, target, reason)` here.

### 3.2 🟢 `RolePathApiFactory.CreateAsync()` (Api)

Every one of the 28 API tests starts with:

```csharp
await using var factory = new RolePathApiFactory();
await factory.InitialiseDatabaseAsync();
```

Mirror `SqliteTestDbContextFactory.CreateAsync()`: a static `CreateAsync()` that constructs the factory and migrates the database (fixes T2), so a test can't forget the second line. Add `factory.CreateAuthenticatedClient(userId)` as an instance method, replacing the static `AuthenticatedTestClient.Create(factory, userId)`, and `factory.SeedAsync(...)` (2.5).

### 3.3 🟢 One token generator (Api)

`AuthenticationEndpointTests.GenerateTestToken` duplicates `TestTokenGenerator.Generate` (only `NotBefore` differs). Add an optional `notBefore` parameter to `TestTokenGenerator` and delete the private copy.

### 3.4 🟢 Dialog helpers (Component)

Repeated across the four dialog test classes:

| Pattern | Occurrences |
|---|---|
| `FindAll(".mud-dialog-actions button").Single(b => b.TextContent.Trim() == …)` | 19 |
| `FindComponents<MudTextField<string>>().Single(f => f.Instance.Label == …)` + `ValueChanged.InvokeAsync` | 10 |
| `provider.InvokeAsync(() => dialogService.ShowAsync<T>(title, parameters))` | in every test |
| `WaitForElement(".mud-dialog")` | only some tests |

Extract to `Infrastructure/DialogTestExtensions.cs`:

```csharp
public static async Task<IDialogReference> OpenDialogAsync<TDialog>(
    this IRenderedComponent<MudDialogProvider> provider, IDialogService dialogService,
    string title, DialogParameters<TDialog>? parameters = null) where TDialog : IComponent
// shows the dialog AND waits for .mud-dialog, so every test gets the timing fix

public static IElement DialogButton(this IRenderedComponent<MudDialogProvider> provider, string text)
// WaitForAssertion + Single, with an error message listing the buttons found

public static Task SetTextFieldAsync(this IRenderedComponent<MudDialogProvider> provider, string label, string? value)
// with the "No text field labelled X. Found: …" message
```

Optionally move `Render<MudDialogProvider>()` and resolving `IDialogService` into `ComponentTestContext` (`context.RenderDialogProvider()` / `context.DialogService`).

### 3.5 🟢 Page test arrange (Component)

`CompaniesTests` and `JobApplicationsTests` repeat "configure the client, render the page, wait". After 2.7, a small helper per page, or a generic `context.RenderPage<TPage>(parameters)`, covers it. Lower priority than 3.4.

### 3.6 🟢 JSON helpers (Unit)

`JobApplicationApiClientTests` has private `JsonResponse(...)` and `ApplicationJson(...)`, and `ApiResponseHandlerTests` builds Problem Details responses inline many times. Move to `Infrastructure/HttpResponses.cs`:

```csharp
public static HttpResponseMessage Json(HttpStatusCode status, string json)
public static HttpResponseMessage Problem(HttpStatusCode status, string? code = null, string? traceId = null,
    IDictionary<string, string[]>? errors = null)
```

`Problem(...)` replaces the repeated "new ProblemDetails, set extensions, JsonContent.Create with problem+json" blocks.

### 3.7 Keep as is

`RaceScenario` + `BeforeSaveInterceptor` (after T1), `TestDbContextOptions` (make static), `ApiCallRunnerTests.ApiError(...)` (local and right-sized), `ThrowSwitch`/`ThrowingComponent`, `WebJwtOptionsFactory`, `ValidationAssert`.

---

## Part 4 — Suggested order

Each step keeps the suites green; commit after each.

1. **T1, T2, T6** — three small fixes.
2. **`RolePath.Tests.Shared`** with entity builders and command builders (3.1), including T3–T5. Switch Integration and Api to it; delete their copies and the private command methods. Switch Unit's command factories.
3. **Api fixture** — `RolePathApiFactory.CreateAsync()`, `CreateAuthenticatedClient`, `SeedAsync`, `ReadProblemAsync`/`ReadValidationProblemAsync`, single token generator (3.2, 3.3, 2.5, 2.6).
4. **Integration seeding** — `database.SeedAsync(...)`; delete the per-entity seeders and `SeedApplicationsAsync` (2.5).
5. **Component** — use the context's substitutes everywhere (2.7), dialog extensions (3.4).
6. **Unit** — `HttpResponses` helpers (3.6).
7. **Folders and visibility** (2.1, 2.3) — pure moves; do in one commit so the diff is easy to review.
8. **Naming** (2.4) — now, or apply going forward.

Steps 1–3 matter most for Milestone 3. Steps 6–8 are tidy-ups that can be done when convenient.

---

## Part 5 — Outcome (8 Dec 2026)

| Step | PR | Result |
|---|---|---|
| 1. T1, T2, T6 | #19 | `RaceScenario.DisposeAsync` fixed; Api tests migrate (`MigrateAsync`); debug output removed. |
| 2. Shared builders | #19, #20 | `RolePath.Tests.Shared` created. T3–T5 fixed. |
| 3. Api fixture | #20 | `RolePathApiFactory.CreateAsync()` (private ctor), `CreateAuthenticatedClient`, `SeedAsync(params object[])`, `ReadProblemAsync`/`ReadValidationProblemAsync`/`ReadJsonAsync<T>`, single `TestTokenGenerator`. |
| 4. Integration seeding | #21 | `DbContextExtensions.SeedAsync` (add, save, **clear tracker**); per-entity seeders deleted. |
| 5. Component | #22 | Context substitutes only; `RenderDialogProvider()`, `StubDialogResult<TDialog>()`; `DialogTestExtensions` (`OpenDialogAsync`, `DialogButton`, `TextField`, `SetTextFieldAsync`). Production: blank title on the nested Add Company dialog fixed; `AddEditJobApplicationDialog` renamed. |
| 6. Unit HTTP helpers | #23 | `HttpResponses` (`Json<T>`, `RawJson`, `Problem`, `Text`, `Empty`); `ApiClientTestFactory.Create…Client`; `TestJsonOptions` and `TestRoutes` moved to `Tests.Shared`. |
| 7. Folders and visibility | #24 | Layout and `internal sealed/static` standard applied everywhere; Api route constants replaced by `TestRoutes`. |
| 8. Naming | — | **Deferred:** new tests use `Subject_Condition_Result`; rename an existing class when editing it substantially. |

### Differences from the original plan
- Entity builders are named `TestUser`, `TestCompany`, `TestJobApplication` (not `…TestData`).
- Integration seeding is an extension on `ApplicationDbContext`, not a method on the factory, so race tests can seed through another context.
- `TestJsonOptions` (with `allowIntegerValues: false`, matching the API) and `TestRoutes` are shared, not per project.

### Conventions for new tests (Milestone 3 onwards)
- **Arrange data with builders, seed once.** `TestUser/TestCompany/TestJobApplication.Create(...)`, then `context.SeedAsync(...)` / `factory.SeedAsync(...)`. Set any timestamps *before* seeding. Spread lists with `[.. items]`.
- **After `SeedAsync`, seeded objects are detached.** Read values from them; to change a row in a race, load it through the competing context.
- **Commands:** `JobApplicationCommands.UpdateFor(entity)` (copies `Version`) for service/API tests; parameterless `ValidCreate()`/`ValidUpdate()` only in validator tests. Add `ChangeStatusFor`/`ReopenFor` here in M3.
- **State the values a test depends on** (`with { Name = "Nike" }`), even when a builder default matches.
- **Use named arguments** where two parameters share a type (`TestCompany.Create(userId: …, name: …)`).
- **One reason to fail:** in ownership tests, only the ownership should be wrong (own company, correct `Version`).
- **Component:** use `context.CompanyApiClient` / `context.JobApplicationApiClient`; open dialogs with `OpenDialogAsync` (it waits); `StubDialogResult` for page-refresh tests.
- **Unit HTTP:** `HttpResponses.Json<T>` for behaviour tests; `RawJson` only for the wire-format tests in `JobApplicationApiClientTests`.
- **Naming:** `Subject_Condition_Result`, no "Should".
