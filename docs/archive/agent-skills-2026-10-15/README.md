# Archived agent skills (2026-10-15)

These 17 files were moved here with `git mv` from `.claude/skills/skills/`, keeping their relative paths. Nothing was deleted or rewritten. The only rename is the external package's `SKILL.md`, now `SKILL.original.md`, so no tool treats it as an active skill.

## Why they were archived

- Only one file had skill metadata; the rest were loose reference notes without a name or description.
- Most examples were TypeScript or NestJS, taken from the external `solid-skills` package (MIT, see `skills/solid-skills-main/README.md`).
- Five files described a different project or architecture: `webapi-skill`, `jwt-authentication`, `repository-pattern`, `github-actions-skill` (layers named WebApi/BusinessLogic/DataAccess; roles Client/Dispatcher/Administrator) and `strategy-pattern` (a delivery kitchen).
- `local-ci-check.md` was empty (0 bytes).
- TDD, planning and debugging workflows are already covered by the Superpowers plugin.

## What replaced them

| New project skill | Built from |
| --- | --- |
| `.claude/skills/fulbo-api-feature/` | `dotnet/webapi-skill`, `dotnet/jwt-authentication`, `dotnet/repository-pattern` (corrected to the real layers) |
| `.claude/skills/local-ci-check/` | the empty `local-ci-check.md` (written from scratch) |
| `.claude/skills/fulbo-review/` | selected ideas from `architecture`, `clean-code` and `code-smells` |

A future CI workflow skill should be written from scratch once CI is approved; the archived GitHub Actions note uses outdated layer names and `actions/checkout@v3`.