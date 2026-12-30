# FulboUY - Deployment (M5)

Status: research of 2026-12-22, before the first deploy. **The app was deployed that same day: `docs/21-azure-deployment.md` has the result and replaces what this document estimated or left open**, such as the region.

Labels: **Docs say** = read in the linked official page. **Executed** = run on one Windows machine. **Estimate** = arithmetic on the figures above it. **TODO(Juan)** = needs a decision.

## Recommendation

One Azure App Service (Linux) that serves the API and the built client from the same address, with one Azure SQL database on the free offer.

1. Rehearse on the free F1 plan. Cost: 0.
2. For the beta with real groups, choose between staying on F1 and paying for B1, about 12 to 15 USD per month (**Estimate**).

Why: it keeps SQL Server (D10), needs no container registry, no second host and no CORS, and the first step costs nothing.

## Decisions needed: TODO(Juan)

| Decision | Recommendation |
| --- | --- |
| Azure account | Juan checks the four conditions under "Azure for Students" and creates it. If one fails: a pay-as-you-go account with the same free plans |
| F1 or B1 for the beta | B1 for the weeks of the beta, if the cost is accepted. Microsoft does not support F1 for production |
| Region | Brazil South is nearest to Uruguay, but a student subscription may not allow it. Take the nearest region that the subscription allows and that accepts both App Service and the free database. The region of the first free database cannot be changed later |
| Free limit of the database reached | Pause until the next month, so it can never produce a charge |

## Runtime: .NET 10

Support for .NET 8 ended on 2026-11-10, so the backend moved to .NET 10, the current long-term version, supported until 2028-11-14 ([release index](https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json)).

**Executed** on 2026-12-22: 155 .NET tests, 8 end-to-end tests on the published build, no pending model changes, no known vulnerable packages, and the Docker Compose setup from an empty volume. No source code or migration changed.

`Microsoft.Bcl.Cryptography` is referenced directly only because the version that arrives as an indirect dependency has a high severity advisory (GHSA-jhxf-6qff-p2jg).

## Azure for Students

