import { useCallback, useEffect, useState } from 'react'
import { SESSION_REJECTED } from '../api/client'
import { AuthContext } from './useAuth'

// Read while creating the state, so PrivateRoute already sees the saved session on the first render.
function readStoredUser() {
  try {
    return localStorage.getItem('token') ? JSON.parse(localStorage.getItem('user')) : null
  } catch {
    return null
  }
}

export function AuthProvider({ children }) {
  const [user, setUser] = useState(readStoredUser)

  const login = (userData, token) => {
    localStorage.setItem('token', token)
    localStorage.setItem('user', JSON.stringify(userData))
    setUser(userData)
  }

  const logout = useCallback(() => {
    localStorage.removeItem('token')
    localStorage.removeItem('user')
    setUser(null)
  }, [])

  useEffect(() => {
    window.addEventListener(SESSION_REJECTED, logout)
    return () => window.removeEventListener(SESSION_REJECTED, logout)
  }, [logout])

  const isAdmin = user?.role === 'Admin'

  return (
    <AuthContext.Provider value={{ user, login, logout, isAdmin }}>
      {children}
    </AuthContext.Provider>
  )
}
