# FulboUY - Azure deployment procedure

Status: **executed on 2026-12-22**, with the same resources and values. The result is in `docs/21-azure-deployment.md`. It was run from a script that reads the secrets from an encrypted file, so the settings of the app were sent from a temporary file, deleted afterwards, instead of typed in the portal. The options come from the official pages linked below. The reasons, prices and limits are in `docs/15-deployment.md`.

Every command that creates something is marked **CREATES**. With the values below the expected cost is 0. Creating anything else needs Juan's approval.

## Stop and ask if

- `--use-free-limit true` is rejected. Without it the database is billable ([docs](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer)).
- The F1 plan is not available in the region. Do not switch to B1 to get past it.
- Any screen asks for a credit card or to upgrade the subscription.

## 0. Look, without creating anything

```powershell
az login
az account show --output table                 # is it the right subscription?
az policy assignment list --query "[].{name:displayName, parameters:parameters}" --output json   # look for the allowed regions
az webapp list-runtimes --os linux             # look for .NET 10 and copy the exact name
```

Choose one region that is allowed by the policy **and** where Azure SQL accepts new servers: the policy is not enough. This shows `Available` or the reason of the restriction:

```powershell
$subscription = az account show --query id --output tsv
az rest --method get --url "https://management.azure.com/subscriptions/$subscription/providers/Microsoft.Sql/locations/$region/capabilities?api-version=2021-11-01" --query "{status:status, reason:reason}"
```

All the resources go there.

## 1. Names

```powershell
$region = "<allowed region>"
$group  = "fulbouy-beta"
$server = "<unique name for the SQL server>"
$app    = "<unique name for the app>"          # the address will show it
$runtime = "<exact name from list-runtimes>"   # expected: DOTNETCORE:10.0
$admin  = "<administrator name>"
```

## 2. Resources

The administrator password is asked for on screen, so it is not saved in the history of commands. Use letters, numbers and dashes: a semicolon would break the connection string of step 3.

```powershell
az group create --name $group --location $region                                                        # CREATES
$adminPassword = Read-Host "Administrator password" -MaskInput
az sql server create --name $server --resource-group $group --location $region --admin-user $admin --admin-password $adminPassword   # CREATES
az sql db create --name FulboUY --server $server --resource-group $group --edition GeneralPurpose --family Gen5 --capacity 2 --compute-model Serverless --use-free-limit true --free-limit-exhaustion-behavior AutoPause   # CREATES
az appservice plan create --name fulbouy-plan --resource-group $group --location $region --is-linux --sku F1   # CREATES
az webapp create --name $app --resource-group $group --plan fulbouy-plan --runtime $runtime --https-only true --basic-auth Disabled --min-tls-version 1.2   # CREATES
```

Check before going on: in the portal, the database says that the free offer is applied and that it pauses at the limit, and the plan says F1. The answer of `az appservice plan create` can say `U13` and `LinuxFree`; `az appservice plan show` then says `F1` and `Free`.

## 3. Database

```powershell
$myAddress = "<public IPv4 address of this machine>"
az sql server firewall-rule create --resource-group $group --server $server --name migrations --start-ip-address $myAddress --end-ip-address $myAddress

$env:ConnectionStrings__DefaultConnection = "Server=tcp:$server.database.windows.net,1433;Database=FulboUY;User Id=$admin;Password=$adminPassword;Encrypt=True;Connect Timeout=60"
$env:Jwt__Secret = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))   # only so that the tool starts
$env:ASPNETCORE_ENVIRONMENT = "Migrations"
dotnet tool restore
dotnet ef database update --project src/FulboUY.Infrastructure --startup-project src/FulboUY.API
Remove-Item Env:ConnectionStrings__DefaultConnection, Env:Jwt__Secret, Env:ASPNETCORE_ENVIRONMENT
```

In the query editor of the portal, on the `FulboUY` database, create the user of the app with a password that is not the administrator's:

```sql
CREATE USER fulbouy_app WITH PASSWORD = '<app password>';
ALTER ROLE db_datareader ADD MEMBER fulbouy_app;
ALTER ROLE db_datawriter ADD MEMBER fulbouy_app;
```

Remove the rule of this machine and let the app in:

```powershell
az sql server firewall-rule delete --resource-group $group --server $server --name migrations
az sql server firewall-rule create --resource-group $group --server $server --name azure-services --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
```

The second rule lets in connections from any Azure customer, not only from this app, so the password is what protects the database. It has to be long and random. A private network would be stricter, but it is not part of the free plan.

## 4. Settings of the app

In the portal, App Service, Environment variables. Type them there and not in a command, so they do not stay in any history:

| Name | Value |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | The one of step 3 with the user `fulbouy_app` and its password |
| `Jwt__Secret` | A new random value of 48 bytes or more. Never the local one |

Do not set `ASPNETCORE_ENVIRONMENT`: the default is production, which leaves Swagger off.

## 5. Upload

Build and test the folder as in `docs/15-deployment.md`, and then:

```powershell
$zip = "$out-$(git rev-parse --short HEAD).zip"      # keep it: it is the way back
Compress-Archive -Path "$out/*" -DestinationPath $zip
az webapp deploy --resource-group $group --name $app --src-path $zip --type zip
```

The package is ready to run, so App Service does not build anything ([docs](https://learn.microsoft.com/en-us/azure/app-service/deploy-zip)).

## 6. Check

Run the tests against the address and follow "Check on the real address" in `docs/15-deployment.md`. If the app does not start:

```powershell
az webapp log config --resource-group $group --name $app --docker-container-logging filesystem
az webapp log tail --resource-group $group --name $app
```

The tests leave users and matches. Before inviting anyone, and only while there is no real data, empty the database and register again.

## 7. Go back, or remove everything

- Go back: `az webapp deploy` with the previous zip. It does not undo migrations.
- Remove everything: `az group delete --name $group`. It deletes the database and the data of the testers for good, so it needs Juan's approval at that moment.

## Sources

Read on 2026-12-22: [SQL database](https://learn.microsoft.com/en-us/cli/azure/sql/db), [firewall](https://learn.microsoft.com/en-us/cli/azure/sql/server/firewall-rule), [web app](https://learn.microsoft.com/en-us/cli/azure/webapp), [logs](https://learn.microsoft.com/en-us/cli/azure/webapp/log), [policy](https://learn.microsoft.com/en-us/cli/azure/policy/assignment), [.NET on App Service](https://learn.microsoft.com/en-us/azure/app-service/configure-language-dotnetcore). The options of `az group create`, `az sql server create` and `az appservice plan create` were checked in the same reference. Run each command with `--help` first: the reference changes.
