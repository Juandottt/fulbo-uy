import { test, expect } from '@playwright/test'
import { addParticipants, login, registerAdmin, registerByApi, registerPlayerByApi } from './helpers.js'

test('a player creates a profile and updates it', async ({ page, request }) => {
  const { email } = await registerByApi(request, 'profile')
  await login(page, email)
  await page.getByRole('link', { name: 'Mi Perfil' }).click()

  await page.getByLabel('Nombre en la cancha').fill('Diego')
  await page.getByLabel('Velocidad').fill('9')
  await page.getByRole('button', { name: 'Crear perfil' }).click()
  await expect(page.getByText('Perfil creado correctamente.')).toBeVisible()

  await page.getByLabel('Nombre en la cancha').fill('Diego F.')
  await page.getByRole('button', { name: 'Actualizar perfil' }).click()
  await expect(page.getByText('Perfil actualizado correctamente.')).toBeVisible()

  await page.reload()
  await expect(page.getByLabel('Nombre en la cancha')).toHaveValue('Diego F.')
  await expect(page.getByLabel('Velocidad')).toHaveValue('9')
})

test('a user organizes a match, balances the teams and confirms a payment', { tag: '@database' }, async ({ page, request }) => {
  const location = `Cancha E2E ${Date.now()}`
  const card = page.getByRole('link').filter({ hasText: location })
  const manageButtons = page.getByRole('button', { name: /Balancear equipos|Confirmar pago|Deshacer|Quitar|cambiar de equipo/ })
  const switchUser = async (email) => {
    await page.getByRole('button', { name: 'Salir' }).click()
    await login(page, email)
    await expect(page.getByRole('heading', { name: 'Partidos', exact: true })).toBeVisible()
  }

  // Any registered user can create a match, and becomes its organizer.
  const organizer = await registerPlayerByApi(request, 'Organizador', 10)
  await login(page, organizer.email)
  await page.getByRole('link', { name: '+ Nuevo partido' }).click()
  await page.getByLabel('Lugar').fill(location)
  await page.getByLabel('Fecha y hora').fill(`${new Date().getFullYear() + 1}-06-15T20:00`)
  await page.getByLabel('Precio de la cancha ($)').fill('2005')
  await page.getByRole('button', { name: 'Crear partido' }).click()
  await expect(page.getByRole('heading', { name: location })).toBeVisible()
  await expect(page.getByText('Todavía no hay jugadores inscriptos.')).toBeVisible()
  const matchPath = new URL(page.url()).pathname

  // Nine players are test data; the organizer takes the last spot through the UI.
  const players = []
  for (let i = 1; i <= 9; i++) players.push(await registerPlayerByApi(request, `Jugador ${i}`, i))
  addParticipants(matchPath.split('/').pop(), players)
  await page.goto('/matches')
  await expect(card).toContainText('9 / 10 jugadores')
  await expect(card).toContainText(/, 8:00\sp/)
  await card.click()
  await page.getByRole('button', { name: 'Unirme al partido' }).click()
  await expect(page.getByText('Ya estás inscripto')).toBeVisible()
  await expect(page.getByText('Completo', { exact: true })).toBeVisible()

  // Balancing uses the organizer's levels only, never the ratings players give themselves.
  const difference = page.getByText(/^Diferencia de nivel entre los equipos:/).locator('..')
  await page.getByRole('button', { name: 'Balancear equipos' }).click()
  await expect(page.getByText(/Falta el nivel de:/)).toBeVisible()
  for (const [i, name] of ['Organizador', ...players.map((_, i) => `Jugador ${i + 1}`)].entries()) {
    const saved = page.waitForResponse((response) => response.url().endsWith('/level') && response.ok())
    await page.getByLabel(`Nivel de ${name}`, { exact: true }).selectOption(String(i === 0 ? 10 : i))
    await saved
  }

  await page.getByRole('button', { name: 'Balancear equipos' }).click()
  // The levels 1 to 10 add up to 55, so 1 is the smallest possible difference.
  await expect(difference).toHaveText('Diferencia de nivel entre los equipos: Diferencia 1')
  for (const team of ['Equipo 1', 'Equipo 2']) {
    const teamCard = page.locator('div')
      .filter({ has: page.getByText(team, { exact: true }) })
      .filter({ has: page.getByRole('list') })
      .last()
    await expect(teamCard.getByRole('listitem')).toHaveCount(5)
  }

  const levelsOnPitch = page.getByRole('region', { name: 'Equipos', exact: true }).getByText('Nivel', { exact: true })
  await expect(levelsOnPitch).toHaveCount(10)

  const costs = page.getByRole('region', { name: 'Costo del partido' })
  const paidGroup = page.getByRole('heading', { name: /^Ya pagaron/ })
  await expect(costs).toContainText('Cada jugador transfiere$200,50')
  await expect(costs).toContainText('Total de la cancha: $2.005')
  await expect(costs).toContainText('0 pagaron')
  await expect(paidGroup).toHaveCount(0)
  await page.getByRole('button', { name: 'Confirmar pago' }).first().click()
  await expect(costs).toContainText('$200,501 pagó')
  await expect(costs).toContainText('$1.804,50faltan 9')
  // The player moves to the other group, without a reload.
  await expect(paidGroup).toHaveText('Ya pagaron (1)')

  // A payment marked by mistake can be undone and marked again.
  await page.getByRole('button', { name: /^Deshacer el pago de / }).click()
  await expect(costs).toContainText('0 pagaron')
  await expect(paidGroup).toHaveCount(0)
  await page.getByRole('button', { name: 'Confirmar pago' }).first().click()
  await expect(costs).toContainText('1 pagó')
  await expect(costs).toContainText('faltan 9')

  // A participant sees the match but cannot manage it.
  await switchUser(players[0].email)
  await card.click()
  await expect(costs).toContainText('1 pagó')
  await expect(page.getByText('Debe $200,50')).toHaveCount(9)
  await expect(manageButtons).toHaveCount(0)
  // Levels are private, in the list and on the pitch.
  await expect(page.getByLabel(/^Nivel de/)).toHaveCount(0)
  await expect(levelsOnPitch).toHaveCount(0)
  await expect(difference).toHaveText('Diferencia de nivel entre los equipos: Diferencia 1')

  // Someone unrelated to the match cannot see it, not even with its address.
  const stranger = await registerPlayerByApi(request, 'Otro jugador')
  await switchUser(stranger.email)
  await expect(page.getByText('No hay partidos disponibles')).toBeVisible()
  await page.goto(matchPath)
  await expect(page.getByText('Partido no encontrado.')).toBeVisible()

  // An Admin can step in on a match organized by someone else.
  const admin = await registerAdmin(request)
  await switchUser(admin.email)
  await card.click()
  await page.getByRole('button', { name: 'Confirmar pago' }).first().click()
  await expect(costs).toContainText('2 pagaron')
})
