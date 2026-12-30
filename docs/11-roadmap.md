# FulboUY - Roadmap and First Feature Plan

Status: updated on 2026-12-30. The next section is the current roadmap; the rest is the plan and the results of each milestone, kept as history.
Scope comes from `docs/10-product-scope.md` (decisions D1-D12). Tooling comes from `docs/12-claude-code-tooling.md`.

Labels: **Verified in code** = read in the source on 2026-10-16, not run. **Proposal** = suggested, not decided. **TODO(Juan)** = needs a decision or a check.

## Current roadmap (2026-12-30)

**State: waiting for the pilot. Development is stopped** until the steps of `docs/27-owner-checklist.md` are done. The scope is frozen until the pilot ends (D17). What comes next is evidence from real matches, not features.

### Completed

| What | Where |
| --- | --- |
| M0 to M4: the whole match journey, with an organizer, an invite link, balancing and payments | Results below |
| Undo a payment, remove a participant, swap players, new screens | Results below, `docs/17-frontend-redesign.md` |
| M5: deployed on Azure at 0 USD, with a rollback that was practised | `docs/21-azure-deployment.md` |
| Privacy notice and limits on attempts (D19): built and tested, **not deployed** | `docs/22-security-privacy-review.md` |
| Security audit and fixes, reproducible package, privacy dossier, incident guide (D20): **not deployed** | `docs/24-security-audit.md` to `docs/27-owner-checklist.md` |
| Audit a week later: app available, 0 USD, all tests passing | `docs/21-azure-deployment.md`, `docs/22-security-privacy-review.md` |

### Pilot requirements, in order

Every decision and personal step of Juan is in `docs/27-owner-checklist.md`.

| # | What | Who | Done when |
| --- | --- | --- | --- |
| 1 | Finish the notice, which still needs an address that is not Juan's home (`docs/23-urcdp-inquiry.md`), and deploy (`docs/20-release-checklist.md`, section 7) | Juan approves the text; then the deploy | The new version is on the public address and checked |
| 2 | Send the inquiry to the regulator (`docs/23-urcdp-inquiry.md`), then register the database, and review and sign the draft of the impact assessment (`docs/25-privacy-dossier.md`) | Juan | There is an answer, and what it asks for is done |
| 3 | Juan's account is registered and set as Admin | Juan registers; then one change in the database | He sees the matches of others |
| 4 | Real Android and iPhone (`docs/20-release-checklist.md`, section 2) | Juan | The table is complete, and what failed is fixed |
| 5 | Rehearsal, and then one real match of Juan's group (`docs/16-beta-plan.md`) | Juan | The match meets the list of a successful one |
| 6 | Pilot with 2 or 3 organizers (`docs/19-beta-onboarding.md`) | Juan | Each one organized 2 matches, or said why not |

Steps 3 and 4 do not depend on 2: they use Juan's own data and invented names. Doing them after 1 avoids repeating them. Steps 5 and 6 bring data of other people.

After the pilot: the formal beta, 4 weeks with at least 3 organizers other than Juan. The Azure subscription ends on 2027-04-25, so the beta has to end, or the subscription be renewed, before that date.

### Future features: not approved

None of these is planned. The pilot counts how often each situation happens, and that decides.

- Edit or cancel a match, or change the number of players.
- Recover a password, and sessions longer than 24 hours.
- Balance the teams before the match is full.
- A participant who leaves by themselves or corrects their name.
- Reminders and a waiting list (D9).
- A user deletes their own account. Until then the author does it by hand (`docs/22-security-privacy-review.md`).
- Admin screens, a product screen, statistics, online payments (`docs/10-product-scope.md`, section 6).

## Milestones

One branch and one PR per feature, branch named `feat/<name>` (or `fix/`, `chore/`), Conventional Commits in English.

