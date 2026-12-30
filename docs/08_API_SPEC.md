# API Specification

All protected endpoints require a Bearer JWT. Admin endpoints require the `Admin` role. Match endpoints also depend on the caller's relationship with the match (see below).

## Authentication

| Method | Route | Authorization | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Register and return JWT |
| POST | `/api/auth/login` | Public | Authenticate and return JWT |

The email has up to 256 characters and the password from 8 characters to 72 bytes.

Registering needs `privacyVersion`, the version of the privacy notice that the person accepted. Without the current one the answer is `400` and nothing is stored. It is the same for guests.

Login, register and joining as a guest answer `429` after too many attempts, and so does any endpoint after 600 calls in a minute from one address, with a `message` and the seconds to wait in `Retry-After`. The limits are in `docs/22-security-privacy-review.md`.

## Player Profiles

| Method | Route | Authorization | Purpose |
|---|---|---|---|
| POST | `/api/players` | Authenticated | Create own profile |
| GET | `/api/players/me` | Authenticated | Get own profile |
| GET | `/api/players/{id}` | Authenticated owner | Get own profile by ID; `404` for the profile of another player |
| PUT | `/api/players/{id}` | Authenticated owner | Update profile |

## Matches, Participants, Teams, and Payments

| Method | Route | Authorization | Purpose |
|---|---|---|---|
| POST | `/api/matches` | Authenticated | Create match; the caller becomes its organizer |
| GET | `/api/matches` | Authenticated | List the matches the caller can view |
| GET | `/api/matches/{id}` | Can view | Get match |
| POST | `/api/matches/{id}/join` | Can view | Join match |
| GET | `/api/matches/{id}/participants` | Can view | List participants |
| POST | `/api/matches/{id}/balance-teams` | Can manage | Assign balanced teams |
| POST | `/api/matches/{id}/teams/swap` | Can manage | Exchange two players of different teams: `{ "firstParticipantId", "secondParticipantId" }`. Returns the teams; `400` without teams, for two players of the same team, or once played |
| GET | `/api/matches/{id}/teams` | Can view | Get assigned teams |
| GET | `/api/matches/{id}/cost-split` | Can view | Calculate cost split |
| GET | `/api/matches/{id}/payment-status` | Can view | Get payment status |
| POST | `/api/matches/{id}/participants/{participantId}/pay` | Can manage | Confirm payment |
| DELETE | `/api/matches/{id}/participants/{participantId}/pay` | Can manage | Undo a payment confirmed by mistake; `409` when there is none |
| PUT | `/api/matches/{id}/participants/{participantId}/level` | Can manage | Set a participant's level: `{ "level": 1-10 }` |
| DELETE | `/api/matches/{id}/participants/{participantId}` | Can manage | Remove a participant before the match; `204`. Reopens the match and clears the teams. `409` when they already paid, or once the match started |
| POST | `/api/matches/{id}/invite-link` | Can manage | Create the invite link, or return the active one |
| GET | `/api/matches/{id}/invite-link` | Can manage | Get the active link; `204` when there is none |
| DELETE | `/api/matches/{id}/invite-link` | Can manage | Deactivate the link; `204` |

- **Can view:** Admin, the match's organizer, or a participant.
- **Can manage:** Admin or the match's organizer.
- A match without an organizer (created before organizers existed) is visible to Admin only.

Without a token the answer is `401`. A caller who cannot view the match gets `404`, the same as for a match that does not exist. A caller who can view but not manage gets `403` from the management endpoints.

`organizerId` appears in match responses and is always the user who created the match; a value sent in the request body is ignored. Everyone who is neither the organizer nor an Admin joins through an invitation.

A participant is either a player with a profile or a guest. For a guest, `userId` and `playerProfileId` are `null` and `playerName` is the name they typed. `level` is only filled in for callers who can manage the match; it is `null` for everyone else. The teams include `totalSkill` for each one, `skillDifference`, and `modifiedByOrganizer`, which is true while they differ from the ones the app proposed. Balancing uses only that level, never the ratings in a player's profile; it answers `400` with the missing names while any participant has no level.

Teams come with `averageSkill` per team and `skillDifference`, the difference between the sums of levels of both teams. Both are visible to everyone who can view the match.

## Invitations

| Method | Route | Authorization | Purpose |
|---|---|---|---|
| GET | `/api/invitations/{token}` | Valid token | Place, date and number of players of the match |
| POST | `/api/invitations/{token}/guests` | Valid token | Join as a guest: `{ "name": "...", "privacyVersion": "..." }` |
| POST | `/api/invitations/{token}/players` | Valid token and Authenticated | Join with the caller's own profile |

- One link serves the whole group. It stops working when the match is full or its date arrives, or when the organizer deactivates it.
- `404`: the token does not exist, was deactivated or expired (the same answer for all three).
- `409`: the match is full, the caller already joined, the caller has no player profile, or someone in the match already uses that guest name (upper and lower case count as the same).
- `400`: the guest name is blank or longer than 100 characters, or the current privacy notice was not accepted.
- `429`: too many guests from the same address (D19, which replaces that part of D8).

## Products / US15

| Method | Route | Authorization | Purpose |
|---|---|---|---|
| POST | `/api/products` | Admin | Create product |
| GET | `/api/products` | Authenticated | List active products |
| GET | `/api/products/{id}` | Authenticated | Get product by ID |
| PUT | `/api/products/{id}` | Admin | Update product |
| DELETE | `/api/products/{id}` | Admin | Soft-delete product |

Product requests accept `name`, optional `description`, and `price`. Responses expose `id`, `name`, `description`, `price`, `isActive`, and `createdAt`; persistence entities are not returned directly.

Current caveat: direct ID lookup does not filter inactive products. There are no Product API/integration tests yet.

## Not Available

- No Admin user-management endpoints exist.
- A player cannot leave a match or be removed from it.
