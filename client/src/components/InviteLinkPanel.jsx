import { useEffect, useState } from 'react'
import { createInviteLink, deactivateInviteLink, getInviteLink } from '../api/invitations'
import { useToast } from './useToast'

export default function InviteLinkPanel({ matchId }) {
  const toast = useToast()
  const [link, setLink] = useState(null)
  const [busy, setBusy] = useState(true)

  useEffect(() => {
    getInviteLink(matchId)
      .then(setLink)
      .catch((e) => toast.error(e.message))
      .finally(() => setBusy(false))
  }, [matchId, toast])

  const run = async (action) => {
    setBusy(true)
    try {
      await action()
    } catch (e) {
      toast.error(e.message)
    } finally {
      setBusy(false)
    }
  }

  const url = link && `${window.location.origin}/join/${link.token}`

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(url)
      toast.success('Link copiado.')
    } catch {
      // The browser only allows the clipboard on HTTPS or localhost.
      toast.error('No se pudo copiar. Seleccioná el link y copialo a mano.')
    }
  }

  return (
    <div className="bg-gray-900 rounded-xl p-5 border border-gray-800">
      <h2 className="text-white font-semibold mb-1">Invitar jugadores</h2>
      <p className="text-gray-400 text-sm mb-4">
        Quien tenga el link se anota solo con su nombre, hasta que se llene el partido o llegue la fecha.
      </p>
      {link ? (
        <>
          <label htmlFor="invite-link" className="text-gray-400 text-sm block mb-1">Link de invitación</label>
          <div className="flex flex-col sm:flex-row gap-2">
            <input
              id="invite-link"
              type="text"
              readOnly
              value={url}
              onFocus={(e) => e.target.select()}
              className="flex-1 min-w-0 bg-gray-800 text-white text-sm rounded-lg px-3 py-2 border border-gray-700 focus:border-green-500 focus:outline-none"
            />
            <button
              type="button"
              onClick={copy}
              className="bg-green-700 hover:bg-green-600 text-white text-sm font-semibold px-4 py-2 rounded-lg transition-colors"
            >
              Copiar link
            </button>
            <button
              type="button"
              onClick={() => run(async () => { await deactivateInviteLink(matchId); setLink(null) })}
              disabled={busy}
              className="border border-gray-700 hover:border-red-500 disabled:opacity-50 text-gray-300 text-sm px-4 py-2 rounded-lg transition-colors"
            >
              Desactivar link
            </button>
          </div>
        </>
      ) : (
        <button
          type="button"
          onClick={() => run(async () => setLink(await createInviteLink(matchId)))}
          disabled={busy}
          className="w-full bg-green-700 hover:bg-green-600 disabled:opacity-50 text-white font-semibold py-2.5 rounded-lg transition-colors"
        >
          Crear link de invitación
        </button>
      )}
    </div>
  )
}