| ID | Milestone | Branch | Depends on | Done when |
| --- | --- | --- | --- | --- |
| M0 | Run it for real and fix the provisional base | `chore/local-run-check` | none | The API starts, the client starts, the client talks to the API, a real database is reachable and all migrations apply. Each of these is checked by running it and the results are written down. A green `dotnet build` and green unit tests do not count as M0. M0 is the next work: it also settles how the dedicated SQL Server test database for the API tests will be provisioned |
| M1 | Organizer per match and visibility rules (D5) | `feat/match-organizer` | M0 | See "First feature plan" |
| M2 | Join by link as a guest (D6, D7, D8) | `feat/invite-link-guest-join` | M1 | A guest joins with only a name through a multi-use link on a dedicated route that requires a valid token; the link closes when the match is full or past its date; the organizer can deactivate it and sets each player's level. The general endpoints stay non-public |
| M3 | Fair team balancing (D11) | `fix/team-balancing-fairness` | contracts reviewed first (see below) | Meets the balancing criterion and example in "Balancing criterion" |
| M4 | Payment tracking for the organizer | `feat/organizer-payment-tracking` | M1 | The organizer sees cost per player and marks who paid, from the UI |
| M5 | CI and first deploy (D10) | `chore/ci-and-deploy` | M1 at least | `dotnet build` and `dotnet test` run on every PR; deploy target chosen after re-checking prices, region and limits |
| M6 | Beta (D12) | none | M2, M3, M4, M5 | The D12 thresholds are measured; they are provisional and must be confirmed before the beta starts |

### M3 as a parallel candidate (not guaranteed independent)

M3 is a candidate for parallel work, not an independent task. Before opening a second worktree, review:

- **Same file:** `MatchController.cs` is changed by M1 (authorization) and holds the balance-teams mapping (`MapToTeamsResponse`) that M3 may change.
- **Contract:** `TeamsResultDto` / `TeamsResultResponse` expose `SkillDifference` today; M3 may change what is shown, and the client reads it.
- **Level source:** D7 makes the organizer the source of level for guests (M2); M3 must work with the level data that exists at the time it lands.
- **Tests:** `TeamBalancingServiceTests` and `MatchServiceTests` share test data (`TestData.cs`).

Open a parallel task only after this review shows no conflict, or after the shared pieces are agreed.

## M0 result (2026-10-16)

Accepted by Juan for the verified journey only. Everything below was executed on one Windows machine on 2026-10-16, not inferred from code.

**Verified (executed):**

- SQL Server (local instance) reachable; the four system databases online.
- A new, isolated database (`FulboUY_M0_Verify_20261016_134741_47cc48a0`) was created and the two existing migrations (`InitialCreate`, `AddProducts`) applied to it with `dotnet-ef` 8.0.32. No new migration was created.
- API and client started with process-only configuration (a temporary connection string and a freshly generated JWT secret; neither was printed or stored).
- From the client UI: registration, login and player profile creation, with fictional data. Row counts in the database confirmed the writes.

**Not verified (still pending):**

- The full match journey: create a match, join, balance teams, cost split and payments. Creating a match is Admin-only today.
- The journey from a phone.
- Docker (blocked on this machine; not touched).

**Observation, fixed on 2026-12-22:** after a full page reload the client returned to the login page although the user had just signed in. The saved session was read after the first render, when the private route had already redirected.

**Full match journey, verified on 2026-12-22** with an end-to-end test on a local SQL Server (see `docs/09_TEST_STRATEGY.md`). The Admin role was set directly in the test database. The run found and fixed three defects:

- The match list always showed 0 players.
- Match times were shown in UTC as if they were local (3 hours late in Uruguay).
- A rejected token left the user on a page that could not load data.

**Local state kept on purpose:** the verification database stays until Juan agrees on its cleanup.

## M1 result (2026-12-22)

Implemented on `feat/match-organizer`. Executed on one Windows machine with a local SQL Server:

- `dotnet build` with 0 warnings and `dotnet test` with 100 passed, 0 skipped. The API tests check the status table below for organizer, Admin, participant, another user and anonymous.
- The end-to-end journey passes with a normal user as organizer.
- The migration `AddMatchOrganizer` applies on an empty database and on one that already had a match. That match kept its data and has no organizer.
- The API and end-to-end tests now create and drop their own databases.

Known limit, accepted below: until M2 only the organizer and an Admin can join a match.

## M2 result (2026-12-22)

Implemented on `feat/invite-link-guest-join`. Executed on one Windows machine with a local SQL Server:

- `dotnet build` with 0 warnings, `dotnet test` with 137 passed and 0 skipped, and 7 end-to-end tests passed.
- Guests join with a name and no account. 20 guests arriving at once in a match with 10 spots leave exactly 10 participants; the same test failed before the match row was locked during sign-up.
- The migration `AddGuestParticipants` keeps the participants and links of a populated database. Undoing it works without guests; with guests it fails and changes nothing, because the old schema cannot store them.

