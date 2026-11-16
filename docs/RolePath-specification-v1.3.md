# RolePath

## Software Requirements and Technical Specification

**Version:** 1.3
**Status:** Proposed implementation baseline
**Target:** Single-user experience per account, supporting multiple independent user accounts

---

## 1. Project overview

### 1.1 Purpose

RolePath is a web application that allows users to manage their job search in one place.

Users can record job opportunities, track their progress through recruitment, manage interviews, schedule follow-ups and analyse their application activity.

The application is intended to demonstrate intermediate-level .NET engineering skills through a realistic business domain rather than a large collection of unrelated features.

### 1.2 Primary objectives

1. Provide a central record of job applications and their associated information.
2. Track application progress through a defined recruitment lifecycle.
3. Preserve a history of application status changes.
4. Provide a Kanban board for managing the recruitment pipeline.
5. Track interviews and follow-up activities.
6. Display useful job-search statistics.
7. Secure each user's information using authentication and ownership checks.

### 1.3 Out of scope for the initial release

The first release will not include:

- AI-generated cover letters or CV analysis.
- Automatic importing or scraping of job advertisements.
- Email integration or automatic sending.
- Push notifications or scheduled background email reminders.
- Calendar synchronisation.
- File attachments and CV version management.
- Multiple users collaborating on the same job search.
- Complex analytics or third-party reporting services.

These can be considered after the core application is complete.

---

## 2. Technology stack and hosting

| Layer | Technology |
| --- | --- |
| Frontend | Blazor Web App with Interactive Server rendering (`RolePath.Web`) |
| Web API | ASP.NET Core Minimal APIs (`RolePath.Api`) |
| Language | C# |
| ORM | Entity Framework Core |
| Database | SQLite |
| Authentication | ASP.NET Core Identity for web sign-in; short-lived server-side delegated bearer tokens for Web-to-API requests |
| Authorisation | ASP.NET Core policy-based authorisation and per-user ownership checks |
| Validation | FluentValidation |
| API documentation | ASP.NET Core OpenAPI |
| Logging | `ILogger<T>` |
| Unit testing | xUnit and FluentAssertions |
| Integration testing | xUnit, `WebApplicationFactory`, EF Core with SQLite in-memory |
| UI testing | bUnit |
| Source control | Git / GitHub |

### Architecture decisions

- Use a **modular monolith** with explicit presentation, application, domain and infrastructure boundaries.
- Deploy **two separate ASP.NET Core hosts**, `RolePath.Web` and `RolePath.Api`, which can be run and deployed independently. They share application and infrastructure libraries and the same persistent database, but do not share an in-process request pipeline.
- **All business-data reads and writes initiated by Blazor go through the REST API** using a server-side typed `HttpClient`. Blazor components never call `JobApplicationService`, other business services or `DbContext` directly.
- The API owns request validation, user ownership enforcement, business-use-case execution and persistence operations.
- Use ASP.NET Core Identity cookies for the browser-facing web experience. For authenticated server-to-server calls, use a **short-lived, signed, per-user delegated access token**, generated and held server-side by the trusted Web host and validated by the API. The token's `sub` identifies the signed-in user; it is never sent to browser JavaScript.
- Do not expose a general-purpose token-issuance endpoint in the initial release. External third-party API clients and public API token management are out of scope.
- Avoid microservices, CQRS, MediatR, generic repositories and extra messaging infrastructure without a specific requirement.

### Hosting and configuration

- `RolePath.Web` and `RolePath.Api` each have independent startup configuration, HTTPS endpoints, health checks and logging.
- `RolePath.Web` has a configured `RolePathApi:BaseUrl` and calls the API over HTTPS.
- `RolePath.Api` owns the EF Core business-data access path. The Web host also accesses the Identity store for login/registration only, **not** for job-tracking data. Both use the same SQLite database during local development; concurrent multi-process SQLite access requires normal busy-timeout/retry consideration. A server database such as PostgreSQL is a deployment option if the workload grows.
- Secret signing keys, database credentials if any, and production secrets must be externalised from source control.
- An HTTP reverse proxy may publish Web and API under one public origin, but they remain separate host processes. The API need not be publicly accessible for the first release; restricting ingress to the Web host is preferable.

---

## 3. Application architecture

### 3.1 Logical architecture

```text
Browser
   |  HTTPS + ASP.NET Core Identity cookie
   v
RolePath.Web (Blazor Interactive Server)
   |  Typed HttpClient; HTTPS; short-lived delegated user token
   v
RolePath.Api (Minimal APIs)
   |  Authentication, ownership, validation, Problem Details
   v
RolePath.Application (use cases, DTOs, business rules)
   |
   v
RolePath.Domain (entities, enums, transitions)

RolePath.Api --> RolePath.Infrastructure --> SQLite
RolePath.Web --> Identity persistence (account operations only)
```

The browser interacts with Blazor via normal HTTP and the Interactive Server circuit. The browser does **not** call the API directly or receive API bearer tokens. The Web host acts as a server-side client to the API.

### 3.2 Solution structure

```text
RolePath/
├── src/
│   ├── RolePath.Web/
│   │   ├── Components/
│   │   │   ├── Pages/
│   │   │   └── Shared/
│   │   ├── Authentication/
│   │   ├── ApiClients/
│   │   ├── Security/
│   │   └── Program.cs
│   ├── RolePath.Api/
│   │   ├── Endpoints/
│   │   ├── Authentication/
│   │   ├── ErrorHandling/
│   │   └── Program.cs
│   ├── RolePath.Application/
│   │   ├── Applications/
│   │   ├── Companies/
│   │   ├── Interviews/
│   │   ├── FollowUps/
│   │   ├── Dashboard/
│   │   └── Contracts/
│   ├── RolePath.Domain/
│   │   ├── Entities/
│   │   └── Enums/
│   └── RolePath.Infrastructure/
│       ├── Persistence/
│       ├── Configurations/
│       └── Identity/
├── tests/
│   ├── RolePath.UnitTests/
│   ├── RolePath.IntegrationTests/
│   ├── RolePath.Api.Tests/
│   └── RolePath.ComponentTests/
├── docs/
│   └── specification.md
└── RolePath.slnx
```

