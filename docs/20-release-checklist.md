# FulboUY - Release checklist, pilot version

Status: prepared on 2026-12-22 and **deployed the same day** (`docs/21-azure-deployment.md`). Real phones and the pilot are pending. The scope is frozen (D17): until the pilot ends, only fixes for something that stops or misleads a user go in.

## 1. The code

Checked on 2026-12-22 on the code of PR #11:

- [x] 177 .NET tests, lint, no known vulnerable packages, no pending model changes.
- [x] 12 end-to-end tests in Chrome and the same 12 in WebKit, the engine of Safari. WebKit ran on Windows: it is close to an iPhone, not the same.
- [x] The zip that would be uploaded, in the Linux .NET 10 image with 1 CPU and 1 GB, with a database user that only reads and writes data: 11 of 11 tests, first answer in 1.4 seconds. The twelfth writes directly to the database and is left out.
- [x] Rollback to the previous version on the same database: see section 5.
- [x] CI is green on the commit of `main` that is deployed: `8088118`.

Repeated on 2026-12-30 on the same code: 177 .NET tests, 12 end-to-end tests in Chrome, lint, no known vulnerable packages, no pending model changes. WebKit and the containers were not repeated.

## 2. Real phones

One Android and one iPhone, on the deployed address: it has HTTPS, and it also tests the link inside the messaging app. Allow about 30 minutes per phone.

1. Open the app and wait until it answers: the first time takes about a minute.
2. Use invented names and a match called "PRUEBA". The tests stay in the real database, so write down the email of each test account: they are deleted afterwards.
3. For ten players, open the link on another device and add the guests from there.
4. Write "ok", or what happened with a screenshot. Also the model, the version of the system and the browser.

### Without Azure

Only if the deployed address cannot be used. Run the published folder of `docs/15-deployment.md` on Juan's machine, with its own database:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=FulboUY_Phone;Trusted_Connection=True;TrustServerCertificate=True"
$env:Jwt__Secret = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:ASPNETCORE_ENVIRONMENT = "PhoneTest"
$env:ASPNETCORE_URLS = "http://localhost:5189"
dotnet ef database update --project src/FulboUY.Infrastructure --startup-project src/FulboUY.API
Set-Location $out        # the published folder
dotnet FulboUY.API.dll
```

These commands were run on 2026-12-22; the two ways to reach them from a phone were not. Copying the link and sharing the picture only work on HTTPS or `localhost`, so opening the machine's Wi-Fi address is not enough:

- **Android and iPhone:** with Tailscale on the machine and on the phone, run `tailscale serve 5189` and open the address it shows. Only devices of the same Tailscale network can enter. It asks to enable HTTPS certificates, which makes the name of the machine public ([docs](https://tailscale.com/kb/1312/serve)).
- **Android only:** USB cable, `chrome://inspect/#devices`, port forwarding from 5189 to `localhost:5189`, and open `http://localhost:5189` on the phone ([docs](https://developer.chrome.com/docs/devtools/remote-debugging/local-server)).

### On each phone

| Check | Android | iPhone |
| --- | --- | --- |
| Model, system and browser | | |
| The first visit after 20 minutes without use: seconds until the matches appear | | |
| Register, and create a match with the phone's date picker | | |
| "Copiar link" copies, and it can be pasted in the group chat | | |
| The link opens inside the messaging app, and a guest joins from there without an account | | |
| Copying the link and sharing the picture also work inside the messaging app, or it is clear how to open the browser | | |
| Set ten levels, balance, and swap two players | | |
| "Compartir equipos" opens the share menu, and the picture arrives in the chat | | |
| Confirm and undo a payment | | |
| Remove a player | | |
| The keyboard does not cover the field, and nothing zooms by itself | | |
| It can be read outdoors, in the sun | | |

## 3. Deploy: done on 2026-12-22

- [x] Juan confirms the subscription, the region, and that the cost is 0.
- [x] Follow `docs/18-azure-procedure.md` in order.
- [x] Keep the zip, named with its commit, outside the repository.
- [ ] Follow "Check on the real address" in `docs/15-deployment.md`. Only the part with a real phone is missing.
- [x] Remove the data of the tests, before there is real data.
- [ ] Juan registers, and his account is set as Admin directly in the database.

## 4. Go or no-go for the pilot

Go only if everything is true:

