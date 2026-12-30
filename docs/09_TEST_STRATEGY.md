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

`tests/FulboUY.API.Tests` covers the startup configuration checks (missing, short and revoked JWT secret) and, over HTTP, who can view and manage a match: organizer, Admin, participant, another user and anonymous. It also covers invitations, including several guests who take the last spots at the same time, and confirming and undoing the payment of a guest. `RemoveParticipantTests` covers removing a participant: who may do it, the freed spot, the cleared teams, a confirmed payment, a match that already started, and removing someone while the teams are being balanced. `ManualTeamsTests` covers swapping two players: who may do it, team sizes with an odd count, the new totals, and whether the proposed teams were kept. `HostingTests` checks that the API serves the built client and that joining a match survives a failed first connection to the database. `HardeningTests` covers the problems of `docs/24-security-audit.md`.

Current result: 208 passed (83 Application, 125 API), 0 failed, 0 skipped (2026-12-30).

### Database for the API permission tests

They run the real API against SQL Server:

```powershell
$env:API_TEST_CONNECTION_STRING = "<connection string of a SQL Server where you can create databases>"   # placeholder
dotnet test FulboUY.sln
```

Each run creates its own `FulboUY_ApiTests_<id>` database and drops it at the end. A database named in the variable is ignored, so existing data is never touched. Without the variable these tests are reported as skipped; in CI they fail instead.

Product coverage consists of 13 test methods and 17 executed cases covering creation, validation, null description normalization, reads, active listing, updates, and soft deletion.

## End-to-end tests

Twenty-one Playwright tests drive the real client, API and SQL Server:

- Register, log in, and keep the session after a reload.
- A wrong password shows an error.
- A rejected token sends the user back to login.
- Create and update a player profile.
- Full match journey: a registered user creates a match and becomes its organizer, sets the levels, balances the teams, splits the cost, confirms a payment, undoes it and confirms it again. A participant can see the match and the difference between teams but not manage it, another user cannot see it, and an Admin can step in. Nine of the ten participants are inserted in the database to keep the test short.
- Nobody registers or joins without accepting the privacy notice, and the notice opens without losing the form.
- Someone who reached a limit is told when to try again. The answer of the API is simulated; the real limits are tested in `AttemptLimitTests`.
- Join as a guest using only the keyboard, with the focus always visible.
- The server fails while joining: the guest is told, and tries again without writing everything again. The failures are simulated.
- Without a connection, or when Azure stops the app, the message is in Spanish. While the database wakes up, the app says so.
- The pages work under the content security policy, and what people type is never run as code. Only on the published build.
- A request larger than any form is rejected.
- Join by link as a guest from a browser without a session, reject a repeated name, set the guest's level, and deactivate the link.
- Join by link with an account: log in from the link, return to it and join. The player sees neither the link nor the levels.
- The organizer replaces a player who cannot come: the spot is freed, the old teams disappear, and the same link takes the replacement.
- The organizer swaps two players; the totals and the difference change and stay after a reload. It is done with the keyboard.
- The whole journey on a 360 x 740 touch screen, with long names. On nine screens nothing may scroll sideways or fall outside the screen, every control must be at least 44 pixels high, and axe must find no WCAG A or AA problem. It is an emulated phone, not a real one. Set `SHOTS` to a folder to save a picture of each screen.
- A match with 22 players on a 320 pixel wide screen, with the same checks, for the organizer and for a player.
- The teams are shared as a picture, or downloaded where there is no share menu. The share menu is simulated.

They need PowerShell 7, Google Chrome, `dotnet-ef` (run `dotnet tool restore` once) and a SQL Server. The run starts its own API (port 5189) and client (port 5273), generates a JWT secret, and applies the migrations. Stop any other running copy of the API first: on Windows it locks the build output.

```powershell
cd client
$env:E2E_CONNECTION_STRING = "<connection string of a SQL Server where you can create databases>"   # placeholder
npm run test:e2e
```

Set `E2E_PUBLISHED_DIR` to run the same tests against the build that would be deployed (see `docs/15-deployment.md`). CI always does it. Set `E2E_BASE_URL` to test a copy that is already running; the test tagged `@database` is left out and the data stays there. Set `SHOTS` to a folder to save screenshots of the phone journey.

The tests run with the real limits on attempts, all from one address. Against a deployed copy, run them once per hour at most: a second run can reach the limit of registrations.

Each run creates its own `FulboUY_E2E_<id>` database and drops it at the end. A database named in the variable is ignored. If a run is interrupted, its database stays and has to be dropped by hand. The API has no way to create an Admin, so `client/e2e/promote-admin.ps1` changes the role directly in that database.

## Commands

```powershell
dotnet build FulboUY.sln
dotnet test FulboUY.sln --no-restore -nr:false -m:1 /p:UseSharedCompilation=false
```

## Gaps

Product and player profile endpoints and most error responses are not tested over HTTP. Simultaneous joins are tested for guests, not for players with an account.

Recommended next test layer:

1. Verify Product authorization, active filtering and soft deletion with the existing API test host.
2. Verify simultaneous joins of players with an account.