`RolePath.Application` may contain the DTO types shared by API responses and the Web's typed client. Keep HTTP-specific endpoint logic and UI-specific form models in their respective host projects.

### 3.3 Responsibilities and dependencies

**RolePath.Domain** — Domain entities, enums and domain-specific invariants; no dependency on Blazor, ASP.NET Core or EF Core.

**RolePath.Application** — Use cases, command/query DTOs, service interfaces, validation and result semantics. It depends on Domain; it must not depend on Web or Api.

**RolePath.Infrastructure** — EF Core context, entity mappings, migrations, Identity persistence and implementations of application persistence abstractions. It depends on Domain and Application as needed.

**RolePath.Api** — HTTP endpoints and binding, authentication of delegated tokens, per-user authorisation, validation responses, OpenAPI, exception mapping and calling application services. It composes Infrastructure via DI.

**RolePath.Web** — Blazor pages, Identity sign-in UI, view models, UI state and typed HTTP API clients. It does not reference Infrastructure for business-data access and does not query the business DbContext; its Identity account infrastructure is limited to registration, sign-in and account operations.

### 3.4 API-only data access contract

- All operations for companies, applications, status history, interviews, follow-ups and dashboard use `RolePath.Api` HTTP endpoints, including SSR initial loads and Interactive Server event handlers.
- Use typed clients such as `IApplicationsApiClient` and `ICompaniesApiClient` in Web. These clients handle serialisation, HTTP errors and cancellation; they contain no business rules.
- API endpoints call application services, which enforce business rules regardless of which API client invokes them.
- No alternative direct-to-DbContext data path may exist in Web for job-tracking data.

### 3.5 Server-to-server authentication flow

1. The user authenticates to `RolePath.Web` using ASP.NET Core Identity. The Web host issues a secure, HttpOnly, SameSite-protected authentication cookie to the browser.
2. During an authenticated server-side API call, Web resolves the **current circuit/user identity** through a circuit-appropriate authenticated-user service, not by assuming `HttpContext` is available during an Interactive Server event.
3. The trusted Web host produces a **short-lived signed delegated access token** containing the user's Identity ID (`sub`), `iss`, `aud`, `iat`, `nbf`, `exp` and a unique `jti`. Recommended lifetime: up to five minutes; mint per call or cache only in strictly user-scoped server memory until near expiry. Tokens and signing credentials never enter browser storage or client-side JavaScript.
4. A named/typed `HttpClient` attaches `Authorization: Bearer <token>` for that user's outgoing request to the API. Never use singleton mutable default headers for per-user credentials, and prevent cached tokens from being shared across circuits or users.
5. The API verifies issuer, audience, signature, expiry, signing algorithm and authenticated subject; it reads the user ID from the **validated principal**, not from a client-supplied user ID.
6. The API checks record ownership on **every** business query and mutation. Missing/invalid tokens result in `401`; authenticated callers without permission receive `403` where appropriate; other users' record IDs may return `404` to avoid disclosure.
7. Sign-out invalidates the Web cookie/session and stops new delegated API calls. A token already issued may remain valid until its short expiry; avoid long-lived credentials and rotate signing keys using deployment-managed secrets.

**Implementation choice:** Use an asymmetric signing key pair (for example RS256): the private key is available only to the trusted Web host, and the API validates with the public key. The API accepts only this configured issuer/audience. Do not reuse Identity cookie values as bearer tokens or put a signing secret in the browser. Protect Web login/account endpoints against CSRF, and apply HTTPS to both hops.

The Web host is a trusted token issuer for its own authenticated users; this is **not a general OAuth/OIDC provider**. If third-party/mobile clients or independently managed authorization services are required later, revisit this with a standard OIDC/OAuth architecture.

---

## 4. Domain model

### 4.1 Entity relationships

```text
ApplicationUser
    |
    +---- Companies
    |        |
    |        +---- JobApplications
    |
    +---- JobApplications
                |
                +---- ApplicationStatusHistory
                |
                +---- Interviews
                |
                +---- FollowUps
```

Every company and job application belongs to one authenticated user.

Child records are accessed through the owning job application. Business entities may have navigation properties to other **domain entities**, but they do not reference `ApplicationUser`, which resides in `RolePath.Infrastructure`. Ownership relationships use scalar `UserId` foreign keys and navigation-free EF Core mappings. Navigation properties are for ORM relationship traversal, not for bypassing ownership checks.

### 4.2 Entity: ApplicationUser

Use ASP.NET Core Identity rather than creating a custom authentication system.

| Property     | Type     | Notes                        |
| ------------ | -------- | ---------------------------- |
| Id           | string   | Identity-managed primary key |
| Email        | string   | Unique account email         |
| DisplayName  | string?  | Optional                     |
| CreatedAtUtc | DateTime | Account creation timestamp   |

Passwords and authentication credentials are managed by Identity.

Each user's job-search information is private.

**Navigation properties:** None are required between `ApplicationUser` and the business entities. The `Company.UserId` and `JobApplication.UserId` foreign keys are mapped to `ApplicationUser.Id` in Infrastructure using navigation-free relationships, preserving the Domain project's independence from ASP.NET Core Identity.

### 4.3 Entity: Company

Represents an employer or recruitment organisation associated with job opportunities.

| Property       | Type     | Required | Rules                         |
| -------------- | -------- | -------- | ----------------------------- |
| Id             | Guid     | Yes      | Primary key                   |
| UserId         | string   | Yes      | Owner                         |
| Name           | string   | Yes      | 2–150 characters              |
| NormalizedName | string   | Yes      | Internal comparison key       |
| WebsiteUrl     | string?  | No       | Valid absolute HTTP/HTTPS URL |
| Location       | string?  | No       | Maximum 200 characters        |
| Notes          | string?  | No       | Maximum 2,000 characters      |
| CreatedAtUtc   | DateTime | Yes      | UTC                           |
| UpdatedAtUtc   | DateTime | Yes      | UTC                           |

