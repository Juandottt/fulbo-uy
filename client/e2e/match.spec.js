import { test, expect } from '@playwright/test'
import { login, registerAdmin, registerByApi, registerPlayerByApi } from './helpers.js'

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

test('a match goes from creation to balanced teams and a confirmed payment', async ({ page, request }) => {
  const location = `Cancha E2E ${Date.now()}`
  const admin = await registerAdmin(request)

  // The admin creates a match for 10 players.
  await login(page, admin.email)
  await page.getByRole('link', { name: '+ Nuevo partido' }).click()
  await page.getByLabel('Lugar').fill(location)
  await page.getByLabel('Fecha y hora').fill(`${new Date().getFullYear() + 1}-06-15T20:00`)
  await page.getByLabel('Precio de la cancha ($)').fill('2000')
  await page.getByRole('button', { name: 'Crear partido' }).click()
  await expect(page.getByRole('heading', { name: location })).toBeVisible()
  await expect(page.getByText('Todavía no hay jugadores inscriptos.')).toBeVisible()
  const matchPath = new URL(page.url()).pathname
  const matchId = matchPath.split('/').pop()

  // Nine players join through the API and the last one through the UI.
  for (let i = 1; i <= 9; i++) {
    const player = await registerPlayerByApi(request, `Jugador ${i}`, i)
    const joined = await request.post(`/api/matches/${matchId}/join`, { headers: player.headers })
    expect(joined.status()).toBe(201)
  }
  const lastPlayer = await registerPlayerByApi(request, 'Jugador 10', 10)

  await page.getByRole('button', { name: 'Salir' }).click()
  await login(page, lastPlayer.email)
  const card = page.getByRole('link').filter({ hasText: location })
  await expect(card).toContainText('9 / 10 jugadores')
  await expect(card).toContainText(/, 8:00\sp/)
  await card.click()
  await page.getByRole('button', { name: 'Unirme al partido' }).click()
  await expect(page.getByText('Ya estás inscripto')).toBeVisible()
  await expect(page.getByText('Completo', { exact: true })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Balancear equipos' })).toHaveCount(0)
  await expect(page.getByRole('button', { name: 'Confirmar pago' })).toHaveCount(0)

  // The admin balances the teams and confirms one payment.
  await page.getByRole('button', { name: 'Salir' }).click()
  await login(page, admin.email)
  await page.getByRole('link').filter({ hasText: location }).click()
  await page.getByRole('button', { name: 'Balancear equipos' }).click()
  for (const team of ['Equipo 1', 'Equipo 2']) {
    const teamCard = page.locator('div')
      .filter({ has: page.getByText(team, { exact: true }) })
      .filter({ has: page.getByRole('list') })
      .last()
    await expect(teamCard.getByRole('listitem')).toHaveCount(5)
  }

  const costs = page.locator('div').filter({ has: page.getByRole('heading', { name: 'División de costos' }) }).last()
  await expect(costs).toContainText('$200Por jugador')
  await expect(costs).toContainText('0Pagaron')
  await costs.getByRole('button', { name: 'Confirmar pago' }).first().click()
  await expect(costs).toContainText('1Pagaron')
  await expect(costs).toContainText('9Pendientes')
})
