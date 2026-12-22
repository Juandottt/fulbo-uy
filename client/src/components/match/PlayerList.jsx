import { useEffect, useRef, useState } from 'react'
import { formatMoney } from '../../utils/format'

const LEVELS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]

function Row({ player, canManage, removing, busy, owes, onLevel, onPayment, onRemove }) {
  const name = player.playerName
  return (
    <li className="flex items-center gap-2.5 px-4 py-1 border-b border-rule">
      <span className="flex-1 min-w-0 break-words text-lg leading-tight">{name}</span>
      {!canManage ? (
        <span className={`font-semibold ${player.hasPaid ? 'text-paid' : 'text-owed'}`}>
          {player.hasPaid ? 'Pagó' : owes}
        </span>
      ) : removing ? (
        <button type="button" onClick={() => onRemove(player)} disabled={busy} aria-label={`Quitar a ${name}`} className="btn btn-danger">
          Quitar
        </button>
      ) : (
        <>
          {onLevel && (
            <select
              aria-label={`Nivel de ${name}`}
              value={player.level ?? ''}
              onChange={(e) => onLevel(player.id, Number(e.target.value))}
              className={`min-h-[44px] w-[72px] shrink-0 rounded-lg border bg-white px-1 ${player.level ? 'border-soft' : 'border-2 border-owed'}`}
            >
              <option value="" disabled>Nivel</option>
              {LEVELS.map((level) => <option key={level} value={level}>{level}</option>)}
            </select>
          )}
          <button
            type="button"
            id={`payment-${player.id}`}
            onClick={() => onPayment(player)}
            disabled={busy}
            aria-label={player.hasPaid ? `Deshacer el pago de ${name}` : `Confirmar pago de ${name}`}
            className={`btn w-[124px] shrink-0 px-1 ${player.hasPaid ? 'border-rule text-soft' : ''}`}
          >
            {player.hasPaid ? 'Deshacer' : 'Confirmar pago'}
          </button>
        </>
      )}
    </li>
  )
}

/** Everyone once, with level and payment together. Whoever still owes comes first. */
export default function PlayerList({ match, participants, costSplit, canManage, busyId, onLevel, onPayment, onRemove }) {
  const [removing, setRemoving] = useState(false)
  const lastPaid = useRef(null)
  const removeToggle = useRef(null)
  const count = useRef(participants.length)
  const canEdit = canManage && match.status !== 'Played'

  // The row moves to the other group, so the keyboard has to follow it.
  useEffect(() => {
    if (busyId || !lastPaid.current) return
    document.getElementById(`payment-${lastPaid.current}`)?.focus({ preventScroll: true })
    lastPaid.current = null
  }, [busyId])

  // The row that had the focus is gone.
  useEffect(() => {
    if (participants.length < count.current) removeToggle.current?.focus({ preventScroll: true })
    count.current = participants.length
  }, [participants.length])

  const byArrival = participants.toSorted((a, b) => a.joinedAt.localeCompare(b.joinedAt))
  const groups = [
    { title: 'Faltan pagar', color: 'text-owed', players: byArrival.filter((p) => !p.hasPaid) },
    { title: 'Ya pagaron', color: 'text-paid', players: byArrival.filter((p) => p.hasPaid) },
  ]

  return (
    <section aria-labelledby="players-title" className="panel">
      <div className="flex items-center justify-between gap-3 px-4 pt-4 pb-3">
        <h2 id="players-title" className="text-[22px] leading-tight font-bold">Jugadores y pagos</h2>
        {canEdit && participants.length > 0 && (
          <button type="button" ref={removeToggle} onClick={() => setRemoving(!removing)} aria-pressed={removing} className="btn shrink-0 px-3">
            {removing ? 'Listo' : 'Quitar a alguien'}
          </button>
        )}
      </div>
      {participants.length === 0 && <p className="px-4 pb-5 text-soft">Todavía no hay jugadores inscriptos.</p>}
      {canEdit && participants.length > 0 && (
        <p className="px-4 pb-3 text-soft">
          {removing
            ? 'Quitar a alguien libera su lugar y borra los equipos armados.'
            : 'Nivel: juego y físico, 1 a 10. Es privado.'}
        </p>
      )}
      {groups.filter((group) => group.players.length > 0).map((group) => (
        <div key={group.title}>
          <h3 className={`bg-ground px-4 py-2 font-bold ${group.color}`}>{group.title} ({group.players.length})</h3>
          <ul>
            {group.players.map((player) => (
              <Row
                key={player.id}
                player={player}
                canManage={canManage}
                removing={removing && canEdit}
                busy={busyId === player.id}
                owes={match.status === 'Open' || !costSplit ? 'Falta pagar' : `Debe ${formatMoney(costSplit.costPerPlayer)}`}
                onLevel={canEdit ? onLevel : null}
                onPayment={(p) => { lastPaid.current = p.id; onPayment(p) }}
                onRemove={onRemove}
              />
            ))}
          </ul>
        </div>
      ))}
    </section>
  )
}
