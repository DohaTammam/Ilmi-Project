import { useTranslation } from 'react-i18next'
import { cn } from '../../lib/cn'

/**
 * Placeholder wordmark. The real ilmi logo asset is in the Figma file (Look&Feel / login screen) and should be exported
 * into src/assets and used here; it was not downloaded because of the Figma Starter plan MCP call limits.
 */
export function Logo({ size = 'md', className }: { size?: 'sm' | 'md' | 'lg'; className?: string }) {
  const { t } = useTranslation()
  return (
    <span
      role="img"
      aria-label={t('common.appName')}
      className={cn(
        'inline-flex items-center justify-center rounded-[22%] bg-navy font-brand font-extrabold text-white',
        size === 'sm' && 'size-10 text-sm',
        size === 'md' && 'size-14 text-lg',
        size === 'lg' && 'size-28 text-3xl',
        className,
      )}
    >
      ilmi
    </span>
  )
}
