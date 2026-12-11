# RolePath

## Software Requirements and Technical Specification

**Version:** 1.4
**Status:** Implementation baseline (scope revised 10 Dec 2026)
**Target:** Single-user experience per account, supporting multiple independent user accounts

---

## Change log

### Version 1.4 (10 Dec 2026): scope revision

The scope was reduced so the first release can be finished to a professional standard in the time available. Breadth was cut; engineering standards (boundaries, validation, error handling, security, focused tests) were kept. Deferred items are listed in §14.

| Area | Change | Section |
| --- | --- | --- |
| User time zone | Added `ApplicationUser.TimeZoneId` (IANA) and the user's-local-date rule. This was already built (roadmap 3.1) but missing from v1.3. | §4.2, §4.8 |
| Reopen | **Removed as a separate action.** Terminal → Applied or Interviewing is now an ordinary transition. No `reopen` endpoint, command or required reason. | §5.2, §5.3, §6.1, §7 |
| `AppliedOn` on status change | When a change needs `AppliedOn` and none is stored, the server sets it to the user's local today (the request may supply a date instead). No validation-problem prompt. | §4.4, §5.3 |
| Status-change note | An optional note (≤ 1,000 characters) may accompany any status change. | §5.3 |
| Archived applications | May change status. The UI hides status controls for archived applications; the board excludes them. The `application_archived` error is not used. | §4.4, §5.3 |
| Error codes | Status changes use two distinct `409` codes: `invalid_status_transition` and `concurrency_conflict`. No formal precedence rules beyond ownership → validation → version → transition. | §5.3, §6.1 |
| Kanban | New `GET /applications/board` endpoint (flat list of slim cards, non-archived only, no column cap). A dialog opens only for moves into a terminal status. | FR-05, §6.1 |
| Interviews | Status is set on the edit form. The interview status endpoint and interview transition rules are removed. | §4.6, FR-06, §6.1, §7 |
| Follow-ups | Follow-ups page kept: Overdue, Due today and Upcoming (next 14 days). | FR-07 |
| Dashboard | Metric definitions fixed. Follow-ups appear as counts linking to the Follow-ups page. | FR-08 |
| Concurrency | Optimistic concurrency applies to job applications only. Interviews and follow-ups are last-write-wins. | §8.5 |
| Testing | Each behaviour is tested once, at the lowest layer that can prove it. The host-level Web→API test (§11.5 in v1.3) is deferred. | §11 |
| Security hardening | Signing-key rotation with multiple keys, revalidation tuning, rate limiting and request limits are deferred. | §9, §14 |
| Delivery | Added GitHub Actions build and test, and development seed data. Deployment is deferred. | §12, §13, §14 |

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
- Public deployment (see §14).

These can be considered after the core application is complete.

---

## 2. Technology stack and hosting

| Layer | Technology |
| --- | --- |
| Frontend | Blazor Web App with Interactive Server rendering (`RolePath.Web`), MudBlazor |
| Web API | ASP.NET Core Minimal APIs (`RolePath.Api`) |
| Language | C# |
| ORM | Entity Framework Core |
| Database | SQLite |
| Authentication | ASP.NET Core Identity for web sign-in; short-lived server-side delegated bearer tokens for Web-to-API requests |
| Authorisation | ASP.NET Core policy-based authorisation and per-user ownership checks |
| Validation | FluentValidation |
| Mapping | Mapperly |
| API documentation | ASP.NET Core OpenAPI |
| Logging | `ILogger<T>` |
| Unit testing | xUnit and FluentAssertions |
| Integration testing | xUnit, `WebApplicationFactory`, EF Core with SQLite in-memory |
| UI testing | bUnit, NSubstitute |
| Source control and CI | Git / GitHub, GitHub Actions |

### Architecture decisions