**Navigation properties**

| Property | Type | Relationship |
| --- | --- | --- |
| JobApplications | `ICollection<JobApplication>` | One company to many job applications; initialise to an empty collection |

No `ApplicationUser` navigation property is defined. `UserId` is the required owner foreign key.

**Business rules**

- Company names must be unique per user, using case-insensitive comparison after trimming whitespace.
- Different users may create companies with the same name.
- A company may have multiple job applications.
- A company with associated job applications cannot be deleted until those applications are reassigned or deleted.
- Changing a company's name does not affect its existing applications.

### 4.4 Entity: JobApplication

The central entity of the system.

| Property        | Type              | Required | Rules                                             |
| --------------- | ----------------- | -------- | ------------------------------------------------- |
| Id              | Guid              | Yes      | Primary key                                       |
| UserId          | string            | Yes      | Owner                                             |
| CompanyId       | Guid              | Yes      | Existing company owned by same user               |
| JobTitle        | string            | Yes      | 2–150 characters                                  |
| JobUrl          | string?           | No       | Absolute HTTP/HTTPS URL, maximum 2,048 characters |
| Location        | string?           | No       | Maximum 200 characters                            |
| WorkArrangement | WorkArrangement   | Yes      | Defaults to Unspecified                           |
| EmploymentType  | EmploymentType    | Yes      | Defaults to Unspecified                           |
| Status          | ApplicationStatus | Yes      | Defaults to Interested                            |
| AppliedOn       | DateOnly?         | No       | Required after the application reaches Applied    |
| SalaryMin       | decimal?          | No       | Non-negative                                      |
| SalaryMax       | decimal?          | No       | Must be at least SalaryMin                        |
| SalaryCurrency  | string?           | No       | Three-letter currency code                        |
| SalaryPeriod    | SalaryPeriod?     | No       | Hourly or Annual                                  |
| Notes           | string?           | No       | Maximum 10,000 characters                         |
| IsArchived      | bool              | Yes      | Defaults to false                                 |
| CreatedAtUtc    | DateTime          | Yes      | UTC                                               |
| UpdatedAtUtc    | DateTime          | Yes      | UTC                                               |
| Version         | Guid              | Yes      | Optimistic concurrency token                      |

**Navigation properties**

| Property | Type | Relationship |
| --- | --- | --- |
| Company | `Company` | Required reference; `CompanyId` is the foreign key |
| StatusHistory | `ICollection<ApplicationStatusHistory>` | One application to many history entries |
| Interviews | `ICollection<Interview>` | One application to many interviews |
| FollowUps | `ICollection<FollowUp>` | One application to many follow-ups |

Use `= null!;` for the required `Company` reference when using EF Core materialisation, and initialise each collection to an empty collection. Do not define an `ApplicationUser` navigation property: `UserId` identifies the owner.

**ApplicationStatus**

`ApplicationStatus` is a domain enum defined in `RolePath.Domain/Enums/ApplicationStatus.cs`. The same type is used by `JobApplication.Status`, `ApplicationStatusHistory.FromStatus` and `ApplicationStatusHistory.ToStatus`.

```csharp
namespace RolePath.Domain.Enums;

public enum ApplicationStatus
{
    Interested = 0,
    Applied = 1,
    Interviewing = 2,
    Offered = 3,
    Accepted = 4,
    Rejected = 5,
    Withdrawn = 6
}
```

`Interested` is the default for a new application. `Accepted`, `Rejected` and `Withdrawn` are terminal statuses. Valid transitions, including reopening terminal applications, are defined in Section 5; the numeric enum values do not determine permitted transitions. The REST API represents these values as strings, as specified in Section 6.1; use a consistent JSON enum naming policy.

**WorkArrangement**

- Unspecified
- OnSite
- Hybrid
- Remote

**EmploymentType**

- Unspecified
- FullTime
- PartTime
- Contract
- Casual
- Internship

**SalaryPeriod**

- Hourly
- Annual

**Business rules**

- A job application must belong to an existing company.
- The company must belong to the authenticated user.
- Multiple applications to the same company are permitted.
- The same job title may appear more than once, since users may reapply.
- If either salary amount is provided, currency and period must also be provided.
- If both salary values are provided, minimum cannot exceed maximum.
- `AppliedOn` cannot be later than the current date when entering an applied or later status.
- Archiving does not change the application's recruitment status.
- Archived applications remain available in history and can be restored.
- Deleting an application requires confirmation and deletes its associated interviews, follow-ups and status history.

### 4.5 Entity: ApplicationStatusHistory

Preserves the history of recruitment status changes.

| Property         | Type               | Required | Rules                    |
| ---------------- | ------------------ | -------- | ------------------------ |
| Id               | Guid               | Yes      | Primary key              |
| JobApplicationId | Guid               | Yes      | Parent application       |
| FromStatus       | ApplicationStatus? | No       | Null for initial entry   |
| ToStatus         | ApplicationStatus  | Yes      | New status               |
| ChangedAtUtc     | DateTime           | Yes      | UTC timestamp            |
| Note             | string?            | No       | Maximum 1,000 characters |

**Navigation properties**

| Property | Type | Relationship |
| --- | --- | --- |
| JobApplication | `JobApplication` | Required reference to the parent; `JobApplicationId` is the foreign key |

Use `= null!;` for the required reference when using EF Core materialisation.

**Business rules**

- Creating an application creates an initial history entry.
- Every successful status change creates exactly one history record.
- Updating unrelated fields does not create a history record.
- Setting a status to its existing value does not create a new record.
- Existing history records are immutable through the application.
- History is returned chronologically, with a consistent tie-breaker when timestamps are equal.
- Status updates and history insertion occur in the same database transaction.

### 4.6 Entity: Interview