Choices made during implementation:

- The level is one number from 1 to 10, visible only to the organizer and Admin.
- A guest name cannot repeat inside a match, because it is all that tells two guests apart.
- A match without a level for some guest cannot be balanced.

For M3: players with a profile still fall back to their self-rated average when the organizer sets no level. Check that against D7. Resolved in M3.

Not verified: the link opened from a real phone (only a phone-sized browser window).

## M3 result (2026-12-22)

Implemented on `fix/team-balancing-fairness`. Executed on one Windows machine with a local SQL Server:

- `dotnet build` with 0 warnings, `dotnet test` with 142 passed and 0 skipped, and 7 end-to-end tests passed.
- On the example in "Balancing criterion" the difference between sums is 1 (it was 7) and nobody is left without a team.
- On 500 generated matches of 2 to 22 players the result is never worse than a snake draft.

Choices made during implementation:

- A snake draft, followed by swaps between teams while one reduces the difference. A simulation with random levels from 1 to 10 and 10 players gave an average difference of 1.79 for the draft alone, 0.55 with swaps and 0.51 for the best possible split, so an exhaustive search was not worth its complexity.
- Only the organizer's level counts (D7). The self-rated average of the profile is no longer used, so every player needs a level, also those with an account.
- Ties: the same players and levels always give the same teams. Balancing again does not shuffle them.
- Odd counts: one team has one more player, and the sums are still evened out.

Juan confirmed the choices for ties and odd counts on 2026-12-22.

## M4 result (2026-12-22)

Implemented on `feat/organizer-payment-tracking`. M1 had already let the organizer confirm payments, so this milestone checked the journey and fixed what was wrong in the UI. Executed on one Windows machine with a local SQL Server: `dotnet test` with 143 passed and 0 skipped, and 7 end-to-end tests passed.

- The match header rounded the cost per player to whole pesos and could disagree with the cost card. Both now show the amount calculated by the API.
- After confirming a payment, the list of players kept showing "Pendiente" until a reload.
- A new API test confirms the payment of a guest.

Known limits:

- A confirmed payment could not be undone. Juan approved it on 2026-12-22 and it is done: see "MVP verification".
- Until the match is full, the cost per player is the cost divided by the players who already joined, so it goes down as more people join.

## MVP verification (2026-12-22)

On `feat/undo-payment`, on one Windows machine with a local SQL Server: `dotnet test` with 155 passed and 0 skipped, 8 end-to-end tests passed, lint clean, no known vulnerable packages.

- The organizer and Admin can undo a payment marked by mistake. A participant gets 403 and another user 404.
- The whole journey was tested on a phone-sized screen for the first time. It found and fixed: a long name pushed the controls off the screen, the menu did not fit, some buttons were too small to touch, and the notices covered the page after setting ten levels in a row.

Not verified: a real phone, and Docker Compose after these changes.

## Removing a participant (2026-12-22)

Approved by Juan (D13). The organizer or an Admin removes a participant until the match starts. It frees the spot, reopens the match, and clears the teams.

Choices made during implementation:

- Someone with a confirmed payment cannot be removed until the payment is undone, so a record of money received never disappears by accident.
- Balancing now takes the same lock as joining and removing. Without it, a test that removed a player while the teams were being balanced failed.
- The invite link is not touched: if it is active, it takes the replacement, and the removed person could join again. The organizer can deactivate it.

## Manual team changes (2026-12-22)

Approved by Juan (D15). The organizer or an Admin exchanges two players of different teams, and the totals and the difference are recalculated.

Choices made during implementation:

- Only swaps, never moving one player alone, so the size of each team cannot change.
- Each participant keeps the team the app proposed. The teams count as modified while any player is in another one, so undoing a swap makes them unmodified again. Balancing again makes a new proposal.
- The migration `AddProposedTeams` takes the teams that already existed as proposed ones, because they could not be changed before.

## M5 status (2026-12-22)

CI runs on every PR. Hosting was researched and the code prepared: see `docs/15-deployment.md`. The backend moved to .NET 10 the same day, because support for .NET 8 ended on 2026-11-10.

Deployed on Azure on the free plans, in South Africa North, and verified on the public address: see `docs/21-azure-deployment.md`. Pending: real phones.

