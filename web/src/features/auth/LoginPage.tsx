import { zodResolver } from '@hookform/resolvers/zod'
import { LogIn } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { authApi } from '../../api/endpoints'
import { useAuth } from '../../app/auth'
import { AuthScreen } from '../../app/layouts/AuthLayout'
import { useFieldError } from '../../components/forms/useFieldError'
import { Alert, Button, Logo, PasswordField, TextField } from '../../components/ui'
import { applyApiError, v } from '../../lib/forms'
import { useErrorMessage } from '../../lib/i18n-helpers'

const schema = z.object({ email: v.email(), password: v.password() })
type Values = z.infer<typeof schema>

export interface LoginState {
  email?: string
  from?: string
}

/**
 * Step 1 of login (UC003): email + password -> POST /api/auth/login emails a one-time code. The design's "Email or phone"
 * field is email-only because the backend signs in by email. Quick Login / Face ID and social sign-in are not on the web.
 */
export default function LoginPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const location = useLocation()
  const state = (location.state ?? {}) as LoginState
  const { endReason } = useAuth()
  const fieldError = useFieldError()
  const errorMessage = useErrorMessage()
  const [formError, setFormError] = useState<unknown>(null)

  const { register, handleSubmit, setError, formState } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { email: state.email ?? '', password: '' },
  })

  const onSubmit = async (values: Values) => {
    setFormError(null)
    try {
      const otp = await authApi.login(values.email.trim(), values.password)
      navigate('/login/verify', { state: { email: values.email.trim(), from: state.from, expiresAt: otp.expiresAt } })
    } catch (e) {
      setFormError(applyApiError(e, setError, {}))
    }
  }

  return (
    <AuthScreen title={t('auth.login.title')} backTo="/">
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="flex flex-1 flex-col gap-5">
        <div className="mb-4 flex justify-center">
          <Logo size="lg" />
        </div>
        {endReason === 'expired' && <Alert tone="warning">{t('auth.login.sessionEnded')}</Alert>}
        <TextField
          label={t('auth.login.email')}
          type="email"
          inputMode="email"
          autoComplete="username"
          dir="ltr"
          required
          error={fieldError(formState.errors.email)}
          {...register('email')}
        />
        <PasswordField label={t('auth.login.password')} required error={fieldError(formState.errors.password)} {...register('password')} />
        <Link to="/forgot-password" className="self-start font-brand text-xs font-extrabold text-navy uppercase underline underline-offset-4">
          {t('auth.login.forgot')}
        </Link>
        {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
        <Button type="submit" fullWidth loading={formState.isSubmitting} icon={<LogIn size={18} aria-hidden="true" />}>
          {t('auth.login.submit')}
        </Button>
        <p className="mt-auto pt-6 text-center text-sm text-text-secondary">
          {t('auth.login.noAccount')}{' '}
          <Link to="/register" className="font-brand text-xs font-extrabold text-navy uppercase underline underline-offset-4">
            {t('auth.login.register')}
          </Link>
        </p>
      </form>
    </AuthScreen>
  )
}
