import { test, expect } from '@playwright/test'
import { PRIVACY_VERSION } from '../src/privacy.js'
import { PASSWORD, acceptPrivacy, createMatchByApi, registerByApi, uniqueEmail } from './helpers.js'

const consent = (page) => page.getByRole('checkbox', { name: /acept/ })

/** Counts the requests that would send personal data. */
function countPosts(page, path) {
  const posts = []
  page.on('request', (request) => {
    if (request.method() === 'POST' && request.url().includes(path)) posts.push(request)
  })
  return posts
}

test('nobody registers without accepting the notice, which can be read without losing the form', async ({ page }) => {
  const email = uniqueEmail('privacy')
  const posts = countPosts(page, '/api/auth/register')
  await page.goto('/register')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Contraseña').fill(PASSWORD)

  await expect(consent(page)).not.toBeChecked()
  await page.getByRole('button', { name: 'Registrarse' }).click()
  await expect(consent(page)).toBeFocused()
  await expect(page).toHaveURL('/register')
  expect(posts).toHaveLength(0)

  const opening = page.waitForEvent('popup')
  await page.getByRole('link', { name: 'Aviso de privacidad' }).click()
  const notice = await opening
  await expect(notice.getByText(`Versión ${PRIVACY_VERSION}`)).toBeVisible()
  for (const topic of ['Quién es responsable', 'Dónde se guardan: fuera de Uruguay', 'Hasta cuándo', 'Tus derechos']) {
    await expect(notice.getByRole('heading', { name: topic })).toBeVisible()
  }
  await notice.close()

  await expect(page.getByLabel('Email')).toHaveValue(email)
  await acceptPrivacy(page)
  await page.getByRole('button', { name: 'Registrarse' }).click()
  await expect(page).toHaveURL('/login')
  expect(posts).toHaveLength(1)
})

test('a guest does not join without accepting the notice', async ({ page, request }) => {
  const organizer = await registerByApi(request, 'organizer')
  const match = await createMatchByApi(request, organizer, 'Cancha con aviso')
  const { token } = await (await request.post(`/api/matches/${match.id}/invite-link`, { headers: organizer.headers })).json()
  const posts = countPosts(page, '/guests')
  await page.goto(`/join/${token}`)
  await page.getByLabel('Tu nombre').fill('Ana')

  await expect(consent(page)).not.toBeChecked()
  await page.getByRole('button', { name: 'Anotarme' }).click()
  await expect(consent(page)).toBeFocused()
  expect(posts).toHaveLength(0)

  await acceptPrivacy(page)
  await page.getByRole('button', { name: 'Anotarme' }).click()
  await expect(page.getByText('¡Listo, Ana! Ya estás en el partido.')).toBeVisible()
})

test('someone who tried too many times is told when to try again', async ({ page }) => {
  // The answer is simulated: reaching the real limit would also block the other tests, which share this address.
  const message = 'Hubo demasiados intentos. Probá de nuevo en 4 minutos.'
  await page.route('**/api/auth/login', (route) => route.fulfill({ status: 429, json: { message } }))
  await page.goto('/login')
  await page.getByLabel('Email').fill(uniqueEmail('blocked'))
  await page.getByLabel('Contraseña').fill(PASSWORD)
  await page.getByRole('button', { name: 'Ingresar' }).click()

  await expect(page.getByRole('alert')).toHaveText(message)
})
