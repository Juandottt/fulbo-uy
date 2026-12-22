# FulboUY - Local configuration

Status: written on 2026-10-16 on branch `chore/remove-private-settings`. Labels: **Verified in code** (read in the source), **Executed** (run on one Windows machine on 2026-10-16), **Docs say** (stated by official documentation or repository files, not re-run), **Unknown**.

## Summary

- `src/FulboUY.API/appsettings.json` is public and holds no private values: only `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpirationHours`, logging and `AllowedHosts`.
- The connection string and the JWT secret live outside the repository: in the .NET user-secrets store for local runs, or in environment variables elsewhere.
- The API refuses to start if either is missing or unusable, and says which key is wrong without printing any value.

## Required private keys

| Key | Meaning | Rule checked at startup |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection string | Not empty |
| `Jwt:Secret` | HMAC key used to sign and validate tokens | At least 32 bytes in UTF-8, and not a revoked secret |

Why 32 bytes (Verified in code): `AuthService` signs tokens with `SecurityAlgorithms.HmacSha256` and uses the UTF-8 bytes of the secret as the key. RFC 7518 section 3.2 requires an HS256 key of at least 256 bits. The check counts bytes, not characters. If the signing algorithm changes, review the minimum in `Configuration/StartupConfigurationValidator.cs`.

## One-time local setup (user-secrets)

The project has a `UserSecretsId`, so the .NET SDK stores the values under your Windows profile (`%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json`), outside the repository (Docs say). The store is not encrypted: it is for development only.

From the repository root, in PowerShell. Nothing below prints the secret, and the values are sent through standard input, not as arguments:

```powershell
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$secret = [Convert]::ToBase64String($bytes)
$conn = "<your SQL Server connection string>"   # placeholder: use your own server and database

@{ "Jwt:Secret" = $secret; "ConnectionStrings:DefaultConnection" = $conn } |
    ConvertTo-Json |
    dotnet user-secrets set --project src/FulboUY.API
```

Microsoft documents this piped mechanism for setting several secrets (`type .\input.json | dotnet user-secrets set`). Piping from PowerShell was Executed on 2026-10-16 and stored both keys.

Do not run `dotnet user-secrets list`: it prints every value.

To create the database and apply the existing migrations:

```powershell
dotnet ef database update --project src/FulboUY.Infrastructure --startup-project src/FulboUY.API -- --environment Development
```

The environment is set explicitly so the user-secrets store is loaded. See "Observed, not yet explained" below.

Then start the API and the client as the README describes. User secrets are loaded only in the Development environment (Docs say); `dotnet run` with the `http` launch profile uses Development (Verified in code: `launchSettings.json`).

### Observed, not yet explained

- **Observed (Executed, 2026-10-16):** `dotnet ef migrations list`, run without setting any environment, finished with exit code 0 and without the startup validation error.
- **Not explained:** that result does not show which configuration provider supplied the values, nor which environment `dotnet ef` used by default. Until it is confirmed, use the explicit form above. TODO(Juan): confirm from the official EF Core tools documentation or with a controlled test.

## Other environments

Environment variables override file configuration. Use the double-underscore form: `Jwt__Secret`, `ConnectionStrings__DefaultConnection`. In Production the API reads no user-secrets store.

### Docker Compose

`docker-compose.yml` reads its values from `.env`, which Git ignores; `.env.example` lists them. Compose refuses to start without `DB_PASSWORD` and `JWT_SECRET`. A one-time `migrate` service applies the pending migrations before the API starts.

Executed on 2026-12-22 on one Windows machine with Docker Desktop, with generated credentials and a disposable volume:

- All images build, and the four services start in order.
- Through the client's address: register, log in, create a match, create its invite link and join as a guest. `/join/<token>` opens directly.
- The data survives `docker compose down` and `up`, and the migrations are not applied twice.
- The API and the migrations do not run as root. SQL Server is reachable only from the same machine.

Limits: HTTP only, and the API uses the `sa` account. That is acceptable on a development machine, not for a deployment. Whether Docker was ever run with the old published values is **Unknown**.

## The published secret: retiring is not revoking

- **Retired from the current file.** The old `appsettings.json` contained a connection string and a JWT secret. They are removed from the working tree in this change.
- **Still in the history.** The values are still in the Git history (introduced by commit `75c6b4f`, 2026-04-17) of a public repository. History is not rewritten, and a rewrite would not remove copies already fetched elsewhere. Treat the old secret as exposed.
- **Never reuse it.** Every local setup must generate a new secret. The verification runs for this change used newly generated secrets and compared them to the published one (booleans only).
- **Rejected at startup.** The API refuses to start with the published secret. `StartupConfigurationValidator` stores only its SHA-256 hash. Executed on 2026-12-22 with a missing secret, the published one and a new one: only the new one started.
- **The example value is rejected too.** Earlier versions of `.env.example` had a `JWT_SECRET` placeholder long enough to pass the length check. `JWT_SECRET` is now empty there, `docker-compose.yml` marks it as required, and the API rejects the old placeholder by hash (covered by a unit test).
- **Revocation is per environment.** Revoking means replacing the secret in every environment that ever used it. Replacing it invalidates tokens already issued, so users must sign in again.
- **Where it was used.** Only on Juan's development machine (stated by Juan on 2026-12-22). A new secret was generated in the user-secrets store of that machine on the same day.
