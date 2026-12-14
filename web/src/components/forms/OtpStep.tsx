import { useState, type FormEvent, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { toApiError } from '../../api/errors'
import { useErrorMessage } from '../../lib/i18n-helpers'
import { Button } from '../ui/Button'
import { Alert } from '../ui/Feedback'
import { OTP_LENGTH, OtpInput } from '../ui/OtpInput'
import { ResendCode } from './ResendCode'

interface OtpStepProps {
  heading?: string
  description?: string
  email: string
  submitLabel?: string
  onSubmit: (code: string) => Promise<void>
  onResend?: () => Promise<{ resendsRemaining: number }>
  issuedAt?: number
  footer?: ReactNode
}

/** "Enter OTP code — We sent a code to: …" with the code boxes, Confirm and Resend (registration, login, reset, family). */
export function OtpStep({ heading, description, email, submitLabel, onSubmit, onResend, issuedAt, footer }: OtpStepProps) {
  const { t } = useTranslation()
  const errorMessage = useErrorMessage()
  const [code, setCode] = useState('')
  const [error, setError] = useState<unknown>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (e?: FormEvent, value = code) => {
    e?.preventDefault()
    if (value.length !== OTP_LENGTH || busy) return
    setBusy(true)
    setError(null)
    try {
      await onSubmit(value)
    } catch (err) {
      setError(err)
      if (toApiError(err).code === 'otp.invalid_or_expired') setCode('')
    } finally {
      setBusy(false)
    }
  }

  const codeError = error ? toApiError(error).code.startsWith('otp.') : false

  return (
    <form onSubmit={submit} className="flex flex-col gap-6" noValidate>
      <div className="text-center">
        <h2 className="font-brand text-2xl font-extrabold md:text-3xl">{heading ?? t('otp.heading')}</h2>
        <p className="mt-2 text-text-secondary">{description ?? t('otp.sentTo')}</p>
        <p className="font-bold break-all" dir="ltr">
          {email}
        </p>
      </div>
      <OtpInput value={code} onChange={setCode} onComplete={(v) => void submit(undefined, v)} error={codeError} disabled={busy} />
      {!!error && <Alert tone="error">{errorMessage(error)}</Alert>}
      <Button type="submit" fullWidth loading={busy} disabled={code.length !== OTP_LENGTH}>
        {submitLabel ?? t('common.confirm')}
      </Button>
      {onResend && <ResendCode key={issuedAt} onResend={onResend} />}
      {footer}
    </form>
  )
}
