# API Specification

All protected endpoints require a Bearer JWT. Admin endpoints require the `Admin` role. Match endpoints also depend on the caller's relationship with the match (see below).

## Authentication

| Method | Route | Authorization | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Register and return JWT |
| POST | `/api/auth/login` | Public | Authenticate and return JWT |

## Player Profiles

| Method | Route | Authorization | Purpose |
|---|---|---|---|
| POST | `/api/players` | Authenticated | Create own profile |
| GET | `/api/players/me` | Authenticated | Get own profile |
| GET | `/api/players/{id}` | Authenticated | Get profile by ID |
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
| GET | `/api/matches/{id}/teams` | Can view | Get assigned teams |
| GET | `/api/matches/{id}/cost-split` | Can view | Calculate cost split |
| GET | `/api/matches/{id}/payment-status` | Can view | Get payment status |
| POST | `/api/matches/{id}/participants/{participantId}/pay` | Can manage | Confirm payment |

- **Can view:** Admin, the match's organizer, or a participant.
- **Can manage:** Admin or the match's organizer.
- A match without an organizer (created before organizers existed) is visible to Admin only.

Without a token the answer is `401`. A caller who cannot view the match gets `404`, the same as for a match that does not exist. A caller who can view but not manage gets `403` from the two management endpoints.

`organizerId` appears in match responses and is always the user who created the match; a value sent in the request body is ignored. Until invite links exist, only the organizer and an Admin can join, because nobody else can view the match first.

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
- No Invite Link endpoints exist.
