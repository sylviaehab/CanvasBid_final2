import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../hooks/useAuth.js'

export default function AppShell() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = async () => {
    await logout()
    navigate('/')
  }

  return (
    <div className="app-shell">
      <header className="navbar">
        <div className="container nav-inner">
          <div className="brand">CanvasBid</div>
          <nav className="nav-links">
            <NavLink to="/" className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}>
              Home
            </NavLink>
            <NavLink
              to="/artworks"
              className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
            >
              Explore
            </NavLink>
            {user?.role === 'Buyer' && (
              <NavLink
                to="/watchlist"
                className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
              >
                Watchlist
              </NavLink>
            )}
            {user && (
              <NavLink
                to="/notifications"
                className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
              >
                Notifications
              </NavLink>
            )}
            {user?.role === 'Artist' && (
              <NavLink
                to="/dashboard/artist"
                className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
              >
                Artist Studio
              </NavLink>
            )}
            {user?.role === 'Admin' && (
              <NavLink
                to="/dashboard/admin"
                className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
              >
                Admin
              </NavLink>
            )}
          </nav>
          <div className="nav-actions">
            {user ? (
              <>
                <NavLink
                  to="/profile"
                  className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
                >
                  {user.username}
                </NavLink>
                <button className="button ghost" type="button" onClick={handleLogout}>
                  Sign out
                </button>
              </>
            ) : (
              <>
                <NavLink to="/login" className="button ghost">
                  Login
                </NavLink>
                <NavLink to="/register" className="button primary">
                  Register
                </NavLink>
              </>
            )}
          </div>
        </div>
      </header>
      <main className="container page">
        <Outlet />
      </main>
      <footer className="footer">
        <div className="container">Curated auctions for bold collectors and fearless artists.</div>
      </footer>
    </div>
  )
}
