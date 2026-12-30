# FulboUY - Beta plan (M6)

Status: prepared on 2026-12-22. **The beta has not started** and nobody outside the project has used the app. The app is deployed (`docs/21-azure-deployment.md`); what is missing is in the current roadmap (`docs/11-roadmap.md`).

The beta answers one question: do organizers choose to use this again for their own matches?

## Success thresholds

| Threshold (D12, D14) | How it is measured |
| --- | --- |
| 1. Three organizers other than the author each create at least 2 matches in 4 weeks | The first query below. Only matches that were really played count: creating one is free |
| 2. At least half of the participants entered their own name | The organizer says how many did, per match (question 2). The app cannot tell: one person can open the link and add everybody, which is the old list again. People who joined with an account count as their own; the second query shows how many are guests |
| 3. The organizer keeps the proposed teams in at least half of the matches | The column `MovedByHand` of the second query: 0 means the proposal was kept. The organizer confirms it (question 1), because a change made only at the pitch is not in the app |

For threshold 2, add up the participants of all the matches with an answer: own names divided by participants. A match without an answer is left out and reported as missing, not counted as a success.

TODO(Juan): the start date, and who the first organizers are.

## Stages

1. **Rehearsal.** The author and two or three friends use the deployed app for a match that is not real. The goal is to find what breaks.
2. **One real match**, organized by the author with their own group, with the usual message list kept as a backup.
3. **Pilot** (D16): two or three other organizers, following `docs/19-beta-onboarding.md`. It finds problems; it does not count for the thresholds.
4. **Beta.** Three or more other organizers, 4 weeks. The author answers questions but does not create or manage matches for them.

Move to the next stage only when the current one meets its criteria.

## Rehearsal checklist

Do the table for real phones in `docs/20-release-checklist.md` first.

Use at least one Android phone, one iPhone, and the browser that opens inside the messaging app.

Organizer:

- [ ] Registers and creates a match without help.
- [ ] Shares the link in a group, and it can be opened from there.
- [ ] Sets the level of each player.
- [ ] Balances the teams once the match is full.
- [ ] Removes a player from the full match, a replacement joins with the same link, and the teams are balanced again.
- [ ] Swaps two players, and the totals and the difference change.
- [ ] Confirms a payment, undoes it and confirms it again.
- [ ] Deactivates the link, and it stops working.

Guest:

- [ ] Opens the link without an account, understands the privacy notice, and joins with only a name.
- [ ] Sees a clear message with a repeated name, a full match and a deactivated link.
- [ ] Does not see levels or the organizer's buttons.
- [ ] Opens the link when nobody used the app for 20 minutes, and waits less than they are willing to.

Data:

- [ ] The author knows how to delete the data of a person who asks, and has tried it on test data: the commands are in `docs/22-security-privacy-review.md`, tried on a local copy on 2026-12-30.
- [ ] Testers were told what is stored: email of whoever registers, names, levels and payments. Levels are seen only by the organizer and an Admin.
- [ ] TODO(Juan): ask the regulator the open questions before inviting people outside the group: `docs/22-security-privacy-review.md`.

## A real match is successful when

All of these hold:

1. The organizer did everything without the author touching the app or the database.
2. The match filled through the link, and at least half of the participants entered their own name.
3. The teams were created in the app before the match, and played as proposed or with one change at most.
4. At the end, the payments in the app matched what the organizer really collected.
5. Nobody lost data or saw something they should not.
6. The organizer says they would use it for the next match.

If 5 fails, stop inviting people until it is fixed. If another one fails, write down why before changing anything.

## Situations the app does not solve yet

They are outside the MVP (`docs/10-product-scope.md`, section 6), and a real match can run into them. Count how often each one happens: that decides what comes next.

| Situation | What to do meanwhile |
| --- | --- |
| The match does not fill | Teams can only be created when it is full, and the number of players cannot be changed. Create another match with the right number and share the new link |
| The place, time or price changes | The match cannot be edited. Tell the group, or create another one |
| A player types the wrong name | It cannot be corrected. The organizer removes them and they join again |
| Someone forgets their password | There is no recovery. They register again with another email, or the author helps by hand |

## Inviting an organizer

The steps with each organizer and the guide for them are in `docs/19-beta-onboarding.md`.

In Spanish, ready to paste. Replace the parts in brackets:

