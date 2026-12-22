const DATABASE_PREFIX = 'FulboUY_E2E'

// The tests create users and matches, so they only accept a database reserved for them.
export function connectionString() {
  const value = process.env.E2E_CONNECTION_STRING
  if (!value) {
    throw new Error('Set E2E_CONNECTION_STRING (see docs/09_TEST_STRATEGY.md).')
  }
  const database = /(?:^|;)\s*(?:database|initial catalog)\s*=\s*([^;]+)/i.exec(value)?.[1].trim()
  if (!database?.startsWith(DATABASE_PREFIX)) {
    throw new Error(`E2E_CONNECTION_STRING must point to a database named ${DATABASE_PREFIX}*.`)
  }
  return value
}

export function apiEnvironment(jwtSecret) {
  return {
    // Not Development: user-secrets are not loaded, so the personal database is out of reach.
    ASPNETCORE_ENVIRONMENT: 'E2E',
    ConnectionStrings__DefaultConnection: connectionString(),
    Jwt__Secret: jwtSecret,
  }
}
