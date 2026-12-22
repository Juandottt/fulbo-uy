import { runEfDatabase } from './database.js'

// Drops only the database of this run (see environment.js).
export default function globalTeardown() {
  runEfDatabase('drop', '--force')
}
