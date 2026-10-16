---
name: local-ci-check
description: Run FulboUY's local build and tests and report only what was actually executed.
disable-model-invocation: true
---

# Local CI check

Run from the repository root. Report results, never claims.

1. `dotnet build FulboUY.sln`
2. `dotnet test FulboUY.sln --no-restore -nr:false -m:1 /p:UseSharedCompilation=false`
3. Only if `client/` changed or the task asks for it, from `client/`: `npx vite build --outDir <temporary folder> --emptyOutDir`. The temporary output keeps the existing `client/dist` intact.

## Rules

- Do not run `npm ci`; it deletes `node_modules`. Ask first.
- Do not commit, push, deploy, apply migrations, or start Docker. Docker/Compose has known blockers.
- `dotnet build` regenerates `bin/` and `obj/`; both are ignored by git.

## Report

Give one row per command: command, exit result, test counts, warnings. Then list what was not verified. The app starting, a real database, the frontend talking to the API, and Docker are not covered by these commands. Mark each as `TODO(Juan)` unless it was actually run in this session.