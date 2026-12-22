import { formatMoney } from '../../utils/format'

function Bar({ share }) {
  return (
    <div aria-hidden="true" className="h-3.5 rounded-full bg-owed/20 overflow-hidden mt-4 mb-2">
      <div className="h-full bg-paid transition-all duration-300" style={{ width: `${share * 100}%` }} />
    </div>
  )
}

/** What each player transfers is the largest thing on the screen; then the total, and what came in. */
export default function MoneySummary({ match, costSplit }) {
  const isOpen = match.status === 'Open'
  // While people are still joining, today's share would be too high to ask anyone for.
  const each = isOpen || !costSplit ? match.fieldCost / match.maxPlayers : costSplit.costPerPlayer
  // The share is rounded, so the last cents only match the total when everybody paid.
  const collected = !costSplit ? 0
    : costSplit.pendingCount === 0 ? match.fieldCost
      : Math.min(costSplit.paidCount * costSplit.costPerPlayer, match.fieldCost)

  return (
    <section aria-label="Costo del partido">
      <p className="font-semibold">Cada jugador transfiere</p>
      <p className="text-6xl leading-none font-bold my-1">{formatMoney(each)}</p>
      <p>Total de la cancha: <strong>{formatMoney(match.fieldCost)}</strong></p>
      {isOpen && (
        <p className="text-soft">
          Con los {match.maxPlayers} lugares ocupados.
          {costSplit && ` Con los anotados hasta ahora serían ${formatMoney(costSplit.costPerPlayer)}.`}
        </p>
      )}
      {costSplit && (
        <>
          <Bar share={costSplit.paidCount / costSplit.playerCount} />
          <div className="flex justify-between gap-3">
            <p className="text-paid">
              {!isOpen && <strong className="block text-xl">{formatMoney(collected)}</strong>}
              {costSplit.paidCount === 1 ? '1 pagó' : `${costSplit.paidCount} pagaron`}
            </p>
            <p className="text-owed text-right">
              {!isOpen && <strong className="block text-xl">{formatMoney(match.fieldCost - collected)}</strong>}
              {costSplit.pendingCount === 0 ? 'no falta nadie'
                : costSplit.pendingCount === 1 ? 'falta 1' : `faltan ${costSplit.pendingCount}`}
            </p>
          </div>
        </>
      )}
    </section>
  )
}
