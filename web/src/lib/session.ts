import type { SessionDto } from '../api/types'

/**
 * The signed-in session. The backend token is opaque (looked up by hash server-side) and a Web session does not time out on
 * inactivity, so it is kept in localStorage until it expires or the server rejects it.
 */
const KEY = 'ilmi.session'

export type SessionEndReason = 'logout' | 'expired'
type Listener = (session: SessionDto | null, reason?: SessionEndReason) => void

const listeners = new Set<Listener>()

function read(): SessionDto | null {
  try {
    const raw = localStorage.getItem(KEY)
    if (!raw) return null
    const session = JSON.parse(raw) as SessionDto
    if (new Date(session.expiresAt).getTime() <= Date.now()) {
      localStorage.removeItem(KEY)
      return null
    }
    return session
  } catch {
    return null
  }
}

let current: SessionDto | null = read()

export const sessionStore = {
  get: () => current,
  getToken: () => current?.token ?? null,
  set(session: SessionDto) {
    current = session
    try {
      localStorage.setItem(KEY, JSON.stringify(session))
    } catch {
      /* storage unavailable: the session lives for this tab only */
    }
    listeners.forEach((l) => l(current))
  },
  clear(reason: SessionEndReason = 'logout') {
    if (!current) return
    current = null
    try {
      localStorage.removeItem(KEY)
    } catch {
      /* ignore */
    }
    listeners.forEach((l) => l(null, reason))
  },
  subscribe(listener: Listener) {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}
