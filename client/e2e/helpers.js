import { execFileSync } from 'node:child_process'
import { randomUUID } from 'node:crypto'
import { fileURLToPath } from 'node:url'
import { expect } from '@playwright/test'
import { connectionString } from './environment.js'

export const PASSWORD = 'e2e-only-password'

export const uniqueEmail = (name) => `${name}-${randomUUID()}@example.com`

export async function registerByApi(request, name) {
  const email = uniqueEmail(name)
  const response = await request.post('/api/auth/register', { data: { email, password: PASSWORD } })
  expect(response.status()).toBe(201)
  const { token } = await response.json()
  return { email, headers: { Authorization: `Bearer ${token}` } }
}

export async function registerPlayerByApi(request, name, skill = 5) {
  const player = await registerByApi(request, 'player')
  const response = await request.post('/api/players', {
    headers: player.headers,
    data: { name, speed: skill, defense: skill, passing: skill, shooting: skill },
  })
  expect(response.status()).toBe(201)
  return player
}

export async function registerAdmin(request) {
  const admin = await registerByApi(request, 'admin')
  execFileSync(
    'pwsh',
    ['-NoProfile', '-File', fileURLToPath(new URL('./promote-admin.ps1', import.meta.url)), '-Email', admin.email],
    { env: { ...process.env, E2E_CONNECTION_STRING: connectionString() } },
  )
  return admin
}

export async function login(page, email, password = PASSWORD) {
  await page.goto('/login')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Contraseña').fill(password)
  await page.getByRole('button', { name: 'Ingresar' }).click()
}
