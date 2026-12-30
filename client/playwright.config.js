import { randomBytes } from 'node:crypto'
import { defineConfig } from '@playwright/test'
import { apiEnvironment, chooseRunDatabase } from './e2e/environment.js'

const API_URL = 'http://localhost:5189'
// Set it to a folder made as docs/15-deployment.md says to test the build that is deployed.
const PUBLISHED_DIR = process.env.E2E_PUBLISHED_DIR
// Set it to the address of a deployed copy to test that one. The tests leave their users and matches there.
const DEPLOYED_URL = process.env.E2E_BASE_URL
const CLIENT_URL = DEPLOYED_URL || (PUBLISHED_DIR ? API_URL : 'http://localhost:5273')

if (!DEPLOYED_URL) chooseRunDatabase()

export default defineConfig({
  testDir: './e2e',
  // A deployed copy already has its database, and the tests that write directly to it are left out.
  globalSetup: DEPLOYED_URL ? undefined : './e2e/global-setup.js',
  globalTeardown: DEPLOYED_URL ? undefined : './e2e/global-teardown.js',
  grepInvert: DEPLOYED_URL ? /@database/ : undefined,
  forbidOnly: !!process.env.CI,
  retries: 0,
  // Total time of one test. Every step crosses the network on a deployed copy; the limit of each check is the same.
  timeout: DEPLOYED_URL ? 90_000 : 30_000,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: CLIENT_URL,
    // Uses the installed Google Chrome, so there is no browser download.
    channel: 'chrome',
    locale: 'es-UY',
    timezoneId: 'America/Montevideo',
    trace: 'retain-on-failure',
  },
  webServer: DEPLOYED_URL ? undefined : [
    {
      command: PUBLISHED_DIR ? 'dotnet FulboUY.API.dll' : 'dotnet run --project ../src/FulboUY.API --no-launch-profile',
      cwd: PUBLISHED_DIR,
      url: `${API_URL}/api/matches`, // answers 401 when ready
      env: {
        ...apiEnvironment(randomBytes(48).toString('base64')),
        ASPNETCORE_URLS: API_URL,
      },
      timeout: 120_000,
      reuseExistingServer: false,
    },
    ...(PUBLISHED_DIR ? [] : [{
      command: 'npx vite --port 5273 --strictPort',
      url: CLIENT_URL,
      env: { API_PROXY_TARGET: API_URL },
      reuseExistingServer: false,
    }]),
  ],
})
