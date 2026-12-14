import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { authApi } from '../../api/endpoints'
import { toApiError } from '../../api/errors'
import { AuthScreen } from '../../app/layouts/AuthLayout'
import { useFieldError } from '../../components/forms/useFieldError'
import { ResendCode } from '../../components/forms/ResendCode'
import { Alert, Button, OTP_LENGTH, OtpInput, PasswordField, StepHeading, useToast } from '../../components/ui'
import { applyApiError, v } from '../../lib/forms'
import { useErrorMessage } from '../../lib/i18n-helpers'

const schema = z
  .object({ newPassword: v.password(), confirmPassword: z.string().min(1, 'validation.required') })
  .refine((x) => x.newPassword === x.confirmPassword, { path: ['confirmPassword'], message: 'validation.passwordsMismatch' })
type Values = z.infer<typeof schema>

/**
 * Reset password: the emailed code, then the new password; both go to POST /api/auth/password/reset in one call (the backend
 * checks the code there). A wrong code sends the user back to the code boxes.
 */
export default function ResetPasswordPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const toast = useToast()
  const fieldError = useFieldError()
  const errorMessage = useErrorMessage()
  const email = ((useLocation().state ?? {}) as { email?: string }).email
  const [step, setStep] = useState<'code' | 'password'>('code')
  const [code, setCode] = useState('')
  const [codeError, setCodeError] = useState<unknown>(null)
  const [formError, setFormError] = useState<unknown>(null)
  const { register, handleSubmit, setError, formState } = useForm<Values>({ resolver: zodResolver(schema) })

  if (!email) return <Navigate to="/forgot-password" replace />

  const onSubmit = async (values: Values) => {
    setFormError(null)
    try {
      await authApi.resetPassword(email, code, values.newPassword)
      toast(t('auth.reset.success'))
      navigate('/login', { replace: true, state: { email } })
    } catch (e) {
      if (toApiError(e).code.startsWith('otp.')) {
        setCodeError(e)
        setCode('')
        setStep('code')
        return
      }
      setFormError(applyApiError(e, setError, { 'password.policy': 'newPassword' }))
    }
  }

  if (step === 'code')
    return (
      <AuthScreen title={t('auth.forgot.title')} backTo="/forgot-password">
        <form
          noValidate
          className="flex flex-1 flex-col gap-6"
          onSubmit={(e) => {
            e.preventDefault()
            if (code.length === OTP_LENGTH) setStep('password')
          }}
        >
          <div className="text-center">
            <h2 className="font-brand text-2xl font-extrabold md:text-3xl">{t('auth.reset.heading')}</h2>
            <p className="mt-2 text-text-secondary">{t('auth.reset.enterCode')}</p>
            <p dir="ltr" className="font-bold break-all">
              {email}
            </p>
          </div>
          <OtpInput value={code} onChange={setCode} onComplete={() => setStep('password')} error={!!codeError} />
          {!!codeError && <Alert tone="error">{errorMessage(codeError)}</Alert>}
          <ResendCode onResend={() => authApi.resendOtp('PasswordReset', email)} />
          <Button type="submit" fullWidth disabled={code.length !== OTP_LENGTH} className="mt-auto">
            {t('common.confirm')}
          </Button>
        </form>
      </AuthScreen>
    )

  return (
    <AuthScreen title={t('auth.forgot.title')} onBack={() => setStep('code')}>
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="flex flex-1 flex-col">
        <div className="flex flex-1 flex-col gap-5">
          <StepHeading heading={t('auth.reset.newHeading')} />
          <PasswordField
            label={t('auth.reset.newPassword')}
            autoComplete="new-password"
            required
            hint={t('auth.reset.passwordHint')}
            error={fieldError(formState.errors.newPassword)}
            {...register('newPassword')}
          />
          <PasswordField
            label={t('auth.reset.confirmPassword')}
            autoComplete="new-password"
            required
            error={fieldError(formState.errors.confirmPassword)}
            {...register('confirmPassword')}
          />
          {!!formError && <Alert tone="error">{errorMessage(formError)}</Alert>}
        </div>
        <Button type="submit" fullWidth loading={formState.isSubmitting} className="mt-8">
          {t('auth.reset.submit')}
        </Button>
      </form>
    </AuthScreen>
  )
}
