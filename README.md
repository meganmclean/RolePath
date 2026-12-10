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

# Simplify the RolePath scope

## My constraints (fill in before sending)
- Time available: 3-4 hours per day; finish in 1.5 weeks time. Note: I am a perfectionist so I tend to work slowly.
- Roles I'm applying for: junior/mid .NET full-stack developer
- What the project must demonstrate: Minimal APIs, EF Core, Blazor, auth, testing
- Must keep: kanban board, open to suggestions
- Happy to drop: inability to change status from edit form, complex concurrency handling, also open to suggestions

If you have queries or suggestions, ask me about them before recommending anything.

## Context
RolePath is a portfolio project: a job application tracker. It's a .NET 11 Blazor Web App (Interactive Server, MudBlazor) plus a separate Minimal API host, with EF Core + SQLite, delegated JWTs from Web to API, FluentValidation, ProblemDetails, Mapperly, and xUnit/bUnit/NSubstitute tests.

The scope has grown well beyond what I intended. The project is more complicated than it was meant to be and is taking much longer than expected. I want to finish a professional-quality, portfolio-worthy app in the time I actually have, not build every feature in the specification.

**Where it stands:** Milestones 1–2 are complete (companies, job applications CRUD, search, paging, archive/restore, error handling, test infrastructure). In Milestone 3, step 3.1a (capturing the user's time zone) is merged, and 3.1b (a user clock in both hosts) is next. Nothing from Milestones 4–7 has started.

## Read first
1. `RolePath-specification.md`: the original specification.
2. `claude/RolePath-roadmap.md`: the audit findings, the spec gap decisions (G1–G30) and the step-by-step roadmap with status.
3. `claude/RolePath-working-notes.md`: current state and decisions made so far.
4. The code on `main` in GitHub `meganmclean/rolepath`, only as needed to judge how much is already built.

## What I want from you
Review the specification and the roadmap with a view to **simplifying the project** so I can finish it. Specifically:

1. **Find where the complexity comes from.** Identify the features, requirements and design decisions that add the most time and complexity, both what's left to build and what's already built that keeps costing effort (for example, through tests or cross-cutting rules every feature must follow). For each one, say what it costs and what it actually shows an employer.
2. **Classify every remaining feature and requirement** as **Keep**, **Simplify** (say how), **Defer** (a "future work" item in the README) or **Cut**. Judge each one on its portfolio value against its cost, given my constraints. Be willing to recommend cutting things I've already planned in detail.
3. **Look at the decisions already made** (in the roadmap's G-decisions and the working notes) and flag any that could be simpler without hurting what the project shows. Don't recommend undoing finished, working code unless keeping it costs ongoing effort; say which it is.
4. **Propose a revised plan:** the minimum set of milestones and steps to reach a finished, presentable app, with a rough effort estimate (in sessions or hours) for each, and a clear definition of done.
5. **Recommend how much testing is enough** for the remaining work. I want meaningful tests, not exhaustive ones.

## Principles
- A smaller app that's finished, polished and well tested is a better portfolio piece than a larger one that's half done.
- Keep the engineering standards that matter to employers (clean boundaries, validation, error handling, security, focused tests). Cut breadth, not quality.
- Prefer simplifications that remove whole features or cross-cutting rules over ones that trim details.
- Be direct. If you think the two-host design, the delegated tokens or any other foundation decision is over the top for this project, say so and explain the trade-off. But also say whether changing it now is worth the effort.

## Output
1. A short summary: the main sources of complexity and your overall recommendation.
2. A table of every remaining feature and requirement: item, recommendation (Keep/Simplify/Defer/Cut), reason, effort saved.
3. Decisions to revisit, if any, with the trade-off for each.
4. The revised milestone plan with effort estimates and a definition of done.
5. Open questions for me.

**Don't edit any project documents yet.** Once I've agreed the new scope, I'll ask you to update the specification (as a new version, noting what changed) and the roadmap.