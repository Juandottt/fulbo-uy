import { test, expect } from '@playwright/test'
import { PASSWORD, acceptPrivacy, login, registerByApi, uniqueEmail } from './helpers.js'

const matchesHeading = (page) => page.getByRole('heading', { name: 'Partidos', exact: true })

test('a new user registers, logs in and keeps the session after a reload', async ({ page }) => {
  const email = uniqueEmail('new-user')
  await page.goto('/register')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Contraseña').fill(PASSWORD)
  await acceptPrivacy(page)
  await page.getByRole('button', { name: 'Registrarse' }).click()
  await expect(page).toHaveURL('/login')

  await login(page, email)
  await expect(matchesHeading(page)).toBeVisible()

  await page.goto('/profile')
  await page.reload()
  await expect(page).toHaveURL('/profile')
  await expect(page.getByRole('heading', { name: 'Mi perfil futbolístico' })).toBeVisible()
})

test('a wrong password shows an error and does not log in', async ({ page, request }) => {
  const { email } = await registerByApi(request, 'wrong-password')

  await login(page, email, 'not-the-password')

  await expect(page.getByRole('alert')).toBeVisible()
  await expect(page).toHaveURL('/login')
})

test('a rejected token sends the user back to login', async ({ page, request }) => {
  const { email } = await registerByApi(request, 'expired')
  await login(page, email)
  await expect(matchesHeading(page)).toBeVisible()

  await page.evaluate(() => localStorage.setItem('token', 'no-longer-valid'))
  await page.reload()

  await expect(page).toHaveURL('/login')
})
