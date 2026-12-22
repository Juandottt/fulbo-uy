# FulboUY - Frontend redesign plan

Status: prepared on 2026-12-22. **No screen has changed.** It starts when Juan picks a direction.

## Problem to solve first

On a phone, a match with 10 players is about 2,850 pixels tall, because every player appears three times: in the list, in the teams and in the payments. The redesign shows each player once, with level, team and payment together. Everything else is secondary to that.

## Directions: TODO(Juan) pick one

Open `docs/design/visual-directions.html` in a browser. It works without a server.

| Direction | Good for | Cost |
| --- | --- | --- |
| A. Pizarra (tactics board) | Moving players, the most fun to show | Tight with 22 players; payments need another view |
| B. Planilla (match sheet) | The organizer's real work: level, team and payment in one row | The least striking |
| C. Camisetas (shirts) | Understanding the teams at a glance, sharing them | Payments need another view |

Recommendation: B as the screen for the organizer, with the teams drawn as in A when they are ready. The beta depends on the organizer finishing the job quickly.

## What must not change

- The API: no path, field or status code. The client keeps using `client/src/api/` as it is.
- Every rule stays in the API. The client only decides what to show.
- Levels are private. Players never see them, and **a shared image must not contain them**; the examples show them because they are the organizer's view.
- The addresses `/join/<token>` and `/matches/<id>`: people already have them in their chats.
- The nine end-to-end tests. A label may change together with its test; no step or check is removed.

## Decision needed: TODO(Juan)

Moving players between teams by hand was in the original idea, but the API cannot save it: it only stores the teams it calculates. Options:

1. Keep it as a preview that is lost on reload. Confusing, not recommended.
2. Add one endpoint that saves the teams chosen by the organizer. It adds to the API without changing it, and it would let the app measure threshold 3 of the beta by itself. Recommended, but it is new scope.
3. Leave it out until the beta shows that organizers change the teams.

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
- The match screen with 10 players is less than half as tall as today.

It can be done before or after the beta. After is safer: the beta says which parts people struggle with. Step 1 and 2 before it are reasonable if the rehearsal shows that the long screen gets in the way.