Represents a scheduled or completed recruitment interview.

| Property             | Type            | Required | Rules                                    |
| -------------------- | --------------- | -------- | ---------------------------------------- |
| Id                   | Guid            | Yes      | Primary key                              |
| JobApplicationId     | Guid            | Yes      | Parent application                       |
| InterviewType        | InterviewType   | Yes      | Phone, Video, InPerson, Technical, Other |
| ScheduledStartUtc    | DateTime        | Yes      | UTC                                      |
| DurationMinutes      | int?            | No       | 1–480                                    |
| Interviewer          | string?         | No       | Maximum 200 characters                   |
| LocationOrMeetingUrl | string?         | No       | Maximum 2,048 characters                 |
| Status               | InterviewStatus | Yes      | Scheduled, Completed, Cancelled          |
| Notes                | string?         | No       | Maximum 5,000 characters                 |
| CreatedAtUtc         | DateTime        | Yes      | UTC                                      |
| UpdatedAtUtc         | DateTime        | Yes      | UTC                                      |

**Navigation properties**

| Property | Type | Relationship |
| --- | --- | --- |
| JobApplication | `JobApplication` | Required reference to the parent; `JobApplicationId` is the foreign key |

Use `= null!;` for the required reference when using EF Core materialisation.

**Business rules**

- An application may have multiple interviews.
- Scheduling an interview does not automatically change the application's status.
- An interview must belong to an application accessible by the current user.
- A completed interview cannot be marked Scheduled without an explicit edit.
- Cancelled interviews remain in history.
- Scheduling past interviews is permitted to support historical data entry.
- Interview dates should be displayed in the user's local time zone, not as raw UTC values.

### 4.7 Entity: FollowUp

Represents an action the user needs to complete.

| Property         | Type      | Required | Rules                    |
| ---------------- | --------- | -------- | ------------------------ |
| Id               | Guid      | Yes      | Primary key              |
| JobApplicationId | Guid      | Yes      | Parent application       |
| Title            | string    | Yes      | 2–150 characters         |
| Description      | string?   | No       | Maximum 2,000 characters |
| DueOn            | DateOnly  | Yes      | Due date                 |
| CompletedAtUtc   | DateTime? | No       | Null until completed     |
| CreatedAtUtc     | DateTime  | Yes      | UTC                      |
| UpdatedAtUtc     | DateTime  | Yes      | UTC                      |

**Navigation properties**

| Property | Type | Relationship |
| --- | --- | --- |
| JobApplication | `JobApplication` | Required reference to the parent; `JobApplicationId` is the foreign key |

Use `= null!;` for the required reference when using EF Core materialisation.

**Business rules**

- An application may have multiple follow-ups.
- A follow-up is completed when `CompletedAtUtc` has a value.
- Completing an already completed follow-up is idempotent.
- Reopening a follow-up clears `CompletedAtUtc`.
- Overdue means incomplete and `DueOn` is earlier than the user's current local date.
- Due today means incomplete and `DueOn` equals the user's local date.
- Follow-ups are shown in order of due date, then creation date.
- A follow-up may be created with a past due date.

For the first release, reminders are visible inside the application only. No email or background scheduling system is required.

---

## 5. Application lifecycle

### 5.1 Status values

| Status       | Meaning                                           |
| ------------ | ------------------------------------------------- |
| Interested   | Opportunity identified but not yet applied for    |
| Applied      | Application submitted                             |
| Interviewing | Recruitment interviews or assessments in progress |
| Offered      | Employer has made an offer                        |
| Accepted     | Offer accepted                                    |
| Rejected     | Application unsuccessful                          |
| Withdrawn    | User has withdrawn from the opportunity           |

`Accepted`, `Rejected` and `Withdrawn` are considered terminal statuses.

### 5.2 Allowed transitions

| Current status | Allowed next statuses                       |
| -------------- | ------------------------------------------- |
| Interested     | Applied, Withdrawn                          |
| Applied        | Interviewing, Offered, Rejected, Withdrawn  |
| Interviewing   | Applied, Offered, Rejected, Withdrawn       |
| Offered        | Interviewing, Accepted, Rejected, Withdrawn |
| Accepted       | Reopen only                                 |
| Rejected       | Reopen only                                 |
| Withdrawn      | Reopen only                                 |

Returning from Interviewing to Applied, or Offered to Interviewing, is permitted to support legitimate corrections and unusual recruitment processes.

A dedicated **Reopen** action moves a terminal application to Applied or Interviewing. It requires a reason and creates a new status history record.

### 5.3 Transition rules

1. All status changes must occur through `JobApplicationService.ChangeStatusAsync`.
2. The service validates the transition before updating the entity.
3. Transitioning to Applied or a later non-terminal stage requires `AppliedOn`.
4. A status change updates `UpdatedAtUtc` and regenerates `Version`.
5. The status history entry must be persisted atomically with the new status.
6. Invalid transitions return a business-rule validation result.
7. A stale version produces a concurrency conflict rather than silently overwriting another change.
8. Status changes made through the Kanban board follow exactly the same rules as changes made through the application details page.

---

## 6. Functional requirements

### FR-01 Authentication

Users must be able to register, sign in, sign out and access only their own information. Protected Blazor pages require authentication. Identity's built-in password and account-management capabilities must be used instead of custom credential storage. The Web host issues browser cookies; the API accepts only validated delegated bearer credentials on business endpoints.

### FR-02 Company management

Users must be able to create companies, edit company details, view companies and associated applications, search by name and delete companies when no job applications depend on them.

### FR-03 Job application management

Users must be able to create, edit, view and delete applications; select or create a company; record job title, URL, location, employment details, salary and notes; archive and restore applications; and view status history.

### FR-04 Application list

Support search by job title or company name; status and archived-state filtering; sorting by application date, updated date, company or title; and **server-side pagination**. Default sort is `UpdatedAtUtc` descending. Default page size is 20, with selectable sizes 20 and 50. All queries are restricted to the current user.

