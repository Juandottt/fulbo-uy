import { useEffect, useState } from 'react'
import { getMyProfile, createProfile, updateProfile } from '../api/players'
import { Field, SubmitButton } from '../components/Form'
import { useToast } from '../components/useToast'
import { PageSpinner } from '../components/Spinner'

const ATTRS = [
  { key: 'speed', label: 'Velocidad' },
  { key: 'defense', label: 'Defensa' },
  { key: 'passing', label: 'Pase' },
  { key: 'shooting', label: 'Definición' },
]

function SkillSlider({ id, label, value, onChange }) {
  return (
    <div>
      <div className="flex justify-between items-baseline">
        <label htmlFor={id} className="font-semibold">{label}</label>
        <span aria-hidden="true" className="text-2xl font-bold">{value}</span>
      </div>
      <input
        id={id}
        type="range"
        min="1"
        max="10"
        value={value}
        onChange={(e) => onChange(parseInt(e.target.value))}
        className="w-full h-11 accent-grass"
      />
    </div>
  )
}

export default function ProfilePage() {
  const toast = useToast()
  const [profile, setProfile] = useState(null)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  const [form, setForm] = useState({
    name: '',
    speed: 5,
    defense: 5,
    passing: 5,
    shooting: 5,
  })

  useEffect(() => {
    getMyProfile()
      .then((p) => {
        setProfile(p)
        setForm({ name: p.name, speed: p.speed, defense: p.defense, passing: p.passing, shooting: p.shooting })
      })
      .catch(() => setProfile(null))
      .finally(() => setLoading(false))
  }, [])

  const average = ((form.speed + form.defense + form.passing + form.shooting) / 4).toFixed(2)
  const setAttr = (key) => (val) => setForm((f) => ({ ...f, [key]: val }))

  const handleSubmit = async (e) => {
    e.preventDefault()
    if (!form.name.trim()) { toast.error('El nombre no puede estar vacío.'); return }
    setSaving(true)
    try {
      if (profile) {
        const updated = await updateProfile(profile.id, form)
        setProfile(updated)
        toast.success('Perfil actualizado correctamente.')
      } else {
        const created = await createProfile(form)
        setProfile(created)
        toast.success('Perfil creado correctamente.')
      }
    } catch (err) {
      toast.error(err.message)
    } finally {
      setSaving(false)
    }
  }

  if (loading) return <PageSpinner />

  return (
    <div className="panel p-4 max-w-md mx-auto">
      <h1 className="text-[28px] leading-tight font-bold mb-4">Mi perfil futbolístico</h1>
      <form onSubmit={handleSubmit} className="space-y-3">
        <Field
          id="name"
          label="Nombre en la cancha"
          type="text"
          value={form.name}
          onChange={(e) => setForm((f) => ({ ...f, name: e.target.value }))}
          required
          placeholder="Juan el Rápido"
        />
        <p className="text-soft pt-2">
          Puntuate del 1 al 10. Es solo para vos: los equipos se arman con el nivel que pone el organizador.
        </p>
        {ATTRS.map(({ key, label }) => (
          <SkillSlider key={key} id={key} label={label} value={form[key]} onChange={setAttr(key)} />
        ))}
        <p className="flex justify-between items-baseline border-t border-rule pt-3 pb-2">
          <span className="font-semibold">Promedio de habilidades</span>
          <strong className="text-3xl">{average}</strong>
        </p>
        <SubmitButton busy={saving} busyLabel="Guardando...">{profile ? 'Actualizar perfil' : 'Crear perfil'}</SubmitButton>
      </form>
    </div>
  )
}
