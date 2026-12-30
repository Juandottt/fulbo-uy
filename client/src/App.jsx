import { BrowserRouter, Routes, Route, Navigate, Link } from 'react-router-dom'
import { AuthProvider } from './context/AuthContext'
import { ToastProvider } from './components/Toast'
import PrivateRoute from './components/PrivateRoute'
import Navbar from './components/Navbar'
import LoginPage from './pages/LoginPage'
import RegisterPage from './pages/RegisterPage'
import JoinPage from './pages/JoinPage'
import ProfilePage from './pages/ProfilePage'
import MatchesPage from './pages/MatchesPage'
import PrivacyPage from './pages/PrivacyPage'
import MatchDetailPage from './pages/MatchDetailPage'
import CreateMatchPage from './pages/CreateMatchPage'

function Layout({ children }) {
  return (
    <div className="min-h-screen">
      <Navbar />
      <main className="max-w-5xl mx-auto sm:px-4 pb-6 sm:pt-6">{children}</main>
      <footer className="max-w-5xl mx-auto px-4 pb-4">
        <Link to="/privacidad" className="link">Aviso de privacidad</Link>
      </footer>
    </div>
  )
}

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <ToastProvider>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/join/:token" element={<JoinPage />} />
          <Route path="/privacidad" element={<PrivacyPage />} />
          <Route path="/matches" element={
            <PrivateRoute><Layout><MatchesPage /></Layout></PrivateRoute>
          } />
          <Route path="/matches/new" element={
            <PrivateRoute><Layout><CreateMatchPage /></Layout></PrivateRoute>
          } />
          <Route path="/matches/:id" element={
            <PrivateRoute><Layout><MatchDetailPage /></Layout></PrivateRoute>
          } />
          <Route path="/profile" element={
            <PrivateRoute><Layout><ProfilePage /></Layout></PrivateRoute>
          } />
          <Route path="*" element={<Navigate to="/matches" replace />} />
        </Routes>
        </ToastProvider>
      </AuthProvider>
    </BrowserRouter>
  )
}
