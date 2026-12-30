# FulboUY - Deployment on Azure

Status: **deployed on 2026-12-22** for the pilot, from commit `8088118` of `main` (CI green). Everything below was done and measured on that day unless it says otherwise. The commands are in `docs/18-azure-procedure.md`.

The names of the resources are not written here because this repository is public. The address is not secret: Juan's portfolio links to it since 2026-12-22, so anyone can register and use up the free limits (`docs/22-security-privacy-review.md`).

## What exists

One resource group, `fulbouy-beta`. The app and the database are in **South Africa North**.

| Resource | Configuration |
| --- | --- |
| App Service plan | F1 (Free), Linux, 1 instance |
| Web app | .NET 10, HTTPS only, TLS 1.2 or later, FTP and basic authentication disabled, no Always On (F1 does not have it) |
| SQL server | TLS 1.2 or later. One firewall rule: Azure services |
| Database | Free offer applied, General Purpose serverless Gen5, 0.5 to 2 vCores, 32 GB, local backup, **pauses at the free limit** |
| Subscription | Azure for Students, spending limit **on**. Ends on 2027-04-25 |

Secrets: the app has two settings, the connection string and the JWT key, both new for this deployment. The app connects with a user that can only read and write data; Azure refused its attempts to create and to drop a table. A copy is on Juan's machine, encrypted for the Windows user, outside the repository.

## Why South Africa North

Creating a SQL server was refused with `RegionDoesNotAllowProvisioning` in Brazil South, East US and East US 2, and Azure reports the same restriction in Canada Central. It was the only region allowed by the subscription without it. Juan accepted the distance and that the region of the first free database may be permanent (D18).

| Region | Round trip from Juan's machine, median |
| --- | --- |
| Brazil South | 46 ms |
| East US 2 | 153 ms |
| East US | 156 ms |
| Canada Central | 171 ms |
| South Africa North | 363 ms |

## Verification on the public address

- [x] 11 of 11 end-to-end tests in Chrome, repeated after the rollback drill. The twelfth writes directly to the database and is left out. They cover register, profile, match, link, guests, levels, balance, swap, replacement, payments and the picture of the teams, plus accessibility and the 360 and 320 pixel screens.
- [x] `http://` answers 301 to `https://`; the certificate is valid; TLS 1.1 is refused.
- [x] The Swagger definition and unknown API paths answer 404; direct links such as `/join/<token>` open. `/swagger` shows the client, as any page address does, not Swagger.
- [x] No server errors (HTTP 5xx) in the metrics.
- [x] The data of the tests was deleted. The database starts empty.
- [ ] Real phones, the real share menu, and the link opened inside the messaging app: `docs/20-release-checklist.md`, section 2.

In one run the longest test passed its total time of 30 seconds while the last request was on its way, with no error from the app. The total is now 90 seconds against a deployed copy; the limit of each check did not change.

### Speed on a phone

Median of 3 runs from Juan's machine, with Chrome limited to a 4G connection (9 Mbps) and a processor 4 times slower. It is an emulation, not a real phone.

| Action | Time |
| --- | --- |
| Open the invitation link for the first time | 3.7 s (388 KB) |
| Open the app again | 0.5 s |
| Log in and see the matches | 0.9 s |
| Open a match with 10 players | 1.3 s |
| Confirm or undo a payment | 0.9 s |
| First answer that needs the database after a pause | 53 s (measured once, without the phone limits); 1.1 to 1.3 s right after |

**After 15 minutes without use, the next person waits about a minute.** The page itself opens in 1.4 seconds, but logging in or opening an invitation needs the database. Before sharing a link in the group, the organizer should open the app and wait until it shows the matches.

The first visit is above the 2.5 seconds usually considered good. The distance is most of it. The files are not compressed either, which would be the first thing to improve if organizers complain.

## Cost: 0 USD per month

The plan and the database use meters priced at 0, and no charge was recorded on the first day (Azure can take a day or more to show them).

| Free limit | Amount | What happens at the limit | Used on the first day |
| --- | --- | --- | --- |
| App processor time | 60 minutes per day, 3 per 5 minutes | The app stops until the period ends | 71 seconds in total, with 40 test accounts and 21 matches |
| App traffic | 165 MB per day | The same | About 19 MB |
| Database | 100,000 vCore-seconds per month | It pauses until the next month | See below |

**Database.** The first 35 minutes or so, with all the tests, used about 1,400 vCore-seconds. It was seen paused about 15 minutes after the last use, as the documentation says, although its configuration shows a delay of 60. **Estimate:** at the minimum of 0.5 vCore an isolated visit uses about 450 to 600 vCore-seconds, so the month allows about 170 to 220 separate visits, or 55 hours awake. Enough for 2 or 3 groups that play once a week; not for a monitor that calls the app.

**A week later** (read on 2026-12-30, configuration unchanged):

| What | Value |
| --- | --- |
| Cost recorded in December | 0.00 USD. Every meter is a free one |
| Credit | Not read: the command line does not show it. With no charges it should still be 100 USD. Juan can see it in the portal, under Education |
| Database allowance | 2,062 of 100,000 vCore-seconds used. It starts again each month |
| Use after 2026-12-22 | 42 requests, no server errors. No connection to the database between 2026-12-23 and 2026-12-29 |
| First page when the app itself is asleep | 18 seconds after days without use, and 23 seconds once on 2026-12-22. Data from the database can take about a minute more |
| Budget alert | None exists. The spending limit already prevents a charge |

What prevents a charge, in order:

1. Both resources are free ones, and the database pauses instead of charging. **Never choose "continue using for additional charges": it cannot be undone.**
2. The spending limit of the subscription is on. Do not remove it or upgrade to pay-as-you-go.
3. Without a card, the most that could be used is the credit of the subscription.

Look once a week at the free amount remaining (portal, the database, Overview) and at Cost Management.

**The subscription ends on 2027-04-25.** Renew it before, or export the data and move.

## Rollback

Practised on Azure in both directions before there was real data: the previous version (`57b7dc1`) was online 66 seconds after the command and passed its 3 session tests; the current one came back in 61 seconds. Both packages are kept on Juan's machine, outside the repository. When and how: `docs/20-release-checklist.md`, section 5.

**The database is different.** A free database cannot be the target of a restore ([docs](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer-faq)), so restoring to a moment of the last 7 days creates a **paid** one. It needs Juan's approval at that moment, and it was not practised. For the pilot, the way to protect the data is not to delete anything and to keep migrations out of fixes.

## Known limits of this deployment

- No support or guaranteed availability on either free plan.
- The firewall rule lets in any Azure customer; the long random password is what protects the database.
- Moving to another region means a new app and a new database, and copying the data by hand.
