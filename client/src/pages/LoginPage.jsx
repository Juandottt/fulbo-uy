import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { login as apiLogin } from '../api/auth'
import { useAuth } from '../context/useAuth'
import { Field, FormError, SubmitButton } from '../components/Form'
import PitchLayout from '../components/PitchLayout'

export default function LoginPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const handleSubmit = async (e) => {
    e.preventDefault()
    setError('')
    setLoading(true)
    try {
      const data = await apiLogin(email, password)
      login({ userId: data.userId, email: data.email, role: data.role }, data.token)
      navigate(location.state?.from ?? '/matches')
    } catch (err) {
      setError(err.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <PitchLayout>
      <form onSubmit={handleSubmit} className="space-y-4">
        <h2 className="text-2xl font-bold">Iniciar sesión</h2>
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
          label="Contraseña"
          type="password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          required
          autoComplete="current-password"
        />
        <SubmitButton busy={loading} busyLabel="Ingresando...">Ingresar</SubmitButton>
        <p className="text-center">¿No tenés cuenta? <Link to="/register" className="link">Registrate</Link></p>
      </form>
    </PitchLayout>
  )
}
