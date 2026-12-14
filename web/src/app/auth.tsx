import { useQueryClient } from '@tanstack/react-query'
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { authApi, meApi } from '../api/endpoints'
import type { SessionDto } from '../api/types'
import i18n from '../i18n'
import { sessionStore, type SessionEndReason } from '../lib/session'

interface AuthContextValue {
  session: SessionDto | null
  isAuthenticated: boolean
  /** Why the last session ended, so the login page can explain an expired session. */
  endReason: SessionEndReason | null
  signIn: (session: SessionDto) => Promise<void>
  signOut: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [session, setSession] = useState<SessionDto | null>(sessionStore.get())
  const [endReason, setEndReason] = useState<SessionEndReason | null>(null)

  useEffect(
    () =>
      sessionStore.subscribe((next, reason) => {
        setSession(next)
        if (!next) {
          setEndReason(reason ?? null)
          queryClient.removeQueries({ queryKey: ['me'] })
          queryClient.removeQueries({ queryKey: ['family'] })
          queryClient.removeQueries({ queryKey: ['notifications'] })
        } else setEndReason(null)
      }),
    [queryClient],
  )

  const signIn = useCallback(async (next: SessionDto) => {
    sessionStore.set(next)
    // The account's saved language wins over the browser's after a log in.
    try {
      const settings = await meApi.getSettings()
      if (settings.language !== i18n.language) await i18n.changeLanguage(settings.language)
    } catch {
      /* not critical */
    }
  }, [])

  const signOut = useCallback(async () => {
    try {
      await authApi.logout()
    } catch {
      /* the local session ends regardless */
    }
    sessionStore.clear('logout')
  }, [])

  const value = useMemo(
    () => ({ session, isAuthenticated: !!session, endReason, signIn, signOut }),
    [session, endReason, signIn, signOut],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside <AuthProvider>')
  return ctx
}