### FR-05 Kanban board

Display active applications grouped by recruitment status. Cards show company, title and a relevant date. Support drag-and-drop between valid status columns, validate before persisting, record history, restore previous UI state on failure, and allow opening application details. Terminal states may be separate columns or a collapsed Completed section. Provide an accessible non-drag-and-drop status control.

### FR-06 Interview management

Users can schedule and edit interviews, mark them completed, cancel them and view upcoming and historical interviews associated with an application.

### FR-07 Follow-up management

Users can create follow-ups, assign due dates, complete and reopen them, and view outstanding, due-today and overdue activities.

### FR-08 Dashboard

Display total active applications, applications by status, applications submitted in the past 30 days, upcoming interviews, outstanding follow-ups and overdue follow-ups. Calculate results from persisted data, not separate counters.

### FR-09 Validation and errors

Validate requests on the server before persistence; return field-level validation errors; display user-friendly errors for invalid business operations; handle missing or inaccessible records safely; surface concurrency conflicts with reload/retry guidance; preserve form input after recoverable failures.

### FR-10 Data export — Later enhancement

Export the current user's applications as CSV. Authentication details are excluded.

### FR-11 REST API (initial release)

- Expose versioned, resource-oriented HTTP endpoints using ASP.NET Core Minimal APIs under `/api/v1`.
- Define typed request/response DTOs independent of EF entities and include generated OpenAPI documentation.
- Apply server-side FluentValidation and return standard Validation Problem Details for malformed or invalid inputs.
- Use consistent HTTP semantics: `200` for successful reads/updates, `201` + `Location` for creations, `204` for successful deletes, `400` for invalid commands, `401` for unauthenticated calls, `403` when relevant, `404` for nonexistent or non-owned records, and `409` for conflicts (including stale concurrency versions and prohibited business transitions where applicable).
- List endpoints accept search, sort, paging and filtering parameters; all results are scoped to the authenticated user.
- Status changes, reopening, archiving, follow-up completion and interview state changes use explicit action endpoints rather than allowing unchecked generic entity mutation.
- API endpoints require authenticated bearer tokens except explicitly public operational endpoints (such as an intentionally anonymous liveness check).

### FR-12 Blazor-to-API integration (initial release)

- Use server-side typed `HttpClient` clients for all business-data operations.
- Display appropriate loading, empty, error and retry states; handle validation and Problem Details responses without losing form input.
- API request cancellation should follow page/circuit lifetime when practical. Errors in the API must not expose internal stack traces to the UI.
- No business-data operations may bypass the API.

### 6.1 REST API endpoint inventory

Routes are relative to `/api/v1` and require a validated delegated bearer token unless explicitly documented otherwise.

| Resource | Method and route | Purpose |
| --- | --- | --- |
| Companies | `GET /companies` | List/search current user's companies |
| Companies | `POST /companies` | Create company |
| Companies | `GET /companies/{id}` | Company details |
| Companies | `PUT /companies/{id}` | Update company |
| Companies | `DELETE /companies/{id}` | Delete company if unreferenced |
| Applications | `GET /applications` | Filter, sort and paginate |
| Applications | `POST /applications` | Create with initial status history |
| Applications | `GET /applications/{id}` | Details |
| Applications | `PUT /applications/{id}` | Update editable non-status fields; include version |
| Applications | `DELETE /applications/{id}` | Delete with child records |
| Applications | `POST /applications/{id}/status` | Validated status transition with version |
| Applications | `POST /applications/{id}/reopen` | Reopen terminal application with reason and version |
| Applications | `POST /applications/{id}/archive` | Archive |
| Applications | `POST /applications/{id}/restore` | Restore |
| Applications | `GET /applications/{id}/history` | Immutable status transition timeline |
| Interviews | `GET /applications/{id}/interviews` | Interviews belonging to application |
| Interviews | `POST /applications/{id}/interviews` | Schedule interview |
| Interviews | `GET /applications/{id}/interviews/{interviewId}` | Read interview |
| Interviews | `PUT /applications/{id}/interviews/{interviewId}` | Edit interview |
| Interviews | `POST /applications/{id}/interviews/{interviewId}/status` | Complete/cancel/reopen by explicit edit rules |
| Interviews | `DELETE /applications/{id}/interviews/{interviewId}` | Delete interview |
| Follow-ups | `GET /applications/{id}/follow-ups` | List follow-ups for application |
| Follow-ups | `POST /applications/{id}/follow-ups` | Create follow-up |
| Follow-ups | `GET /applications/{id}/follow-ups/{followUpId}` | Read follow-up |
| Follow-ups | `PUT /applications/{id}/follow-ups/{followUpId}` | Edit follow-up |
| Follow-ups | `POST /applications/{id}/follow-ups/{followUpId}/complete` | Mark completed |
| Follow-ups | `POST /applications/{id}/follow-ups/{followUpId}/reopen` | Reopen follow-up |
| Follow-ups | `DELETE /applications/{id}/follow-ups/{followUpId}` | Delete follow-up |
| Follow-ups | `GET /follow-ups/outstanding` | Cross-application outstanding, due-today, overdue overview |
| Dashboard | `GET /dashboard/summary` | Aggregated current-user summary |

**Contract rules:** JSON is camelCase; enums are represented consistently as strings; timestamps use UTC ISO 8601 and date-only fields use `YYYY-MM-DD`. Create commands never accept `UserId`, timestamps or DB-generated identifiers. Status change and reopen commands include the expected `Version` concurrency token; mutations return the new version so the UI can submit subsequent updates. Application update commands exclude `Status` to prevent bypassing the transition workflow. Lists use a common page envelope (`items`, `pageNumber`, `pageSize`, `totalCount`).

**Error contract:** Return RFC 9457 Problem Details for failures, with safe `title`, `status`, `detail` and machine-readable error codes where useful; validation failures include field errors. Do not return raw exception messages to callers. For status changes, distinguish an invalid transition (business-rule conflict) from stale data (concurrency conflict) with distinct error codes even if both use `409`.