- Use a **modular monolith** with explicit presentation, application, domain and infrastructure boundaries.
- Deploy **two separate ASP.NET Core hosts**, `RolePath.Web` and `RolePath.Api`, which can be run and deployed independently. They share application and infrastructure libraries and the same persistent database, but do not share an in-process request pipeline.
- **All business-data reads and writes initiated by Blazor go through the REST API** using a server-side typed `HttpClient`. Blazor components never call `JobApplicationService`, other business services or `DbContext` directly.
- The API owns request validation, user ownership enforcement, business-use-case execution and persistence operations.
- Use ASP.NET Core Identity cookies for the browser-facing web experience. For authenticated server-to-server calls, use a **short-lived, signed, per-user delegated access token**, generated and held server-side by the trusted Web host and validated by the API. The token's `sub` identifies the signed-in user; it is never sent to browser JavaScript.
- Do not expose a general-purpose token-issuance endpoint in the initial release. External third-party API clients and public API token management are out of scope.
- Avoid microservices, CQRS, MediatR, generic repositories and extra messaging infrastructure without a specific requirement.

### Hosting and configuration

- `RolePath.Web` and `RolePath.Api` each have independent startup configuration, HTTPS endpoints and logging.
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

- All operations for companies, applications, status history, interviews, follow-ups, the board and the dashboard use `RolePath.Api` HTTP endpoints, including SSR initial loads and Interactive Server event handlers.
- Use typed clients such as `IJobApplicationsApiClient` and `ICompaniesApiClient` in Web. These clients handle serialisation, HTTP errors and cancellation; they contain no business rules.
- API endpoints call application services, which enforce business rules regardless of which API client invokes them.
- No alternative direct-to-DbContext data path may exist in Web for job-tracking data.

### 3.5 Server-to-server authentication flow

1. The user authenticates to `RolePath.Web` using ASP.NET Core Identity. The Web host issues a secure, HttpOnly, SameSite-protected authentication cookie to the browser.
2. During an authenticated server-side API call, Web resolves the **current circuit/user identity** through a circuit-appropriate authenticated-user service, not by assuming `HttpContext` is available during an Interactive Server event.
3. The trusted Web host produces a **short-lived signed delegated access token** containing the user's Identity ID (`sub`), the user's time zone (`zoneinfo`, see §4.8), `iss`, `aud`, `iat`, `nbf`, `exp` and a unique `jti`. Lifetime: up to five minutes; mint per call or cache only in strictly user-scoped server memory until near expiry. Tokens and signing credentials never enter browser storage or client-side JavaScript.
4. A named/typed `HttpClient` attaches `Authorization: Bearer <token>` for that user's outgoing request to the API. Never use singleton mutable default headers for per-user credentials, and prevent cached tokens from being shared across circuits or users.
5. The API verifies issuer, audience, signature, expiry, signing algorithm and authenticated subject; it reads the user ID from the **validated principal**, not from a client-supplied user ID.
6. The API checks record ownership on **every** business query and mutation. Missing/invalid tokens result in `401`; authenticated callers without permission receive `403` where appropriate; other users' record IDs return `404` to avoid disclosure.
7. Sign-out invalidates the Web cookie/session and stops new delegated API calls. A token already issued may remain valid until its short expiry; avoid long-lived credentials. Other open circuits stay authenticated until the next Identity revalidation (a known limitation, see §14).

**Implementation choice:** Use an asymmetric signing key pair (RS256): the private key is available only to the trusted Web host, and the API validates with the public key. The API accepts only this configured issuer/audience. Do not reuse Identity cookie values as bearer tokens or put a signing secret in the browser. Protect Web login/account endpoints against CSRF, and apply HTTPS to both hops.

The Web host is a trusted token issuer for its own authenticated users; this is **not a general OAuth/OIDC provider**. If third-party/mobile clients or independently managed authorisation services are required later, revisit this with a standard OIDC/OAuth architecture.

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
| TimeZoneId   | string?  | IANA time zone id (e.g. `Australia/Perth`), maximum 100 characters. Pre-filled from the browser at registration; editable on the Account page. |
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
| AppliedOn       | DateOnly?         | No       | Set when the application reaches Applied (see §5.3) |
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
- `AppliedOn` cannot be later than the user's local today (§4.8).
- Archiving does not change the application's recruitment status.
- Archived applications remain available in history and can be restored. Their status may still be changed through the API; the UI hides status controls for archived applications.
- Deleting an application requires confirmation and deletes its associated interviews, follow-ups and status history.

### 4.5 Entity: ApplicationStatusHistory

Preserves the history of recruitment status changes.

