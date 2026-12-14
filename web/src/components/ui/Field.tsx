import { Eye, EyeOff } from 'lucide-react'
import {
  forwardRef,
  useId,
  useState,
  type InputHTMLAttributes,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react'
import { useTranslation } from 'react-i18next'
import { cn } from '../../lib/cn'

/**
 * Figma "inputField": 56px, radius 12, 1px border, the label sitting on the top border ("Email", "Full name *").
 * Error state turns the border and helper text red.
 */
interface FieldShellProps {
  id: string
  label: string
  required?: boolean
  error?: string
  hint?: string
  counter?: string
  className?: string
  children: ReactNode
}

export function FieldShell({ id, label, required, error, hint, counter, className, children }: FieldShellProps) {
  return (
    <div className={cn('flex flex-col gap-1', className)}>
      <div className="relative">
        <label
          htmlFor={id}
          className={cn(
            'pointer-events-none absolute -top-2 start-3 z-10 bg-surface px-1 text-xs leading-4',
            error ? 'text-error' : 'text-text-secondary',
          )}
        >
          {label}
          {required && (
            <span aria-hidden="true" className="text-error">
              {' '}
              *
            </span>
          )}
        </label>
        {children}
      </div>
      {(error || hint || counter) && (
        <div className="flex justify-between gap-2 px-1 text-xs leading-4">
          <span id={`${id}-msg`} className={error ? 'text-error' : 'text-text-secondary'} role={error ? 'alert' : undefined}>
            {error ?? hint}
          </span>
          {counter && <span className="shrink-0 text-text-secondary">{counter}</span>}
        </div>
      )}
    </div>
  )
}

export const controlClasses = (error?: string) =>
  cn(
    'w-full rounded-s border bg-surface px-4 text-base text-text-primary placeholder:text-text-disabled',
    'focus:outline-none focus:ring-2 focus:ring-lavender/40 disabled:bg-surface-muted disabled:text-text-disabled',
    error ? 'border-error' : 'border-border hover:border-border-strong focus:border-navy',
  )

export interface TextFieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string
  error?: string
  hint?: string
  endAdornment?: ReactNode
}

export const TextField = forwardRef<HTMLInputElement, TextFieldProps>(function TextField(
  { label, error, hint, endAdornment, required, className, id: idProp, ...rest },
  ref,
) {
  const autoId = useId()
  const id = idProp ?? autoId
  return (
    <FieldShell id={id} label={label} required={required} error={error} hint={hint} className={className}>
      <input
        ref={ref}
        id={id}
        aria-invalid={!!error || undefined}
        aria-describedby={error || hint ? `${id}-msg` : undefined}
        aria-required={required || undefined}
        className={cn(controlClasses(error), 'h-14', endAdornment && 'pe-12')}
        {...rest}
      />
      {endAdornment && <div className="absolute inset-y-0 end-2 flex items-center">{endAdornment}</div>}
    </FieldShell>
  )
})

export const PasswordField = forwardRef<HTMLInputElement, Omit<TextFieldProps, 'type' | 'endAdornment'>>(function PasswordField(
  props,
  ref,
) {
  const { t } = useTranslation()
  const [visible, setVisible] = useState(false)
  return (
    <TextField
      ref={ref}
      type={visible ? 'text' : 'password'}
      autoComplete="current-password"
      endAdornment={
        <button
          type="button"
          onClick={() => setVisible((v) => !v)}
          aria-label={visible ? t('auth.login.hidePassword') : t('auth.login.showPassword')}
          aria-pressed={visible}
          className="flex size-10 items-center justify-center rounded-full text-text-secondary hover:bg-surface-muted"
        >
          {visible ? <EyeOff size={20} /> : <Eye size={20} />}
        </button>
      }
      {...props}
    />
  )
})

export interface SelectFieldProps extends SelectHTMLAttributes<HTMLSelectElement> {
  label: string
  error?: string
  hint?: string
}

export const SelectField = forwardRef<HTMLSelectElement, SelectFieldProps>(function SelectField(
  { label, error, hint, required, className, id: idProp, children, ...rest },
  ref,
) {
  const autoId = useId()
  const id = idProp ?? autoId
  return (
    <FieldShell id={id} label={label} required={required} error={error} hint={hint} className={className}>
      <select
        ref={ref}
        id={id}
        aria-invalid={!!error || undefined}
        aria-describedby={error || hint ? `${id}-msg` : undefined}
        className={cn(controlClasses(error), 'h-14 appearance-none bg-[length:16px] pe-10')}
        {...rest}
      >
        {children}
      </select>
      <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 end-4 flex items-center text-text-secondary">
        ▾
      </span>
    </FieldShell>
  )
})

export interface TextAreaFieldProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  label: string
  error?: string
  hint?: string
  counter?: string
}

export const TextAreaField = forwardRef<HTMLTextAreaElement, TextAreaFieldProps>(function TextAreaField(
  { label, error, hint, counter, required, className, id: idProp, ...rest },
  ref,
) {
  const autoId = useId()
  const id = idProp ?? autoId
  return (
    <FieldShell id={id} label={label} required={required} error={error} hint={hint} counter={counter} className={className}>
      <textarea
        ref={ref}
        id={id}
        aria-invalid={!!error || undefined}
        aria-describedby={error || hint ? `${id}-msg` : undefined}
        className={cn(controlClasses(error), 'min-h-36 resize-y py-4')}
        {...rest}
      />
    </FieldShell>
  )
})
