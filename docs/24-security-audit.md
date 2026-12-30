# FulboUY - Security audit

Status: done on 2026-12-30, on the code of `feat/production-hardening` and read-only on Azure. The public app was not attacked or loaded. It still runs `8088118`, **without** these fixes.

Each fixed problem was first shown with a failing test (`HardeningTests`, `HostingTests`, `access.spec.js`, `security.spec.js`), except where it says otherwise. The list follows the topics of the [OWASP Top 10](https://owasp.org/www-project-top-ten/). No critical problem was found.

## Found

| Severity | Problem | State |
| --- | --- | --- |
| High | Login, register and guest joining had no limit. About 1,300 attempts in 5 minutes stop the app on the free plan, and passwords could be guessed freely | Fixed in PR #13 |
| High (legal) | Personal data was stored without notice or consent | Fixed in PR #13. The text is not final |
| Medium | Any registered user could read the name and self-ratings of any player whose identifier they had. Players of the same match receive that identifier | Fixed: only the owner. Others get `404` |
| Medium | Anyone could make the API work without limit on every other address | Fixed: 600 calls per minute per address |
| Medium | The list of matches read **every** match and player from the database, for each visit | Fixed: only the caller's own |
| Medium | A request could be as large as 30 MB | Fixed: 64 KB, then `413` |
| Medium | No Content-Security-Policy, HSTS, frame or referrer protection. The address of an invitation is what lets people in | Fixed |
| Low | BCrypt ignores what comes after 72 bytes, so a long password was cut without saying so | Fixed: rejected when registering. Existing accounts keep working |
| Low | Two registrations at once with the same email, or two profiles, gave a server error, and the log received the email | Fixed: `409`, and nothing in the log |
| Low | An email over 256 characters or a cost over 99,999,999 gave a server error | Fixed: `400` |
| Low | Login answered faster when the email did not exist, which tells who has an account | Fixed, read in code. No automatic test: times vary too much |
| Low | API answers could stay in the browser's cache | Fixed: `no-store` |
| Low | `main` accepted a direct push, and GitHub did not warn about vulnerable packages | Fixed on 2026-12-30: `main` needs a pull request and the checks `backend`, `client` and `e2e`, also for the owner. Dependabot alerts are on |
| Low | GitHub Actions were referenced by a tag that its owner can move, and NuGet versions were open | Fixed: exact commits and lock files |

Also fixed, not security: connection, validation and Azure errors were shown in English; the wait for the database had no explanation; files were not compressed (the free plan stops at 165 MB a day).

## Open

| Severity | Problem | Why it stays |
| --- | --- | --- |
| Medium | **Anyone can use up the free limits.** Each visit that wakes the database uses about 450 to 600 of its 100,000 vCore-seconds. A call every few minutes would stop the app for the rest of the month in about two days | No free way to prevent it. There is no charge: the app stops. Taking the link out of the portfolio during the pilot reduces it. TODO(Juan) |
| Medium | Registering says whether an email exists | Avoiding it needs sending email, outside the scope. Limited to 40 per hour and address |
| Low | A session lasts 24 hours and the server cannot end it: "Salir" only forgets it in that browser. It is kept in `localStorage` | The policy lets no foreign script run, and React shows what people type as text. Changing `Jwt__Secret` ends every session |
| Low | The database firewall lets in any Azure customer | A private network is not free. Long random password, and a user that only reads and writes data |
| Low | Common passwords such as `12345678` are accepted | Attempts are limited. A list of forbidden ones is a change for after the pilot |
| Low | Counters are in memory and start again when the app sleeps | One instance, and a shared store is not free |

## Checked, without problems

- **Access to matches:** every action on a match loads it and asks who is calling. Another person's match answers `404`. Tests cover organizer, Admin, participant, stranger and anonymous. A participant or payment of another match cannot be changed.
- **Role:** a request cannot set its own role or organizer; `Admin` is only set in the database.
- **SQL injection:** every query goes through EF Core. The only written SQL takes the identifier as a parameter.
- **XSS:** no HTML is built from data. A match called `<img onerror=...>` is shown as text (tested).
- **CSRF:** the session travels in a header, not in a cookie, so another site cannot use it.
- **CORS:** none is open. The client and the API share one address.
- **JWT:** issuer, audience, time and signature are checked. The app does not start with a missing, short or already published key.
- **Passwords:** BCrypt with a random salt, cost 11.
- **Invitations:** 122 random bits. They stop at the date of the match, when it is full, or when deactivated. The page shows only place, date and number of players. Two guests cannot take the last place.
- **Errors:** an unexpected error answers a fixed text. Swagger is off outside development.
- **Packages:** 0 known vulnerabilities in npm and NuGet.
- **Secrets:** none found in the files or in the new commits. GitHub blocks pushes with known secrets.
- **Azure (read):** HTTPS only, TLS 1.2, FTP and basic authentication off, remote debugging off, two settings, encryption at rest on, access logs off.