| Property         | Type               | Required | Rules                    |
| ---------------- | ------------------ | -------- | ------------------------ |
| Id               | Guid               | Yes      | Primary key; time-ordered (`Guid.CreateVersion7()`) |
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
- History is returned chronologically by `ChangedAtUtc`, then `Id`.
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
| LocationOrMeetingUrl | string?         | No       | Free text, maximum 2,048 characters      |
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
- A new interview is created as Scheduled. Its status is changed on the edit form; any status may be set. There is no separate interview status action.
- Cancelled interviews remain in the list.
- Scheduling past interviews is permitted to support historical data entry.
- Web converts the user's local date and time to UTC using the user's time zone (§4.8) before sending it, and converts back for display. The API accepts UTC only. Times that fall in a daylight-saving gap or overlap are not specially handled (known limitation).
- `LocationOrMeetingUrl` is rendered as a link only when it parses as an absolute HTTP/HTTPS URL; otherwise it is shown as text.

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
- Completing an already completed follow-up is idempotent: the original `CompletedAtUtc` is kept.
- Reopening a follow-up clears `CompletedAtUtc`.
- Overdue means incomplete and `DueOn` is earlier than the user's local today.
- Due today means incomplete and `DueOn` equals the user's local today.
- Upcoming means incomplete and `DueOn` is within the next 14 days after the user's local today.
- Follow-ups are shown in order of due date, then creation date.
- A follow-up may be created with a past due date.
- Follow-ups on terminal applications still count as outstanding. Follow-ups on archived applications are excluded from cross-application views (Follow-ups page, dashboard).

For the first release, reminders are visible inside the application only. No email or background scheduling system is required.

### 4.8 User's local date and time

- "Today" always means the **user's** local date, derived from `TimeProvider` and the user's `TimeZoneId` through `IUserClock`, in both hosts.
- The zone travels as a `zoneinfo` claim: from `ApplicationUser.TimeZoneId` to the Identity cookie, and from Web into the delegated token. The API reads it from the validated principal.
- Missing or unknown zone ids fall back to the configured `UserClock:DefaultTimeZoneId`. Invalid configuration fails at startup.
- Only IANA zone ids are stored and transmitted.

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
| Accepted       | Applied, Interviewing                       |
| Rejected       | Applied, Interviewing                       |
| Withdrawn      | Applied, Interviewing                       |

Returning from Interviewing to Applied, or Offered to Interviewing, is permitted to support legitimate corrections and unusual recruitment processes.

Moving a terminal application back to Applied or Interviewing **reopens** it. Reopening is an ordinary transition: it uses the same action and rules as any other status change. An application cannot return to Interested.

The transition table is defined once, in `RolePath.Domain`, and is the single source of truth for the API, the details page and the Kanban board.

### 5.3 Transition rules

