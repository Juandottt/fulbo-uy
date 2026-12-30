import { randomUUID } from 'node:crypto'
import { expect } from '@playwright/test'
import { PRIVACY_VERSION } from '../src/privacy.js'
import { runScript } from './database.js'

export const PASSWORD = 'e2e-only-password'

export const uniqueEmail = (name) => `${name}-${randomUUID()}@example.com`

export async function registerByApi(request, name) {
  const email = uniqueEmail(name)
  const response = await request.post('/api/auth/register', { data: { email, password: PASSWORD, privacyVersion: PRIVACY_VERSION } })
  expect(response.status()).toBe(201)
  const { token } = await response.json()
  return { email, headers: { Authorization: `Bearer ${token}` } }
}

export const joinByApi = (request, token, name) =>
  request.post(`/api/invitations/${token}/guests`, { data: { name, privacyVersion: PRIVACY_VERSION } })

export const acceptPrivacy = (page) => page.getByRole('checkbox', { name: /acept/ }).check()

export async function registerPlayerByApi(request, name, skill = 5) {
  const player = await registerByApi(request, 'player')
  const response = await request.post('/api/players', {
    headers: player.headers,
    data: { name, speed: skill, defense: skill, passing: skill, shooting: skill },
  })
  expect(response.status()).toBe(201)
  return player
}

export async function createMatchByApi(request, organizer, location, maxPlayers = 10) {
  const response = await request.post('/api/matches', {
    headers: organizer.headers,
    data: { location, date: new Date(Date.now() + 7 * 86_400_000).toISOString(), fieldCost: 2000, maxPlayers },
  })
  expect(response.status()).toBe(201)
  return response.json()
}

export async function registerAdmin(request) {
  const admin = await registerByApi(request, 'admin')
  runScript('./promote-admin.ps1', '-Email', admin.email)
  return admin
}

export function addParticipants(matchId, players) {
  const emails = players.map((player) => player.email).join(',')
  runScript('./add-participants.ps1', '-MatchId', matchId, '-Emails', emails)
}

export async function login(page, email, password = PASSWORD) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Contraseña').fill(password)
  await page.getByRole('button', { name: 'Ingresar' }).click()
}
