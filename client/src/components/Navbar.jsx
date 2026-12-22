import { Link, NavLink, useNavigate } from 'react-router-dom'
import { useAuth } from '../context/useAuth'

const linkClass = ({ isActive }) =>
  `inline-flex items-center min-h-[44px] whitespace-nowrap border-b-4 border-t-4 border-t-transparent ${
    isActive ? 'border-b-sun font-semibold' : 'border-b-transparent hover:border-b-white/50'
  }`

export default function Navbar() {
  const { user, logout, isAdmin } = useAuth()
  const navigate = useNavigate()

  const handleLogout = () => {
    logout()
    navigate('/login')
  }

  return (
    <nav aria-label="Principal" className="bg-grass-dark text-white">
      <div className="max-w-5xl mx-auto px-4 flex items-center justify-between gap-3">
        <Link to="/matches" className="inline-flex items-center min-h-[52px] font-bold text-xl">FulboUY</Link>
        {user && (
          <div className="flex items-center gap-4 sm:gap-6">
            <NavLink to="/matches" end className={linkClass}>Partidos</NavLink>
            <NavLink to="/profile" className={linkClass}>Mi Perfil</NavLink>
            <span className="hidden md:inline">{user.email}</span>
            {isAdmin && <span className="hidden sm:inline font-semibold text-sun">Admin</span>}
            <button onClick={handleLogout} className="min-h-[44px] hover:underline underline-offset-4">Salir</button>
          </div>
        )}
      </div>
    </nav>
  )
}
