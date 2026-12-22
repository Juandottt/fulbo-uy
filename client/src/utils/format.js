export const formatMoney = (amount) =>
  '$' + amount.toLocaleString('es-UY', {
    minimumFractionDigits: Number.isInteger(amount) ? 0 : 2,
    maximumFractionDigits: 2,
  })

export function formatDate(date, dateStyle = 'full') {
  const text = new Date(date).toLocaleString('es-UY', { dateStyle, timeStyle: 'short' })
  return text[0].toUpperCase() + text.slice(1)
}

/** Alphabetical, with "Invitado 2" before "Invitado 10". The API's order could hint at the levels. */
export const sortByName = (players) =>
  players.toSorted((a, b) => a.playerName.localeCompare(b.playerName, 'es', { numeric: true }))
