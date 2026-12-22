# FulboUY - Learning backlog

Interview questions about code in this repository, for Juan to answer. They never block development. Mark a question as done once its answer has been reviewed.

## Configuration and security

- [ ] Why does the API fail at startup when the JWT key is missing, instead of failing at the first login? (`StartupConfigurationValidator`)
- [ ] Why does the code store the hash of the old key and not the key? Would plain SHA-256 also be enough for user passwords?
- [ ] How could someone who has the JWT key act as Admin? What happens to the tokens already issued when the key is replaced?

## Defects found by the end-to-end tests

- [ ] Why did the unit tests pass while the match list showed 0 players? (`MatchRepository.GetAllAsync`)
- [ ] Why were match times 3 hours late, and why fix it where dates are read from the database instead of in React? (`AppDbContext`)
- [ ] Why did reading the session in `useEffect` send the user to login after a reload, and why does the `useState` initializer fix it? (`AuthContext.jsx`)

## Organizer per match (M1)

- [ ] Why does the API answer 404 and not 403 to a user who cannot view a match? When is 403 the right answer? (`MatchPermissions`)
- [ ] Why is "organizer" a column on `Match` and not a new value in `UserRole`? What would go wrong with `[Authorize(Roles = "Organizer")]`?
- [ ] The client hides the manage buttons and the API checks again. Why are both needed, and which one is security?
- [ ] Why is `OrganizerId` never read from the request body? What is that kind of attack called?
- [ ] Why do the permission tests use a real SQL Server and not mocks?

## Join by link (M2)

- [ ] Two guests take the last spot at the same moment. What went wrong before the lock, and why must the match be loaded inside it? (`MatchRepository.ExecuteLockedAsync`)
- [ ] Why do an unknown, a deactivated and an expired link all give the same 404?
- [ ] The invitation endpoints need no login. What protects them, and what does a leaked link allow?
- [ ] Why is a guest a `MatchParticipant` with a name and not a `User` without a password? What does the check constraint prevent?
- [ ] Why does the unique index on match and profile need a filter now that the profile is optional?

## Fair balancing (M3)

- [ ] Why does assigning sorted players alternately always favor team 1? Show it with 9, 8, 8, 7. (`TeamBalancingService`)
- [ ] The swaps stop when no single swap helps. Why can that still miss the best split, and why was it accepted?
- [ ] Why does the loop always end?
- [ ] Why is the id used to break ties, and what would users notice without it?
- [ ] Why is "never worse than a snake draft" a better test than checking the exact teams?

## Payment tracking (M4)

- [ ] Why did the header and the cost card show different amounts, and why should only one place calculate it? (`MatchDetailPage.jsx`)
- [ ] Why did the list still show "Pendiente" after a payment, if the API had saved it?
- [ ] Why is money a `decimal` and not a `double`? Who pays the difference when 1000 is split by 3?

## Manual team changes

- [ ] Why does the API swap two players instead of accepting "move this player to team 2"? Which rule becomes impossible to break?
- [ ] Why store the proposed team of each player instead of a flag "modified"? What happens with each one when a swap is undone?
- [ ] Why does the migration copy the current team into the new column? What would the beta numbers say without it?

## Removing a participant

- [ ] What went wrong when a player was removed while the teams were being balanced, and how does the lock on the match row fix it? (`TeamBalancingService`, `MatchRepository.ExecuteLockedAsync`)
- [ ] Why does removing a player clear every team instead of only that player's? What would the players see otherwise?
- [ ] Why is a paid participant answered with 409 and not simply removed?

## Undo, phone and hosting

- [ ] Why is undoing a payment a `DELETE` on the same path and not a `POST` with `paid: false`? Why does undoing twice answer 409? (`MatchController`)
- [ ] Why did a long name break the layout in a flex row, and what does `min-w-0` change? (`MatchDetailPage.jsx`)
- [ ] With retries on, why must the whole transaction be retried and not only the query that failed? Why is the change tracker cleared first? (`MatchRepository.ExecuteLockedAsync`)
- [ ] A retry can run after a commit whose answer was lost. What would happen when a guest joins, and what stops a duplicate?
- [ ] Why does `/join/<token>` need a fallback to `index.html`, and why must `/api/unknown` not use it? (`Program.cs`)
