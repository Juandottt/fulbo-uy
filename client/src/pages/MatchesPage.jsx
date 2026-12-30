import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { getMatches } from '../api/matches'
import { FormError } from '../components/Form'
import MatchStatus from '../components/match/MatchStatus'
import { SkeletonCard, SlowNotice } from '../components/Spinner'
import { formatDate, formatMoney } from '../utils/format'

function MatchCard({ match }) {
  const missing = match.maxPlayers - match.participantCount

  return (
    <Link to={`/matches/${match.id}`} className="block bg-white border border-rule hover:border-grass rounded-xl p-4">
      <div className="flex items-start justify-between gap-3">
        <h2 className="text-xl leading-tight font-bold min-w-0 break-words">{match.location}</h2>
        <MatchStatus status={match.status} />
      </div>
      <p className="text-soft mt-1 mb-3">{formatDate(match.date, 'medium')}</p>
      <div aria-hidden="true" className="h-2 rounded-full bg-rule overflow-hidden mb-2">
        <div className="h-full bg-grass" style={{ width: `${(match.participantCount / match.maxPlayers) * 100}%` }} />
      </div>
      <p className="flex justify-between gap-3">
        <span>
          {match.participantCount} / {match.maxPlayers} jugadores
          {match.status === 'Open' && missing > 0 && (missing === 1 ? ', falta 1' : `, faltan ${missing}`)}
        </span>
        <strong>{formatMoney(match.fieldCost)}</strong>
      </p>
    </Link>
  )
}

export default function MatchesPage() {
  const [matches, setMatches] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    getMatches()
      .then(setMatches)
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false))
  }, [])

  return (
    <div className="px-4 sm:px-0 pt-5 sm:pt-0">
      <div className="flex items-center justify-between gap-3 mb-5">
        <h1 className="text-[28px] leading-tight font-bold">Partidos</h1>
        <Link to="/matches/new" className="btn btn-primary">+ Nuevo partido</Link>
      </div>

      <FormError message={error} />

      {loading ? (
        <div className="space-y-3">
          <SlowNotice label="Cargando..." />
          <div className="grid gap-3 sm:grid-cols-2">
            {[1, 2, 3, 4].map((i) => <SkeletonCard key={i} />)}
          </div>
        </div>
      ) : !error && matches.length === 0 ? (
        <div className="pitch rounded-xl p-2.5 text-white text-center">
          <div className="border-[3px] border-white/70 rounded px-4 py-14">
            <p className="text-xl font-bold mb-1">No hay partidos disponibles</p>
            <p>Creá el primero y compartí el link con tu grupo.</p>
          </div>
        </div>
      ) : (
        <div className="grid gap-3 sm:grid-cols-2">
          {matches.map((match) => <MatchCard key={match.id} match={match} />)}
        </div>
      )}
    </div>
  )
}
