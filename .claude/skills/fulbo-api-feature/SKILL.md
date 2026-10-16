---
name: fulbo-api-feature
description: Implement an approved FulboUY API feature across Domain, Application, Infrastructure and API, using the Product slice as the reference.
disable-model-invocation: true
argument-hint: [feature-name]
---

# FulboUY API feature

Use only for a feature that already has an approved plan and branch (see `AGENTS.md`). Read the Product slice first; it is the most complete example in the repo.

## Where each piece goes

| Layer | Path | Holds |
| --- | --- | --- |
| Domain | `src/FulboUY.Domain/Entities/` | Entity, no infrastructure references |
| Application | `src/FulboUY.Application/Interfaces/` | `IXService` and `IXRepository` contracts |
| Application | `src/FulboUY.Application/Services/` | Business rules and validation |
| Application | `src/FulboUY.Application/DTOs/X/` | Internal DTOs |
| Infrastructure | `src/FulboUY.Infrastructure/Repositories/` | EF Core repository; add the `DbSet` in `Data/AppDbContext.cs` |
| API | `src/FulboUY.API/Controllers/` | Thin controller |
| API | `src/FulboUY.API/DTOs/X/` | Request and response DTOs |
| API | `src/FulboUY.API/Program.cs` | `AddScoped` for the repository and the service |

Tests go in `tests/FulboUY.Application.Tests/`.

## Procedure

1. Read `AGENTS.md`, the Product files above, and the closest existing feature.
2. Write the failing service test first (MSTest, Moq, FluentAssertions). Follow the existing style: `Method_ShouldX_WhenY`, one `Mock<IXRepository>`, a `CreateService()` helper.
3. Implement the smallest change in the service, then the repository, then the controller.
4. Keep the controller thin: `[ApiController]`, `[Route("api/...")]`, `[Authorize]` on the class, `[Authorize(Roles = "Admin")]` for admin actions, `[ProducesResponseType]` for each outcome. Map to response DTOs; never return entities.
5. Before adding a new error-to-status mapping, look at how existing controllers and middleware translate service failures. Do not classify errors by message text (see `docs/technical-debt/2026-10-15-match-join-errors.md`).
6. Authentication is existing JWT plus BCrypt with roles Admin and Player. Do not redesign it.
7. Create an EF migration only when the model changes. Never run `dotnet ef database update` without explicit approval.
8. Verify with the `local-ci-check` skill and report what was actually run.
9. Commit on the feature branch with Conventional Commits (`test:` before `feat:`). Stage explicit paths only. Never push.

## Status codes in use

200 read or update, 201 create (`CreatedAtAction`), 204 delete, 400 invalid input, 401 missing token, 403 wrong role, 404 not found, 409 conflict.