import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './auth'

/** Pages that need a session. Guests (or an expired session) go to log in and come back afterwards. */
export function RequireAuth() {
  const { isAuthenticated } = useAuth()
  const location = useLocation()
  if (!isAuthenticated) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />
  return <Outlet />
}

/** Log in / register / password reset: a signed-in user goes home. */
export function GuestOnly() {
  const { isAuthenticated } = useAuth()
  if (isAuthenticated) return <Navigate to="/" replace />
  return <Outlet />
}
