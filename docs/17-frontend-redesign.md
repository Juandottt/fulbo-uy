# FulboUY - Frontend redesign plan

Status: **done on 2026-12-22** on `feat/frontend-redesign`, with direction D, chosen by Juan the same day (D16). Not checked on a real phone.

## Problem to solve first

On a phone, a match with 10 players is about 2,850 pixels tall, because every player appears three times: in the list, in the teams and in the payments. The redesign shows each player once, with level, team and payment together. Everything else is secondary to that.

## Directions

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

The proposal was checked at 360 pixels wide with 10, 11 and 22 players: nothing scrolls sideways, every control is at least 44 pixels high, and swapping works with the keyboard. With 10 players the proposal is about 1,550 pixels tall; the old screen was about 2,850.

One thing D shows is not in the API: "go back to the proposed teams". The screen can do it by balancing again, which gives the same teams while players and levels are the same.

## What must not change

- The API: no path, field or status code. The client keeps using `client/src/api/` as it is.
- Every rule stays in the API. The client only decides what to show.
- Levels are private. Players never see them, and **a shared image must not contain them**; the examples show them because they are the organizer's view.
- The addresses `/join/<token>` and `/matches/<id>`: people already have them in their chats.
- The end-to-end tests. A label may change together with its test; no step or check is removed.

## Manual swaps

Done in the API before the redesign (D15 in `docs/10-product-scope.md`), which only changed how they look.

## Result

All the screens changed, in one branch instead of the five PRs planned, because they share the same colors, type and fields.

| Criterion | Result |
| --- | --- |
| .NET and end-to-end tests, lint | 177 and 12 passed, lint clean. No step was removed; some texts and the place where the payments are read changed with the screen |
| 360 pixels wide, and 320 with 22 players | Nothing scrolls sideways and every control is at least 44 pixels high. Checked by the tests on every screen |
| Accessibility | No finding of axe for WCAG A and AA on the phone screens, contrast included. An automatic check finds only part of the problems: no one has used it with a screen reader |
| Keyboard | Swapping works, and the focus follows a player who changes team, pays or is removed |
| Reduced motion | The animation is skipped. Read in the code, not tested |
| Match screen at most 60% as tall as before | **Not met:** about 1,900 pixels, 66%, with 10 players, two of them with very long names. A test keeps it below 1,900 |

Also new:

- "Compartir equipos" makes a picture in the browser and opens the phone's share menu, or downloads it. It has no levels, and names are in alphabetical order because the order of the API could hint at them. The share menu itself was only simulated.
- While the match is open, the large amount is the one with all the spots taken: today's share would be too high to ask for.
- To go back to the proposed teams there is no extra button: the text on the pitch says to balance again.
- The font, IBM Plex Sans Condensed, is served by the app. No page asks another site for anything.
