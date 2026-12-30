import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { register as apiRegister } from '../api/auth'
import { Field, FormError, SubmitButton } from '../components/Form'
import PitchLayout from '../components/PitchLayout'
import PrivacyConsent from '../components/PrivacyConsent'

export default function RegisterPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [accepted, setAccepted] = useState(false)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const navigate = useNavigate()

  const handleSubmit = async (e) => {
    e.preventDefault()
    setError('')
    setLoading(true)
    try {
      await apiRegister(email, password)
      navigate('/login')
    } catch (err) {
      setError(err.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <PitchLayout>
      <form onSubmit={handleSubmit} className="space-y-4">
        <h2 className="text-2xl font-bold">Crear cuenta</h2>
        <FormError message={error} />
        <Field
          id="email"
          label="Email"
          type="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          required
          autoComplete="email"
        />
        <Field
          id="password"
          label="Contraseña (mín. 8 caracteres)"
          type="password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          required
          minLength={8}
          autoComplete="new-password"
        />
        <PrivacyConsent
          stored="Guardamos tu email y los partidos que organices o juegues."
          label="Tengo 18 años o más y acepto el aviso, también que mis datos se guarden en Sudáfrica."
          checked={accepted}
          onChange={setAccepted}
        />
        <SubmitButton busy={loading} busyLabel="Registrando...">Registrarse</SubmitButton>
        <p className="text-center">¿Ya tenés cuenta? <Link to="/login" className="link">Iniciá sesión</Link></p>
      </form>
    </PitchLayout>
  )
}
