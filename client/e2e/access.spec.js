import { test, expect } from '@playwright/test'
import { acceptPrivacy, createMatchByApi, login, registerByApi } from './helpers.js'

async function invitation(request, location) {
  const organizer = await registerByApi(request, 'organizer')
  const match = await createMatchByApi(request, organizer, location)
  const { token } = await (await request.post(`/api/matches/${match.id}/invite-link`, { headers: organizer.headers })).json()
  return { organizer, match, token }
}

/** Presses Tab until the control has the focus, as someone without a mouse does. */
async function tabTo(page, control) {
  for (let i = 0; i < 25; i++) {
    if (await control.evaluate((element) => element === document.activeElement)) return
    await page.keyboard.press('Tab')
  }
  throw new Error('The keyboard does not reach the control.')
}

test('a guest reads the invitation and joins using only the keyboard', async ({ page, request }) => {
  const { token } = await invitation(request, 'Cancha con teclado')
  await page.goto(`/join/${token}`)

  await tabTo(page, page.getByLabel('Tu nombre'))
  await page.keyboard.type('Ana')
  const checkbox = page.getByRole('checkbox', { name: /acept/ })
  await tabTo(page, checkbox)
  await page.keyboard.press('Space')
  await expect(checkbox).toBeChecked()
  const join = page.getByRole('button', { name: 'Anotarme' })
  await tabTo(page, join)
  // Whoever uses the keyboard has to see where they are
  expect(await join.evaluate((element) => getComputedStyle(element).outlineStyle)).not.toBe('none')
  await page.keyboard.press('Enter')

  await expect(page.getByText('¡Listo, Ana! Ya estás en el partido.')).toBeVisible()
})

test('when the server fails, the guest is told and can try again without writing everything again', async ({ page, request }) => {
  const { token } = await invitation(request, 'Cancha sin servidor')
  await page.goto(`/join/${token}`)
  await page.getByLabel('Tu nombre').fill('Ana')
  await acceptPrivacy(page)

  await page.route('**/guests', (route) => route.fulfill({ status: 500, json: { message: 'Ocurrió un error interno. Intente nuevamente.' } }))
  await page.getByRole('button', { name: 'Anotarme' }).click()
  await expect(page.getByRole('alert')).toContainText('Ocurrió un error interno')
  await expect(page.getByLabel('Tu nombre')).toHaveValue('Ana')

  await page.unroute('**/guests')
  await page.getByRole('button', { name: 'Anotarme' }).click()
  await expect(page.getByText('¡Listo, Ana! Ya estás en el partido.')).toBeVisible()
})

test('while the database wakes up, the organizer sees that the app is working', async ({ page, request }) => {
  const { organizer, match } = await invitation(request, 'Cancha dormida')
  let wake
  const awake = new Promise((resolve) => { wake = resolve })
  await page.route('**/api/matches', async (route) => {
    await awake
    await route.continue()
  })
  await login(page, organizer.email)

  await expect(page.getByText('Cargando...')).toBeVisible()
  await expect(page.getByText('La app se está despertando. Puede tardar un minuto.')).toBeVisible()
  wake()
  await expect(page.getByText(match.location).first()).toBeVisible()
})

test('without a connection, or when the host stops the app, the message is in Spanish', async ({ page }) => {
  await page.route('**/api/auth/login', (route) => route.abort('internetdisconnected'))
  await page.goto('/login')
  await page.getByLabel('Email').fill('a@example.com')
  await page.getByLabel('Contraseña').fill('una-clave-larga')
  await page.getByRole('button', { name: 'Ingresar' }).click()

  await expect(page.getByRole('alert')).toContainText('Revisá tu conexión')

  // What App Service answers by itself when the free plan runs out
  await page.route('**/api/auth/login', (route) => route.fulfill({ status: 403, contentType: 'text/html', body: '<h1>Error 403 - This web app is stopped.</h1>' }))
  await page.getByRole('button', { name: 'Ingresar' }).click()
  await expect(page.getByRole('alert')).toHaveText('La app no pudo responder. Probá de nuevo en un rato.')
})