- [ ] Sections 1 to 3 are complete.
- [ ] The release of section 7 is deployed, and the open questions of `docs/22-security-privacy-review.md` are answered.
- [ ] Everything in `docs/27-owner-checklist.md`, sections 1 and 2, is done.
- [ ] No open problem loses data, shows levels to a player, or shows a wrong amount.
- [ ] The rehearsal and one real match of the author's group went well (`docs/16-beta-plan.md`).
- [ ] The checklist of `docs/19-beta-onboarding.md` is complete.
- [ ] The author can be reached on the day of each match.

## 5. Rollback

**When:** the app does not start, people cannot join, amounts or teams are wrong, or private data is visible.

1. Tell the organizers to use their usual list. It costs nothing and gives time.
2. If private data is visible, stop the app first: `az webapp stop --resource-group $group --name $app`.
3. Upload the previous zip: `az webapp deploy --resource-group $group --name $app --src-path <previous zip> --type zip`.
4. Run the "Check on the real address" steps by hand. Do not run the automatic tests: they leave data.

The previous zip is `57b7dc1`, the version before the redesign: it uses the same database.

Practised on Azure on 2026-12-22, in both directions: about a minute each. Before that, in Linux containers: with the database already used by the new version, the files of `57b7dc1` answered in 1.6 seconds and passed 9 of 9 of their own tests.

**Database:** do not undo migrations. The two versions above share the same one, and undoing the migrations deletes what they added. If data was damaged, restore to a moment before the damage, within the last 7 days, **into a new database, which is paid** because the free offer does not accept restores; check it, and then change the connection string. What was written after that moment is lost, so Juan decides. This was not rehearsed.

## 6. Known limitations

For the organizers, before they start:

- The first visit after a while can take about a minute.
- A forgotten password cannot be recovered, and the session ends after 24 hours.
- A match cannot be edited or deleted after it is created.
- A player who paid cannot be removed until the payment is undone.
- Teams can only be balanced when the match is full and everyone has a level.
- The app does not move money and sends no notices.

For the author:

- There is no alert when the app fails. Until section 7 is deployed, there is no limit on login or join attempts either.
- The free plan has no support or guaranteed availability, and stops at its daily or monthly limits.
- The firewall of the database lets in any Azure service; the password protects it.
- No one has used the app with a screen reader.
- With 10 players, two with very long names, the match screen is about 1,900 pixels tall.

## 7. Next release: privacy notice, limits and hardening. Prepared, not deployed

Needs Juan's approval. Cost: 0 USD, no new resource. The app keeps working during the migration.

**Checked locally on 2026-12-30:**

- [x] 208 .NET tests. 21 end-to-end tests on the package itself, with the real limits.
- [x] The security fixes of `docs/24-security-audit.md`, each one with its test. They add no migration.
- [x] Two builds of the same commit are identical.
- [x] The migration `AddPrivacyAcceptance` on a database with data: it only adds four optional columns, and the old account and guest kept working.
- [x] Rollback without touching the database: version `8088118` works on the new schema.
- [x] A visitor who writes false addresses in the header does not avoid the limit.

**Before:**

- [x] Juan confirmed the date of 2027-04-25 and that the pilot is only for people aged 18 or older (2026-12-30).
- [ ] **The notice is final. Do not deploy before.** Missing: which address it shows, which is not Juan's home (`docs/23-urcdp-inquiry.md`), and Juan's approval of the whole text.
- [ ] If the text changes: a new version in both files, and the package is built again.
- [ ] CI is green on the commit of `main` that is deployed. Use the package of that commit: the one CI keeps, or one built with `scripts/build-release.ps1`.

**Deploy:**

1. Temporary firewall rule for Juan's machine and `dotnet ef database update`, as in `docs/18-azure-procedure.md`, section 3. Then remove the rule.
2. Upload the zip, as in section 5 of the same document. The zip of `8088118` stays as the way back.
3. Run the end-to-end tests once against the address, and delete only the accounts ending in `@example.com` and their matches.
4. Look for accounts without a stored acceptance (`docs/22-security-privacy-review.md`).
5. Turn off a cookie of Azure that the app does not need: `az webapp update --resource-group $group --name $app --client-affinity-enabled false`.

**Only Azure can show this:**

- [ ] The page answers with `Strict-Transport-Security` and `Content-Security-Policy`, compressed.
- [ ] The first visit after a long pause shows "La app se está despertando" and then works.
- [ ] 41 wrong logins in a row: the last one answers 429, also with a false `X-Forwarded-For`.
- [ ] At that moment, a phone **on mobile data** can still log in. If it cannot, the app is counting everybody as one address: go back to the previous zip.
