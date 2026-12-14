import { http as mswHttp, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { sessionStore } from '../lib/session'
import { server } from '../test/server'
import { http } from './client'
import { ApiError } from './errors'

const session = { sessionId: 's', userId: 'u', token: 'tok', issuedAt: '2026-01-01T00:00:00Z', expiresAt: '2999-01-01T00:00:00Z' }

describe('API client errors', () => {
  it('turns RFC 7807 problem details into an ApiError with the backend code', async () => {
    server.use(
      mswHttp.post('/api/auth/login', () =>
        HttpResponse.json({ status: 401, title: 'auth.invalid_credentials', detail: 'The email or password is incorrect.', code: 'auth.invalid_credentials' }, { status: 401 }),
      ),
    )
    const error = await http.post('/api/auth/login', {}).catch((e) => e)
    expect(error).toBeInstanceOf(ApiError)
    expect(error).toMatchObject({ status: 401, code: 'auth.invalid_credentials', detail: 'The email or password is incorrect.' })
  })

  it('reports a network failure as code "network"', async () => {
    server.use(mswHttp.get('/api/me', () => HttpResponse.error()))
    const error = await http.get('/api/me').catch((e) => e)
    expect(error).toMatchObject({ code: 'network', isNetwork: true })
  })

  it('sends the bearer token and ends the session on an authentication 401 (no body)', async () => {
    sessionStore.set(session)
    let auth: string | null = null
    server.use(
      mswHttp.get('/api/me', ({ request }) => {
        auth = request.headers.get('authorization')
        return new HttpResponse(null, { status: 401 })
      }),
    )
    await http.get('/api/me').catch(() => undefined)
    expect(auth).toBe('Bearer tok')
    expect(sessionStore.get()).toBeNull()
  })

  it('keeps the session on a business 401 such as a wrong current password', async () => {
    sessionStore.set(session)
    server.use(
      mswHttp.post('/api/auth/password/change', () =>
        HttpResponse.json({ status: 401, code: 'auth.invalid_credentials', title: 'auth.invalid_credentials' }, { status: 401 }),
      ),
    )
    await http.post('/api/auth/password/change', {}).catch(() => undefined)
    expect(sessionStore.get()).not.toBeNull()
    sessionStore.clear()
  })
})
