# FulboUY - Frontend redesign plan

Status: prepared on 2026-12-22. **No screen has changed.** It starts when Juan picks a direction.

## Problem to solve first

On a phone, a match with 10 players is about 2,850 pixels tall, because every player appears three times: in the list, in the teams and in the payments. The redesign shows each player once, with level, team and payment together. Everything else is secondary to that.

## Directions: TODO(Juan) choose

They work in a browser without a server. A, B and C are in `docs/design/visual-directions.html`; D is in `docs/design/hybrid-proposal-d.html`.

| Direction | Good for | Cost |
| --- | --- | --- |
| A. Pizarra (tactics board) | Moving players, the most fun to show | Suggests positions, tight with 22 players |
| B. Planilla (match sheet) | The organizer's real work: level, team and payment in one row | The least striking |
| C. Camisetas (shirts) | Understanding the teams at a glance | Payments need another view |
| **D. Hybrid of A and B** | Money first, then the teams on a pitch, then players and payments | Each player appears twice instead of once |

D follows what Juan asked for on 2026-12-22:

- The amount each player transfers is the largest thing on the screen, with the total, what was collected and what is missing.
- The pitch only groups people. Names are in alphabetical order and flow like text, so no place means a position, a formation or a goalkeeper.
- Each half shows its total level, and the difference is on the halfway line. A tap on one player of each team swaps them, and one button goes back to the proposed teams.
- Players who still owe come first. Removing is behind its own button, so nobody is removed by accident.
- Players see the teams, the amount and who paid, but never the levels.

Checked at 360 pixels wide with 10, 11 and 22 players: nothing scrolls sideways, every control is at least 44 pixels high, and swapping works with the keyboard. With 10 players the screen is about 1,550 pixels tall; today it is about 2,850.

One thing D shows is not in the API: "go back to the proposed teams". The screen can do it by balancing again, which gives the same teams while players and levels are the same.

## What must not change

- The API: no path, field or status code. The client keeps using `client/src/api/` as it is.
- Every rule stays in the API. The client only decides what to show.
- Levels are private. Players never see them, and **a shared image must not contain them**; the examples show them because they are the organizer's view.
- The addresses `/join/<token>` and `/matches/<id>`: people already have them in their chats.
- The end-to-end tests. A label may change together with its test; no step or check is removed.

## Manual swaps

Done in the API and in the current screen (D15 in `docs/10-product-scope.md`). The redesign only changes how they look.

## Steps, each one a separate PR

1. Page language (`es`), title, colors and type as tokens; shared button, field and row. No screen changes its behavior.
2. Match screen, the one with the problem above. It is one file of 434 lines: split it by section while changing it.
3. Join screen: the first thing a new player sees.
4. Match list, create match, profile, login and register.
5. Animated balancing, and sharing the teams as an image made in the browser, without levels.

## Each step is done when

- The .NET and end-to-end tests pass, and lint is clean.
- It works at 360 pixels wide, with the keyboard alone, and with reduced motion.
- Text contrast is at least 4.5 to 1, and controls are at least 44 pixels high.
- Phone and desktop screenshots were looked at, with long names, an empty match and a full one.
- The match screen with 10 players is at most 60% as tall as today.

It can be done before or after the beta. After is safer: the beta says which parts people struggle with. Step 1 and 2 before it are reasonable if the rehearsal shows that the long screen gets in the way.
