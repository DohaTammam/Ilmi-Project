import { useTranslation } from 'react-i18next'
import { cn } from '../../lib/cn'

export function Spinner({ size = 24, className }: { size?: number; className?: string }) {
  return (
    <span
      aria-hidden="true"
      className={cn('inline-block animate-spin rounded-full border-2 border-current border-e-transparent', className)}
      style={{ width: size, height: size }}
    />
  )
}

export function PageLoader() {
  const { t } = useTranslation()
  return (
    <div role="status" className="flex min-h-[40vh] flex-col items-center justify-center gap-3 text-text-secondary">
      <Spinner size={32} className="text-lavender" />
      <span className="text-sm">{t('common.loading')}</span>
    </div>
  )
}

export function Skeleton({ className }: { className?: string }) {
  return <div aria-hidden="true" className={cn('animate-pulse rounded-s bg-surface-muted', className)} />
}