## Frontend redesign (2026-12-22)

Done with direction D (D16): see `docs/17-frontend-redesign.md`.

## M6 status (2026-12-22)

Plan, checklists and feedback questions: see `docs/16-beta-plan.md`. Waiting for the test on real phones, for a start date and for the first organizers. The second threshold was replaced (D14).

## Base branch

Decision (provisional, local): the next branches are created from `docs/product-scope-roadmap`, after the roadmap commit. This does not authorize merging or integrating any branch, opening a PR, or publishing anything.

Facts from Git on 2026-10-16:

- `main` is at `6034f24`; `origin/develop` is at `68a90bc` and has 2 merges that the working branches lack.
- The commits for US15 (Product CRUD) are already in the history of `docs/product-scope-roadmap`. US15 stays in that history but is outside the functional scope of the MVP.
- `origin/feature/us15-product-crud` (`bf3d0e8`) has divergent history that was not compared.
- The local commits made after the last push of `docs/product-scope-roadmap` are not published.

## First feature plan: organizer per match (D5)

Goal: any registered user can create a match and becomes its organizer; the organizer and Admin can manage that match; who can see a match is enforced by the server.

### What the code does today (Verified in code)

- `MatchController` creates a match with `[Authorize(Roles = "Admin")]`; `balance-teams` and `pay` are Admin-only the same way. Joining only needs login.
- `Match` has no organizer field. `MatchService.CreateAsync`, `TeamBalancingService.BalanceTeamsAsync` and `CostSplitService.ConfirmPaymentAsync` do not receive the caller, so they cannot decide who is allowed.
- The role comes from the JWT claim `ClaimTypes.Role` set in `AuthService`. Everyone registers as `Player`.
- `GET /api/matches` and the detail, participants, teams, cost-split and payment-status endpoints return data to any logged-in user.
- The client gates on `isAdmin` in `MatchesPage`, `MatchDetailPage` and `Navbar`.
- The latest migration is `20260717074704_AddProducts`. The only test project is `FulboUY.Application.Tests`; there are no API-level tests.

### Why it is more than adding a field

"Organizer" is not a role, it is a relationship between a user and one match, so the decision needs the match loaded and the caller's id. That touches the entity, a migration, service signatures, the controller, the client and the tests.

### Rules

**Who can see a match** (`CanView`): Admin; the match's organizer; a user who participates in it. Filtering in the frontend is not authorization: the server enforces it on every endpoint below.

**Who can manage a match** (`CanManage`): Admin or the match's organizer. A participant who is not the organizer can view but not manage.

**Existing matches without `OrganizerId`:** view and manage are Admin-only. No owner is assigned automatically. Consequence to accept: users who already joined such a match lose access to it.

**Ownership:** `OrganizerId` is taken from the authenticated user when the match is created. It is never read from the request body; `CreateMatchRequest` has no owner field.

**Responses:**

| Situation | Status |
| --- | --- |
| Not authenticated | 401 |
| Authenticated, cannot view the match | 404 |
| Can view, cannot manage, tries to manage | 403 |
| Can manage | 200/201 as today |

| Endpoint | Rule |
| --- | --- |
| `POST /api/matches` | any authenticated user; caller becomes the organizer |
| `GET /api/matches` | returns only matches the caller can view (all for Admin) |
| `GET /api/matches/{id}`, `/participants`, `/teams`, `/cost-split`, `/payment-status` | `CanView`, else 404 |
| `POST /api/matches/{id}/balance-teams`, `/participants/{participantId}/pay` | `CanView` (else 404), then `CanManage` (else 403) |
| `POST /api/matches/{id}/join` | see the open point below |

Invitation access is defined in M2 on a specific route with a valid token. It does not make the general endpoints public.

### Layers

- **API:** reads the authenticated identity (user id and role from the token) and passes it to Application. Controllers stay thin: no permission logic.
- **Application:** applies `CanView` / `CanManage` before reading restricted data or modifying anything. The rule lives in one small, unit-testable class.
- **Domain / Infrastructure:** `OrganizerId` (nullable) on `Match`, the foreign key to `User` in `AppDbContext`, and a migration.

### Steps (Proposal)

