import { execFileSync } from 'node:child_process'
import { randomBytes } from 'node:crypto'
import { fileURLToPath } from 'node:url'
import { apiEnvironment, connectionString } from './environment.js'

// Playwright starts the API first, so the build already exists. Building again would hit locked files.
export function runEfDatabase(...command) {
  execFileSync(
    'dotnet',
    [
      'ef', 'database', ...command, '--no-build',
      '--project', '../src/FulboUY.Infrastructure',
      '--startup-project', '../src/FulboUY.API',
    ],
    {
      env: { ...process.env, ...apiEnvironment(randomBytes(48).toString('base64')) },
      stdio: ['ignore', 'ignore', 'inherit'],
    },
  )
}

export function runScript(name, ...args) {
  execFileSync(
    'pwsh',
    ['-NoProfile', '-File', fileURLToPath(new URL(name, import.meta.url)), ...args],
    { env: { ...process.env, E2E_CONNECTION_STRING: connectionString() } },
  )
}