---

## 7. Application services and API clients

Service interfaces below represent application use cases. They are implemented behind the API and are **not injected into Blazor components**.

### IJobApplicationService

- `GetPagedAsync(query, userId, ct)`
- `GetByIdAsync(id, userId, ct)`
- `CreateAsync(command, userId, ct)`
- `UpdateAsync(id, command, userId, ct)`
- `ChangeStatusAsync(id, command, userId, ct)`
- `ReopenAsync(id, command, userId, ct)`
- `ArchiveAsync(id, userId, ct)`
- `RestoreAsync(id, userId, ct)`
- `DeleteAsync(id, userId, ct)`

### ICompanyService

- `GetAllAsync(userId, ct)`
- `GetByIdAsync(id, userId, ct)`
- `CreateAsync(command, userId, ct)`
- `UpdateAsync(id, command, userId, ct)`
- `DeleteAsync(id, userId, ct)`

### IInterviewService

- `GetForApplicationAsync(applicationId, userId, ct)`
- `CreateAsync(command, userId, ct)`
- `UpdateAsync(id, command, userId, ct)`
- `ChangeStatusAsync(id, status, userId, ct)`
- `DeleteAsync(id, userId, ct)`

### IFollowUpService

- `GetForApplicationAsync(applicationId, userId, ct)`
- `GetOutstandingAsync(userId, ct)`
- `CreateAsync(command, userId, ct)`
- `UpdateAsync(id, command, userId, ct)`
- `CompleteAsync(id, userId, ct)`
- `ReopenAsync(id, userId, ct)`
- `DeleteAsync(id, userId, ct)`

### IDashboardService

- `GetSummaryAsync(userId, ct)`

### Cross-cutting application rules

The API obtains the user's Identity ID from its validated principal and passes it to application services through a trusted user-context abstraction. Neither Web forms nor API JSON requests may specify or override `UserId`. The services verify ownership on all affected records, including child records.

Application command/query DTOs, validation and result types are independent of HTTP and Blazor. EF Core entities never appear in public API responses.

### Typed clients in RolePath.Web

Provide small focused Web client interfaces (`IJobApplicationsApiClient`, `ICompaniesApiClient`, `IInterviewsApiClient`, `IFollowUpsApiClient`, `IDashboardApiClient`). Implement them using an `HttpClient` configured with `RolePathApi:BaseUrl` and a user-scoped token provider. Handle Problem Details, `401`/`403`, `404`, validation and `409` explicitly. Do not duplicate server-side business rules in clients; client-side form validation is for usability only.

---

## 8. Persistence design

### 8.1 EF Core configuration

Use Fluent API entity configurations rather than relying exclusively on data annotations.

Each entity should define:

- Primary key.
- Required properties.
- Maximum string lengths.
- Relationships and delete behaviour.
- Relevant database indexes.
- Concurrency configuration.

### 8.2 Navigation-property and relationship mappings

Navigation properties defined in Section 4 belong in `RolePath.Domain.Entities`. EF Core Fluent API relationship mappings belong in `RolePath.Infrastructure/Persistence/Configurations`. Configure each relationship once, preferably in the dependent entity's configuration. The relationship mappings are:

| Dependent | Required foreign key | Principal | Reference navigation on dependent | Collection navigation on principal | Delete behaviour |
| --- | --- | --- | --- | --- | --- |
| Company | `UserId` | ApplicationUser | None | None | Restrict |
| JobApplication | `UserId` | ApplicationUser | None | None | Restrict |
| JobApplication | `CompanyId` | Company | `Company` | `JobApplications` | Restrict |
| ApplicationStatusHistory | `JobApplicationId` | JobApplication | `JobApplication` | `StatusHistory` | Cascade |
| Interview | `JobApplicationId` | JobApplication | `JobApplication` | `Interviews` | Cascade |
| FollowUp | `JobApplicationId` | JobApplication | `JobApplication` | `FollowUps` | Cascade |

For example, map the company relationship in `JobApplicationConfiguration`:

```csharp
builder.HasOne(application => application.Company)
    .WithMany(company => company.JobApplications)
    .HasForeignKey(application => application.CompanyId)
    .OnDelete(DeleteBehavior.Restrict);
```

Map an application child relationship, such as status history, in the child's configuration:

```csharp
builder.HasOne(history => history.JobApplication)
    .WithMany(application => application.StatusHistory)
    .HasForeignKey(history => history.JobApplicationId)
    .OnDelete(DeleteBehavior.Cascade);
```

Apply the same pattern to `Interview` and `FollowUp`. For user ownership, use navigation-free mappings in Infrastructure, for example:

```csharp
builder.HasOne<ApplicationUser>()
    .WithMany()
    .HasForeignKey(company => company.UserId)
    .OnDelete(DeleteBehavior.Restrict);
```

Use the equivalent mapping for `JobApplication.UserId`. These mappings do **not** create `ApplicationUser` references in the Domain project.

Navigation properties must not be returned directly from API endpoints. Project entities to response DTOs so API responses do not produce cyclic JSON or expose unrelated user-owned data. **Foreign-key constraints alone do not guarantee that an application's `CompanyId` belongs to its `UserId`:** application services must verify ownership on creation and reassignment.

### 8.3 Recommended indexes

| Entity                   | Index                                   |
| ------------------------ | --------------------------------------- |
| Company                  | Unique `(UserId, NormalizedName)`       |
| JobApplication           | `(UserId, Status)`                      |
| JobApplication           | `(UserId, UpdatedAtUtc)`                |
| JobApplication           | `(UserId, IsArchived)`                  |
| JobApplication           | `(UserId, CompanyId)`                   |
| ApplicationStatusHistory | `(JobApplicationId, ChangedAtUtc)`      |
| Interview                | `(JobApplicationId, ScheduledStartUtc)` |
| FollowUp                 | `(JobApplicationId, DueOn)`             |

### 8.4 Delete behaviour

