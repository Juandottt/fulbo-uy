import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { createMatch } from '../api/matches'
import { Field, SubmitButton } from '../components/Form'
import { useToast } from '../components/useToast'
import { formatMoney } from '../utils/format'

export default function CreateMatchPage() {
  const navigate = useNavigate()
  const toast = useToast()
  const [form, setForm] = useState({
    location: '',
    date: '',
    fieldCost: '',
    maxPlayers: 10,
  })
  const [loading, setLoading] = useState(false)

  const set = (field) => (e) => setForm((f) => ({ ...f, [field]: e.target.value }))

  const handleSubmit = async (e) => {
    e.preventDefault()
    setLoading(true)
    try {
      const match = await createMatch({
        location: form.location,
        date: new Date(form.date).toISOString(),
        fieldCost: parseFloat(form.fieldCost),
        maxPlayers: parseInt(form.maxPlayers),
      })
      toast.success('Partido creado correctamente.')
      navigate(`/matches/${match.id}`)
    } catch (err) {
      toast.error(err.message)
    } finally {
      setLoading(false)
    }
  }

  const each = parseFloat(form.fieldCost) / form.maxPlayers

  return (
    <div className="panel p-4 pt-1 max-w-md mx-auto">
      <Link to="/matches" className="link">← Partidos</Link>
      <h1 className="text-[28px] leading-tight font-bold mb-4">Nuevo partido</h1>
      <form onSubmit={handleSubmit} className="space-y-4">
        <Field
          id="location"
          label="Lugar"
          type="text"
          value={form.location}
          onChange={set('location')}
          required
          placeholder="Complejo Urbano - Cancha 3"
        />
        <Field id="date" label="Fecha y hora" type="datetime-local" value={form.date} onChange={set('date')} required />
        <Field
          id="fieldCost"
          label="Precio de la cancha ($)"
          type="number"
          inputMode="decimal"
          value={form.fieldCost}
          onChange={set('fieldCost')}
          required
          min="1"
          step="0.01"
          placeholder="2000"
        />
        <div>
          <label htmlFor="maxPlayers" className="block font-semibold">
            Máximo de jugadores: <span className="text-2xl font-bold">{form.maxPlayers}</span>
          </label>
          <input
            id="maxPlayers"
            type="range"
            value={form.maxPlayers}
            onChange={set('maxPlayers')}
            min="10"
            max="22"
            step="2"
            className="w-full h-11 accent-grass"
          />
          <p className="text-soft">10 para fútbol 5, 14 para fútbol 7, 22 para fútbol 11.</p>
        </div>
        {each > 0 && <p aria-live="polite">Cada jugador transfiere <strong>{formatMoney(each)}</strong>.</p>}
        <SubmitButton busy={loading} busyLabel="Creando...">Crear partido</SubmitButton>
      </form>
    </div>
  )
}
