import { execFileSync } from 'node:child_process'
import { randomBytes } from 'node:crypto'
import { apiEnvironment } from './environment.js'

// Playwright starts the API first, so the build already exists. Building again would hit locked files.
export default function globalSetup() {
  execFileSync(
    'dotnet',
    [
      'ef', 'database', 'update', '--no-build',
      '--project', '../src/FulboUY.Infrastructure',
      '--startup-project', '../src/FulboUY.API',
    ],
    {
      env: { ...process.env, ...apiEnvironment(randomBytes(48).toString('base64')) },
      stdio: ['ignore', 'ignore', 'inherit'],
    },
  )
}
