import { randomBytes } from 'node:crypto'

const RUN_DATABASE = /^FulboUY_E2E_[0-9a-f]{32}$/

// Each run uses its own database, created and dropped by the run. Workers load this configuration
// again and must reuse the name chosen by the main process, which never takes it from outside.
export function chooseRunDatabase() {
  if (process.env.TEST_WORKER_INDEX === undefined) {
    process.env.E2E_DATABASE = `FulboUY_E2E_${randomBytes(16).toString('hex')}`
  }
}

export function connectionString() {
  const server = process.env.E2E_CONNECTION_STRING
  if (!server) {
    throw new Error('Set E2E_CONNECTION_STRING (see docs/09_TEST_STRATEGY.md).')
  }
  const database = process.env.E2E_DATABASE
  if (!RUN_DATABASE.test(database)) {
    throw new Error('The end-to-end tests only run on a database created by the run itself.')
  }
  // The last value wins, so a database named in the variable is never used.
  return `${server};Database=${database}`
}

export function apiEnvironment(jwtSecret) {
  return {
    // Not Development: user-secrets are not loaded, so the personal database is out of reach.
    ASPNETCORE_ENVIRONMENT: 'E2E',
    ConnectionStrings__DefaultConnection: connectionString(),
    Jwt__Secret: jwtSecret,
  }
}
