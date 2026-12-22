import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { login as apiLogin } from '../api/auth'
import { useAuth } from '../context/useAuth'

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
    <div className="min-h-screen bg-gray-950 flex items-center justify-center px-4">
      <div className="w-full max-w-sm">
        <h1 className="text-3xl font-bold text-green-400 text-center mb-8">⚽ FulboUY</h1>
        <form onSubmit={handleSubmit} className="bg-gray-900 rounded-xl p-6 border border-gray-800 space-y-4">
          <h2 className="text-white font-semibold text-lg">Iniciar sesión</h2>
          {error && <p role="alert" className="text-red-400 text-sm bg-red-900/20 px-3 py-2 rounded">{error}</p>}
          <div>
            <label htmlFor="email" className="text-gray-400 text-sm block mb-1">Email</label>
            <input
              id="email"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
              className="w-full bg-gray-800 text-white rounded-lg px-3 py-2 border border-gray-700 focus:border-green-500 focus:outline-none"
            />
          </div>
          <div>
            <label htmlFor="password" className="text-gray-400 text-sm block mb-1">Contraseña</label>
            <input
              id="password"
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              required
              className="w-full bg-gray-800 text-white rounded-lg px-3 py-2 border border-gray-700 focus:border-green-500 focus:outline-none"
            />
          </div>
          <button
            type="submit"
            disabled={loading}
            className="w-full bg-green-600 hover:bg-green-500 disabled:opacity-50 text-white font-semibold py-2.5 rounded-lg transition-colors flex items-center justify-center gap-2"
          >
            {loading && (
              <span className="inline-block h-4 w-4 rounded-full border-2 border-white/30 border-t-white animate-spin" />
            )}
            {loading ? 'Ingresando...' : 'Ingresar'}
          </button>
          <p className="text-gray-500 text-sm text-center">
            ¿No tenés cuenta?{' '}
            <Link to="/register" className="inline-block py-1 text-green-400 hover:underline">Registrate</Link>
          </p>
        </form>
      </div>
    </div>
  )
}
