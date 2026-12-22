import { runEfDatabase } from './database.js'

export default function globalSetup() {
  runEfDatabase('update')
}
