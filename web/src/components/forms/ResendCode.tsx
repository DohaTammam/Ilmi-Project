import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useErrorMessage } from '../../lib/i18n-helpers'
import { Button } from '../ui/Button'
import { useToast } from '../ui/Toast'

/**
 * UX countdown before the "Resend code" link is enabled. It mirrors UsersIdentity:Security:OtpResendCooldownSeconds so
 * users are not invited to click into a guaranteed error; the backend remains the authority (otp.resend_cooldown).
 */
export const RESEND_COOLDOWN_SECONDS = 60

interface ResendCodeProps {
  onResend: () => Promise<{ resendsRemaining: number }>
}

/** Render with `key={issuedAt}` to restart the countdown when a new code was issued elsewhere. */
export function ResendCode({ onResend }: ResendCodeProps) {
  const { t } = useTranslation()
  const toast = useToast()
  const errorMessage = useErrorMessage()
  const [seconds, setSeconds] = useState(RESEND_COOLDOWN_SECONDS)
  const [busy, setBusy] = useState(false)
  const [remaining, setRemaining] = useState<number | null>(null)

  useEffect(() => {
    if (seconds <= 0) return
    const id = window.setTimeout(() => setSeconds((s) => s - 1), 1000)
    return () => window.clearTimeout(id)
  }, [seconds])

  const resend = async () => {
    setBusy(true)
    try {
      const result = await onResend()
      setRemaining(result.resendsRemaining)
      setSeconds(RESEND_COOLDOWN_SECONDS)
      toast(t('otp.resent'), 'success')
    } catch (e) {
      toast(errorMessage(e), 'error')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="flex items-center justify-between gap-3 text-xs text-text-secondary">
      <span aria-live="polite">
        {seconds > 0 ? t('otp.resendIn', { seconds }) : remaining !== null ? t('otp.resendsLeft', { count: remaining }) : ''}
      </span>
      <Button variant="link" onClick={resend} disabled={seconds > 0 || busy || remaining === 0} loading={busy}>
        {t('otp.resend')}
      </Button>
    </div>
  )
}
