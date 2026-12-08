# RolePath — Error Handling Review

**Baseline:** `main` @ `e886a7c` ("Milestone 2.6 review (#9)"), reviewed 3 Dec 2026.
**Verdict:** No complete rewrite. The foundations (`GlobalExceptionHandler`, `ValidationFilter`, `ApiResponseHandler`, `ApiCallRunner`, `FormDialogBase`, `DataGridPageBase`) are the right shape. The problems are **gaps and inconsistencies between them**: errors that are swallowed, messages built from the wrong source, and pages that bypass the shared plumbing. A targeted refactor in seven steps (Part 5) fixes all of it, and makes Milestones 3–5 cheaper because new error types slot in without new handler code.

---

## Part 1 — Why you're not seeing errors

These are bugs: a failure happens, and the user sees nothing or sees success.

| # | Where | What happens | Why |
|---|---|---|---|
| E1 | `DeleteCompanyDialog.DeleteAsync` | A failed delete (e.g. company has applications) **closes the dialog as if it succeeded**. The page reloads and the company is still there, with no message. | `MudDialog.Close(DialogResult.Ok(true))` runs after `RunApiAsync` regardless of `result.Succeeded`. |
| E2 | `JobApplicationDetails` and `CompanyDetails` (load) | Opening a missing or another user's record shows a **blank page**, not "This … no longer exists". | `GetByIdAsync` uses `allowNotFound`, so a 404 becomes `null`, and `ApiCallRunner` reports that as **success**. The pages' `MapApiError` for `*_not_found` is never reached. |
| E3 | `FormDialogBase` (validation) | Server validation errors for fields that **aren't on the form** (e.g. `Version`, or a rule keyed to a field the dialog doesn't render) are **silently dropped**. The banner shows only "One or more validation errors occurred." | Server errors are only surfaced through `ValidatePropertyAsync`, which runs per *rendered* input. Nothing shows the leftovers. |
| E4 | `InvalidJobApplicationException` (e.g. AppliedOn rule) | Returned as a **400 with no `errors`**, so it can't be shown on the field it's about. | It's a business-rule exception mapped to a bare 400, not a validation problem. |
| E5 | Blazor event handlers outside `ApiCallRunner` | Any unexpected exception (a null reference in a handler, a bug in a dialog) **kills the circuit**. The user gets the generic reconnect UI. | There's no `ErrorBoundary` around page content. |

## Part 2 — Why the messages are poor

| # | Where | Problem |
|---|---|---|
| M1 | `GlobalExceptionHandler` → `Detail = exception.Message` | `ConcurrencyConflictException` and `JobApplicationNotFoundException` have **no message**, so `detail` is *"Exception of type 'RolePath.Application.JobApplications.Exceptions.ConcurrencyConflictException' was thrown."* That leaks internal type names and is meaningless to users. |
| M2 | `ApiResponseHandler` → `ApiException.Message = Detail ?? Title` | The server's `detail` becomes the exception message, and several `MapApiError`s show it directly (`{ StatusCode: Conflict } => ex.Message`, and even `InternalServerError => ex.Message`). So users see whatever text the server produced, including M1. |
| M3 | Message wording scattered across components | "This company no longer exists." appears in **5 places**; the concurrency message in 4; `Forbidden`/`Unauthorized` are re-mapped in pages even though `ApiCallRunner` handles them *before* `mapError` (dead code). Any change means hunting through components, and they've already drifted ("…while deleting the **company**" in the *application* delete dialog). |
| M4 | 500s and unknown errors | The user sees a generic message; the log says only `API returned 500`. There's **no trace id** in the API's handled responses (the handler writes JSON directly instead of via `IProblemDetailsService`), and Web doesn't capture or show one, so you can't match a user's report to the API log (SEC-06). |
| M5 | Validation banner | "One or more validation errors occurred." is the framework's title, not a helpful instruction. |
| M6 | Session expired | The message is right, but there's no way to act on it (no sign-in link). |

## Part 3 — Smaller inconsistencies

