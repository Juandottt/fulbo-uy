# FulboUY - When something goes wrong during the pilot

One page to follow on the day. Juan is the only person on duty. `$group` and `$app` are the names of the Azure resources (`docs/18-azure-procedure.md`).

## First: how bad is it

| Level | Examples | Act within |
| --- | --- | --- |
| **1. Private data** | Someone saw data of another match or person; signs that somebody entered an account, the database or Azure | At once: step A |
| **2. Wrong or lost data** | Amounts, teams or the list are wrong; a match disappeared | The same day: step B |
| **3. It does not work** | It does not open, or nobody can join | Before the match: step C |
| **4. Annoying** | A text, a screen that looks bad | Write it down |

In every case: tell the organizer to use their usual list, and write the time and what was seen. Do not delete anything: it is the evidence.

## A. Private data

1. Stop the app: `az webapp stop --resource-group $group --name $app`.
2. Write down when it started, when it was noticed, which data and how many people.
3. If someone entered with a session or the key leaked, put a new `Jwt__Secret`: it closes every session. If it was the database, change the password of its user too. If it was Azure, change the password of the account and close its sessions.
4. Decree 64/020 says to **start containing it within 24 hours** and **tell the regulator within 72 hours of knowing it**: infourcdp@datospersonales.gub.uy, 2901 0065 option 3. Tell also the people affected if it can harm them significantly. When in doubt, ask the regulator.
5. Fix it with a test that shows the problem, deploy, check, and only then start the app: `az webapp start`.

Message for the people affected, in Spanish:

> Hola. El [fecha] descubrimos que [qué pasó] en FulboUY. Pudieron verse estos datos tuyos: [cuáles]. No se vieron [cuáles no]. Ya [qué hicimos]. [Qué conviene que hagas; por ejemplo, cambiar esa contraseña si la usás en otro lado.] Si querés que borremos tus datos o tenés dudas, respondé este mensaje. Perdón.

## B. Wrong or lost data

1. Ask the organizer for a screenshot, and compare with their list.
2. Correct it from the app if possible. Direct changes in the database only for one row, written down first, and never during a match.
3. If the last version caused it, go back (step C, 3).
4. Restoring a backup creates a **paid** database: only with Juan's decision.

## C. It does not work

1. Wait one minute: the database may be waking up.
2. Look at the reason in the portal:

| What is seen | Cause | What to do |
| --- | --- | --- |
| "This web app is stopped", or error 403 | The free processor time or traffic of the day ran out | Wait until the next day, UTC. Do not upgrade the plan |
| The page opens but nothing loads, and the database says "Paused" with the free amount at 0 | The month's allowance ran out | It returns on the first day of the next month. Do not accept charges |
| It fails since the last deploy | The new version | Go back |
| Azure shows an incident | Azure | Wait |

3. Go back: upload the previous zip (`docs/20-release-checklist.md`, section 5). About a minute.

## Afterwards

In the private file: what happened, how it was noticed, how long it lasted, what stops it from happening again. Stop inviting people after a level 1 until it is fixed.
