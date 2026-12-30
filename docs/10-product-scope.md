# FulboUY - Product Scope (draft)

Status: draft for review. Date: 2026-10-15. Branch: `docs/product-scope-roadmap`.
Decisions are the author's.

## How to read this document

Every claim carries one label:

- **Evidence**: lived by the author in real matches (a single group, so a small sample).
- **Assumption**: believed, not checked.
- **Unknown**: a question the beta or further research must answer.
- **Verified in code**: read in the source on 2026-10-15. Reading is not running.
- **Docs say**: stated in repository documents, not re-checked.

Nothing here claims users or demand. The app was deployed for the pilot on 2026-12-22 (`docs/21-azure-deployment.md`).

## 1. Problem

Amateur players in Uruguay who play about once a week organize each match by hand. Three frictions came up, not ranked:

1. **Convocation.** Filling the list is tedious: sometimes there is nobody to ask, or each person is messaged privately, one by one. (Evidence)
2. **Uneven teams.** Teams are sometimes uneven, usually by accident: the person assembling them does not know the others, or does not know how to split them. Physical condition matters as much as skill. One recent match ended 10-7 while the winners played at half speed. (Evidence, one match plus the author's memory of others; the frequency is "every now and then", unquantified.)
3. **Money.** Collecting the court cost is rarely a problem, but some players have no cash, and the court accepts one total transfer, not one per player (as reported by the author, not verified; it is unclear whether the limit comes from the venue or the booking app). (Evidence, rare)

Whether any of these hurts enough to make people adopt a new tool is an **Unknown**.

## 2. Users

- **Initial audience:** people who play amateur football about once a week in Uruguay.
- **Primary user (Assumption):** the organizer, one person per group who builds the list and the teams. Players are secondary and should need as little effort as possible.

## 3. How it works today (Evidence, one group)

- A messaging group of about 30 people. Someone posts a list, started with 2 or 3 players already agreed, and it is copied and pasted until it fills. It is sometimes hard to fill because of work and other activities.
- Matches are 7-a-side with 14 players.
- Courts are booked in a third-party app (Quiero Jugar). A screenshot with the time and place is shared.
- Teams are built by the organizer. Known methods: the two best players pick; or pair players of similar level and split them across teams.
- Payment is in person (cash) or by card transfer.

Third-party context: the App Store listing for [Quierojugar - Quieroentrenar](https://apps.apple.com/uy/app/quierojugar-quieroentrenar/id1187323332) describes court booking with a deposit paid in the app. It does not mention organizing matches, player lists or team formation. Only the listing was read; its silence does not prove the app lacks those features.

## 4. Goal and validation approach

- **Goal (decision D1):** a product that people actually use. This replaces the earlier framing as a portfolio-only piece.
- **Validation (decision D2):** build the MVP first, then run a beta. The author chose not to run a pre-build test with the group.
- **Risk:** weeks of work happen before any outside signal. Mitigation: keep the MVP small and define beta success criteria before building.
- **Adoption cost (Verified in code):** a player must register and create a profile with four skill ratings before joining a match. A messaging-group list asks nothing of players. Reducing this gap is the main product risk; decision D6 (guest sign-up) targets it.

Candidate beta signals (thresholds are open decision O5):

- matches a real organizer creates without help from the author,
- share of invited players who join through the link instead of the group list,
- whether the organizer keeps the proposed teams or rebuilds them by hand.

## 5. MVP journey (proposed)

| Step | What happens | State today |
| --- | --- | --- |
| 1 | The organizer creates a match (date, place, 14 spots, court cost). | Done on 2026-12-22 (D5): any registered user creates a match and becomes its organizer. Becoming Admin still needs a manual database change. |
| 2 | The organizer shares one link in the group. | Done on 2026-12-22 (D8): one link for everyone, which the organizer can deactivate. |
| 3 | Players join. | Done on 2026-12-22 (D6, D7): guests join from the link with only a name; players with an account can join as themselves. The organizer sets each level. |
| 4 | The app proposes balanced teams. | Done on 2026-12-22 (D7, D11): teams with an even sum of the levels set by the organizer, and the difference shown to the players. Only when the match is full. |
| 5 | The app shows the cost per player and tracks who paid. | Done on 2026-12-22: court cost divided by players, rounded to 2 decimals; the organizer and Admin mark who paid, guests included, and can undo a mistake. The app does not move money. |

**Observation (from reading the code, not run):** players are sorted by average of four ratings (speed, defense, passing, shooting) and assigned alternately to team 1 and team 2. With 14 players team 1 holds ranks 1, 3, ..., 13, which likely favors team 1 every time. The ratings also do not capture stamina or physical condition. Confirmed and fixed on 2026-12-22 in M3: on the example in `docs/11-roadmap.md` the difference between sums went from 7 to 1.

## 6. Out of scope for the MVP

| Item | Reason |
| --- | --- |
| Match MVP voting, match statistics, personal statistics (lungs, shot, endurance, height, weight) | **Assumption** only. No evidence. Weight and height are personal data and could embarrass players. Revisit after the beta shows interest. |
| Product catalog (CRUD) | No evidence ties it to the journey. Backend only today (Docs say). |
| Online payments or integration with court booking | No evidence it is possible or needed. |
| Admin management screens | Postponed unless the organizer question (O1) requires part of it. |
| A player leaving by themselves; match lifecycle (played, cancelled) | Docs say there is no leave flow or lifecycle. Revisit after the beta. The organizer can remove a player since 2026-12-22 (D13). |

## 7. Decisions taken

| ID | Date | Decision |
| --- | --- | --- |
| D1 | 2026-10-15 | The goal is a product people use. |
| D2 | 2026-10-15 | MVP first, then beta. No pre-build test with the group. |
| D3 | 2026-10-15 | Statistics and MVP voting stay out until the beta shows interest. |
| D4 | 2026-10-15 | The initial audience is weekly amateur players in Uruguay, with the organizer as primary user (Assumption). |
| D5 | 2026-10-15 | Any registered user can organize a match and becomes its organizer. The Admin role is kept and can intervene in every match. Resolves O1. |
| D6 | 2026-10-15 | Players join from the link as guests with only a name, without an account. Resolves O2. |
| D7 | 2026-10-16 | Only the organizer sets a player's level, including physical condition. Guests do not rate themselves. Weight and height are not collected (D3). Resolves O3. |
| D8 | 2026-10-16 | The link is multi-use. It stops working when the match is full or its date has passed, and the organizer can deactivate it. No per-IP rate limit at first; add one if the beta shows abuse. Resolves O4. |
| D9 | 2026-10-16 | The link only removes the work of sending the list. It does not promise to fill the match. Reminders and waiting lists are out of the MVP. Resolves O6. |
| D10 | 2026-10-16 | Keep SQL Server. Azure SQL free offer plus App Service is the candidate for the beta; prices, region and limits are re-checked just before the first deploy. Resolves O7. |
| D11 | 2026-10-16 | "Fair" means an even sum of player levels between teams (snake draft or difference minimization), and the difference is shown to players. Resolves O8. |
| D12 | 2026-10-16 | Beta success thresholds, provisional, to be revisited before the beta starts: (1) 3 distinct organizers, other than the author, each create at least 2 matches in 4 weeks; (2) at least half of the joined players come through the link; (3) the organizer keeps the proposed teams in at least half of the matches. Resolves O5. Threshold (2) was replaced by D14. Threshold (3) is stored by the app since D15. |
| D13 | 2026-12-22 | The organizer can remove a participant before the match. It frees the spot and clears the teams. |
| D14 | 2026-12-22 | Threshold (2) of D12 becomes: at least half of the participants entered their own name. The original could not fail, because the link is almost the only way to join. |
| D15 | 2026-12-22 | The organizer can swap players between teams. The size of each team does not change, and the app remembers whether the teams differ from its proposal. |
| D16 | 2026-12-22 | The screens follow design D (`docs/17-frontend-redesign.md`): money first, then the teams on a pitch without positions, then players and payments. Two or three organizers try the app in a pilot before the formal beta. |
| D17 | 2026-12-22 | The scope of the MVP is frozen until the pilot ends. Only fixes go in; ideas from the pilot are written down, not built. |
| D18 | 2026-12-22 | The pilot runs on App Service F1 and the Azure SQL free offer in South Africa North, because the nearer regions refuse new SQL servers for this subscription. Accepted: more latency, and that the region of the free database may be permanent. No upgrade to pay-as-you-go. |
| D19 | 2026-12-30 | Two exceptions to D17: a privacy notice accepted before storing data, and limits on login, register and guest attempts. The second replaces the part of D8 about not having a limit per IP. |
| D20 | 2026-12-30 | Hardening before the pilot, without new features: the fixes of `docs/24-security-audit.md`. The pilot is only for people aged 18 or older, and all its data is deleted by 2027-04-25. |

### Consequences of D5 and D6

- Both need a schema change and an EF migration. D5 is implemented (migration `AddMatchOrganizer`), and D6 too since 2026-12-22.
- Guests have no history. This fits D3 (no statistics) but rules out player history for now.
- A public link that many people can use needs abuse limits (see O4).
- The organizer becomes the default source of player level (see O3).

## 8. Open decisions

| ID | Question |
| --- | --- |
| O1 | Resolved by D5. |
| O2 | Resolved by D6. |
| O3 | Resolved by D7. |
| O4 | Resolved by D8. |
| O5 | Resolved by D12 (provisional thresholds). |
| O6 | Resolved by D9. |
| O7 | Resolved by D10. |
| O8 | Resolved by D11. |

## 9. Not verified (TODO(Juan))

Verified on 2026-10-15 in this working copy: `dotnet build FulboUY.sln` finished with 0 warnings and 0 errors, and `dotnet test` passed 36 of 36.

Not verified:

- the API and the frontend starting and talking to each other,
- a real database, migrations applied, and the Docker setup (works locally since 2026-12-22, see `docs/13-local-configuration.md`),
- the full journey from a real phone (since 2026-12-22 an automated test covers it on an emulated one),
- the JWT lifetime configured for real use,
- any claim about users or demand.