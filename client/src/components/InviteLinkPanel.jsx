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
    <section aria-labelledby="invite-title" className="panel p-4 max-sm:border-t-8 max-sm:border-ground">
      <h2 id="invite-title" className="text-[22px] leading-tight font-bold mb-1">Invitar jugadores</h2>
      <p className="text-soft mb-3">
        Quien tenga el link se anota solo con su nombre, hasta que se llene el partido o llegue la fecha.
      </p>
      {link ? (
        <>
          <label htmlFor="invite-link" className="block mb-1 font-semibold">Link de invitación</label>
          <input id="invite-link" type="text" readOnly value={url} onFocus={(e) => e.target.select()} className="input" />
          <div className="flex flex-wrap gap-2 mt-3">
            <button type="button" onClick={copy} className="btn btn-primary flex-1">Copiar link</button>
            <button
              type="button"
              onClick={() => run(async () => { await deactivateInviteLink(matchId); setLink(null) })}
              disabled={busy}
              className="btn flex-1"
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
          className="btn btn-primary w-full"
        >
          Crear link de invitación
        </button>
      )}
    </section>
  )
}