1. All status changes must occur through `JobApplicationService.ChangeStatusAsync`.
2. The service checks, in order: ownership (`404`), request validation (`400`), version (`409 concurrency_conflict`), then the transition (`409 invalid_status_transition`).
3. Requesting the application's current status is a no-op: `200` with the unchanged application, no history record and no version change.
4. Moving to Applied or a later status requires `AppliedOn`. If the request supplies `AppliedOn`, it is used (and must not be later than the user's local today). If the request does not supply it and none is stored, the server sets it to the user's local today. A stored value is otherwise left unchanged.
5. The request may include an optional note (maximum 1,000 characters), stored on the history record.
6. A status change updates `UpdatedAtUtc` and regenerates `Version`, using one timestamp for both `UpdatedAtUtc` and the history `ChangedAtUtc`.
7. The status history entry must be persisted atomically with the new status (a single `SaveChangesAsync`).
8. A stale version produces a concurrency conflict rather than silently overwriting another change.
9. Application responses include `allowedNextStatuses`, computed from the domain transition table. The UI displays these and does not duplicate the rules.
10. Status changes made through the Kanban board follow exactly the same rules as changes made through the application details page.

---

## 6. Functional requirements

### FR-01 Authentication

Users must be able to register, sign in, sign out and access only their own information. Protected Blazor pages require authentication. Identity's built-in password and account-management capabilities must be used instead of custom credential storage. The user's time zone is captured at registration and editable on the Account page. The Web host issues browser cookies; the API accepts only validated delegated bearer credentials on business endpoints.

### FR-02 Company management

Users must be able to create companies, edit company details, view companies and associated applications, search by name and delete companies when no job applications depend on them.

### FR-03 Job application management

Users must be able to create, edit, view and delete applications; select or create a company; record job title, URL, location, employment details, salary and notes; archive and restore applications; change status from the details page; and view status history as a timeline in local time.

### FR-04 Application list

Support search by job title or company name; status and archived-state filtering; sorting by application date, updated date, company or title; and **server-side pagination**. Default sort is `UpdatedAtUtc` descending. Default page size is 20, with selectable sizes 20 and 50. All queries are restricted to the current user.

### FR-05 Kanban board

- Display non-archived applications grouped by recruitment status, one column per status (seven columns).
- Load cards from `GET /applications/board`: a flat list of slim cards (id, company, title, status, relevant date, version, allowed next statuses), grouped in Web. Cards within a column are ordered by `UpdatedAtUtc` descending. There is no column cap and no manual reordering.
- The relevant date is the created date for Interested, `AppliedOn` for Applied/Interviewing/Offered and `UpdatedAtUtc` for terminal statuses.
- Support drag-and-drop between allowed columns only. Moves are optimistic: the card moves at once, then the status API is called; on failure the card returns to its previous column with an error message.
- A move into a terminal status opens a confirmation dialog with an optional note; cancelling it returns the card. Other moves open no dialog.
- Provide an accessible, keyboard-operable "Move to…" menu on each card that uses the same move handler.
- Cards link to the application details page.

### FR-06 Interview management

Users can schedule, edit and delete interviews, set their status (Scheduled, Completed, Cancelled) on the edit form, and view an application's interviews in date order on its details page.

### FR-07 Follow-up management

Users can create, edit and delete follow-ups, assign due dates, and complete and reopen them on an application's details page. A Follow-ups page (main navigation) lists outstanding follow-ups across all non-archived applications in three sections, Overdue, Due today and Upcoming (next 14 days), each with a complete action and a link to its application.

### FR-08 Dashboard

Display, for the current user, calculated from persisted data:

- **In progress:** applications that are not archived and not terminal.
- **Applications by status:** a count for every status, including zeros, excluding archived applications.
- **Submitted in the last 30 days:** non-archived applications with `AppliedOn` from the user's local today minus 29 days to today, inclusive.
- **Upcoming interviews:** a count and the next five Scheduled interviews starting from now within the next 14 days, excluding archived applications.
- **Follow-ups:** counts of overdue and outstanding follow-ups, each linking to the Follow-ups page.
- An empty account shows a first-run prompt ("Add your first company").

### FR-09 Validation and errors

Validate requests on the server before persistence; return field-level validation errors; display user-friendly errors for invalid business operations; handle missing or inaccessible records safely; surface concurrency conflicts with reload guidance; preserve form input after recoverable failures.

### FR-10 Data export — deferred (§14)

### FR-11 REST API (initial release)

- Expose versioned, resource-oriented HTTP endpoints using ASP.NET Core Minimal APIs under `/api/v1`.
- Define typed request/response DTOs independent of EF entities and include generated OpenAPI documentation.
- Apply server-side FluentValidation and return standard Validation Problem Details for malformed or invalid inputs.
- Use consistent HTTP semantics: `200` for successful reads/updates, `201` + `Location` for creations, `204` for successful deletes, `400` for invalid commands, `401` for unauthenticated calls, `404` for nonexistent or non-owned records, and `409` for conflicts (stale concurrency versions and prohibited transitions).
- List endpoints accept search, sort, paging and filtering parameters where specified; all results are scoped to the authenticated user.
- Application status changes, archiving and follow-up completion use explicit action endpoints rather than generic entity mutation.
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
| Applications | `GET /applications/board` | Slim cards for all non-archived applications |
| Applications | `POST /applications` | Create with initial status history |
| Applications | `GET /applications/{id}` | Details |
| Applications | `PUT /applications/{id}` | Update editable non-status fields; include version |
| Applications | `DELETE /applications/{id}` | Delete with child records |
| Applications | `POST /applications/{id}/status` | Validated status transition (including reopening) with version |
| Applications | `POST /applications/{id}/archive` | Archive |
| Applications | `POST /applications/{id}/restore` | Restore |
| Applications | `GET /applications/{id}/history` | Immutable status transition timeline |
| Interviews | `GET /applications/{id}/interviews` | Interviews belonging to application |
| Interviews | `POST /applications/{id}/interviews` | Schedule interview |
| Interviews | `GET /applications/{id}/interviews/{interviewId}` | Read interview |
| Interviews | `PUT /applications/{id}/interviews/{interviewId}` | Edit interview, including status |
| Interviews | `DELETE /applications/{id}/interviews/{interviewId}` | Delete interview |
| Follow-ups | `GET /applications/{id}/follow-ups` | List follow-ups for application |
| Follow-ups | `POST /applications/{id}/follow-ups` | Create follow-up |
| Follow-ups | `GET /applications/{id}/follow-ups/{followUpId}` | Read follow-up |
| Follow-ups | `PUT /applications/{id}/follow-ups/{followUpId}` | Edit follow-up |
| Follow-ups | `POST /applications/{id}/follow-ups/{followUpId}/complete` | Mark completed (idempotent) |
| Follow-ups | `POST /applications/{id}/follow-ups/{followUpId}/reopen` | Reopen follow-up |
| Follow-ups | `DELETE /applications/{id}/follow-ups/{followUpId}` | Delete follow-up |
| Follow-ups | `GET /follow-ups/outstanding` | Overdue, due-today and upcoming groups across applications |
| Dashboard | `GET /dashboard/summary` | Aggregated current-user summary |

**Contract rules:** JSON is camelCase; enums are represented as strings; timestamps use UTC ISO 8601 and date-only fields use `YYYY-MM-DD`. Create commands never accept `UserId`, timestamps or DB-generated identifiers. The status-change command contains the target status, the expected `Version`, an optional `note` and an optional `appliedOn`; it returns the updated application including the new version. Application update commands exclude `Status`. Lists use a common page envelope (`items`, `pageNumber`, `pageSize`, `totalCount`). A child id under the wrong parent application returns `404`.

**Error contract:** Return RFC 9457 Problem Details for failures, with safe `title`, `status`, `detail` and machine-readable error codes where useful; validation failures include field errors. Do not return raw exception messages to callers. Status changes use distinct codes for an invalid transition (`invalid_status_transition`) and stale data (`concurrency_conflict`), both with `409`.

---

## 7. Application services and API clients

Service interfaces below represent application use cases. They are implemented behind the API and are **not injected into Blazor components**. Signatures are indicative; child-record methods take the parent `applicationId` from the route.

### IJobApplicationService

- `GetPagedAsync(query, userId, ct)`
- `GetBoardAsync(userId, ct)`
- `GetByIdAsync(id, userId, ct)`
- `GetStatusHistoryAsync(id, userId, ct)`
- `CreateAsync(command, userId, ct)`
- `UpdateAsync(id, command, userId, ct)`
- `ChangeStatusAsync(id, command, userId, ct)`
- `ArchiveAsync(id, userId, ct)`
- `RestoreAsync(id, userId, ct)`
- `DeleteAsync(id, userId, ct)`

### ICompanyService

- `GetAllAsync(query, userId, ct)`
- `GetByIdAsync(id, userId, ct)`
- `CreateAsync(command, userId, ct)`
- `UpdateAsync(id, command, userId, ct)`
- `DeleteAsync(id, userId, ct)`

### IInterviewService

- `GetForApplicationAsync(applicationId, userId, ct)`
- `GetByIdAsync(applicationId, id, userId, ct)`
- `CreateAsync(applicationId, command, userId, ct)`
- `UpdateAsync(applicationId, id, command, userId, ct)`
- `DeleteAsync(applicationId, id, userId, ct)`

### IFollowUpService

- `GetForApplicationAsync(applicationId, userId, ct)`
- `GetByIdAsync(applicationId, id, userId, ct)`
- `GetOutstandingAsync(userId, ct)`
- `CreateAsync(applicationId, command, userId, ct)`
- `UpdateAsync(applicationId, id, command, userId, ct)`
- `CompleteAsync(applicationId, id, userId, ct)`
- `ReopenAsync(applicationId, id, userId, ct)`
- `DeleteAsync(applicationId, id, userId, ct)`

### IDashboardService

- `GetSummaryAsync(userId, ct)`

### Cross-cutting application rules

The API obtains the user's Identity ID from its validated principal and passes it to application services. Neither Web forms nor API JSON requests may specify or override `UserId`. The services verify ownership on all affected records, including child records (through the parent application).

Application command/query DTOs, validation and result types are independent of HTTP and Blazor. EF Core entities never appear in public API responses. Date rules use `IUserClock` (§4.8).

### Typed clients in RolePath.Web

Provide small focused Web client interfaces (`IJobApplicationsApiClient`, `ICompaniesApiClient`, `IInterviewsApiClient`, `IFollowUpsApiClient`, `IDashboardApiClient`). Implement them using an `HttpClient` configured with `RolePathApi:BaseUrl` and a user-scoped token provider. Handle Problem Details, `401`, `404`, validation and `409` explicitly. Do not duplicate server-side business rules in clients; client-side form validation is for usability only.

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
- Concurrency configuration (job applications only).

`DateTime` values are stored and read as UTC through a model-wide convention.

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

The application must never delete another user's records. Self-service account deletion is not offered in the first release.

### 8.5 Concurrency

Job applications use an application-managed `Guid Version` configured as an EF Core concurrency token.

Each successful update, status change, archive and restore regenerates the value.

Commands that modify an application include the version last read by the UI. If another operation has already changed the record, the API returns a `409 concurrency_conflict` and the UI asks the user to reload instead of overwriting data. Services also translate `DbUpdateConcurrencyException` into the same conflict.

This is suitable for SQLite, which does not provide SQL Server-style automatic `rowversion` behaviour.

Interviews and follow-ups have no concurrency token: last write wins (known limitation). Changes to them do not change the parent application's `Version` or `UpdatedAtUtc`.

### 8.6 Database migrations

- Store EF Core migrations in source control.
- Use migrations to create and evolve the database.
- Do not use `EnsureCreated()` for normal application startup.
- Use SQLite in-memory databases for relational integration tests.
- Keep development seed data (a demo account with sample companies, applications, interviews and follow-ups) separate from production data, and run it in Development only.
- API host owns business-data access and migrations; the Web host only accesses Identity persistence for authentication/account management.
- Both hosts require a consistent Identity user store; local SQLite file locking should be handled through normal EF Core transaction and connection settings.

---

## 9. Security requirements

### SEC-01 Browser authentication

`RolePath.Web` uses ASP.NET Core Identity for registration, sign-in, sign-out and account handling, and issues secure HttpOnly authentication cookies. Account and sign-in flows use normal HTTP response endpoints/static SSR where required by Blazor Interactive Server. Protect cookie-authenticated state-changing HTTP requests against CSRF and use HTTPS in deployed environments. Unused template features (personal-data deletion, passkeys) are removed or hidden.

### SEC-02 Web-to-API authentication

The Web host must issue short-lived, signed per-user delegation tokens **only after validating the current authenticated Identity session**. The private signing key remains on the Web server; the API holds only verification material. Set strict issuer/audience/signature/lifetime checks, disable unexpected signing algorithms, and reject missing/expired/invalid tokens with `401`. The API must never accept an untrusted `X-User-Id` header or an unsigned user identifier as authorisation. Browser JavaScript never receives API tokens.

Keep bearer credentials in per-call headers only, not a singleton HTTP client header shared across users. Avoid persisting tokens in browser storage or logging them. Ensure interactive circuits use a supported authentication-state abstraction. Short token expiry bounds post-sign-out validity.

### SEC-03 User ownership

Every business query and mutation must enforce ownership. Users cannot access others' companies, applications or children by changing URL IDs. Return not-found behaviour for non-owned resource IDs, to reduce disclosure. On company reassignment, verify that the target company belongs to the caller.

### SEC-04 Input handling

- Validate all submitted data server-side with FluentValidation and domain invariants.
- Do not render stored notes as raw HTML.
- Validate external URLs before presenting them as links.
- Use EF Core parameterised queries.
- Avoid logging passwords, tokens, sensitive notes or user credentials.
- Do not trust `UserId`, timestamps, status history, time zone values or concurrency values that should be system-controlled.

### SEC-05 Transport and API exposure

Both Web and API run over HTTPS, with HSTS outside Development. Restrict API network exposure to the Web host where possible; network isolation is defence in depth, **not** a substitute for API authentication. CORS is unnecessary for server-side Blazor calls and should not be enabled. Rate limiting and request-size limits are deferred until public deployment (§14).

### SEC-06 Error handling

Return consistent, safe Problem Details from the API, log unexpected errors server-side, and display user-friendly errors in Web. Do not expose SQL, signing keys, stack traces or internal connection information.

### SEC-07 Secret management

Keep private signing keys and production secrets outside repository/configuration files committed to Git. Supply the API with public verification material. Document how to provision development keys (user secrets) without checking them into source control, and document the manual key-rotation procedure. Automated rotation with overlapping keys is deferred (§14).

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

**Overview**

- Company
- Job title
- Status, with a status menu showing the allowed next statuses (hidden when archived)
- Employment details
- Salary
- Job advertisement link
- Notes

**Status history**

- Chronological timeline of status transitions
- Date and time in the user's time zone
- Previous and new status ("Created" for the initial entry)
- Optional note

**Interviews**

- Interviews in date order with type, local start time, status and location
- Add, edit and delete actions

**Follow-ups**

- Pending and completed activities
- Due dates
- Complete, reopen, edit and delete actions

### 10.3 UX requirements

- Responsive layouts for desktop and mobile.
- Consistent loading and empty states.
- Accessible labels and validation feedback.
- Keyboard-accessible controls, including a non-drag alternative on the board.
- Confirmation before destructive actions and before moves into terminal statuses.
- Clear feedback for save and status-change operations.
- UI text uses sentence case.
- All business-data interactions use typed API clients; forms map server validation and Problem Details to user-facing feedback.

---

## 11. Testing strategy

**Principle:** test each behaviour once, at the lowest layer that can prove it. API tests cover what is specific to HTTP (status codes, routing, `Location`, ownership through routes); component tests cover components with their own logic. Every test must be able to fail for the reason its name gives. Conventions for new tests are in `claude/RolePath-test-infrastructure-review.md` (Part 5) and the working notes.

### 11.1 Unit tests

- The status transition table (every pair, as a truth table).
- Follow-up due rules (overdue, due today, upcoming) at date boundaries, including a time-zone boundary.
- `UserClock` and time-zone resolution.
- Validators: one focused test set per command covering its key rules.
- Salary range validation and company name normalisation.

### 11.2 Persistence and application integration tests

Use SQLite in-memory databases (not EF Core's InMemory provider):

- Creating an application persists its initial history.
- A status change persists the new status, exactly one history row and a new version; `AppliedOn` is defaulted when required.
- Invalid transitions and stale versions leave the database unchanged.
- A same-status request saves nothing.
- History is returned in chronological order.
- Deleting an application removes associated child records.
- Deleting a company with applications is rejected; duplicate company names are rejected per user.
- Queries return only the current user's records; filtering, sorting and pagination return expected results.
- Completing a follow-up twice keeps the original timestamp.
- The board excludes archived applications.
- Dashboard figures, with seeded edge data (30-day boundary, archived and terminal applications, another user's data).

### 11.3 API endpoint integration tests

Use `WebApplicationFactory<RolePath.Api.Program>`, an isolated SQLite database and a test token issuer:

- Anonymous requests and invalid, expired, wrong-audience or incorrectly signed tokens return `401`.
- For each resource: one creation returns `201` with `Location`; another user's id returns `404`; for child resources, a child under the wrong parent returns `404`.
- Invalid input returns validation Problem Details without database writes.
- Invalid transitions and concurrency conflicts return `409` with their distinct codes.
- No status or ownership field can be changed through generic application updates.
- Outstanding follow-ups and the dashboard are scoped to the user.

### 11.4 Blazor component tests

Use bUnit with fake typed API clients:

- Application form validation and API validation errors mapped to fields without losing input.
- Status change from the details page, including the conflict message.
- Kanban: a move succeeds; a failed move rolls back; cancelling the terminal confirmation rolls back (driven through the "Move to…" menu).
- Follow-up completion feedback.

### 11.5 Manual smoke tests

1. Start both hosts, register and sign in through Web (or sign in as the demo user).
2. Create a company and an Interested application.
3. Move it to Applied; check `AppliedOn` was set and the timeline shows the change.
4. Schedule an interview and move the application to Interviewing on the board.
5. Create a follow-up due today; check it appears on the Follow-ups page and dashboard; complete it.
6. Move to Offered and then Accepted (confirm dialog); reopen it to Interviewing; check history and dashboard.
7. Sign in with a different account and verify cross-user isolation.
8. Verify API calls return `401` without credentials.
9. Open the same application in two tabs, change status in one, then in the other; check the reload message.

---

## 12. Implementation plan

The step-by-step plan with estimates and status is in `claude/RolePath-roadmap.md`.

| Milestone | Status | Scope |
| --- | --- | --- |
| 1 — Foundation and hosts | ✅ Complete | Solution, both hosts, Identity, delegated tokens, EF Core, migrations |
| 2 — Companies and applications | ✅ Complete | CRUD, search, filtering, paging, archive/restore, error handling, test infrastructure |
| 3 — Recruitment workflow | In progress (time zone done) | Transition table, status changes, history, details page status menu and timeline |
| 4 — Kanban board | Not started | Board endpoint, drag-and-drop with rollback, accessible menu |
| 5 — Interviews and follow-ups | Not started | Both resources, details page sections, Follow-ups page |
| 6 — Dashboard | Not started | Summary endpoint and page |
| 7 — Finalisation | Not started | README, keys/secrets setup, seed data, CI, screenshots, UX pass |

**Final exit criterion:** a developer can clone the repository, configure keys and the database, run both hosts, sign in, use RolePath through its API-backed Blazor UI and run the full test suite, using the README.

---

## 13. Definition of done

The first release is complete when:

- Both hosts run from the README on a fresh clone, with development keys and migrations set up, in about ten minutes.
- Users can register and sign in through the Web host; a demo account with sample data is seeded in Development.
- All business-data operations initiated by Blazor use the API, which validates delegated user tokens and enforces data isolation; cross-user access is tested at the API for every resource.
- Companies and applications can be managed as in Milestone 2.
- Applications move through valid statuses from the details page and the Kanban board (drag-and-drop and the accessible menu), using one transition table; every change is recorded once in history and shown on the timeline; stale versions produce a clear reload message.
- Interviews and follow-ups can be managed on the details page; follow-ups can be completed and reopened; the Follow-ups page shows overdue, due-today and upcoming items.
- The dashboard shows correct current-user figures as defined in FR-08.
- All automated tests pass in GitHub Actions, and there are no open essential audit findings.
- The README covers the architecture, setup, running, testing, OpenAPI usage, key decisions, known limitations and the future work in §14.

### Success criterion

The finished application demonstrates maintainable .NET business software with meaningful relational data, workflow rules, secure authentication and authorisation, a real API-driven Blazor frontend, focused automated testing and a professional user interface.

---

## 14. Future work (deferred from the first release)

Listed in the README as next steps.

| Item | Notes |
| --- | --- |
| Public deployment | Hosting for both hosts, production database, secrets and key provisioning. |
| Signing-key rotation | `kid` in tokens and multiple verification keys on the API. Manual procedure documented in v1. |
| Sign-out across circuits | Shorter Identity revalidation interval; other open circuits currently stay signed in until revalidation. |
| Host-level Web→API test | Two `WebApplicationFactory` instances verifying the delegated identity end to end. |
| Rate limiting and request-size limits | Needed once publicly deployed. |
| Health checks on both hosts; trace id shown in Web error messages | Operational polish. |
| Concurrency on interviews and follow-ups | Currently last-write-wins. |
| Daylight-saving edge cases for interview times | Gap/overlap times are not specially handled. |
| Board accessibility polish | Live-region announcements and focus return after moves. |
| CSV export (FR-10 in v1.3) | Export the current user's applications. |
| Self-service account deletion | Requires an API use case that deletes the user's business data. |