**Docs say** ([overview](https://learn.microsoft.com/en-us/azure/education-hub/about-azure-for-students), [offer](https://azure.microsoft.com/en-us/pricing/offers/ms-azr-0170p/)), read on 2026-12-22. All of these are needed, and only Juan can confirm them:

- [ ] 18 or older.
- [ ] Full-time student at an accredited, degree-granting institution.
- [ ] Academic status verified with an email address of the institution. The personal address is not enough.
- [ ] No earlier Azure for Students subscription: it is one per person.

What it gives: 100 USD for 12 months without a credit card, renewable each year as a student. When the credit runs out the subscription is disabled, so it cannot produce a bill. The B1 plan would use 12 to 15 USD of it per month, so the credit covers the beta (**Estimate**).

Risks:

- **Regions.** Student subscriptions have a policy, "Allowed resource deployment regions", usually with about five regions that change from person to person. This comes from answers in Microsoft's forum, not from its documentation ([example](https://learn.microsoft.com/en-us/answers/questions/5789117/error-code-requestdisallowedbyazuremessage-resourc)). See the list in the portal under Policy, Assignments, before creating anything.
- Compute can be removed after 90 days without charges or activity, with notice.
- The offer is for learning and for developing and demonstrating software. The parts read do not forbid a small free beta, but they were not read as legal advice. If the app ever charges money, move it to a normal subscription.

## Options compared

| Option | Cost | What matters here |
| --- | --- | --- |
| **App Service F1** | 0 | 60 CPU minutes per day and 3 per 5 minutes, 1 GB of memory, 165 MB of traffic (the pages do not say per which period), no custom domain, no Always On, no SLA. "Use of free plan for production workloads is not supported" ([pricing](https://azure.microsoft.com/en-us/pricing/details/app-service/linux/), [limits](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/azure-subscription-service-limits#azure-app-service-limits)) |
| **App Service B1, Linux** | 0.020 USD/hour in Brazil South, 0.017 in East US 2: 14.60 or 12.41 per month of 730 hours | 1 core, 1.75 GB, Always On. The plan is what is charged, not the visits |
| Container Apps | Free up to 180,000 vCPU-seconds, 360,000 GiB-seconds and 2 million requests per month; no usage charge at zero instances ([pricing](https://azure.microsoft.com/en-us/pricing/details/container-apps/)) | Needs a registry: Azure's Basic one is 0.1666 USD per day, about 5 per month. More to set up |
| Static Web Apps plus an API | Not confirmed in an official price page | Two hosts instead of one; linking your own API needs the Standard plan ([docs](https://learn.microsoft.com/en-us/azure/static-web-apps/apis-overview)) |
| Render free | 0 | Sleeps after 15 minutes and takes about a minute to wake. Its page offers Postgres, not SQL Server, and the free one expires after 30 days. "Do not use them for production applications" ([docs](https://render.com/docs/free)) |
| Fly.io | From 2.19 USD per month (256 MB), 3.69 (512 MB); volumes 0.15 per GB ([pricing](https://docs.fly.io/about/pricing)) | No managed SQL Server in the pages read, so the database would still be on Azure |

App Service and registry prices come from the [Azure Retail Prices API](https://prices.azure.com/api/retail/prices), before tax. Render and Fly.io only make sense by replacing SQL Server, which D10 rules out, or by splitting providers.

### Database: Azure SQL free offer

**Docs say** ([offer](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer), [FAQ](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer-faq)):

- 100,000 vCore-seconds, 32 GB of data and 32 GB of backup per month, for the life of the subscription. No SLA.
- At the limit the database either pauses until the next month or starts charging. Choose the pause. Changing to charges cannot be undone.
- It pauses after 15 minutes without use, and backups go back 7 days.

**Estimate:** at the minimum of 0.5 vCore the allowance is about 55 hours awake per month. Each visit after a pause uses at least 15 minutes, so about 220 separate visits. Enough for a few groups, not for steady traffic. A monitor that calls the database every few minutes would use it up in about two days.

**Not confirmed:** that a new free database can be created in Brazil South on a given subscription. The price list has free meters there, but only the portal shows whether the region accepts it.

## What is ready in the code

**Executed** on 2026-12-22:

- The API serves the client from `wwwroot`, including direct links such as `/join/<token>`. Unknown `/api/` paths and missing files still answer 404.
- Connections are retried, because a paused Azure SQL database rejects the first ones. A test makes the first connection fail and checks that joining a match still works. It was not tried against a real paused database.
- The published folder below, run as in production with one process, passes the end-to-end tests.
- The page of the client is sent with `no-cache`, so a phone does not keep an old page after a new deploy.

## Rehearsal on Linux containers

**Executed** on 2026-12-22 on Juan's machine, not on Azure: the zip that would be uploaded, in the official .NET 10 image limited to 1 CPU and 1 GB, read-only, with SQL Server in another container.

| Check | Result |
| --- | --- |
| Migrations with the administrator, app with a user that only reads and writes data | Works |
| End-to-end tests against the running copy | 8 of 8 passed (the ninth writes directly to the database and is left out) |
| Start until the first answer | 1.4 seconds |
| Processor time for those 8 tests, several full matches included | About 8 seconds |
| Highest memory | 111 MB |
| Login while SQL Server restarts | Correct answer after 3.8 seconds |
| `/swagger` and unknown API paths | 404 |
| First visit download | About 340 KB, not compressed |

**Estimate:** F1 allows 3,600 seconds of processor time per day. Its processor is shared and slower, but the margin is several hundred times. Its 165 MB of traffic is the tighter limit: about 480 first visits. F1 is enough for the rehearsal and probably for the first real match; the reason to pay for B1 is Always On and support, not capacity.

Repeated on 2026-12-22 with the redesign, plus a rollback: see `docs/20-release-checklist.md`. 11 of 11 tests, about 10 seconds of processor time, highest memory 242 MB.

This does not test HTTPS, the App Service proxy, the network, a paused Azure SQL database or a real phone.

## Build and test what will be deployed

From the repository root, in PowerShell, with everything committed:

```powershell
./scripts/build-release.ps1 -Output "<a folder outside the repository>"
$out = "<that folder>/fulbouy-<commit>"

$env:E2E_PUBLISHED_DIR = $out
$env:E2E_CONNECTION_STRING = "<connection string of a SQL Server where you can create databases>"   # placeholder
npm --prefix client run test:e2e
```

The script uses only the versions of the lock files, refuses private files, and writes the zip and a list with the hash of every file. **Executed** on 2026-12-30: two builds of the same commit on one machine gave the same hashes. CI builds the package with the same script, tests it, and keeps the one of `main` for 30 days under Artifacts, `release`.

After changing a NuGet package: `dotnet restore --force-evaluate`, and commit the lock files.

## First deploy: checklist (not executed)

The commands for each step are in `docs/18-azure-procedure.md`, and the order of the whole release, with the rollback, in `docs/20-release-checklist.md`.

Before:

- [ ] The decisions above are taken, and prices and limits checked again.
- [ ] CI is green on `main`.
- [ ] A budget alert exists on the subscription.

Resources:

- [ ] SQL server and database on the free offer, set to pause at the limit.
- [ ] App Service plan and app (Linux, .NET 10) in the same region, with "HTTPS Only" on: the API does not redirect to HTTPS by itself behind the App Service proxy.
- [ ] App settings `Jwt__Secret` (a new one, never the local one) and `ConnectionStrings__DefaultConnection`, typed in the portal and never committed. Use a connection timeout of 60 seconds.
- [ ] The app connects with its own database user that can only read and write data. The administrator is only for migrations.

Release:

- [ ] Apply the migrations from Juan's machine with `dotnet ef database update`, with a firewall rule for that address only; remove the rule afterwards.
- [ ] Upload the tested folder as a zip.
- [ ] Set the author's account as Admin directly in the database.
- [ ] Run the tests against the address before inviting anyone. They leave their users and matches there, so do it before there is real data:

```powershell
$env:E2E_BASE_URL = "https://<app address>"
npm --prefix client run test:e2e
```

Check on the real address:

- [ ] Register, create a match, open the link on a real phone without a session, join, set levels, balance, remove a player, confirm and undo a payment.
- [ ] `http://` goes to `https://`, and "copy link" works.
- [x] Wait more than 15 minutes, open the app again and note how long it takes: 53 seconds.
- [ ] `/swagger` is not available.

Undo: keep the previous zip and upload it again. A migration that already ran is not undone by that, and a free database cannot be the target of a restore: restoring creates a paid one (`docs/21-azure-deployment.md`).

## Known limits accepted for the beta

- After a pause the first visit can take about a minute.
- There is no password recovery and no email. The author would have to help by hand.
- There is no limit on login or join attempts in the version deployed first. Replaced by D19: `docs/22-security-privacy-review.md`.
- Sessions last 24 hours, so an organizer signs in again almost every time.
- There is no alert when the app fails; only the App Service logs.