1. Domain: add `OrganizerId` (nullable) and `Organizer` to `Match`.
2. Infrastructure: configure the foreign key; add migration `AddMatchOrganizer`.
3. Application: add the permission class; change `CreateAsync`, `GetAllAsync`, `GetByIdAsync`, `GetParticipantsAsync`, `BalanceTeamsAsync`, `GetTeamsAsync`, `GetCostSplitAsync`, `ConfirmPaymentAsync`, `GetPaymentStatusAsync` to receive the caller and apply the rule.
4. API: pass the identity from the token; map "not visible" to 404 and "not manageable" to 403; add `organizerId` to `MatchDto` and `MatchResponse`.
5. Client: show "create match" to every logged-in user; manage controls depend on `isAdmin || match.organizerId === user.userId`. This is only presentation; the server decides.
6. Docs: update the permissions in `docs/08_API_SPEC.md`.

### Tests (planned)

- **Application unit tests** for the permission class and the changed services: organizer manages; Admin manages; participant views but cannot manage; another user cannot view or modify; match without organizer is Admin-only; `CreateAsync` stores the caller as organizer.
- **Bounded API tests** in a new test project (for example `FulboUY.API.Tests`, using the ASP.NET Core test host). They check the boundaries over HTTP, not the whole app. Cases: for each of organizer, Admin, participant, other user and anonymous, the status of list, detail, balance-teams and pay (200, 403, 404 or 401 as in the table); and a create request that includes an `organizerId` in the body still stores the authenticated user as organizer. Decided by Juan on 2026-10-16: these tests use SQL Server with a dedicated, disposable test database, separate from any real-use database. They must not delete or modify existing data. How to provision that database stays pending until M0 is verified; no tools or dependencies are installed yet.
- A manual check with two users does not replace either of these.

### Done criteria

- M0 is complete (real start of API, client and database; migrations verified).
- `dotnet build FulboUY.sln` finishes with 0 errors and 0 warnings.
- `dotnet test` passes, including the new Application and API tests. The API tests run against the dedicated test database, never a real-use one.
- The status-code table above holds for every listed role and endpoint.
- The migration `AddMatchOrganizer` applies on a real database.
- Existing matches without `OrganizerId` are reachable only by Admin.

### Decision: M1 is an intermediate stage; joining waits for M2

Decided by Juan on 2026-10-16. With "cannot view means 404", a registered user who is not the organizer cannot see a match, so `POST /api/matches/{id}/join` returns 404 for them. Until M2 delivers the token route, the only people who can join are those who can already view the match (Admin and the organizer). M1 alone therefore does not let a group complete the journey, and that is accepted.

- No temporary rule for joining is added, and visibility is not weakened.
- Joining by invitation arrives in M2, on its own route with a valid token.
- Participant permissions in M1 are checked with test data prepared in an isolated environment.

### Risks

- The JWT carries the role fixed at login, but organizer and participant checks read the database, so they do not go stale.
- Every service that returns match data changes its signature, so the existing tests need updating.

## Balancing criterion (for M3)

Verified in code: `TeamBalancingService` sorts participants by the average of the four ratings, descending, and assigns them alternately to team 1 and team 2.

"Balanced" does not require equal sums. Equality is often impossible: with levels that add up to an odd total, the smallest possible difference is 1. Proposal for the criterion: the difference between team sums must be no larger than the difference a snake draft (1-2-2-1-1-2-2-1...) produces on the same input, and the result shows the difference to the players.

Worked example (arithmetic only, not run against the code). 14 players, level = average of the four ratings, sorted: 9, 8, 8, 7, 7, 6, 6, 5, 5, 4, 4, 3, 3, 2. Total 77, so the best possible difference is 1.

| Method | Team 1 levels | Team 2 levels | Sums | Sum difference |
| --- | --- | --- | --- | --- |
| Current (alternating) | 9, 8, 7, 6, 5, 4, 3 | 8, 7, 6, 5, 4, 3, 2 | 42 vs 35 | 7 (team averages 6.00 vs 5.00) |
| Snake draft | 9, 7, 7, 5, 5, 3, 3 | 8, 8, 6, 6, 4, 4, 2 | 39 vs 38 | 1 (team averages 5.57 vs 5.43) |

Expected result for M3 on this input: sum difference of 1 or less and no player left unassigned. Ties and odd player counts need their own cases, decided in "M3 result" and confirmed by Juan.
