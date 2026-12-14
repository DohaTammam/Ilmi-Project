import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import { RequireAuth } from '../../app/guards'
import { sessionStore } from '../../lib/session'
import { problem, renderRoutes } from '../../test/render'
import { server } from '../../test/server'
import LoginOtpPage from './LoginOtpPage'
import LoginPage from './LoginPage'
import RegisterPage from './RegisterPage'

const session = { sessionId: 's1', userId: 'u1', token: 'secret-token', issuedAt: '2026-12-01T00:00:00Z', expiresAt: '2999-01-01T00:00:00Z' }
const otpSent = { expiresAt: '2999-01-01T00:00:00Z', resendsRemaining: 3 }
const countries = [{ id: 1, nameEn: 'Saudi Arabia', nameAr: 'السعودية', callingCode: '+966', minLength: 9, maxLength: 9, example: '501234567', isDefault: true }]

const loginRoutes = [
  { path: '/login', element: <LoginPage /> },
  { path: '/login/verify', element: <LoginOtpPage /> },
  { path: '/', element: <p>home page</p> },
  { element: <RequireAuth />, children: [{ path: '/account/profile', element: <p>profile page</p> }] },
]

describe('login', () => {
  it('logs in with email + password, then the emailed code, and stores the session', async () => {
    let loginBody: unknown
    let verifyBody: unknown
    server.use(
      http.post('/api/auth/login', async ({ request }) => {
        loginBody = await request.json()
        return HttpResponse.json(otpSent)
      }),
      http.post('/api/auth/login/verify-otp', async ({ request }) => {
        verifyBody = await request.json()
        return HttpResponse.json(session)
      }),
      http.get('/api/me/settings', () => HttpResponse.json({ language: 'en', marketingEmailsOptIn: false, newsletterOptIn: false })),
    )
    renderRoutes(loginRoutes, ['/login'])

    await userEvent.type(await screen.findByLabelText(/^email/i), 'sara@example.com')
    await userEvent.type(screen.getByLabelText(/^password/i), 'correct horse battery')
    await userEvent.click(screen.getByRole('button', { name: /log in/i }))

    expect(await screen.findByText('sara@example.com')).toBeInTheDocument()
    expect(loginBody).toEqual({ email: 'sara@example.com', password: 'correct horse battery' })

    await userEvent.type(screen.getAllByRole('textbox')[0], '4567')
    expect(await screen.findByText('home page')).toBeInTheDocument()
    expect(verifyBody).toEqual({ email: 'sara@example.com', code: '4567' })
    expect(sessionStore.getToken()).toBe('secret-token')
    sessionStore.clear()
  })

  it('shows the backend message for wrong credentials and stays on the page', async () => {
    server.use(http.post('/api/auth/login', () => HttpResponse.json(problem(401, 'auth.invalid_credentials'), { status: 401 })))
    renderRoutes(loginRoutes, ['/login'])
    await userEvent.type(await screen.findByLabelText(/^email/i), 'sara@example.com')
    await userEvent.type(screen.getByLabelText(/^password/i), 'wrong')
    await userEvent.click(screen.getByRole('button', { name: /log in/i }))
    expect(await screen.findByRole('alert')).toHaveTextContent('The email or password is incorrect.')
  })

  it('validates the email format before calling the API', async () => {
    renderRoutes(loginRoutes, ['/login'])
    await userEvent.type(await screen.findByLabelText(/^email/i), 'not-an-email')
    await userEvent.type(screen.getByLabelText(/^password/i), 'x')
    await userEvent.click(screen.getByRole('button', { name: /log in/i }))
    expect(await screen.findByText('Enter a valid email address.')).toBeInTheDocument()
  })

  it('sends guests from a protected page to log in', async () => {
    renderRoutes(loginRoutes, ['/account/profile'])
    expect(await screen.findByRole('heading', { name: /log in/i })).toBeInTheDocument()
  })
})

