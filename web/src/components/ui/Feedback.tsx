import { AlertCircle, CheckCircle2, Info, Inbox, RefreshCw } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { cn } from '../../lib/cn'
import { useErrorMessage } from '../../lib/i18n-helpers'
import { Button } from './Button'

type Tone = 'error' | 'success' | 'info' | 'warning'

const toneClasses: Record<Tone, string> = {
  error: 'border-error/30 bg-error-50 text-error',
  success: 'border-success/40 bg-success-50 text-success',
  info: 'border-navy/15 bg-surface-action-secondary text-navy',
  warning: 'border-warning/30 bg-warning-50 text-warning',
}
const toneIcon: Record<Tone, ReactNode> = {
  error: <AlertCircle size={20} />,
  success: <CheckCircle2 size={20} />,
  info: <Info size={20} />,
  warning: <AlertCircle size={20} />,
}

/** Inline banner, as in the Figma "OTP code has been sent." success message. */
export function Alert({ tone = 'info', children, className }: { tone?: Tone; children: ReactNode; className?: string }) {
  return (
    <div
      role={tone === 'error' ? 'alert' : 'status'}
      className={cn('flex items-start gap-3 rounded-s border px-4 py-3 text-sm', toneClasses[tone], className)}
    >
      <span aria-hidden="true" className="mt-px shrink-0">
        {toneIcon[tone]}
      </span>
      <div className="text-text-primary">{children}</div>
    </div>
  )
}

export function EmptyState({ title, text, icon, action }: { title: string; text?: string; icon?: ReactNode; action?: ReactNode }) {
  return (
    <div className="flex flex-col items-center gap-3 rounded-m bg-surface-muted px-6 py-12 text-center">
      <span aria-hidden="true" className="flex size-16 items-center justify-center rounded-full bg-surface text-lavender">
        {icon ?? <Inbox size={28} />}
      </span>
      <p className="font-brand text-lg font-bold text-text-primary">{title}</p>
      {text && <p className="max-w-sm text-sm text-text-secondary">{text}</p>}
      {action}
    </div>
  )
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const { t } = useTranslation()
  const message = useErrorMessage()
  return (
    <div role="alert" className="flex flex-col items-center gap-3 rounded-m border border-error/20 bg-error-50 px-6 py-10 text-center">
      <AlertCircle size={32} className="text-error" aria-hidden="true" />
      <p className="font-brand text-lg font-bold">{t('errors.title')}</p>
      <p className="max-w-md text-sm text-text-secondary">{message(error)}</p>
      {onRetry && (
        <Button variant="outline" size="sm" onClick={onRetry} icon={<RefreshCw size={16} />}>
          {t('common.retry')}
        </Button>
      )}
    </div>
  )
}
