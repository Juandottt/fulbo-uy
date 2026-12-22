import { test, expect } from '@playwright/test'
import { PASSWORD, registerPlayerByApi } from './helpers.js'

test.use({ viewport: { width: 360, height: 740 }, isMobile: true, hasTouch: true })

const LONG_NAME = 'Maximiliano Etcheverrygaray Rodríguez de la Fuente'
const UNBROKEN_NAME = 'MaximilianoEtcheverrygarayRodriguez'

/** The page must not scroll sideways, and every control must be big enough for a finger (WCAG 2.2, 2.5.8: 24 px). */
async function expectUsableOnAPhone(page, screen) {
  if (process.env.SHOTS) await page.screenshot({ path: `${process.env.SHOTS}/${screen}.png`, fullPage: true })
  const problems = await page.evaluate(() => {
    const visible = [...document.querySelectorAll('a, button, input, select')].filter((e) => e.getClientRects().length)
    const name = (e) => e.getAttribute('aria-label') || e.textContent.trim() || e.id
    const width = document.documentElement.clientWidth
    return [
      ...(document.documentElement.scrollWidth > width ? ['the page scrolls sideways'] : []),
      ...visible.filter((e) => e.getBoundingClientRect().right > width + 1).map((e) => `outside the screen: ${name(e)}`),
      ...visible.filter((e) => e.type !== 'range' && e.getBoundingClientRect().height < 24).map((e) => `too small: ${name(e)}`),
    ]
  })
  expect.soft(problems, screen).toEqual([])
}

test('the whole match journey works on a phone', async ({ page, browser, request }) => {
  await page.goto('/register')
  await expectUsableOnAPhone(page, 'register')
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
  await guest.getByRole('button', { name: 'Anotarme' }).tap()
  await expect(guest.getByText(/^¡Listo, Maximiliano/)).toBeVisible()
  await expectUsableOnAPhone(guest, 'joined')
  const token = new URL(await link.inputValue()).pathname.split('/').pop()
  for (const name of guests.slice(1)) {
    expect((await request.post(`/api/invitations/${token}/guests`, { data: { name } })).ok()).toBe(true)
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
  await expect(page.getByText('Diferencia de nivel entre los equipos: 1')).toBeVisible()
  await page.getByRole('button', { name: 'Confirmar pago' }).first().tap()
  await expect(page.getByRole('button', { name: /^Deshacer el pago/ })).toBeVisible()
  await expectUsableOnAPhone(page, 'full-match')
})
