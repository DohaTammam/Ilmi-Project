import axios from 'axios'
import { sessionStore } from '../lib/session'
import { toApiError } from './errors'

/**
 * The single HTTP client. In development the base URL is empty and Vite proxies /api to the backend (vite.config.ts).
 * In other environments set VITE_API_BASE_URL (the backend then needs a CORS policy, or the app must share its origin).
 */
export const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? '',
  headers: { Accept: 'application/json' },
  timeout: 30_000,
})

http.interceptors.request.use((config) => {
  const token = sessionStore.getToken()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

http.interceptors.response.use(
  (response) => response,
  (error) => {
    const apiError = toApiError(error)
    // A rejected session (revoked, expired, logged out elsewhere) ends the local session. Only a session failure counts:
    // the authentication handler answers 401 without a body (-> auth.unauthenticated). Other 401s are business answers,
    // e.g. auth.invalid_credentials for a wrong current password on "change password", and must not log the user out.
    if (apiError.status === 401 && apiError.code === 'auth.unauthenticated' && sessionStore.getToken()) sessionStore.clear('expired')
    return Promise.reject(apiError)
  },
)
