---
name: fulbo-review
description: Review a FulboUY diff or branch for behavior, layer boundaries and missing verification, without editing files.
---

# FulboUY review (read-only)

Do not edit, stage or commit anything. Read `AGENTS.md`, then review the diff against its base branch (`git diff`, `git log`, `git show`).

## Checklist

1. **Layers.** Domain has no infrastructure references. Application has no EF Core or HTTP types. Repository interfaces live in Application and implementations in Infrastructure. Controllers only handle HTTP and delegate.
2. **Boundaries.** API requests and responses use DTOs; entities are not returned. Authorization attributes match the intended roles (Admin, Player).
3. **Behavior.** Each new business rule has a service test. In the history, `test:` commits come before the matching `feat:` commit when the plan called for TDD.
4. **Scope.** The diff matches the approved task. Flag unrelated refactors, renamed projects, or new abstractions without a concrete need.
5. **Hygiene.** No `.env`, secrets, connection strings, `bin/`, `obj/`, `settings.local.json`, `.agents/`, or temporary verification files. Commits follow Conventional Commits.
6. **Evidence.** Separate what the author claims from what was run. A passing unit test does not prove that the app starts or that the user journey works.

## Output

List findings from most to least severe, each with `file:line`, the problem, and a concrete failure scenario. Skip style preferences. If nothing is wrong, say so and list what was not verified.