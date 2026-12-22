import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { getInvitation, joinAsGuest, joinAsPlayer } from '../api/invitations'
import { PageSpinner } from '../components/Spinner'
import { useAuth } from '../context/useAuth'

export default function JoinPage() {
  const { token } = useParams()
  const { user } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()

  const [invitation, setInvitation] = useState(null)
  const [name, setName] = useState('')
  const [joinedName, setJoinedName] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [joining, setJoining] = useState(false)

  useEffect(() => {
    getInvitation(token)
      .then(setInvitation)
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false))
  }, [token])

  const join = async (action) => {
    setError('')
    setJoining(true)
    try {
      await action()
    } catch (e) {
      setError(e.message)
    } finally {
      setJoining(false)
    }
  }

  const handleGuest = (e) => {
    e.preventDefault()
    join(async () => setJoinedName((await joinAsGuest(token, name)).playerName))
  }

  const handlePlayer = () =>
    join(async () => navigate(`/matches/${(await joinAsPlayer(token)).matchId}`))

  return (
    <div className="min-h-screen bg-gray-950 flex items-center justify-center px-4">
      <main className="w-full max-w-sm">
        <p className="text-3xl font-bold text-green-400 text-center mb-8">⚽ FulboUY</p>
        {loading ? <PageSpinner /> : (
          <div className="bg-gray-900 rounded-xl p-6 border border-gray-800 space-y-4">
            {invitation && (
              <div>
                <p className="text-gray-400 text-sm">Te invitaron a jugar en</p>
                <h1 className="text-white font-semibold text-xl">{invitation.location}</h1>
                <p className="text-gray-400 text-sm mt-1">
                  {new Date(invitation.date).toLocaleString('es-UY', { dateStyle: 'full', timeStyle: 'short' })}
                </p>
                {!joinedName && (
                  <p className="text-green-400 text-sm mt-1">
                    {invitation.participantCount} / {invitation.maxPlayers} jugadores
                  </p>
                )}
              </div>
            )}
            {error && <p role="alert" className="text-red-400 text-sm bg-red-900/20 px-3 py-2 rounded">{error}</p>}
            {joinedName && (
              <p role="status" className="text-green-400 bg-green-900/20 border border-green-700/30 px-3 py-2 rounded-lg">
                ¡Listo, {joinedName}! Ya estás en el partido.
              </p>
            )}
            {invitation && !joinedName && (
              <>
                {user && (
                  <button
                    type="button"
                    onClick={handlePlayer}
                    disabled={joining}
                    className="w-full bg-green-600 hover:bg-green-500 disabled:opacity-50 text-white font-semibold py-2.5 rounded-lg transition-colors"
                  >
                    Unirme con mi cuenta
                  </button>
                )}
                <form onSubmit={handleGuest} className="space-y-4">
                  <div>
                    <label htmlFor="name" className="text-gray-400 text-sm block mb-1">Tu nombre</label>
                    <input
                      id="name"
                      type="text"
                      value={name}
                      onChange={(e) => setName(e.target.value)}
                      required
                      maxLength={100}
                      autoComplete="name"
                      className="w-full bg-gray-800 text-white rounded-lg px-3 py-2 border border-gray-700 focus:border-green-500 focus:outline-none"
                    />
                  </div>
                  <button
                    type="submit"
                    disabled={joining}
                    className={`w-full disabled:opacity-50 text-white font-semibold py-2.5 rounded-lg transition-colors ${
                      user ? 'border border-gray-700 hover:border-green-500' : 'bg-green-600 hover:bg-green-500'
                    }`}
                  >
                    {user ? 'Anotar a un invitado' : 'Anotarme'}
                  </button>
                </form>
                {!user && (
                  <p className="text-gray-400 text-sm text-center">
                    ¿Tenés cuenta?{' '}
                    <Link to="/login" state={{ from: location.pathname }} className="inline-block py-1 text-green-400 hover:underline">
                      Iniciá sesión
                    </Link>
                  </p>
                )}
              </>
            )}
          </div>
        )}
      </main>
    </div>
  )
}