- **Two Problem Details shapes.** Framework-generated responses (validation, 401, 500) go through `IProblemDetailsService` and carry `traceId`; `GlobalExceptionHandler`'s don't. Bodyless results (`TypedResults.NotFound()` on GET by id, the 401 from authentication) have **no `code`**.
- **Malformed requests** (bad JSON, numeric enum, unparsable GUID in a body) surface as `BadHttpRequestException`. They're not mapped explicitly, so their status and body depend on pipeline defaults.
- **Log levels:** every mapped business outcome (a 404, a duplicate name) logs at **Warning with a stack trace**. That's noise; these are expected outcomes.
- `GetUserId()` throws `UnauthorizedAccessException`, which is unmapped and becomes a 500. It's unreachable in practice, but if it happens it should be a 401.
- `DeleteJobApplicationDialog` hand-rolls its own try/catch instead of using `FormDialogBase`, so it misses the shared behaviour (and has the wrong entity in one message).
- `ApiErrorCodes` is a non-static class, and there's no code for validation, malformed requests, or unexpected errors.
- The GET list endpoint validates by hand while every other endpoint uses `ValidationFilter<T>`.

---

## Part 4 — Target design

### Principles
1. **Every non-success response is RFC 9457 Problem Details with a `code` and a `traceId`**, whatever produced it: domain exception, validation, binding failure, auth, 404, or crash.
2. **The API's `detail` is safe and developer-oriented; the UI owns user-facing wording.** Web chooses messages from the **error code**, through one catalog. Server text is never shown to users.
3. **Expected outcomes aren't errors in the logs.** 4xx business outcomes log at Information without a stack; 5xx log at Error with one.
4. **No silent failures.** Every API call in Web goes through `ApiCallRunner`; every result is checked; every field error is shown somewhere.

### API

**Exception categories (Application layer).** Replace "one handler case per exception" with a small hierarchy, so new errors in Milestones 3–5 need **no handler changes**:

```text
RolePathException (abstract)      Code (string), Message (safe text)
 ├─ NotFoundException       → 404   CompanyNotFound, JobApplicationNotFound, …
 ├─ ConflictException       → 409   DuplicateCompanyName, CompanyHasApplications,
 │                                   ConcurrencyConflict, (M3) InvalidStatusTransition, ApplicationArchived
 └─ BusinessRuleException   → 400   + optional Field (spec FR-11: 400 for invalid commands)   (AppliedOn rules)
```

- The Application layer knows **categories**, not HTTP statuses. The API maps category → status in one place.
- Every concrete exception passes a **code** from `ApiErrorCodes` and a **curated message** to the base constructor. No exception is ever message-less again (fixes M1).
- `BusinessRuleException` with a `Field` is written as a **validation problem** with `errors[field]`, so the UI shows it on the input (fixes E4). Without a field, it's a plain problem.

**`GlobalExceptionHandler`**
- One case per **category**, plus `BadHttpRequestException` → 400 `invalid_request`, and `UnauthorizedAccessException` → 401.
- Write through **`IProblemDetailsService.TryWriteAsync`**, not `WriteAsJsonAsync`, so `traceId` and the standard fields are added consistently (fixes the two shapes).
- Information-level log with the code; no stack for expected outcomes.

**`AddProblemDetails(options => options.CustomizeProblemDetails = …)`**
- Add `traceId` (`Activity.Current?.Id ?? HttpContext.TraceIdentifier`) if missing.
- If there's no `code` yet, add one from the status: 400 `validation_failed` (when `errors` exists), 401 `unauthenticated`, 403 `forbidden`, 404 `not_found`, 500 `unexpected_error`. This covers framework-generated and bodyless responses.

**Endpoints**
- GET by id: when the service returns `null`, return a 404 problem with the **entity-specific** code (throw the `…NotFoundException`, or `TypedResults.Problem` with the code). That gives the details pages something to map (fixes part of E2).
- Use `ValidationFilter<T>` for the list query as well.

### Web

**`ApiException`:** add `TraceId` and keep the server `Detail` as a separate property for **logging only**. Its `Message` is no longer shown to users.

**`ApiErrorMessages` (new, one catalog):** a dictionary from error code to user message, e.g. `company_not_found` → "This company no longer exists.", `concurrency_conflict` → the reload message. It's the single place wording lives (fixes M3).

**`ApiCallRunner` resolution order:**
1. `UnauthorizedAccessException` / 401 → session expired (unchanged, cannot be overridden).
2. 400 with `errors` → field errors + banner "Please correct the highlighted fields." (fixes M5).
3. Component's `mapError` (only for **context-specific** overrides; most go away).
4. **Catalog by code.**
5. Status fallback (403, 404, 409).
6. The call's `failureMessage`. For 5xx and unexpected errors, append "Reference: {traceId}" and log at Error with the trace id (fixes M4).

