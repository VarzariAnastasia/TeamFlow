import { Navigate, Outlet, useLocation } from 'react-router'
import { hasSignedOut, useSession } from './session'

/** Shows its child pages only to signed-in users (AC-UI-7). */
export function ProtectedRoute() {
  const session = useSession()
  const location = useLocation()

  if (!session) {
    const from = hasSignedOut() ? undefined : location
    return <Navigate to="/login" state={{ from }} replace />
  }

  return <Outlet />
}
