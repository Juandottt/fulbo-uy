import { useEffect, useState, useCallback } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  getMatch, getParticipants, joinMatch, getTeams,
  balanceTeams, getCostSplit, confirmPayment, undoPayment,
  setParticipantLevel, removeParticipant, swapPlayers,
} from '../api/matches'
import { useAuth } from '../context/useAuth'
import { useToast } from '../components/useToast'
import { PageSpinner } from '../components/Spinner'
import InviteLinkPanel from '../components/InviteLinkPanel'
import MatchStatus from '../components/match/MatchStatus'
import MoneySummary from '../components/match/MoneySummary'
import PlayerList from '../components/match/PlayerList'
import TeamsPitch from '../components/match/TeamsPitch'
import { formatDate } from '../utils/format'
import { shareTeams } from '../utils/teamsImage'
import { withTransition } from '../utils/transition'

export default function MatchDetailPage() {
  const { id } = useParams()
  const { user, isAdmin } = useAuth()
  const toast = useToast()

  const [match, setMatch] = useState(null)
  const [participants, setParticipants] = useState([])
  const [loading, setLoading] = useState(true)
  const [joining, setJoining] = useState(false)
  const [teams, setTeams] = useState(null)
  const [costSplit, setCostSplit] = useState(null)
  const [balancing, setBalancing] = useState(false)
  const [busyId, setBusyId] = useState(null)
  const [swapPick, setSwapPick] = useState(null)

  const load = useCallback(async () => {
    try {
      const [m, p, t] = await Promise.all([getMatch(id), getParticipants(id), getTeams(id)])
      // The API answers 400 to the cost split of a match without participants.
      const cs = p.length > 0 ? await getCostSplit(id) : null
      setMatch(m)
      setParticipants(p)
      setTeams(t)
      setCostSplit(cs)
    } catch (e) {
      toast.error(e.message)
    } finally {
      setLoading(false)
    }
  }, [id, toast])

  useEffect(() => { load() }, [load])

  const handleJoin = async () => {
    setJoining(true)
    try {
      await joinMatch(id)
      toast.success('¡Te inscribiste al partido!')
      await load()
    } catch (e) {
      toast.error(e.message)
    } finally {
      setJoining(false)
    }
  }

  const handleBalanceTeams = async () => {
    setBalancing(true)
    try {
      const result = await balanceTeams(id)
      withTransition(() => {
        setTeams(result)
        setSwapPick(null)
      })
      toast.success('Equipos balanceados correctamente.')
    } catch (e) {
      toast.error(e.message)
    } finally {
      setBalancing(false)
    }
  }

  const handlePayment = async (player) => {
    setBusyId(player.id)
    try {
      const updated = await (player.hasPaid ? undoPayment : confirmPayment)(id, player.id)
      setParticipants((current) => current.map((p) => (p.id === player.id ? { ...p, hasPaid: updated.hasPaid } : p)))
      setCostSplit(await getCostSplit(id))
      toast.success(updated.hasPaid ? 'Pago confirmado.' : 'Pago deshecho.')
    } catch (e) {
      toast.error(e.message)
    } finally {
      setBusyId(null)
    }
  }

  const handleLevel = async (participantId, level) => {
    try {
      const updated = await setParticipantLevel(id, participantId, level)
      setParticipants((current) => current.map((p) => (p.id === participantId ? updated : p)))
      setTeams(await getTeams(id))
      toast.success('Nivel guardado.')
    } catch (e) {
      toast.error(e.message)
    }
  }

  // The first tap picks a player; a second one on the other team swaps them.
  const handleSwapPick = async (player) => {
    if (!swapPick || swapPick.teamNumber === player.teamNumber) {
      setSwapPick(swapPick?.id === player.id ? null : player)
      return
    }
    setSwapPick(null)
    try {
      const result = await swapPlayers(id, swapPick.id, player.id)
      withTransition(() => setTeams(result))
      toast.success(`${swapPick.playerName} y ${player.playerName} cambiaron de equipo.`)
    } catch (e) {
      toast.error(e.message)
    }
  }

  const handleRemove = async (player) => {
    const hasTeams = teams?.team1.players.length > 0
    const teamsNote = hasTeams ? ' Los equipos se borran y hay que armarlos de nuevo.' : ''
    if (!window.confirm(`¿Quitar a ${player.playerName} del partido? Su lugar queda libre.${teamsNote}`)) return
    setBusyId(player.id)
    setSwapPick(null)
    try {
      await removeParticipant(id, player.id)
      toast.success('Jugador quitado. Su lugar quedó libre.')
      await load()
    } catch (e) {
      toast.error(e.message)
    } finally {
      setBusyId(null)
    }
  }

  const handleShare = async () => {
    try {
      await shareTeams(match, teams)
    } catch {
      toast.error('No se pudo crear la imagen de los equipos.')
    }
  }

  if (loading) return <PageSpinner />
  if (!match) return <p role="alert" className="text-owed font-semibold text-center py-12">Partido no encontrado.</p>

  // Presentation only: the API decides who can manage the match.
  const canManage = isAdmin || match.organizerId === user?.userId
  const isJoined = participants.some((p) => p.userId === user?.userId)
  const isOpen = match.status === 'Open'
  const canChangeTeams = canManage && match.status === 'Full'
  const levels = canManage ? Object.fromEntries(participants.map((p) => [p.id, p.level])) : null

  return (
    <div className="lg:grid lg:grid-cols-2 lg:gap-6 lg:items-start">
      <div className="sm:space-y-6">
        <div className="panel p-4 pt-1">
          <div className="flex items-center justify-between gap-3">
            <Link to="/matches" className="link">← Partidos</Link>
            <MatchStatus status={match.status} />
          </div>
          <h1 className="text-[28px] leading-tight font-bold break-words">{match.location}</h1>
          <p className="text-soft mb-4">
            {formatDate(match.date)}
            <span className="block">{match.participantCount}/{match.maxPlayers} jugadores</span>
          </p>
          <MoneySummary match={match} costSplit={costSplit} />
          {isOpen && !isJoined && (
            <button type="button" onClick={handleJoin} disabled={joining} className="btn btn-primary w-full mt-5">
              {joining ? 'Inscribiendo...' : 'Unirme al partido'}
            </button>
          )}
          {isJoined && <p className="mt-4 font-semibold text-paid">✓ Ya estás inscripto</p>}
        </div>
        {canManage && isOpen && <InviteLinkPanel matchId={id} />}
        {!isOpen && (
          <TeamsPitch
            teams={teams}
            levels={levels}
            picked={swapPick}
            onPick={canChangeTeams ? handleSwapPick : null}
            onBalance={canChangeTeams ? handleBalanceTeams : null}
            balancing={balancing}
            onShare={handleShare}
          />
        )}
      </div>
      <div className="sm:mt-6 lg:mt-0">
        <PlayerList
          match={match}
          participants={participants}
          costSplit={costSplit}
          canManage={canManage}
          busyId={busyId}
          onLevel={handleLevel}
          onPayment={handlePayment}
          onRemove={handleRemove}
        />
      </div>
    </div>
  )
}
