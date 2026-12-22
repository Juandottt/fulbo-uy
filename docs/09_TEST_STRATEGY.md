# Test Strategy

## Current Tooling

- MSTest
- Moq
- FluentAssertions
- `Microsoft.NET.Test.Sdk`
- Playwright, with the installed Google Chrome (`client/e2e`)

## Current Coverage

The backend has Application service unit tests for:

- Authentication
- Player profiles
- Matches
- Team balancing
- Cost split and payment confirmation
- Product CRUD

`tests/FulboUY.API.Tests` covers the startup configuration checks (missing, short and revoked JWT secret). It does not test HTTP endpoints.

Current result: 43 passed, 0 failed, 0 skipped (2026-12-22).

Product coverage consists of 13 test methods and 17 executed cases covering creation, validation, null description normalization, reads, active listing, updates, and soft deletion.

## End-to-end tests

Five Playwright tests drive the real client, API and SQL Server:

- Register, log in, and keep the session after a reload.
- A wrong password shows an error.
- A rejected token sends the user back to login.
- Create and update a player profile.
- Full match journey: an Admin creates a match, ten players join, teams are balanced, the cost is split and a payment is confirmed.

They need PowerShell 7, Google Chrome, the `dotnet-ef` 8 tool and a SQL Server. The run starts its own API (port 5189) and client (port 5273), generates a JWT secret, and applies the migrations. Stop any other running copy of the API first: on Windows it locks the build output.

```powershell
cd client
$env:E2E_CONNECTION_STRING = "<connection string of a database named FulboUY_E2E>"   # placeholder
npm run test:e2e
```

The run stops if the database name does not start with `FulboUY_E2E`. Each run adds users and matches and does not delete them. The API has no way to create an Admin, so `client/e2e/promote-admin.ps1` changes the role directly in that database.

## Commands

```powershell
dotnet build FulboUY.sln
dotnet test FulboUY.sln --no-restore -nr:false -m:1 /p:UseSharedCompilation=false
```

## Gaps

There are no API/integration tests. The end-to-end tests cover the main journeys only: Product endpoints, Admin authorization on the server, most error responses, and simultaneous joins to the same match are not tested over HTTP.

Recommended next test layer:

1. Add a dedicated integration test project using `WebApplicationFactory`.
2. Verify public/authenticated/Admin authorization boundaries.
3. Verify Product active filtering and soft deletion against a test database.
4. Confirm the first run of `.github/workflows/ci.yml` on GitHub. It was written on 2026-12-22 and has not run yet.
