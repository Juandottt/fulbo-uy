# FulboUY — Project Instructions

## Collaboration and boundaries

- Write code, documentation, branch names, and commit messages in English.
- User validation runs in parallel and does not block development of the agreed MVP. Existing code and backlog items do not establish user demand or expand the approved scope.
- Inspect relevant code before proposing changes. Prefer minimal changes and existing patterns; do not perform broad refactors without an explicit request.
- Do not delete existing files. Before an approved replacement, preserve a dated archive and verify that it matches the original. Never overwrite an existing archive.
- Never print or commit secrets, real tokens, environment files, or connection strings. Use placeholders in `.env.example`.

## Operating model

Work in continuous cycles within the approved MVP (`docs/10-product-scope.md`, `docs/11-roadmap.md`):

1. Inspect the current state.
2. Pick the next task by priority.
3. Implement it with the existing patterns, using TDD where appropriate.
4. Run tests, builds, and security checks (secret scan, `npm audit`, `dotnet list package --vulnerable`).
5. Fix the regressions found.
6. Commit verified changes in logical groups.
7. Continue with the next task.

- Routine implementation decisions do not need approval. Use subagents and parallel work when they help. Prefer progress reports over permission requests.
- Stop and ask only for: destructive operations, unverified credentials, significant product decisions, changes outside the approved scope, blockers that cannot be resolved independently, and the actions that need explicit authorization under "Git and document ownership".

## Architecture — actual project names

The backend targets .NET 10. `global.json` selects SDK 10.0.301 or a later 10.0 SDK, and `dotnet-tools.json` pins `dotnet-ef` (run `dotnet tool restore` once).

| Location | Responsibility |
| --- | --- |
| `src/FulboUY.API/` | HTTP controllers, request/response DTOs, middleware, authentication/authorization setup, and dependency wiring in `Program.cs` |
| `src/FulboUY.Application/` | Use-case services, business rules, service/repository interfaces, application DTOs, and JWT settings |
| `src/FulboUY.Domain/` | Entities and enums; no infrastructure dependencies |
| `src/FulboUY.Infrastructure/` | EF Core SQL Server persistence, `Data/AppDbContext.cs`, repositories, and migrations |
| `client/src/` | React 19 JavaScript UI; pages, components, auth context, and HTTP calls in `api/` |
| `tests/FulboUY.Application.Tests/` | Application service tests using MSTest, Moq, and FluentAssertions |
| `tests/FulboUY.API.Tests/` | API startup configuration tests, and HTTP permission tests on a disposable SQL Server database, using MSTest and FluentAssertions |

Project references: API references Application and Infrastructure; Application references Domain; Infrastructure references Application and Domain; Domain has no project references. Do not rename projects to WebApi, BusinessLogic, or DataAccess.

- Keep controllers thin: HTTP concerns and delegation belong there; business decisions belong in Application services.
- Keep persistence in Infrastructure behind the repository interfaces in Application. Do not add EF Core or SQL dependencies to Domain.
- Use DTOs at API boundaries rather than returning persistence entities directly. A DTO is the explicit data shape accepted or returned by a boundary.
- Existing authentication uses JWT and BCrypt. `AuthService` currently creates tokens in Application. Do not move it or redesign authentication without an approved task.
- Frontend tooling: React 19, Vite, Tailwind CSS, React Router, and Axios. The existing client uses `/api`; inspect its configuration before changing API URLs.
- Docker files exist; their presence does not establish a working deployment.

## Verification

From the repository root:

```powershell
dotnet build FulboUY.sln
dotnet test FulboUY.sln
```

From `client/`:

```powershell
npm ci
npm run lint
npm run build
```

- These commands generate or replace dependencies/build outputs. Preserve existing outputs or use a separate verification copy when required by the file-preservation rule.
- Use TDD for complex features: first demonstrate a failing behavior test, implement the smallest change, then improve structure while tests pass. Focus tests on business behavior.
- Report the commands actually run, their results, warnings, and limitations. Distinguish documentation claims, code inspection, compilation, unit tests, and a working user journey.
- Never invent passing tests, deployed environments, or completed features. Mark unresolved verification and decisions as TODOs in the relevant handoff or task document.
- Read `docs/09_TEST_STRATEGY.md` and `.claude/GUIA_PRUEBAS.md` when relevant. Verify examples against the code before using them; historical guides may be outdated.

## Git and document ownership

- Follow the approved task and branch plan; never work directly on main/develop. Use Conventional Commits such as `test:`, `feat:`, `fix:`, `refactor:`, `docs:`, and `chore:`.
- Local commits of verified work within the approved MVP do not need prior approval. Pushes, merges, force pushes, pull requests, branch deletions, visibility changes, and GitHub settings changes each require explicit authorization.
- Never include AI attribution in commits, pull requests, or documentation: no co-author trailers, session links, or generated-by lines. Technical references to coding tools are allowed.
- Never use destructive cleanup or history rewriting to discard work. Inspect the diff and stage only files belonging to the approved task; never stage all untracked files blindly.
- Keep local tool settings and temporary verification files out of commits. Changes to shared agent configuration must be explicitly scoped and reviewed.
- Consult `HANDOFF.md`, `docs/00_PROJECT_OVERVIEW.md`, `docs/05_USER_STORIES.md`, and `docs/06_ROADMAP.md` for context. Their historical next steps do not override the current approved scope. Do not replace `HANDOFF.md` or `docs/06_ROADMAP.md` without explicit approval.
- Verify claims about coding tools against official documentation and cite sources. Keep tool research, verification results, and the changing backlog outside this instruction file.
