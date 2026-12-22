# FulboUY - Beta plan (M6)

Status: prepared on 2026-12-22. **The beta has not started** and nobody outside the project has used the app. It needs a deploy first (`docs/15-deployment.md`).

The beta answers one question: do organizers choose to use this again for their own matches?

## Decisions needed before starting: TODO(Juan)

D12 marked its thresholds as provisional. Checking them against what the app stores gave this:

| D12 threshold | Can it be measured? | Proposal |
| --- | --- | --- |
| 1. Three organizers other than the author create at least 2 matches each in 4 weeks | Yes, with the first query below | Keep, but count only matches that were played. Creating one is free |
| 2. At least half of the joined players come through the link | **It cannot fail.** The link is the only way in for everyone except the organizer and an Admin, so the answer is always close to 100% | Replace with: at least half of the players typed their own name. One person can open the link and add everybody, which is the old list again. Ask the organizer |
| 3. The organizer keeps the proposed teams in at least half of the matches | Not stored. The app does not know who played with whom | Keep, and ask the organizer after each match |

Also to decide: the start date, and who the first organizers are.

## Stages

1. **Rehearsal.** The author and two or three friends use the deployed app for a match that is not real. The goal is to find what breaks.
2. **One real match**, organized by the author with their own group, with the usual message list kept as a backup.
3. **Beta.** Three or more other organizers, 4 weeks. The author answers questions but does not create or manage matches for them.

Move to the next stage only when the current one meets its criteria.

## Rehearsal checklist

Use at least one Android phone, one iPhone, and the browser that opens inside the messaging app.

Organizer:

- [ ] Registers and creates a match without help.
- [ ] Shares the link in a group, and it can be opened from there.
- [ ] Sets the level of each player.
- [ ] Balances the teams once the match is full.
- [ ] Confirms a payment, undoes it and confirms it again.
- [ ] Deactivates the link, and it stops working.

Guest:

- [ ] Opens the link without an account and joins with only a name.
- [ ] Sees a clear message with a repeated name, a full match and a deactivated link.
- [ ] Does not see levels or the organizer's buttons.
- [ ] Opens the link when nobody used the app for 20 minutes, and waits less than they are willing to.

Data:

- [ ] The author knows how to delete the data of a person who asks, and has tried it on test data.
- [ ] Testers were told what is stored: email of whoever registers, names, levels and payments. Levels are seen only by the organizer and an Admin.
- [ ] TODO(Juan): check what Uruguayan personal data rules ask for before inviting people outside the group. Not researched here.

## A real match is successful when

All of these hold:

1. The organizer did everything without the author touching the app or the database.
2. The match filled through the link, and at least half of the players typed their own name.
3. The teams were created in the app before the match, and played as proposed or with one change at most.
4. At the end, the payments in the app matched what the organizer really collected.
5. Nobody lost data or saw something they should not.
6. The organizer says they would use it for the next match.

If 5 fails, stop inviting people until it is fixed. If another one fails, write down why before changing anything.

## Situations the app does not solve yet

They are outside the MVP (`docs/10-product-scope.md`, section 6), and a real match can run into them. Count how often each one happens: that decides what comes next.

| Situation | What to do meanwhile |
| --- | --- |
| Someone who joined cannot come | They cannot be removed. If somebody replaces them, the organizer adjusts the level and balances again; the old name stays |
| The match does not fill | Teams can only be created when it is full, and the number of players cannot be changed. Create another match with the right number and share the new link |
| The place, time or price changes | The match cannot be edited. Tell the group, or create another one |
| A player types the wrong name | It cannot be corrected |
| Someone forgets their password | There is no recovery. They register again with another email, or the author helps by hand |

## Collecting feedback

No form inside the app and no analytics tool: with a few organizers, talking gives more and adds nothing to build.

**After each match**, send this to the organizer the next day (in Spanish, ready to paste):

> ¡Gracias por usar FulboUY! Cuatro preguntas cortas:
> 1. ¿Jugaron con los equipos que armó la app, o los cambiaron? ¿Por qué?
> 2. ¿Cada uno se anotó solo, o anotaste vos (u otro) a varios?
> 3. ¿Hubo algo que tuviste que resolver por fuera de la app?
> 4. ¿La usarías para el próximo partido? ¿Qué te haría no usarla?

**At the end**, a 15 minute talk with each organizer, also with those who stopped. Ask what they did the last time, not what they would like to have.

**Two players per match**, chosen by the author and not by the organizer: "¿Te costó algo anotarte? ¿Los equipos quedaron parejos?"

Write one row per match, without names or contact details, in a private file outside this public repository:

| Date | Organizer (code) | Players | Typed their own name | Teams kept | Result | Payments matched | Solved outside the app | Would use again |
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
       COUNT(CASE WHEN p.HasPaid = 1 THEN 1 END) AS Paid
FROM Matches m
LEFT JOIN MatchParticipants p ON p.MatchId = m.Id
WHERE m.CreatedAt >= @start AND m.OrganizerId <> @author
GROUP BY m.Id, m.Date, m.MaxPlayers
ORDER BY m.Date;
```

## At the end of the 4 weeks

| Result | Next step |
| --- | --- |
| The three thresholds are met | Continue. Choose the next feature from the counted situations |
| Organizers repeat but change the teams | The problem is the balancing. Talk about levels before touching the algorithm |
| Organizers try once and do not repeat | Do not add features. Find out what the message list does better |
| Fewer than three organizers tried it | The beta says nothing about the product. Fix how people are invited and repeat |
