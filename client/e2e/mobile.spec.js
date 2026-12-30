import AxeBuilder from '@axe-core/playwright'
import { test, expect } from '@playwright/test'
import { PASSWORD, acceptPrivacy, createMatchByApi, joinByApi, login, registerPlayerByApi } from './helpers.js'

test.use({ viewport: { width: 360, height: 740 }, isMobile: true, hasTouch: true })

const LONG_NAME = 'Maximiliano Etcheverrygaray Rodríguez de la Fuente'
const UNBROKEN_NAME = 'MaximilianoEtcheverrygarayRodriguez'

/** No sideways scroll, controls big enough for a finger (44 px), and no automatic accessibility finding (WCAG A and AA). */
async function expectUsableOnAPhone(page, screen) {
  if (process.env.SHOTS) await page.screenshot({ path: `${process.env.SHOTS}/${screen}.png`, fullPage: true })
  const problems = await page.evaluate(() => {
    const visible = [...document.querySelectorAll('a, button, input, select')].filter((e) => e.getClientRects().length)
    const name = (e) => e.getAttribute('aria-label') || e.textContent.trim() || e.id
    const width = document.documentElement.clientWidth
    return [
      ...(document.documentElement.scrollWidth > width ? ['the page scrolls sideways'] : []),
      ...visible.filter((e) => e.getBoundingClientRect().right > width + 1).map((e) => `outside the screen: ${name(e)}`),
      ...visible.filter((e) => e.getBoundingClientRect().height < 44).map((e) => `too small: ${name(e)}`),
    ]
  })
  const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).analyze()
  const findings = violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).slice(0, 3).join(' | ')}`)
  expect.soft([...problems, ...findings], screen).toEqual([])
}

test('the whole match journey works on a phone', async ({ page, browser, request }) => {
  await page.goto('/register')
  await expectUsableOnAPhone(page, 'register')
  await page.goto('/privacidad')
  await expect(page.getByRole('heading', { name: 'Aviso de privacidad de FulboUY' })).toBeVisible()
  await expectUsableOnAPhone(page, 'privacy')
  const organizer = await registerPlayerByApi(request, 'Organizador')
  await page.goto('/login')
  await expectUsableOnAPhone(page, 'login')
  await page.getByLabel('Email').fill(organizer.email)
  await page.getByLabel('Contraseña').fill(PASSWORD)
  await page.getByRole('button', { name: 'Ingresar' }).tap()
  await expect(page.getByRole('heading', { name: 'Partidos', exact: true })).toBeVisible()
  await expectUsableOnAPhone(page, 'matches')
  await page.getByRole('link', { name: 'Mi Perfil' }).tap()
  await expect(page.getByLabel('Nombre en la cancha')).toHaveValue('Organizador')
  await expectUsableOnAPhone(page, 'profile')

  await page.goto('/matches/new')
  await page.getByLabel('Lugar').fill(`Complejo Deportivo Parque Batlle, cancha 3 ${Date.now()}`)
  await page.getByLabel('Fecha y hora').fill(`${new Date().getFullYear() + 1}-06-15T20:00`)
  await page.getByLabel('Precio de la cancha ($)').fill('3500')
  await expectUsableOnAPhone(page, 'new-match')
  await page.getByRole('button', { name: 'Crear partido' }).tap()
  await page.getByRole('button', { name: 'Crear link de invitación' }).tap()
  const link = page.getByLabel('Link de invitación')
  await expect(link).toHaveValue(/\/join\//)
  await expectUsableOnAPhone(page, 'open-match')

  const guestContext = await browser.newContext({ viewport: { width: 360, height: 740 }, isMobile: true, hasTouch: true })
  const guest = await guestContext.newPage()
  const guests = [LONG_NAME, UNBROKEN_NAME, 'Beto', 'Caro', 'Dani', 'Eli', 'Fede', 'Gabi', 'Hugo', 'Ine']
  await guest.goto(await link.inputValue())
  await guest.getByLabel('Tu nombre').fill(LONG_NAME)
  await expectUsableOnAPhone(guest, 'join')
  await acceptPrivacy(guest)
  await guest.getByRole('button', { name: 'Anotarme' }).tap()
  await expect(guest.getByText(/^¡Listo, Maximiliano/)).toBeVisible()
  await expectUsableOnAPhone(guest, 'joined')
  const token = new URL(await link.inputValue()).pathname.split('/').pop()
  for (const name of guests.slice(1)) {
    expect((await joinByApi(request, token, name)).ok()).toBe(true)
  }
  await guestContext.close()

  await page.reload()
  for (const [i, name] of guests.entries()) {
    const saved = page.waitForResponse((response) => response.url().endsWith('/level') && response.ok())
    await page.getByLabel(`Nivel de ${name}`, { exact: true }).selectOption(String(i + 1))
    await saved
  }
  // Saving ten levels in a row must not cover the screen with notices.
  expect(await page.getByRole('button', { name: 'Cerrar aviso' }).count()).toBeLessThanOrEqual(2)
  await page.getByRole('button', { name: 'Balancear equipos' }).tap()
  await expect(page.getByText(/^Diferencia de nivel entre los equipos:/).locator('..')).toContainText('Diferencia 1')
  await page.getByRole('button', { name: 'Confirmar pago' }).first().tap()
  await expect(page.getByRole('button', { name: /^Deshacer el pago/ })).toBeVisible()
  await expectUsableOnAPhone(page, 'full-match')
  // Each player was listed three times, which made this screen 2850 px tall.
  expect(await page.evaluate(() => document.querySelector('main').scrollHeight)).toBeLessThan(1900)
})

test('a match with 22 players fits the narrowest phone, for the organizer and for a player', async ({ page, request }) => {
  await page.setViewportSize({ width: 320, height: 640 })
  const [organizer, player] = await Promise.all([
    registerPlayerByApi(request, 'Organizador'), registerPlayerByApi(request, 'Jugador con cuenta'),
  ])
  const match = await createMatchByApi(request, organizer, 'Cancha de once', 22)
  const path = `/api/matches/${match.id}`
  const { token } = await (await request.post(`${path}/invite-link`, { headers: organizer.headers })).json()
  expect((await request.post(`/api/invitations/${token}/players`, { headers: player.headers })).ok()).toBe(true)
  for (let i = 2; i <= 22; i++) {
    expect((await joinByApi(request, token, `Invitado ${i}`)).ok()).toBe(true)
  }
  const participants = await (await request.get(`${path}/participants`, { headers: organizer.headers })).json()
  for (const [i, { id }] of participants.entries()) {
    const response = await request.put(`${path}/participants/${id}/level`, { headers: organizer.headers, data: { level: (i % 10) + 1 } })
    expect(response.ok()).toBe(true)
  }
  expect((await request.post(`${path}/balance-teams`, { headers: organizer.headers })).ok()).toBe(true)

  for (const [person, screen] of [[organizer, 'organizer-22'], [player, 'player-22']]) {
    await login(page, person.email)
    await expect(page.getByRole('heading', { name: 'Partidos', exact: true })).toBeVisible()
    await page.goto(`/matches/${match.id}`)
    await expect(page.getByText(/^Diferencia de nivel entre los equipos:/)).toBeAttached()
    await expectUsableOnAPhone(page, screen)
    await page.evaluate(() => localStorage.clear())
  }
  await expect(page.getByText('Debe $90,91')).toHaveCount(22)
})
