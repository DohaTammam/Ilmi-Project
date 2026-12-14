import { ChevronLeft, ChevronRight } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router-dom'
import { cn } from '../../lib/cn'
import { IconButton } from './Button'

/** Back chevron that mirrors in RTL. */
export function BackIcon({ size = 20 }: { size?: number }) {
  return <ChevronLeft size={size} className="rtl:rotate-180" aria-hidden="true" />
}
export function ForwardIcon({ size = 20 }: { size?: number }) {
  return <ChevronRight size={size} className="rtl:rotate-180" aria-hidden="true" />
}

export function BackButton({ to }: { to?: string }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  return (
    <IconButton label={t('common.back')} onClick={() => (to ? navigate(to) : navigate(-1))}>
      <BackIcon />
    </IconButton>
  )
}

/** Screen header: round back button, centred uppercase title, optional action on the end side (Figma "topContainer"). */
export function PageHeader({ title, back, backTo, action }: { title: string; back?: boolean; backTo?: string; action?: ReactNode }) {
  return (
    <header className="mb-6 grid grid-cols-[2.5rem_1fr_2.5rem] items-center gap-2 md:mb-8 md:flex md:gap-4">
      <div>{back && <BackButton to={backTo} />}</div>
      <h1 className="text-center font-brand text-sm font-extrabold tracking-wide uppercase md:text-start md:text-3xl md:normal-case md:tracking-normal">
        {title}
      </h1>
      <div className="flex justify-end md:ms-auto">{action}</div>
    </header>
  )
}

/** Content width for app pages: full width on phones, a readable column on larger screens. */
export function Page({ children, width = 'default', className }: { children: ReactNode; width?: 'narrow' | 'default' | 'wide'; className?: string }) {
  return (
    <div
      className={cn(
        'mx-auto w-full px-4 py-6 md:px-8 md:py-10',
        width === 'narrow' && 'max-w-2xl',
        width === 'default' && 'max-w-4xl',
        width === 'wide' && 'max-w-7xl',
        className,
      )}
    >
      {children}
    </div>
  )
}

/** Centred heading + description at the top of an auth / wizard step ("Date of birth", "Sign up"…). */
export function StepHeading({ heading, description }: { heading: string; description?: string }) {
  return (
    <div className="text-center">
      <h2 className="font-brand text-2xl font-extrabold md:text-3xl">{heading}</h2>
      {description && <p className="mt-2 text-text-secondary">{description}</p>}
    </div>
  )
}

export function SectionTitle({ children, action }: { children: ReactNode; action?: ReactNode }) {
  return (
    <div className="mb-3 flex items-end justify-between gap-4">
      <h2 className="font-brand text-lg font-extrabold text-text-primary md:text-xl">{children}</h2>
      {action}
    </div>
  )
}

export function Card({ children, className }: { children: ReactNode; className?: string }) {
  return <div className={cn('overflow-hidden rounded-s bg-surface-muted', className)}>{children}</div>
}

interface ListRowProps {
  label: string
  value?: ReactNode
  icon?: ReactNode
  to?: string
  onClick?: () => void
  trailing?: ReactNode
  badge?: ReactNode
}

/** A row in a grouped card list ("My Profile" fields, "My account" menu). Renders a link, a button or plain content. */
export function ListRow({ label, value, icon, to, onClick, trailing, badge }: ListRowProps) {
  const content = (
    <>
      {icon && (
        <span aria-hidden="true" className="flex size-9 shrink-0 items-center justify-center rounded-full bg-surface text-lavender">
          {icon}
        </span>
      )}
      <span className="flex min-w-0 flex-1 flex-col">
        <span className={cn(value !== undefined ? 'text-xs text-text-secondary' : 'text-base text-text-primary')}>{label}</span>
        {value !== undefined && <span className="truncate text-base text-text-primary">{value}</span>}
      </span>
      {badge}
      {trailing ?? ((to || onClick) && <ForwardIcon />)}
    </>
  )
  const classes =
    'flex w-full items-center gap-3 border-b border-surface px-4 py-3 text-start last:border-b-0 min-h-14'
  if (to)
    return (
      <Link to={to} className={cn(classes, 'hover:bg-border-disabled/60')}>
        {content}
      </Link>
    )
  if (onClick)
    return (
      <button type="button" onClick={onClick} className={cn(classes, 'hover:bg-border-disabled/60')}>
        {content}
      </button>
    )
  return <div className={classes}>{content}</div>
}

/** The segmented progress bar of the registration wizard. */
export function ProgressSteps({ current, total, label }: { current: number; total: number; label: string }) {
  return (
    <div role="progressbar" aria-label={label} aria-valuemin={1} aria-valuemax={total} aria-valuenow={current} className="flex gap-1.5">
      {Array.from({ length: total }, (_, i) => (
        <span key={i} className={cn('h-1.5 flex-1 rounded-full', i < current ? 'bg-lavender' : 'bg-surface-muted')} />
      ))}
    </div>
  )
}

export function Badge({ children, tone = 'lavender' }: { children: ReactNode; tone?: 'lavender' | 'navy' | 'muted' }) {
  return (
    <span
      className={cn(
        'inline-flex h-6 items-center rounded-full px-2.5 text-xs font-bold whitespace-nowrap',
        tone === 'lavender' && 'bg-lavender-50 text-lavender',
        tone === 'navy' && 'bg-navy text-white',
        tone === 'muted' && 'bg-surface-muted text-text-secondary',
      )}
    >
      {children}
    </span>
  )
}
