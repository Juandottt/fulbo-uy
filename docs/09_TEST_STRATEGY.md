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
- Matches, including who can view and manage them
- Team balancing
- Cost split and payment confirmation
- Product CRUD

`tests/FulboUY.API.Tests` covers the startup configuration checks (missing, short and revoked JWT secret) and, over HTTP, who can view and manage a match: organizer, Admin, participant, another user and anonymous. It also covers invitations, including several guests who take the last spots at the same time, and confirming the payment of a guest.

Current result: 143 passed (80 Application, 63 API), 0 failed, 0 skipped (2026-12-22).

### Database for the API permission tests

They run the real API against SQL Server:

```powershell
$env:API_TEST_CONNECTION_STRING = "<connection string of a SQL Server where you can create databases>"   # placeholder
dotnet test FulboUY.sln
```

Each run creates its own `FulboUY_ApiTests_<id>` database and drops it at the end. A database named in the variable is ignored, so existing data is never touched. Without the variable these tests are reported as skipped; in CI they fail instead.

Product coverage consists of 13 test methods and 17 executed cases covering creation, validation, null description normalization, reads, active listing, updates, and soft deletion.

## End-to-end tests

Seven Playwright tests drive the real client, API and SQL Server:

- Register, log in, and keep the session after a reload.
- A wrong password shows an error.
- A rejected token sends the user back to login.
- Create and update a player profile.
- Full match journey: a registered user creates a match and becomes its organizer, sets the levels, balances the teams, splits the cost and confirms a payment. A participant can see the match and the difference between teams but not manage it, another user cannot see it, and an Admin can step in. Nine of the ten participants are inserted in the database to keep the test short.
- Join by link as a guest from a browser without a session, reject a repeated name, set the guest's level, and deactivate the link.
- Join by link with an account: log in from the link, return to it and join. The player sees neither the link nor the levels.

They need PowerShell 7, Google Chrome, the `dotnet-ef` 8 tool and a SQL Server. The run starts its own API (port 5189) and client (port 5273), generates a JWT secret, and applies the migrations. Stop any other running copy of the API first: on Windows it locks the build output.

```powershell
cd client
$env:E2E_CONNECTION_STRING = "<connection string of a SQL Server where you can create databases>"   # placeholder
npm run test:e2e
```

Each run creates its own `FulboUY_E2E_<id>` database and drops it at the end. A database named in the variable is ignored. If a run is interrupted, its database stays and has to be dropped by hand. The API has no way to create an Admin, so `client/e2e/promote-admin.ps1` changes the role directly in that database.

## Commands

```powershell
dotnet build FulboUY.sln
dotnet test FulboUY.sln --no-restore -nr:false -m:1 /p:UseSharedCompilation=false
```

## Gaps

Product and player profile endpoints, most error responses, and simultaneous joins to the same match are not tested over HTTP.

Recommended next test layer:

1. Verify Product authorization, active filtering and soft deletion with the existing API test host.
2. Verify simultaneous joins to a match with one spot left.
