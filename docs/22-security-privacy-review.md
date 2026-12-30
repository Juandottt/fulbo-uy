# FulboUY - Security and privacy review before the pilot

Status: reviewed on 2026-12-30, on the deployed version (`8088118`). **External people should not be invited until the two items marked "Before inviting" are decided.** Neither is built: the scope is frozen (D17), so they need Juan's approval.

Labels: **Executed** = run on that day. **Read in code** = not run. **Docs say** = read in the linked official page.

## Before inviting

### 1. Nobody is told what is stored, or where

**Read in code:** the screens to register and to join by link ask for an email or a name without saying who keeps them, what for, or where. The organizer also records a level and a payment for each person, who does not know it.

**Docs say** ([Law 18.331](https://www.impo.com.uy/bases/leyes/18331-2008)), read on 2026-12-30. This is not legal advice:

- Only databases for exclusively personal or domestic activities are left out (article 3). A public app for other groups probably is not one.
- Consent has to be free, prior, express, informed and documented, with exceptions (article 9).
- Before collecting data, people must be told the purpose, who sees the data, who is responsible and their address, whether each answer is mandatory, their rights, and whether the data goes abroad (article 13).
- Requests to see, correct or delete data are answered within 5 working days (articles 14 and 15).
- Sending data to a country without adequate protection is forbidden, with exceptions such as unequivocal consent (article 23). **South Africa, where the database is, is not named** in the lists of the regulator ([23/021](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/resolucion-n-23021), [63/023](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/resolucion-n-63023)).
- Databases are registered with the regulator, [online and free](https://www.gub.uy/tramites/inscripcion-bases-datos-personales). Whether this pilot has to be is not confirmed.

Proposed fix: a short notice on both screens, with a link to a page with the details, and a box to accept it whose date is stored. Storing it needs a migration. The invitation message of `docs/16-beta-plan.md` reaches the organizer only, not the players.

TODO(Juan): ask the regulator (URCDP, 2901 0065 option 3) whether the pilot has to be registered and whether consent is enough for South Africa.

### 2. No limit on attempts

**Executed** on a local copy: 40 wrong passwords in a row for the same account, all answered 401 and none blocked. Each attempt used 141 ms of processor time, because checking a password is slow on purpose.

- Passwords can be guessed without a limit.
- The F1 plan stops the app after 3 minutes of processor time in 5 minutes, or 60 minutes in a day. **Estimate:** at that cost, 1,300 attempts in 5 minutes would stop the app for everybody. Azure's processor is slower than Juan's, so probably fewer.
- Every visit that reaches the database also uses its monthly allowance. When it ends, the app does not work until the next month.

D8 accepted having no limit on the link. What changed: the address is linked from Juan's public portfolio, so it is not known only by the pilot groups.

Proposed fix: the rate limiter included in ASP.NET Core, on login, register and join, without new packages. It has to read the real address of the visitor behind the Azure proxy, and allow a whole group joining from the same Wi-Fi.

## Accepted for the pilot

| Limitation | Why it can wait |
| --- | --- |
| Anyone can register and create matches | They see only their own matches. It uses the same free limits. Removing the link from the portfolio during the pilot would reduce it |
| Email addresses are not verified, and registering says whether an email exists | No email is sent and nothing is recovered by email |
| The session is kept in the browser's `localStorage` for 24 hours and cannot be cancelled from the server | React escapes what people type, and the app loads no script from other sites |
| No `Strict-Transport-Security`, `Content-Security-Policy` or frame protection headers (**Executed**: absent) | HTTP is redirected to HTTPS and TLS below 1.2 is refused. Cheap to add together with the rate limit |
| The database firewall lets in any Azure customer | Long random password, and a user that only reads and writes data |
| Any registered user can read a player profile if they know its identifier | It is a random GUID, and the profile holds a name and the player's own ratings |
| No alert when the app fails, and no backup outside Azure | Few users, and organizers keep their usual list |

## Checked and correct

- **Executed:** 177 .NET tests and 12 end-to-end tests. They cover who can see and manage a match, that players do not receive levels, and the last spots being taken at the same time.
- **Executed:** no known vulnerable packages in NuGet or npm. No secret found in the files of the repository.
- **Executed** on the public address: 401 without a session; 404 for configuration files and for the Swagger definition. `/swagger` answers 200 because the client answers any page address; it is not Swagger.
- **Read in code:** passwords are stored with BCrypt, unexpected errors do not show details, and the invitation shows only the place, date and number of players.
- **Read in Azure:** HTTPS only, TLS 1.2, FTP and basic authentication disabled, only the two expected settings, one firewall rule.

## Deleting the data of a person

**Executed** on 2026-12-30 on a disposable local database: the match where the person played stayed open to the others with the same totals, and the person could not log in. Not run on Azure, where it needs a temporary firewall rule for the author's machine.

Before: if their match has not started, the organizer uses "Quitar", so the spot is free. If they organize a match that has not been played, agree on what happens with it: afterwards only an Admin can open or manage it, its link stops working, and its players no longer see it.

A person with an account:

```sql
SET XACT_ABORT, QUOTED_IDENTIFIER ON;
DECLARE @email nvarchar(256) = N'<email>';
DECLARE @user uniqueidentifier = (SELECT Id FROM Users WHERE Email = @email);
DECLARE @profile uniqueidentifier = (SELECT Id FROM PlayerProfiles WHERE UserId = @user);
IF @user IS NULL THROW 50000, 'No account with that email.', 1;

BEGIN TRANSACTION;
UPDATE MatchParticipants SET PlayerProfileId = NULL, GuestName = CONCAT('Jugador borrado ', LEFT(CONVERT(nvarchar(36), Id), 4))
WHERE PlayerProfileId = @profile;
UPDATE InviteLinks SET IsRevoked = 1 WHERE MatchId IN (SELECT Id FROM Matches WHERE OrganizerId = @user);
UPDATE Matches SET OrganizerId = NULL WHERE OrganizerId = @user;
DELETE FROM PlayerProfiles WHERE Id = @profile;
DELETE FROM Users WHERE Id = @user;
COMMIT;
```

A guest, with the match identified by its address:

```sql
UPDATE MatchParticipants SET GuestName = CONCAT('Jugador borrado ', LEFT(CONVERT(nvarchar(36), Id), 4))
WHERE MatchId = '<match id>' AND GuestName = N'<name>';
```

The level, team and payment stay without a name, so the totals of the match do not change. Azure's automatic backups keep the old data for up to 7 more days: tell the person.
