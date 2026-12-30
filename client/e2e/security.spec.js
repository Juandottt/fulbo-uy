import { test, expect } from '@playwright/test'
import { createMatchByApi, login, registerByApi } from './helpers.js'

test('the pages work under the content security policy', async ({ page, request }) => {
  test.skip(!process.env.E2E_PUBLISHED_DIR && !process.env.E2E_BASE_URL, 'Only the published client is served with the headers.')
  const blocked = []
  page.on('console', (message) => {
    if (/content security policy/i.test(message.text())) blocked.push(message.text())
  })
  const organizer = await registerByApi(request, 'organizer')
  const match = await createMatchByApi(request, organizer, '<img src=x onerror="document.title=\'broken\'">')

  const answer = await page.goto('/privacidad')
  expect(answer.headers()['content-security-policy']).toContain("default-src 'self'")
  await page.goto('/register')
  await login(page, organizer.email)
  await expect(page).toHaveURL('/matches')
  await page.goto(`/matches/${match.id}`)

  // What people type is shown as text, never run
  await expect(page.getByText('<img src=x', { exact: false }).first()).toBeVisible()
  await expect(page).toHaveTitle('FulboUY')
  // Every font of the page arrived
  expect(await page.evaluate(() => [...document.fonts].filter((font) => font.status === 'error').length)).toBe(0)
  expect(blocked).toEqual([])
})

test('a request much larger than any form is rejected', async ({ request }) => {
  const response = await request.post('/api/auth/login', { data: { email: 'a@example.com', password: 'x'.repeat(100_000) } })

  expect(response.status()).toBe(413)
})
