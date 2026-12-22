import { test, expect } from '@playwright/test'
import { PASSWORD, createMatchByApi, login, registerByApi, registerPlayerByApi } from './helpers.js'

const linkField = (page) => page.getByLabel('Link de invitación')

async function openMatchAndCreateLink(page, organizer, match) {
  await login(page, organizer.email)
  await expect(page.getByRole('heading', { name: 'Partidos', exact: true })).toBeVisible()
  await page.goto(`/matches/${match.id}`)
  await page.getByRole('button', { name: 'Crear link de invitación' }).click()
  await expect(linkField(page)).toHaveValue(/\/join\/[0-9a-f-]{36}$/)
  return linkField(page).inputValue()
}

test('guests join by link with only a name, and the organizer sets their level', async ({ page, browser, request }) => {
  const organizer = await registerPlayerByApi(request, 'Organizador')
  const match = await createMatchByApi(request, organizer, 'Cancha con invitados')
  const link = await openMatchAndCreateLink(page, organizer, match)

  // A separate context is another phone: no account and no session.
  const guestContext = await browser.newContext()
  const guest = await guestContext.newPage()
  await guest.goto(link)
  await expect(guest.getByRole('heading', { name: 'Cancha con invitados' })).toBeVisible()
  await expect(guest.getByText('0 / 10 jugadores')).toBeVisible()
  await guest.getByLabel('Tu nombre').fill('Nacho')
  await guest.getByRole('button', { name: 'Anotarme' }).click()
  await expect(guest.getByText('¡Listo, Nacho! Ya estás en el partido.')).toBeVisible()

  // The same link works again, but not for a repeated name.
  await guest.goto(link)
  await expect(guest.getByText('1 / 10 jugadores')).toBeVisible()
  await guest.getByLabel('Tu nombre').fill('nacho')
  await guest.getByRole('button', { name: 'Anotarme' }).click()
  await expect(guest.getByRole('alert')).toContainText('Ya hay alguien anotado con ese nombre')

  await page.reload()
  const level = page.getByLabel('Nivel de Nacho')
  await expect(level).toHaveValue('')
  await level.selectOption('8')
  await expect(page.getByText('Nivel guardado.')).toBeVisible()
  await page.reload()
  await expect(level).toHaveValue('8')

  await page.getByRole('button', { name: 'Desactivar link' }).click()
  await expect(page.getByRole('button', { name: 'Crear link de invitación' })).toBeVisible()
  await guest.goto(link)
  await expect(guest.getByRole('alert')).toContainText('El link no es válido o ya no está activo.')
  await expect(guest.getByLabel('Tu nombre')).toHaveCount(0)
  await guestContext.close()
})

test('a player with an account logs in from the link and joins as themselves', async ({ page, browser, request }) => {
  const organizer = await registerByApi(request, 'organizer')
  const match = await createMatchByApi(request, organizer, 'Cancha con cuentas')
  const link = await openMatchAndCreateLink(page, organizer, match)
  const player = await registerPlayerByApi(request, 'Lucía')

  const playerContext = await browser.newContext()
  const playerPage = await playerContext.newPage()
  await playerPage.goto(link)
  await playerPage.getByRole('link', { name: 'Iniciá sesión' }).click()
  await playerPage.getByLabel('Email').fill(player.email)
  await playerPage.getByLabel('Contraseña').fill(PASSWORD)
  await playerPage.getByRole('button', { name: 'Ingresar' }).click()

  await expect(playerPage).toHaveURL(link)
  await playerPage.getByRole('button', { name: 'Unirme con mi cuenta' }).click()
  await expect(playerPage).toHaveURL(`/matches/${match.id}`)
  await expect(playerPage.getByText('Ya estás inscripto')).toBeVisible()

  // Participants see neither the link nor the levels.
  await expect(playerPage.getByText('Link de invitación')).toHaveCount(0)
  await expect(playerPage.getByLabel('Nivel de Lucía')).toHaveCount(0)
  await playerContext.close()
})

test('the organizer replaces a player who cannot come', async ({ page, request }) => {
  const organizer = await registerPlayerByApi(request, 'Organizador')
  const match = await createMatchByApi(request, organizer, 'Cancha con una baja')
  const token = (await openMatchAndCreateLink(page, organizer, match)).split('/').pop()
  const join = (name) => request.post(`/api/invitations/${token}/guests`, { data: { name } })
  for (let i = 1; i <= 10; i++) expect((await join(`Invitado ${i}`)).status()).toBe(201)
  const participants = await (await request.get(`/api/matches/${match.id}/participants`, { headers: organizer.headers })).json()
  for (const { id } of participants) {
    const path = `/api/matches/${match.id}/participants/${id}/level`
    expect((await request.put(path, { headers: organizer.headers, data: { level: 5 } })).ok()).toBe(true)
  }

  await page.reload()
  await page.getByRole('button', { name: 'Balancear equipos' }).click()
  await expect(page.getByText(/^Diferencia de nivel entre los equipos:/).locator('..')).toContainText('0')

  // Cancelling the question changes nothing.
  await page.getByRole('button', { name: 'Quitar a alguien' }).click()
  const remove = page.getByRole('button', { name: 'Quitar a Invitado 3', exact: true })
  page.once('dialog', (dialog) => dialog.dismiss())
  await remove.click()
  await expect(page.getByText('10/10')).toBeVisible()

  page.once('dialog', (dialog) => {
    expect(dialog.message()).toContain('Los equipos se borran')
    return dialog.accept()
  })
  await remove.click()
  await expect(page.getByText('9/10')).toBeVisible()
  await expect(page.getByText('Abierto', { exact: true })).toBeVisible()
  await expect(remove).toHaveCount(0)
  await expect(page.getByRole('button', { name: 'Listo' })).toBeFocused()
  // The same link is still there for the replacement.
  await expect(linkField(page)).toHaveValue(new RegExp(`/join/${token}$`))

  expect((await join('Suplente')).status()).toBe(201)
  await page.reload()
  await expect(page.getByText('Completo', { exact: true })).toBeVisible()
  await expect(page.getByText('Los equipos aún no fueron balanceados.')).toBeVisible()
})

