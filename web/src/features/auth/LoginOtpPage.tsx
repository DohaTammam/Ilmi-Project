import { useTranslation } from 'react-i18next'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { authApi } from '../../api/endpoints'
import { useAuth } from '../../app/auth'
import { AuthScreen } from '../../app/layouts/AuthLayout'
import { OtpStep } from '../../components/forms/OtpStep'
import type { LoginState } from './LoginPage'

/** Step 2 of login: the emailed code -> POST /api/auth/login/verify-otp returns the session token. */
export default function LoginOtpPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { signIn } = useAuth()
  const state = (useLocation().state ?? {}) as LoginState
  if (!state.email) return <Navigate to="/login" replace />
  const email = state.email

  return (
    <AuthScreen title={t('auth.loginOtp.title')} onBack={() => navigate('/login', { state: { email, from: state.from } })}>
      <OtpStep
        email={email}
        onSubmit={async (code) => {
          const session = await authApi.verifyLoginOtp(email, code)
          await signIn(session)
          navigate(state.from && state.from.startsWith('/') ? state.from : '/', { replace: true })
        }}
        onResend={() => authApi.resendOtp('Login', email)}
      />
    </AuthScreen>
  )
}
