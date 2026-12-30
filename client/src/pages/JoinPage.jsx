import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { getInvitation, joinAsGuest, joinAsPlayer } from '../api/invitations'
import { Field, FormError, SubmitButton } from '../components/Form'
import PitchLayout from '../components/PitchLayout'
import PrivacyConsent from '../components/PrivacyConsent'
import { PageSpinner } from '../components/Spinner'
import { useAuth } from '../context/useAuth'
import { formatDate } from '../utils/format'

export default function JoinPage() {
  const { token } = useParams()
  const { user } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()

  const [invitation, setInvitation] = useState(null)
  const [name, setName] = useState('')
  const [accepted, setAccepted] = useState(false)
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
    <PitchLayout titleTag="p">
      {loading ? <PageSpinner /> : (
        <div className="space-y-4">
          {invitation && (
            <div>
              <p className="text-soft">Te invitaron a jugar en</p>
              <h1 className="text-[28px] leading-tight font-bold break-words">{invitation.location}</h1>
              <p className="mt-1">{formatDate(invitation.date)}</p>
              {!joinedName && (
                <p className="mt-1 font-semibold text-paid">
                  {invitation.participantCount} / {invitation.maxPlayers} jugadores
                </p>
              )}
            </div>
          )}
          <FormError message={error} />
          {joinedName && (
            <p role="status" className="rounded-lg bg-paid px-4 py-3 text-xl font-semibold text-white break-words">
              ¡Listo, {joinedName}! Ya estás en el partido.
            </p>
          )}
          {invitation && !joinedName && (
            <>
              {user && (
                <button type="button" onClick={handlePlayer} disabled={joining} className="btn btn-primary w-full">
                  Unirme con mi cuenta
                </button>
              )}
              <form onSubmit={handleGuest} className="space-y-4">
                <Field
                  id="name"
                  label="Tu nombre"
                  type="text"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  required
                  maxLength={100}
                  autoComplete="name"
                />
                <PrivacyConsent
                  stored="Guardamos tu nombre, tu equipo, si pagaste y el nivel que te ponga el organizador."
                  label={user
                    ? 'Esta persona tiene 18 años o más, leyó el aviso y acepta, también que sus datos se guarden en Sudáfrica.'
                    : 'Tengo 18 años o más y acepto el aviso, también que mis datos se guarden en Sudáfrica.'}
                  checked={accepted}
                  onChange={setAccepted}
                />
                <SubmitButton busy={joining} busyLabel="Anotando..." className={user ? '' : 'btn-primary'}>
                  {user ? 'Anotar a un invitado' : 'Anotarme'}
                </SubmitButton>
              </form>
              {!user && (
                <p className="text-center">
                  ¿Tenés cuenta?{' '}
                  <Link to="/login" state={{ from: location.pathname }} className="link">Iniciá sesión</Link>
                </p>
              )}
            </>
          )}
        </div>
      )}
    </PitchLayout>
  )
}
