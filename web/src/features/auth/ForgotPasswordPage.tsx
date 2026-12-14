import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { useLocation, useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { authApi } from '../../api/endpoints'
import { AuthScreen } from '../../app/layouts/AuthLayout'
import { useFieldError } from '../../components/forms/useFieldError'
import { Alert, Button, StepHeading, TextField } from '../../components/ui'
import { applyApiError, v } from '../../lib/forms'
import { useErrorMessage } from '../../lib/i18n-helpers'

const schema = z.object({ email: v.email() })

/** Forgot password: POST /api/auth/password/forgot (always 204, so unknown emails are not revealed), then the reset screen. */
export default function ForgotPasswordPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const fieldError = useFieldError()
  const errorMessage = useErrorMessage()
  const [formError, setFormError] = useState<unknown>(null)
  const initialEmail = ((useLocation().state ?? {}) as { email?: string }).email ?? ''
  const { register, handleSubmit, setError, formState } = useForm({ resolver: zodResolver(schema), defaultValues: { email: initialEmail } })

  const onSubmit = async ({ email }: { email: string }) => {
    setFormError(null)
    try {
      await authApi.forgotPassword(email.trim())
      navigate('/reset-password', { state: { email: email.trim() } })
    } catch (e) {
      setFormError(applyApiError(e, setError, {}))
    }
  }

  return (
    <AuthScreen title={t('auth.forgot.title')} backTo="/login">
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="flex flex-1 flex-col">
        <div className="flex flex-1 flex-col gap-6">
          <StepHeading heading={t('auth.forgot.heading')} description={t('auth.forgot.description')} />
          <TextField label={t('auth.forgot.email')} type="email" autoComplete="email" dir="ltr" required error={fieldError(formState.errors.email)} {...register('email')} />
          {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
        </div>
        <Button type="submit" fullWidth loading={formState.isSubmitting} className="mt-8">
          {t('auth.forgot.submit')}
        </Button>
      </form>
    </AuthScreen>
  )
}