- User to Company: restrict application-level deletion unless explicitly handled.
- User to JobApplication: restrict application-level deletion unless explicitly handled.
- Company to JobApplication: Restrict.
- JobApplication to StatusHistory: Cascade.
- JobApplication to Interview: Cascade.
- JobApplication to FollowUp: Cascade.

The application must never delete another user's records.

### 8.5 Concurrency

Use an application-managed `Guid Version` configured as an EF Core concurrency token.

Each successful update regenerates the value.

Update commands should include the version last read by the UI.

If another operation has already changed the record, return a conflict and prompt the user to reload instead of overwriting data.

This is suitable for SQLite, which does not provide SQL Server-style automatic `rowversion` behaviour.

### 8.6 Database migrations

- Store EF Core migrations in source control.
- Use migrations to create and evolve the database.
- Do not use `EnsureCreated()` for normal application startup.
- Use SQLite in-memory databases for relational integration tests.
- Keep development seed data separate from production data.
- API host owns business-data access and migrations; the Web host only accesses Identity persistence for authentication/account management.
- Both hosts require a consistent Identity user store; local SQLite file locking should be handled through normal EF Core transaction and connection settings.

---

## 9. Security requirements

### SEC-01 Browser authentication

`RolePath.Web` uses ASP.NET Core Identity for registration, sign-in, sign-out and account handling, and issues secure HttpOnly authentication cookies. Account and sign-in flows use normal HTTP response endpoints/static SSR where required by Blazor Interactive Server. Protect cookie-authenticated state-changing HTTP requests against CSRF and use HTTPS in deployed environments.

### SEC-02 Web-to-API authentication

The Web host must issue short-lived, signed per-user delegation tokens **only after validating the current authenticated Identity session**. The private signing key remains on the Web server; the API holds only verification material. Set strict issuer/audience/signature/lifetime checks, disable unexpected signing algorithms, and reject missing/expired/invalid tokens with `401`. The API must never accept an untrusted `X-User-Id` header or an unsigned user identifier as authorisation. Browser JavaScript never receives API tokens.

Keep bearer credentials in per-call headers only, not a singleton HTTP client header shared across users. Avoid persisting tokens in browser storage or logging them. Ensure interactive circuits use a supported authentication-state abstraction and react appropriately to sign-out/revalidation. Short token expiry bounds post-sign-out validity.

### SEC-03 User ownership

Every business query and mutation must enforce ownership. Users cannot access others' companies, applications or children by changing URL IDs. Return not-found behaviour for non-owned resource IDs when appropriate, to reduce disclosure. On company reassignment, verify that the target company belongs to the caller.

### SEC-04 Input handling

- Validate all submitted data server-side with FluentValidation and domain invariants.
- Do not render stored notes as untrusted raw HTML.
- Validate external URLs before presenting them as links.
- Use EF Core parameterised queries.
- Avoid logging passwords, tokens, sensitive notes or user credentials.
- Do not trust `UserId`, timestamps, status history or concurrency values that should be system-controlled.

### SEC-05 Transport and API exposure

Both Web and API run over HTTPS. Restrict API network exposure to the Web host where possible; network isolation is defence in depth, **not** a substitute for API authentication. CORS is unnecessary for server-side Blazor calls and should not be broadly enabled. Use sensible request-body limits and rate limiting for login/public endpoints if deployed publicly.

### SEC-06 Error handling

Return consistent, safe Problem Details from the API, log unexpected errors server-side, and display user-friendly errors in Web. Do not expose SQL, signing keys, stack traces or internal connection information. Capture correlation/trace identifiers across Web-to-API requests for troubleshooting.

### SEC-07 Secret management

Keep private signing keys and production secrets outside repository/configuration files committed to Git. Supply the API with public verification material. Support planned key rotation (with overlapping valid verification keys as necessary) and document how to provision development credentials and keys without checking them into source control.

---

## 10. User interface

### 10.1 Navigation

```text
Dashboard
Applications
    ├── List View
    └── Kanban Board
Companies
Follow-ups
Account
```

### 10.2 Application details page

Recommended sections:

**Overview**

- Company
- Job title
- Status
- Employment details
- Salary
- Job advertisement link
- Notes

**Status history**

- Chronological timeline of status transitions
- Date and time
- Previous and new status
- Optional note

**Interviews**

- Scheduled and previous interviews
- Create/edit interview actions

**Follow-ups**

- Pending and completed activities
- Due dates
- Completion actions

### 10.3 UX requirements

- Responsive layouts for desktop and mobile.
- Consistent loading and empty states.
- Accessible labels and validation feedback.
- Keyboard-accessible controls.
- Confirmation before destructive actions.
- Clear feedback for save and status-change operations.
- All business-data interactions use typed API clients; forms map server validation and Problem Details to user-facing feedback.

---

## 11. Testing strategy

### 11.1 Unit tests

Test application and domain logic without a database where practical:

- Valid and invalid status transitions.
- Creation of status history entries.
- Reopening terminal applications.
- Salary range validation.
- Company name normalisation.
- Follow-up completion and reopening.
- Overdue follow-up date rules.

### 11.2 Persistence and application integration tests

