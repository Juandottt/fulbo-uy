import { useEffect, useRef } from 'react'
import { sortByName } from '../../utils/format'
import Spinner from '../Spinner'

function Chip({ player, level, picked, onPick }) {
  const style = { viewTransitionName: `player-${player.id}` }
  const color = player.teamNumber === 2 ? 'bg-sun' : 'bg-white'
  const base = `inline-flex items-center gap-2 max-w-full min-h-[44px] rounded-3xl text-ink font-semibold text-left leading-tight ${color}`
  const name = <span className="min-w-0 break-words">{player.playerName}</span>

  if (level == null) return <span style={style} className={`${base} px-4`}>{name}</span>

  const content = (
    <>
      <span className="sr-only">Nivel </span>
      <span className="grid place-items-center h-[34px] w-[34px] shrink-0 rounded-full bg-ink text-white font-bold">{level}</span>
      {name}
    </>
  )
  if (!onPick) return <span style={style} className={`${base} pl-1 pr-3.5`}>{content}</span>
  return (
    <button
      type="button"
      id={`pick-${player.id}`}
      style={style}
      onClick={() => onPick(player)}
      aria-pressed={picked}
      className={`${base} pl-1 pr-3.5 ${picked ? 'ring-4 ring-[#ff7a59]' : ''}`}
    >
      {content}
      <span className="sr-only">cambiar de equipo</span>
    </button>
  )
}

/**
 * The pitch only groups people: names flow in alphabetical order, so no place on it means a
 * position, a formation or a goalkeeper. Levels are only there for whoever manages the match.
 */
export default function TeamsPitch({ teams, levels, picked, onPick, onBalance, balancing, onShare }) {
  const lastPick = useRef(null)

  // A swapped player's button is drawn again in the other team, so the keyboard has to follow it.
  useEffect(() => {
    if (!lastPick.current) return
    document.getElementById(`pick-${lastPick.current}`)?.focus({ preventScroll: true })
    lastPick.current = null
  }, [teams])

  const pick = onPick && ((player) => {
    lastPick.current = player.id
    onPick(player)
  })
  const hasTeams = teams && (teams.team1.players.length > 0 || teams.team2.players.length > 0)

  const half = (team, position) => (
    <div className={position}>
      <div className="flex items-baseline justify-between gap-2 px-2 pb-3 text-lg font-semibold">
        <h3>Equipo {team.teamNumber}</h3>
        <p>Nivel total <span className="text-[26px] font-bold">{team.totalSkill}</span></p>
      </div>
      <ul className="flex flex-wrap justify-center gap-2">
        {sortByName(team.players).map((player) => (
          <li key={player.id} className="max-w-full">
            <Chip player={player} level={levels?.[player.id]} picked={picked?.id === player.id} onPick={pick} />
          </li>
        ))}
      </ul>
    </div>
  )

  return (
    <section aria-labelledby="teams-title" className="pitch text-white p-2.5 lg:rounded-xl">
      <h2 id="teams-title" className="sr-only">Equipos</h2>
      {hasTeams ? (
        <div className="border-[3px] border-white/70 rounded">
          {half(teams.team1, 'px-1.5 pt-3 pb-9')}
          <div className="relative border-t-[3px] border-white/70">
            <p className="absolute left-1/2 top-0 -translate-x-1/2 -translate-y-1/2 whitespace-nowrap rounded-full border-[3px] border-white/70 bg-grass-dark px-4 py-1.5 font-semibold">
              <span className="sr-only">Diferencia de nivel entre los equipos: </span>
              <span aria-hidden="true">Diferencia </span>
              <span className="text-[22px] font-bold">{teams.skillDifference}</span>
            </p>
            {half(teams.team2, 'px-1.5 pt-9 pb-3')}
          </div>
        </div>
      ) : (
        <p className="border-[3px] border-white/70 rounded px-4 py-14 text-center text-lg">
          Los equipos aún no fueron balanceados.
        </p>
      )}

      {hasTeams && onPick && (
        <p aria-live="polite" className="px-2 pt-3">
          {picked
            ? `Elegí con quién del otro equipo cambia ${picked.playerName}.`
            : 'Para un cambio, tocá uno de cada equipo.'}
          {teams.modifiedByOrganizer && ' Estos equipos no son los que propuso la app. Para volver a esos, balanceá de nuevo.'}
        </p>
      )}
      {(onBalance || hasTeams) && (
        <div className="flex flex-wrap gap-2 p-2 pt-3">
          {onBalance && (
            <button type="button" onClick={onBalance} disabled={balancing} className="btn border-white flex-1 px-1 whitespace-nowrap">
              {balancing && <Spinner />}
              {balancing ? 'Balanceando...' : 'Balancear equipos'}
            </button>
          )}
          {hasTeams && (
            <button type="button" onClick={onShare} className="btn border-white bg-transparent text-white hover:bg-white/10 flex-1 px-1 whitespace-nowrap">
              Compartir equipos
            </button>
          )}
        </div>
      )}
    </section>
  )
}
