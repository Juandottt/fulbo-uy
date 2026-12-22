import { randomBytes } from 'node:crypto'
import { defineConfig } from '@playwright/test'
import { apiEnvironment, chooseRunDatabase } from './e2e/environment.js'

const API_URL = 'http://localhost:5189'
const CLIENT_URL = 'http://localhost:5273'

chooseRunDatabase()

export default defineConfig({
  testDir: './e2e',
  globalSetup: './e2e/global-setup.js',
  globalTeardown: './e2e/global-teardown.js',
  forbidOnly: !!process.env.CI,
  retries: 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: CLIENT_URL,
    // Uses the installed Google Chrome, so there is no browser download.
    channel: 'chrome',
    locale: 'es-UY',
    timezoneId: 'America/Montevideo',
    trace: 'retain-on-failure',
  },
  webServer: [
    {
      command: 'dotnet run --project ../src/FulboUY.API --no-launch-profile',
      url: `${API_URL}/api/matches`, // answers 401 when ready
      env: {
        ...apiEnvironment(randomBytes(48).toString('base64')),
        ASPNETCORE_URLS: API_URL,
      },
      timeout: 120_000,
      reuseExistingServer: false,
    },
    {
      command: 'npx vite --port 5273 --strictPort',
      url: CLIENT_URL,
      env: { API_PROXY_TARGET: API_URL },
      reuseExistingServer: false,
    },
  ],
})
