# FulboUY - Privacy dossier

Status: **draft** of 2026-12-30, for Juan and, if possible, a lawyer. It is not legal advice and **does not state that FulboUY complies with the law**. Nothing was sent to the regulator.

- Requirements read, with their sources, and how to delete data: `docs/22-security-privacy-review.md`.
- The controller's address, the inquiry and what each answer changes: `docs/23-urcdp-inquiry.md`.
- What only Juan can do: `docs/27-owner-checklist.md`.

## 1. Privacy notice

The draft is the page `/privacidad` (`client/src/pages/PrivacyPage.jsx`), version 2026-12-30. It covers the points of article 13 and of Resolution 70/023 **except the address of the controller**. Juan has not approved the text yet. When it changes, the version changes in `client/src/privacy.js` and `PrivacyNotice.cs`.

## 2. Data inventory

Read in the code. Purpose of all of it: organizing matches. Basis: consent.

| Data | About | Who sees it | Where |
| --- | --- | --- | --- |
| Email | Who has an account | The person and the Admin | `Users` |
| Password | Who has an account | Nobody: a BCrypt hash | `Users` |
| Role and date of registration | Who has an account | Admin | `Users` |
| Name and four self-ratings, 1 to 10 | Who creates a profile | The ratings, only the person. The name, also their matches | `PlayerProfiles` |
| Name | Guest | The organizer and the players with an account of that match | `MatchParticipants` |
| Team, and whether they paid | Every player | The same | `MatchParticipants` |
| Level, 1 to 10 | Every player | The organizer and the Admin | `MatchParticipants` |
| Version and date of the acceptance | Accounts and guests | Admin | `Users`, `MatchParticipants` |
| Place, date, cost and organizer of the match | Organizer | Its participants. Place and date, whoever has the link | `Matches` |
| Internet address | Every visitor | Nobody. In memory, one day at most, for the limits | Not stored |
| Session, email and role | Who has an account | That browser | `localStorage`, until "Salir" |

"Admin" is Juan. No sensitive data is asked for, but free text could contain it. Outside the app: emails asking for something, and the pilot's private file.

**Automatic evaluation:** the app splits the teams with the levels the organizer sets. The organizer can change the result, and it has no other effect.

## 3. Retention

| Data | Until |
| --- | --- |
| Everything in the database | The person asks, or **2027-04-25** at the latest. Planned: 2027-04-16 |
| Backups | 7 days after the deletion. They go at once if the server is deleted |
| Internet addresses | One day at most, or until the app sleeps |
| Emails and notes about requests | 2027-04-25 |

## 4. International transfer

| Question | Answer | State |
| --- | --- | --- |
| Where | Azure SQL and App Service, South Africa North (Johannesburg) | Read in Azure |
| Backups | In the same region: the setting is local redundancy, which [keeps the copies in one place of the region](https://learn.microsoft.com/en-us/azure/azure-sql/database/automated-backups-overview) | Read in Azure |
| Can Microsoft move it | "Microsoft may copy customer data between regions within a given Geo" and not outside it without authorization ([data residency](https://azure.microsoft.com/en-us/explore/global-infrastructure/data-residency/)) | Read |
| Role of Microsoft | Processor, following the customer's instructions; it reports a security incident "promptly and without undue delay" ([Data Protection Addendum](https://www.microsoft.com/licensing/docs/view/Microsoft-Products-and-Services-Data-Protection-Addendum-DPA), November 2026) | Read. **Not confirmed** that it covers Azure for Students |
| Is South Africa adequate | It is not in the lists of the regulator that were read | Read |
| Basis for the transfer | Express consent, article 23 | **Not confirmed as enough**: question 3 of the inquiry |
| Why there | The nearer regions refused a new free server on 2026-12-22 (`docs/21-azure-deployment.md`) | Tested |

**Conclusion of this draft:** do not bring in data of people outside Juan's group before the regulator answers question 3.

## 5. Impact assessment, draft

It follows the minimum content of [Decree 64/020, article 7](https://www.impo.com.uy/bases/decretos/64-2020). The regulator also has a [longer guide](https://www.gub.uy/agencia-gobierno-electronico-sociedad-informacion-conocimiento/comunicacion/publicaciones/guia-evaluacion-impacto-proteccion-datos/capitulo-2-metodologia-para-0), made with Argentina's authority: only its section on applicable rules was read.

**Why it is needed:** the data goes to a country without recognized adequate protection (article 6, letter f).

**a. The processing.** A web app for 2 or 3 organizers and their groups, up to about 100 adults, for less than four months. It stores the data of section 2 to fill a match, make even teams and track who paid. Controller: Juan Constantin. Processor: Microsoft.

**b. Compliance.** Data is limited to what the match needs: a guest gives only a name. Consent is express and recorded. Rights are answered in 5 working days, by hand. Retention has a fixed end. Pending: address, registration, basis of the transfer.

**c. Risks for people.**

| Risk | Likelihood | Harm | What reduces it | What is left |
| --- | --- | --- | --- | --- |
| Someone outside the match sees names, teams or payments | Low | Low | Permission checks with tests | Low |
| A player learns the level the organizer gave them | Low | Medium: embarrassment | The level is only sent to who manages the match | Low |
| The link of the invitation reaches other people | High | Low: place and date of the match | It ends with the match and can be deactivated | Low |
| The database is stolen or opened | Low | Medium: emails, names, places and dates | Encryption at rest, TLS, a limited user, hashed passwords | Low to medium: the firewall lets in any Azure customer |
| Guessed or reused password | Medium | Medium | Limits on attempts | Medium: no second factor or recovery |
| Another person signs someone up without asking | Medium | Low | The box asks them to declare it | Medium: it depends on their word |
| A minor joins | Medium | Medium | Notice and declaration of being 18 | Medium: age is not checked |
| The authorities or rules of another country reach the data | Low | Low: no sensitive data | Little data, short time | Not evaluated by a lawyer |
| A request to delete is not answered in time | Medium: one person does it | Low | Tested commands | Low |

**d. Security measures.** `docs/24-security-audit.md` and, for incidents, `docs/26-incident-response.md`.

**Result (proposal, Juan decides):** the risk that is left is low to medium, with little and ordinary data. Whether it is the "potential and significant" risk that makes sending the assessment mandatory is question 8 of the inquiry.

Assessed by: ____________ Date: ____________

## 6. Registration checklist

[Online and free](https://www.gub.uy/tramites/inscripcion-bases-datos-personales). **Do not start until it is known which address is published.** Juan does it and signs it.

- [ ] A gub.uy user with verified identity.
- [ ] Chosen address and email (`docs/23-urcdp-inquiry.md`).
- [ ] Name of the database: FulboUY.
- [ ] Controller: Juan Constantin, individual.
- [ ] Kinds of data and purpose: section 2.
- [ ] How it is collected: a web form, from the person or, for some guests, from whoever signs them up.
- [ ] Where it is, and the processor: section 4.
- [ ] International transfer: country, importer and basis.
- [ ] Retention: section 3.
- [ ] Security measures: `docs/24-security-audit.md`.
- [ ] How people use their rights: by email, 5 working days.
- [ ] Afterwards: put the number and date of the resolution where users see it (Decree 414/009, art. 19), and report changes every quarter (art. 20).

The exact fields of the form were not seen: they need a login.

If the 90 days count from the first deploy, they end on **2027-03-22**. Which date counts is question 6.
