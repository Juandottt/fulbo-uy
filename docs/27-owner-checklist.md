# FulboUY - What only Juan can do

Status: 2026-12-30. The one list of decisions and personal steps. Everything technical that could be done without them is done.

## 1. Before the deploy

- [ ] **Send the inquiry** to the regulator (`docs/23-urcdp-inquiry.md`), after checking that its facts are true. It is the step that takes longest, so it goes first.
- [ ] **Choose the address of the notice.** Not the home. Recommended: ask if the email is enough; if not, a professional's office with written permission.
- [ ] **Read and approve the notice** (`/privacidad`), including the name, the email and the dates.
- [ ] **Approve the deploy.**

## 2. Before inviting anyone outside the group

- [ ] The regulator's answer about South Africa. **If consent is not enough, do not invite: decide between an authorization and moving.**
- [ ] Register the database, once it is known which address is published. Earliest possible deadline: 2027-03-22.
- [ ] Review and sign the impact assessment (`docs/25-privacy-dossier.md`, section 5).
- [ ] Register in the app, so the account can be made Admin.
- [ ] Test on a real Android and a real iPhone (`docs/20-release-checklist.md`, section 2).
- [ ] Rehearsal, and one real match of Juan's own group (`docs/16-beta-plan.md`).
- [ ] Choose 2 or 3 organizers, with dates.
- [ ] Copy `docs/templates/pilot-feedback.csv` to a private place. Never fill it in inside this public repository.

## 3. Small decisions, recommended

- [ ] Take the link to the app out of the portfolio during the pilot: anyone can use up the free limits.
- [ ] GitHub, Settings: require a pull request and the three CI checks on `main`, and turn on Dependabot alerts. Free.
- [ ] Two-step sign-in on the Microsoft and GitHub accounts, if it is not on: they control everything.

## 4. Dates

| Date | What |
| --- | --- |
| 2027-03-22 | 90 days since the first deploy: registration, if they count from there |
| 2027-04-02 | Tell the organizers that the data will be deleted |
| 2027-04-16 | Delete everything (`docs/22-security-privacy-review.md`) |
| 2027-04-25 | Last day promised in the notice, and end of the Azure subscription |
