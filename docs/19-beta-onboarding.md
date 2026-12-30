# FulboUY - Onboarding for 2 or 3 organizers

Status: prepared on 2026-12-22. Nobody has been invited as of 2026-12-30. The app is deployed; the rehearsal of `docs/16-beta-plan.md` and the list at the end come first.

## How many organizers

Two or three, as a **pilot** before the formal beta (D16). It looks for problems and does not decide anything about the product: threshold 1 asks for three organizers with 2 matches each, so two cannot meet it and with three nobody can drop out. Their matches do not count for the thresholds. The formal beta needs four invited, to end up with three.

## Who to choose

- They already organize a match about once a week, and have two planned in the next 4 weeks.
- They are not all from the author's group: at least one from another one.
- They will say what is wrong, not only be polite.
- At least one uses Android and one uses iPhone.

## Steps for each organizer

| When | What the author does | Done when |
| --- | --- | --- |
| Day 0 | Sends the invitation of `docs/16-beta-plan.md` | They said yes and gave the date of their next match |
| Day 1 | 15 minutes, in person or by call, sharing the screen. The organizer does everything on their own phone; the author only watches and writes down where they stop | They created a test match and joined it from the link |
| Before the match | Sends the guide below. Is available, but does not touch their match | The match is full and has teams |
| The day after | Sends the four questions | The row of the match is written down |
| After the second match | The 15 minute talk | It is known whether they would go on, and why |

During the first call, do not explain the app before they try. Note:

- Minutes from opening the address to having the link copied. Goal: under 5.
- Every time they asked what to do.
- What they expected to find and did not.

## Guide for the organizer (in Spanish, ready to paste)

> **Tu partido en FulboUY**
>
> 1. Entrá a [dirección de la app] y registrate con tu email. Anotá la contraseña: por ahora no se puede recuperar.
> 2. Si vos también jugás, entrá a "Mi Perfil" y creá tu perfil.
> 3. Tocá "+ Nuevo partido" y poné lugar, fecha, precio de la cancha y cantidad de jugadores. Revisalo bien: después no se puede cambiar.
> 4. Si jugás, tocá "Unirme al partido".
> 5. Tocá "Crear link de invitación", copialo y mandalo al grupo. Pedí que cada uno se anote con su nombre: tiene que aceptar el aviso de privacidad. Es solo para mayores de 18.
> 6. A medida que se anotan, ponele a cada uno un nivel del 1 al 10, contando el estado físico. Los jugadores no lo ven.
> 7. Cuando se llena, tocá "Balancear equipos". Si querés cambiar algo, tocá un jugador de cada equipo. Con "Compartir equipos" mandás la imagen al grupo.
> 8. Si alguien se baja, tocá "Quitar a alguien" y después "Quitar" al lado de su nombre. Su lugar queda libre, el mismo link sirve para el reemplazo y después hay que balancear de nuevo.
> 9. Cuando te pagan, tocá "Confirmar pago". Si te equivocaste, "Deshacer". La app no mueve plata: solo lleva la cuenta.
>
> Dos cosas a saber: si hace rato que nadie la usa, la primera vez puede tardar cerca de un minuto en abrir. Y como es una prueba, mantené también la lista de siempre.
>
> Si algo falla, mandame una captura y qué estabas haciendo.

## When something goes wrong

For failures and private data, follow `docs/26-incident-response.md`.

| Problem | Answer |
| --- | --- |
| The app does not open before a match | They use the usual list. The author looks at the logs afterwards |
| They forgot the password | They register again with another email. Their matches stay in the old account, but the Admin still manages them |
| Someone wants their data deleted | A guest who has not paid and whose match has not started: "Quitar". Any other case: the author does it in the database within 5 working days, with the commands of `docs/22-security-privacy-review.md`, and confirms it |
| Someone sees something they should not | Stop the beta: turn off the app, fix it, and tell the people affected. Tell the regulator within 72 hours (`docs/22-security-privacy-review.md`) |
| "Hubo demasiados intentos" | Wait the time it says. If it happens to a real group, write down how many people were on the same Wi-Fi: the limit can be raised without a deploy |

## Ready to invite the first one

- [ ] The rehearsal is done, on a real Android and a real iPhone.
- [x] The tests against the address passed and their data was removed (2026-12-22).
- [ ] The author's account is Admin.
- [ ] The privacy notice and the limits are deployed, and the open questions of `docs/22-security-privacy-review.md` are answered.
- [ ] The author opened the app a minute before each call or link, so that nobody waits for the database.
- [ ] The guide matches the texts on screen (reviewed on 2026-12-22, after the redesign).
- [ ] The private file for the results exists, outside this repository.
- [ ] There is a date for each organizer's first match.