describe('registration', () => {
  const routes = [
    { path: '/register', element: <RegisterPage /> },
    { path: '/login', element: <p>login page</p> },
  ]

  function mockLookups() {
    server.use(
      http.get('/api/lookups/countries', () => HttpResponse.json(countries)),
      http.get('/api/lookups/disability-types', () => HttpResponse.json([])),
    )
  }

  async function fillUntilEmail(email: string) {
    await userEvent.type(await screen.findByLabelText(/your birthday/i), '2000-05-14')
    await userEvent.click(screen.getByRole('button', { name: /continue/i }))
    await userEvent.type(await screen.findByLabelText(/^first name/i), 'Sara')
    await userEvent.type(screen.getByLabelText(/^last name/i), 'Alharbi')
    await waitFor(() => expect(screen.getByLabelText(/country code/i)).toHaveValue('1'))
    await userEvent.type(screen.getByLabelText(/^phone number/i), '501234567')
    await userEvent.click(screen.getByLabelText(/female/i))
    await userEvent.click(screen.getByRole('checkbox', { name: /i agree/i }))
    await userEvent.click(screen.getByRole('button', { name: /continue/i }))
    await userEvent.type(await screen.findByLabelText(/^email/i), email)
    await userEvent.click(screen.getByRole('button', { name: /send code/i }))
  }

  it('sends every detail in one request, verifies the code and explains the emailed password', async () => {
    mockLookups()
    let requestBody: unknown
    server.use(
      http.post('/api/auth/register/request', async ({ request }) => {
        requestBody = await request.json()
        return HttpResponse.json(otpSent)
      }),
      http.post('/api/auth/register/verify', () =>
        HttpResponse.json({ userId: 'u2', email: 'sara@example.com', passwordEmailed: true }, { status: 201 }),
      ),
    )
    renderRoutes(routes, ['/register'])
    await fillUntilEmail('sara@example.com')

    expect(await screen.findByText(/enter otp code/i)).toBeInTheDocument()
    expect(requestBody).toEqual({
      firstName: 'Sara',
      lastName: 'Alharbi',
      email: 'sara@example.com',
      mobileCountryId: 1,
      mobileNationalNumber: '501234567',
      dateOfBirth: '2000-05-14',
      gender: 'Female',
      newsletterOptIn: false,
      disabilityTypeIds: null,
      language: 'en',
      acceptedTerms: true,
    })

    await userEvent.type(screen.getAllByRole('textbox')[0], '1234')
    expect(await screen.findByText(/your account is ready/i)).toBeInTheDocument()
    expect(screen.getByText(/we sent your password to sara@example.com/i)).toBeInTheDocument()
  })

  it('puts "email already registered" on the email field', async () => {
    mockLookups()
    server.use(http.post('/api/auth/register/request', () => HttpResponse.json(problem(409, 'registration.email_taken'), { status: 409 })))
    renderRoutes(routes, ['/register'])
    await fillUntilEmail('taken@example.com')
    expect(await screen.findByText('This email address is already registered.')).toBeInTheDocument()
    expect(screen.getByLabelText(/^email/i)).toHaveAttribute('aria-invalid', 'true')
  })

  it('sends an age error back to the date of birth step', async () => {
    mockLookups()
    server.use(
      http.post('/api/auth/register/request', () => HttpResponse.json(problem(400, 'registration.under_minimum_age'), { status: 400 })),
    )
    renderRoutes(routes, ['/register'])
    await fillUntilEmail('young@example.com')
    expect(await screen.findByText('You must be at least 13 years old to register.')).toBeInTheDocument()
    expect(screen.getByLabelText(/your birthday/i)).toBeInTheDocument()
  })

  it('checks the mobile length against the selected country', async () => {
    mockLookups()
    renderRoutes(routes, ['/register'])
    await userEvent.type(await screen.findByLabelText(/your birthday/i), '2000-05-14')
    await userEvent.click(screen.getByRole('button', { name: /continue/i }))
    await userEvent.type(await screen.findByLabelText(/^first name/i), 'Sara')
    await userEvent.type(screen.getByLabelText(/^last name/i), 'Alharbi')
    await waitFor(() => expect(screen.getByLabelText(/country code/i)).toHaveValue('1'))
    await userEvent.type(screen.getByLabelText(/^phone number/i), '123')
    await userEvent.click(screen.getByRole('checkbox', { name: /i agree/i }))
    await userEvent.click(screen.getByRole('button', { name: /continue/i }))
    expect(await screen.findByText('Enter 9 to 9 digits.')).toBeInTheDocument()
  })
})
