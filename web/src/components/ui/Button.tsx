import { forwardRef, type ButtonHTMLAttributes, type ReactNode } from 'react'
import { Link, type LinkProps } from 'react-router-dom'
import { cn } from '../../lib/cn'
import { Spinner } from './Spinner'

export type ButtonVariant = 'primary' | 'secondary' | 'outline' | 'ghost' | 'danger' | 'link'
export type ButtonSize = 'md' | 'sm'

/** Figma "button/M": ExtraBold brand font, uppercase, 56px high, radius 12. Primary is the sky-blue action. */
export function buttonClasses(variant: ButtonVariant = 'primary', size: ButtonSize = 'md', fullWidth = false) {
  return cn(
    'inline-flex items-center justify-center gap-2 font-brand font-extrabold uppercase tracking-wide transition-colors',
    'disabled:cursor-not-allowed aria-disabled:cursor-not-allowed',
    variant !== 'link' && (size === 'md' ? 'h-14 rounded-s px-6 text-sm' : 'h-10 rounded-s px-4 text-xs'),
    {
      primary:
        'bg-sky text-navy hover:bg-sky-hover disabled:bg-surface-muted disabled:text-text-disabled disabled:border disabled:border-border-disabled',
      secondary: 'bg-surface-action-secondary text-navy hover:bg-navy/15 disabled:text-text-disabled',
      outline: 'border border-border-strong bg-surface text-navy hover:bg-surface-muted disabled:text-text-disabled',
      ghost: 'text-navy hover:bg-surface-muted disabled:text-text-disabled',
      danger: 'bg-error text-white hover:bg-error/90 disabled:opacity-50',
      link: 'text-xs text-navy underline underline-offset-4 hover:text-lavender disabled:text-text-disabled',
    }[variant],
    fullWidth && 'w-full',
  )
}

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant
  size?: ButtonSize
  fullWidth?: boolean
  loading?: boolean
  icon?: ReactNode
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(function Button(
  { variant = 'primary', size = 'md', fullWidth, loading, icon, className, children, disabled, type = 'button', ...rest },
  ref,
) {
  return (
    <button
      ref={ref}
      type={type}
      className={cn(buttonClasses(variant, size, fullWidth), className)}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      {...rest}
    >
      {loading ? <Spinner size={18} /> : icon}
      {children}
    </button>
  )
})

export interface ButtonLinkProps extends LinkProps {
  variant?: ButtonVariant
  size?: ButtonSize
  fullWidth?: boolean
  icon?: ReactNode
}

export function ButtonLink({ variant = 'primary', size = 'md', fullWidth, icon, className, children, ...rest }: ButtonLinkProps) {
  return (
    <Link className={cn(buttonClasses(variant, size, fullWidth), className)} {...rest}>
      {icon}
      {children}
    </Link>
  )
}

export interface IconButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  label: string
  tone?: 'muted' | 'light' | 'plain'
}

/** The round 40px icon button from the screen headers (back, close). */
export const IconButton = forwardRef<HTMLButtonElement, IconButtonProps>(function IconButton(
  { label, tone = 'muted', className, children, type = 'button', ...rest },
  ref,
) {
  return (
    <button
      ref={ref}
      type={type}
      aria-label={label}
      title={label}
      className={cn(
        'inline-flex size-10 shrink-0 items-center justify-center rounded-full transition-colors',
        tone === 'muted' && 'bg-surface-muted text-navy hover:bg-border-disabled',
        tone === 'light' && 'bg-white/15 text-white hover:bg-white/25',
        tone === 'plain' && 'text-navy hover:bg-surface-muted',
        className,
      )}
      {...rest}
    >
      {children}
    </button>
  )
})