> Hola [nombre]. Estoy probando FulboUY, una app gratis para armar partidos: compartís un link, cada uno se anota solo con su nombre, la app arma equipos parejos y llevás la cuenta de quién pagó. No cobra ni mueve plata.
>
> ¿La usarías para tus próximos dos partidos? Después de cada uno te mando cuatro preguntas cortas.
>
> Es una prueba: puede fallar, así que mantené también la lista de siempre. Guarda tu email, los nombres de los que se anotan, el nivel que les pongas y quién pagó. Los niveles los ven solo vos y yo, que administro la app. Los datos se guardan fuera de Uruguay, en Sudáfrica; el detalle está en el aviso de privacidad de la app. Si alguien quiere que borre sus datos, me avisa y los borro. Por ahora es solo para mayores de 18.
>
> Link: [dirección de la app]

## Collecting feedback

No form inside the app and no analytics tool: with a few organizers, talking gives more and adds nothing to build.

**After each match**, send this to the organizer the next day (in Spanish, ready to paste):

> ¡Gracias por usar FulboUY! Cuatro preguntas cortas:
> 1. ¿Jugaron con los equipos que armó la app, o los cambiaron? ¿Por qué?
> 2. ¿Cuántos se anotaron ellos mismos, y a cuántos anotaste vos u otra persona?
> 3. ¿Hubo algo que tuviste que resolver por fuera de la app?
> 4. ¿La usarías para el próximo partido? ¿Qué te haría no usarla?

**At the end**, a 15 minute talk with each organizer, also with those who stopped. Ask what they did the last time, not what they would like to have.

**Two players per match**, chosen by the author and not by the organizer: "¿Te costó algo anotarte? ¿Los equipos quedaron parejos?"

Write one row per match, without names or contact details, in a private file outside this public repository. `docs/templates/pilot-feedback.csv` is the empty file to copy, with some columns more than these:

| Date | Organizer (code) | Players | Entered their own name (number) | Teams kept | Result | Payments matched | Solved outside the app | Would use again |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |

A defect goes to a GitHub issue, without personal data. A request is only counted: nothing is built because one person asked.

## Measuring

Run it against the deployed database with a user that can only read. **Executed** on 2026-12-22 on a disposable database with sample rows, where it gave the expected counts.

```sql
DECLARE @start date = '2026-01-01';                                          -- first day of the beta
DECLARE @author uniqueidentifier = '00000000-0000-0000-0000-000000000000';   -- the author's user id

-- Organizers, other than the author, with 2 or more matches in the 4 weeks
SELECT OrganizerId, COUNT(*) AS Matches
FROM Matches
WHERE CreatedAt >= @start AND CreatedAt < DATEADD(week, 4, @start) AND OrganizerId <> @author
GROUP BY OrganizerId
HAVING COUNT(*) >= 2;

-- How far each match got
SELECT m.Id, m.Date, m.MaxPlayers,
       COUNT(p.Id) AS Joined,
       COUNT(p.GuestName) AS Guests,
       COUNT(CASE WHEN p.TeamNumber > 0 THEN 1 END) AS InATeam,
       COUNT(CASE WHEN p.TeamNumber <> p.ProposedTeamNumber THEN 1 END) AS MovedByHand,
       COUNT(CASE WHEN p.HasPaid = 1 THEN 1 END) AS Paid
FROM Matches m
LEFT JOIN MatchParticipants p ON p.MatchId = m.Id
WHERE m.CreatedAt >= @start AND m.OrganizerId <> @author
GROUP BY m.Id, m.Date, m.MaxPlayers
ORDER BY m.Date;
```

From the private file, once a week:

| Number | How to calculate it |
| --- | --- |
| Own names | Sum of "Entered their own name" divided by the sum of "Players", only for matches with an answer |
| Teams kept | Matches with "yes" divided by matches with an answer |
| Payments matched | Matches with "yes" divided by matches with an answer |
| Would use again | Organizers whose last answer was "yes" divided by organizers with an answer |
| Answers missing | Matches played without an answer. With more than one in four missing, the other numbers are not reliable |

## At the end of the 4 weeks

| Result | Next step |
| --- | --- |
| The three thresholds are met | Continue. Choose the next feature from the counted situations |
| Organizers repeat but change the teams | The problem is the balancing. Talk about levels before touching the algorithm |
| Organizers try once and do not repeat | Do not add features. Find out what the message list does better |
| Fewer than three organizers tried it | The beta says nothing about the product. Fix how people are invited and repeat |