test('the organizer swaps two players and the balance is recalculated', async ({ page, request }) => {
  const organizer = await registerPlayerByApi(request, 'Organizador')
  const match = await createMatchByApi(request, organizer, 'Cancha con cambios')
  const token = (await openMatchAndCreateLink(page, organizer, match)).split('/').pop()
  const api = (path) => `/api/matches/${match.id}${path}`
  for (let level = 1; level <= 10; level++) {
    const joined = await request.post(`/api/invitations/${token}/guests`, { data: { name: `Nivel ${level}` } })
    const { id } = await joined.json()
    expect((await request.put(api(`/participants/${id}/level`), { headers: organizer.headers, data: { level } })).ok()).toBe(true)
  }
  const balanced = await (await request.post(api('/balance-teams'), { headers: organizer.headers })).json()
  const level = (player) => Number(player.playerName.split(' ')[1])
  const strongest = balanced.team1.players.toSorted((a, b) => level(b) - level(a))[0]
  const weakest = balanced.team2.players.toSorted((a, b) => level(a) - level(b))[0]
  const moved = level(strongest) - level(weakest)
  const [total1, total2] = [balanced.team1.totalSkill - moved, balanced.team2.totalSkill + moved]

  await page.reload()
  const pick = ({ playerName }) => page.getByRole('button', { name: new RegExp(`^Nivel ?\\d+ ${playerName} cambiar de equipo$`) })
  await expect(page.getByText('Estos equipos no son los que propuso la app.')).toHaveCount(0)
  // With the keyboard, as someone who does not use a touch screen would.
  await pick(strongest).press('Enter')
  await expect(pick(strongest)).toHaveAttribute('aria-pressed', 'true')
  await pick(weakest).press('Enter')

  const expectSwapped = async () => {
    await expect(page.getByText(/^Diferencia de nivel entre los equipos:/).locator('..')).toContainText(`Diferencia ${Math.abs(total1 - total2)}`)
    await expect(page.getByText(`Nivel total ${total1}`, { exact: true })).toBeVisible()
    await expect(page.getByText(`Nivel total ${total2}`, { exact: true })).toBeVisible()
    await expect(page.getByText('Estos equipos no son los que propuso la app.')).toBeVisible()
  }
  await expectSwapped()
  // The button moved to the other team: the keyboard must not start again from the top of the page.
  await expect(pick(weakest)).toBeFocused()
  await page.reload()
  await expectSwapped()
})

test('the teams are shared as a picture, or downloaded where there is no share menu', async ({ page, request }) => {
  await page.addInitScript(() => {
    navigator.canShare = () => window.canShareFiles
    navigator.share = async ({ files }) => {
      window.sharedFile = { name: files[0].name, type: files[0].type, size: files[0].size }
    }
  })
  const organizer = await registerPlayerByApi(request, 'Organizador')
  const match = await createMatchByApi(request, organizer, 'Cancha para compartir')
  const token = (await openMatchAndCreateLink(page, organizer, match)).split('/').pop()
  for (let i = 1; i <= 10; i++) {
    const { id } = await (await request.post(`/api/invitations/${token}/guests`, { data: { name: `Invitado ${i}` } })).json()
    expect((await request.put(`/api/matches/${match.id}/participants/${id}/level`, { headers: organizer.headers, data: { level: i } })).ok()).toBe(true)
  }
  expect((await request.post(`/api/matches/${match.id}/balance-teams`, { headers: organizer.headers })).ok()).toBe(true)
  await page.reload()
  const share = page.getByRole('button', { name: 'Compartir equipos' })

  const downloading = page.waitForEvent('download')
  await share.click()
  const download = await downloading
  expect(download.suggestedFilename()).toBe('equipos.png')
  if (process.env.SHOTS) await download.saveAs(`${process.env.SHOTS}/shared.png`)

  await page.evaluate(() => { window.canShareFiles = true })
  await share.click()
  await expect.poll(() => page.evaluate(() => window.sharedFile)).toMatchObject({ name: 'equipos.png', type: 'image/png' })
  expect(await page.evaluate(() => window.sharedFile.size)).toBeGreaterThan(10_000)
  if (process.env.SHOTS) await page.screenshot({ path: `${process.env.SHOTS}/desktop.png`, fullPage: true })
})
