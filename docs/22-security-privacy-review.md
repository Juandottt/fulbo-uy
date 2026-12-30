# FulboUY - Security and privacy review before the pilot

Status: reviewed on 2026-12-30. The notice and the limits below were approved by Juan as an exception to the frozen scope (D19). They are **built and tested, not deployed**: the public app still runs `8088118`, without them. **Do not invite external people until they are deployed and the open legal questions are answered.**

Labels: **Executed** = run on that day. **Read in code** = not run. **Docs say** = read in the linked official page.

## 1. Personal data in Uruguay

Read on 2026-12-30 in official sources: the text of the laws at IMPO, and the regulator (URCDP). This is a developer's reading, not legal advice.

### Confirmed in the sources

| Requirement | Source | In FulboUY |
| --- | --- | --- |
| The law leaves out only databases for exclusively personal or domestic activities | [Law 18.331, art. 3](https://www.impo.com.uy/bases/leyes/18331-2008/3) | A public app for other groups does not look like one. Treated as covered |
| Before collecting data, say: purpose and who sees it; who is responsible, **with their address**; whether answers are mandatory and what happens without them; rights; international transfers; automatic evaluations | [art. 13](https://www.impo.com.uy/bases/leyes/18331-2008/13) | In the notice, **except the address**. Juan's home address is not published: see `docs/23-urcdp-inquiry.md` |
| Consent is free, prior, express, informed and documented. The controller keeps the proof, and a box cannot be marked beforehand | [art. 9](https://www.impo.com.uy/bases/leyes/18331-2008/9), [Decree 414/009, art. 6](https://www.impo.com.uy/bases/decretos/414-2009) | Empty box; the version and the date are stored with the account or the guest |
| Answer requests to see, correct or delete data within 5 working days, free | [art. 14](https://www.impo.com.uy/bases/leyes/18331-2008/14), [15](https://www.impo.com.uy/bases/leyes/18331-2008/15) | In the notice. Done by hand with the commands below |
| Delete data that is no longer needed. No number of days is given | [art. 8](https://www.impo.com.uy/bases/leyes/18331-2008/8) | The notice promises 2027-04-25 at the latest, the end of the Azure subscription |
| Every database, public or private, is registered. A new one, within 90 days of starting. It is [online and free](https://www.gub.uy/tramites/inscripcion-bases-datos-personales) | [arts. 6](https://www.impo.com.uy/bases/leyes/18331-2008/6), [28](https://www.impo.com.uy/bases/leyes/18331-2008/28) and [29](https://www.impo.com.uy/bases/leyes/18331-2008/29); Decree 414/009, arts. 15 and 17 | **Not done.** TODO(Juan) |
| Storing data in a foreign cloud is an international transfer | [Ruling 8/014](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/dictamen-82014) | The database is in South Africa |
| Tell people the destination, the role of who receives the data, for how long, the legal basis and what is done with it | [Resolution 70/023](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/resolucion-n-70023) | In the notice |
| Transfers to a country without adequate protection are forbidden, with exceptions. One is unequivocal consent | [art. 23](https://www.impo.com.uy/bases/leyes/18331-2008/23) | South Africa is not named in the lists read ([23/021](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/resolucion-n-23021), [63/023](https://www.gub.uy/unidad-reguladora-control-datos-personales/institucional/normativa/resolucion-n-63023)). The box asks for that consent expressly |
| An impact assessment is needed before transferring data to a country without adequate protection, "en todos los casos". It describes the processing, its compliance, the risks and the security measures, and it is sent to the regulator if it shows a significant risk. No exception for small projects was found | [Decree 64/020, arts. 6 and 7](https://www.impo.com.uy/bases/decretos/64-2020), [Resolution 41/021](https://www.gub.uy/unidad-reguladora-control-datos-personales/sites/unidad-reguladora-control-datos-personales/files/2021-09/Res%2041-2021%20Cl%C3%A1usulas%20contractuales%20-Transferencias%20Internacionales.pdf) | **Not done.** TODO(Juan) |
| Tell the regulator about a security breach within 72 hours of knowing it, and the people affected if it is significant | Decree 64/020, art. 4 | In the onboarding guide |
| For a survey of pupils aged 12 and 13, the parents have to consent. For working adolescents, their own consent is not enough | [Ruling 1/020](https://www.gub.uy/unidad-reguladora-control-datos-personales/sites/unidad-reguladora-control-datos-personales/files/2020-03/Dictamen%201-020.pdf), [13/019](https://www.gub.uy/unidad-reguladora-control-datos-personales/comunicacion/publicaciones/resoluciones-dictamenes-informes-2019/dictamenes/dictamen-13019-24) | The pilot is for people aged 18 or older, who declare it in the box |

### Not resolved: to ask the regulator

URCDP: 2901 0065 option 3, infourcdp@datospersonales.gub.uy.

1. **Is consent enough to keep the data in South Africa?** Article 23 lists it as an exception. But ruling 8/014 told a company that both the service and its backups "deberán ubicarse en países adecuados", without mentioning consent. This is the question that could force a change of region.
2. Can the pilot start before the registration is finished? The decree and the regulator's [guide for small companies](https://www.gub.uy/unidad-reguladora-control-datos-personales/book/14116/download) give 90 days from the start. But the same guide says that handling the data lawfully depends on the registration, and Resolution 70/023 asks for it before any transfer.
3. Is there a simplified impact assessment for this size, and does it have to be sent?
4. When a player adds a friend, does it count that they declare the friend accepted? The box says so, but the proof is their word.
5. Which address can the notice show instead of Juan's home? **The public list of registered controllers shows an address.**

The message to send, and the alternatives for the address, are in `docs/23-urcdp-inquiry.md`.

If the answer to 1 is no, the options are an authorization from the regulator, or a region in a country with adequate protection. The European Union is on the list, but **whether this subscription can create the free database there was not checked**, and moving means a new app and database.

## 2. Limits on attempts

**Executed** before the change, on a local copy: 40 wrong passwords in a row, none blocked, 141 ms of processor time each. The F1 plan stops the app after 3 minutes of processor time in 5 minutes or 60 in a day. The address is linked from Juan's public portfolio.

| What | Limit | Why |
| --- | --- | --- |
| Login, per address | 40 in 5 minutes and 200 in a day | A group of 22 can log in from the same Wi-Fi. Someone guessing gets 200 tries a day |
| Register, per address | 40 in an hour | The same group, with mistakes |
| Join as a guest, per address | 100 in 5 minutes | A match of 22 with several attempts each |
| Login and register, everybody together | 300 in 5 minutes and 5,000 in a day | At 141 ms each: 42 seconds of the 3 minutes, and 12 of the 60 |

Whoever goes over sees how long to wait. Joining and using a session that is already open keep working when the password limits are reached.

Uses the rate limiter included in ASP.NET Core, without new packages or cost. The values can be changed with settings such as `AttemptLimits__LoginsPer5Minutes`, without a deploy.

What it does not do:

- The counters are in memory. They start again when the app sleeps or restarts.
- Many addresses at once can reach the total and stop the others from logging in for some minutes. It is better than the app stopping for everybody.
- Many people behind one mobile network share an address. The limits leave room for a pilot, not for hundreds of users.
- Opening an invitation page is not limited, and it wakes the database.

## Accepted for the pilot

| Limitation | Why it can wait |
| --- | --- |
| Anyone can register and create matches | They see only their own matches. It uses the same free limits. Removing the link from the portfolio during the pilot would reduce it |
| Email addresses are not verified, and registering says whether an email exists | No email is sent and nothing is recovered by email |
| The session is kept in the browser's `localStorage` for 24 hours and cannot be cancelled from the server | React escapes what people type, and the app loads no script from other sites |
| No `Strict-Transport-Security`, `Content-Security-Policy` or frame protection headers (**Executed**: absent) | HTTP is redirected to HTTPS and TLS below 1.2 is refused. Outside the two approved changes |
| The database firewall lets in any Azure customer | Long random password, and a user that only reads and writes data |
| Any registered user can read a player profile if they know its identifier | It is a random GUID, and the profile holds a name and the player's own ratings |
| No alert when the app fails, and no backup outside Azure | Few users, and organizers keep their usual list |

## Checked and correct

- **Executed:** 193 .NET tests and 15 end-to-end tests. They cover the notice, the limits, who can see and manage a match, that players do not receive levels, and the last spots being taken at the same time.
- **Executed:** no known vulnerable packages in NuGet or npm. No secret found in the files of the repository.
- **Executed** on the public address: 401 without a session; 404 for configuration files and for the Swagger definition. `/swagger` answers 200 because the client answers any page address; it is not Swagger.
- **Read in code:** passwords are stored with BCrypt, unexpected errors do not show details, and the invitation shows only the place, date and number of players.
- **Read in Azure:** HTTPS only, TLS 1.2, FTP and basic authentication disabled, only the two expected settings, one firewall rule.

## Accounts without a stored acceptance

An account made before the notice has none. To find them, before inviting anyone:

```sql
SELECT Email, CreatedAt FROM Users WHERE PrivacyVersion IS NULL;
```

Everyone except Juan has to be asked, or deleted if they do not answer. If the text of the notice changes, change its version in `client/src/privacy.js` and `PrivacyNotice.cs`: new people accept the new one, but **the app does not ask again those who already accepted**.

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

## Deleting everything: 2027-04-25 at the latest

Decided by Juan on 2026-12-30. The notice promises this date, so it can only move with a new notice that people accept.

**Do it by 2027-04-16.** The subscription ends on the 25th. [Microsoft says](https://learn.microsoft.com/en-us/azure/cost-management-billing/manage/subscription-states) that a disabled subscription can still delete resources, but also that its data can stay for up to 90 days before Microsoft deletes it. Do not leave the deletion to the end of the subscription.

These steps destroy data and cannot be undone. Nobody runs them without Juan's order on that day.

| When | Step |
| --- | --- |
| 2027-04-02 | Tell the organizers the date, so they can note down what they need |
| By 2027-04-16 | Write down the results of the pilot as totals only, without names or emails. Then delete with option A or B |
| Same day | Check, and write the date and the result in this document |
| By 2027-04-25 | Delete requests by email, notes and screenshots with names of people, on the computer and the phone. If the database was registered with the regulator, tell them it ended |

**A. The pilot ends (recommended).** Delete the SQL server. Its databases and [their backups are deleted with it](https://learn.microsoft.com/en-us/azure/azure-sql/database/recovery-using-backups), and a deleted server cannot be restored. There are no long-term backups: **Executed** on 2026-12-30, 7 days of backups and no other policy. Look at the list first:

```powershell
az resource list --resource-group fulbouy-beta --output table
az sql server delete --resource-group fulbouy-beta --name <sql server>
az sql server list --resource-group fulbouy-beta --output table
```

The last command has to show nothing. The app stays without a database: stop it, or delete it too, and take the link out of the portfolio.

**B. The app stays without anyone's data.** Empty the tables, with the temporary firewall rule of `docs/18-azure-procedure.md`:

```sql
SET XACT_ABORT, QUOTED_IDENTIFIER ON;
BEGIN TRANSACTION;
DELETE FROM InviteLinks;
DELETE FROM MatchParticipants;
DELETE FROM Matches;
DELETE FROM PlayerProfiles;
DELETE FROM Users;
COMMIT;
SELECT (SELECT COUNT(*) FROM Users) + (SELECT COUNT(*) FROM PlayerProfiles) + (SELECT COUNT(*) FROM Matches)
     + (SELECT COUNT(*) FROM MatchParticipants) + (SELECT COUNT(*) FROM InviteLinks) AS RowsLeft;
```

`RowsLeft` has to be 0. It also deletes Juan's account. The backups keep the old data for 7 more days, so do it by the 16th as well. **Executed** on 2026-12-30 on a disposable local database: 0 rows left, and the app kept working. Not run on Azure.