Use SQLite in-memory databases (not EF Core's InMemory provider) to verify relational behaviour:

- Creating an application persists its initial history.
- Changing status persists the new status and history atomically.
- Invalid transitions do not modify the database.
- Deleting an application removes associated child records.
- Deleting a company with applications is rejected.
- Duplicate company names are rejected for the same user.
- Different users can have companies with the same name.
- Queries return only the current user's records.
- A user cannot update another user's application.
- Concurrent updates are detected.
- Filtering, sorting and pagination return expected results.

### 11.3 API endpoint integration tests

Use `WebApplicationFactory<RolePath.Api.Program>` (or equivalent public entry point), an isolated SQLite database and deterministic authenticated test principals / test token issuer to exercise the real HTTP pipeline. Cover:

- Anonymous requests return `401`.
- Invalid, expired, wrong-audience and incorrectly signed delegated bearer tokens return `401`.
- Valid authenticated requests reach the expected use case.
- Users cannot read or modify other users' records (including nested routes and cross-user company IDs).
- Creating a resource returns `201` with `Location`; reads, updates and deletes return the agreed status codes.
- Invalid input returns validation Problem Details without database writes.
- Missing records return `404`; invalid transitions and concurrency conflicts return `409` with distinct error codes.
- Filter/sort/pagination results are user-scoped.
- Status changes create exactly one history entry through the API.
- No status or ownership field can be changed through generic application updates.

### 11.4 Blazor component tests

Use bUnit with a fake typed API client (not direct application services):

- Application form validation.
- Application list loading and empty state.
- Status badges and displayed values.
- Kanban status-change interaction and failure rollback.
- Follow-up completion feedback.
- Handling of API validation failures and conflicts without losing edits.
- Unauthorised/error states where practical.

### 11.5 Web-to-API integration and authentication checks

Add at least one end-to-end host-level check verifying that authenticated Blazor operations call the real API and that the API receives the correct user's delegated identity. Verify that one user's token is never reused for another user, and that sign-out prevents further authorised Web API calls. Use controlled test key material; do not require production credentials. Validate actual configured typed-client registration, not just hand-built HTTP clients.

### 11.6 Manual smoke tests

1. Start both hosts, register and sign in through Web.
2. Create a company and an Interested application through Blazor.
3. Move it to Applied; verify status history.
4. Schedule an interview and move to Interviewing.
5. Create and complete a follow-up.
6. Move to Offered and then Accepted; check history and dashboard.
7. Sign in with a different account and verify cross-user isolation.
8. Verify API calls return `401` without credentials and reject invalid tokens.
9. Verify validation messages and a deliberately stale update result in appropriate user-facing errors.
10. Confirm the same business data is accessed through Web's API clients, not a Web-side database query.

---

## 12. Implementation plan

### Milestone 1 — Solution foundation and host configuration

- Create the solution and modular project structure, including **both** `RolePath.Web` and `RolePath.Api`.
- Configure Blazor Interactive Server, Minimal APIs, OpenAPI, HTTPS and typed Web API clients.
- Configure EF Core and SQLite, ASP.NET Core Identity, shared Identity persistence and development configuration.
- Implement domain entities, Fluent API configurations and the initial database migration.
- Establish secure cookie sign-in on Web and signed delegated-token verification on API, including key configuration and first authenticated API smoke test.

**Exit criterion:** Both hosts start; users can authenticate on Web; an authenticated server-side Web request reaches a protected API endpoint; unauthenticated API requests are denied; migrations create the database.

### Milestone 2 — Companies and applications API + Blazor features

- Implement company management and application CRUD through application services.
- Implement and document versioned Minimal API endpoints and DTOs.
- Add FluentValidation, Problem Details and user-ownership checks.
- Add Blazor pages wired only to typed API clients.
- Add search, filtering, sorting and server-side pagination.
- Add unit, SQLite integration and API endpoint tests.

**Exit criterion:** An authenticated user can manage only their own applications and companies through Blazor using the API.

### Milestone 3 — Recruitment workflow

- Implement application statuses, valid transitions, reopening and immutable status history.
- Implement status and history endpoints with optimistic concurrency handling.
- Add status timeline to Blazor details page.
- Test transition rules, transaction atomicity, API error responses and concurrency.

**Exit criterion:** Status changes through the API are validated, persisted and auditable.

### Milestone 4 — Kanban board

- Build Kanban status columns and drag-and-drop.
- Use the same status API as application detail controls.
- Implement an accessible alternative to drag-and-drop.
- Surface API errors and roll back optimistic UI changes after rejected transitions.

**Exit criterion:** Status changes work consistently through the API from board and detail views.

### Milestone 5 — Interviews and follow-ups

- Implement interview and follow-up services and API endpoints.
- Add corresponding Blazor components, upcoming/due-today/overdue views.
- Complete integration, API endpoint and component tests.

**Exit criterion:** Authenticated users can manage recruitment activities through the API.

### Milestone 6 — Dashboard

- Implement current-user aggregate queries and dashboard summary API endpoint.
- Display application totals, recently submitted applications, interviews and follow-ups.
- Test calculations and user isolation.

**Exit criterion:** Dashboard figures accurately reflect the authenticated user's persisted information.

### Milestone 7 — Finalisation

- Complete UX, accessibility, validation and error-handling review.
- Run all unit, integration, API and bUnit suites.
- Verify server-side delegation security and cross-user isolation.
- Write README/setup documentation covering both hosts, database migrations, keys/secrets and OpenAPI usage.
- Add screenshots and prepare deployment or demonstration environment.

**Exit criterion:** A developer can clone, configure, run **both hosts**, authenticate, use RolePath through its API-backed Blazor UI and run the full test suite using the README.

---

## 13. Definition of done

The first release is complete when:

- Users can register and authenticate through the Blazor Web host.
- Both `RolePath.Web` and `RolePath.Api` run as separate ASP.NET Core hosts.
- All business-data operations initiated by Blazor use the API over HTTPS and no business-data access bypasses it.
- The API validates short-lived delegated user credentials and enforces data isolation between users.
- Companies and applications can be managed through the REST API.
- Applications move through valid recruitment statuses and every change is recorded in history.
- The Kanban board supports status changes through the API.
- Interviews and follow-ups are functional.
- The dashboard displays correct current-user statistics.
- API errors, validation results and concurrency conflicts are handled consistently and presented clearly in Blazor.
- Relevant business rules, persistence, HTTP endpoints, authentication integration and Blazor components have automated tests.
- Database migrations are included in source control.
- Documentation explains how to configure and run both hosts, authenticate, call the API and execute the tests.

### Success criterion

The finished application demonstrates maintainable .NET business software with meaningful relational data, workflow rules, secure authentication and authorisation, a real API-driven Blazor frontend, automated testing and a professional user interface.

---