**`FormDialogBase`**
- Track which properties have been validated by a rendered input (`ValidatePropertyAsync` already sees every one). After a failed save, any server field error for a property **not** in that set goes into the banner, so nothing is dropped (fixes E3).
- `SubmitAsync` stays the only path to close on success.

**Delete dialogs:** move both onto a shared confirm pattern (`FormDialogBase` or a small `ConfirmDialogBase`) that **only closes on success** (fixes E1) and uses the runner (removes the hand-rolled try/catch).

**Details pages:** treat a `null` result as **not found**, with an empty state: "This application no longer exists." plus a link back to the list (fixes the rest of E2). Keep the current record visible while reloading instead of clearing it first.

**Safety net:** wrap `@Body` in `MainLayout` with an **`<ErrorBoundary>`** that shows a friendly "Something went wrong" panel with a "Try again" button, and call `Recover()` on navigation so one broken page doesn't block the rest (fixes E5).

**Session expired (optional):** show a "Sign in" action with the session message, pointing at the login page with a `returnUrl` and `forceLoad: true`.

---

## Part 5 — Refactor plan (build order)

Each step leaves the suite green. Do this **before** the 2.10 tests, so you test the final behaviour rather than writing tests for behaviour you're about to change.

**EH.1 — Exception hierarchy and codes (Application)**
- Files: C `Application/Common/Exceptions/RolePathException`, `NotFoundException`, `ConflictException`, `BusinessRuleException`; T every existing domain exception to derive from the right base with a code and curated message; T `ApiErrorCodes` (make static; add `validation_failed`, `invalid_request`, `unauthenticated`, `forbidden`, `not_found`, `unexpected_error`).
- Watch out: keep codes stable; they're part of the API contract and Web's catalog keys.

**EH.2 — API handler and Problem Details customisation**
- Files: T `GlobalExceptionHandler` (category switch, `IProblemDetailsService`, `BadHttpRequestException`, log levels); T `AddApi` (`CustomizeProblemDetails`).
- Watch out: `TryWriteAsync` returns `false` if no writer can handle the request (e.g. an `Accept` header that excludes JSON). Fall back to `WriteAsJsonAsync` in that case so the client still gets a body.

**EH.3 — Endpoints**
- Files: T both endpoint classes (GET by id → coded 404; list query via `ValidationFilter<T>`); move the AppliedOn checks in `JobApplicationService` to `BusinessRuleException` with `Field = "AppliedOn"`.

**EH.4 — Web exception and message catalog**
- Files: T `ApiException` (+ `TraceId`, `Detail`); T `ApiResponseHandler` (read `traceId`, stop using `detail` as the message); C `ApiErrorMessages`; T `ApiCallRunner` (resolution order above).
- Watch out: `traceId` arrives as an extension (`problem.Extensions["traceId"]`), like `code`.

**EH.5 — Components**
- Files: T `FormDialogBase` (unmatched field errors → banner); T `DeleteCompanyDialog`, `DeleteJobApplicationDialog` (close only on success, use the runner); T `JobApplicationDetails`, `CompanyDetails` (`null` → not-found state); delete `MapApiError` cases now covered by the catalog. Keep only genuinely contextual overrides.

**EH.6 — Safety net**
- Files: T `MainLayout.razor` (`ErrorBoundary` + recover on navigation); C a small `ErrorFallback` component.

**EH.7 — Tests**
- **API:** each category returns its status with `code` and `traceId`; a domain exception's `detail` is the curated message (never "Exception of type …"); malformed JSON → 400 `invalid_request`; GET by id for another user's record → 404 with the entity code; AppliedOn in the future → validation problem with an `AppliedOn` key.
- **Web unit:** `ApiCallRunner` resolves catalog → status → fallback in order; 5xx message includes the trace id; 401 can't be overridden.
- **bUnit:** delete dialog stays open and shows the message on 409; details page shows the not-found state; a server error for a field not on the form appears in the banner; `ErrorBoundary` shows the fallback when a child throws.

### What stays as it is
`ValidationFilter<T>`, the per-request bearer token flow, `ApiCallRunner`'s cancellation handling, `DataGridPageBase.LoadAsync`'s superseded-request logic, `FormDialogBase`'s per-field server-error precedence, and the snackbar pattern for row actions. These are working well.
