# FulboUY - Deployment (M5)

Status: researched on 2026-12-22. **Nothing is deployed and no cloud resource exists.** Prices and limits change: check them again on the day of the first deploy (D10).

Labels: **Docs say** = read in the linked official page. **Executed** = run on one Windows machine. **Estimate** = arithmetic on the figures above it. **TODO(Juan)** = needs a decision.

## Recommendation

One Azure App Service (Linux) that serves the API and the built client from the same address, with one Azure SQL database on the free offer.

1. Move to .NET 10 first (see "Blocker: .NET 8").
2. Rehearse on the free F1 plan. Cost: 0.
3. For the beta with real groups, choose between staying on F1 and paying for B1, about 12 to 15 USD per month (**Estimate**).

Why: it keeps SQL Server (D10), needs no container registry, no second host and no CORS, and the first step costs nothing.

## Decisions needed: TODO(Juan)

| Decision | Recommendation |
| --- | --- |
| Upgrade to .NET 10 | Yes, before anything is public |
| Azure account | Juan creates it. A full-time university student can get Azure for Students: 100 USD for 12 months, no credit card. It must not be "Students Starter", which has no free SQL database |
| F1 or B1 for the beta | B1 for the weeks of the beta, if the cost is accepted. Microsoft does not support F1 for production |
| Region | Brazil South is nearest to Uruguay. The region of the first free database cannot be changed later |
| Free limit of the database reached | Pause until the next month, so it can never produce a charge |

## Blocker: .NET 8 is out of support

Support ended on 2026-11-10, so there are no more security fixes. .NET 10 is the current long-term version, supported until 2028-11-14 ([release index](https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json)). App Service keeps running apps on an old runtime, without security patches or support ([policy](https://learn.microsoft.com/en-us/azure/app-service/language-support-policy)).

**Executed** on 2026-12-22 in a throwaway copy, not in this repository: with the target framework and the Microsoft packages changed to 10.0, and no change to the source code, 155 .NET tests and 8 end-to-end tests passed. `Microsoft.Bcl.Cryptography` 10.0.2 arrives as an indirect dependency with a high severity advisory (GHSA-jhxf-6qff-p2jg); referencing 10.0.16 directly removes it.

The real change also touches `global.json`, both Dockerfile stages, the `dotnet-ef` version in CI and `src/Dockerfile`, and the version stated in `AGENTS.md` and `README.md`. The Docker images were not tried on .NET 10.

## Options compared

| Option | Cost | What matters here |
| --- | --- | --- |
| **App Service F1** | 0 | 60 CPU minutes per day and 3 per 5 minutes, 1 GB of memory, 165 MB of traffic (the page does not say per which period), no custom domain, no Always On, no SLA. "Use of free plan for production workloads is not supported" ([pricing](https://azure.microsoft.com/en-us/pricing/details/app-service/linux/), [limits](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/azure-subscription-service-limits#azure-app-service-limits)) |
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
- The published folder below, run as in production with one process, passes the 8 end-to-end tests.

## Build and test what will be deployed

From the repository root, in PowerShell:

```powershell
$out = "<an empty folder outside the repository>"
npm --prefix client ci
npm --prefix client run build
dotnet publish src/FulboUY.API -c Release -o $out
Copy-Item client/dist $out/wwwroot -Recurse

$env:E2E_PUBLISHED_DIR = $out
$env:E2E_CONNECTION_STRING = "<connection string of a SQL Server where you can create databases>"   # placeholder
npm --prefix client run test:e2e
```

## First deploy: checklist (not executed)

Before:

- [ ] The decisions above are taken, and prices and limits checked again.
- [ ] .NET 10 is on `main` and CI is green.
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

Check on the real address:

- [ ] Register, create a match, open the link on a real phone without a session, join, set levels, balance, confirm and undo a payment.
- [ ] `http://` goes to `https://`, and "copy link" works.
- [ ] Wait more than 15 minutes, open the link again and note how long it takes.
- [ ] `/swagger` is not available.

Undo: keep the previous zip and upload it again. A migration that already ran is not undone by that, so take note of the time before migrating: the database can be restored to any point in the last 7 days.

## Known limits accepted for the beta

- After a pause the first visit can take about a minute.
- There is no password recovery and no email. The author would have to help by hand.
- There is no limit on login or join attempts (D8 accepts this for the link).
- Sessions last 24 hours, so an organizer signs in again almost every time.
- There is no alert when the app fails; only the App Service logs.
