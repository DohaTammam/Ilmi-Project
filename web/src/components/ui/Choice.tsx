import { Check } from 'lucide-react'
import { forwardRef, useId, type InputHTMLAttributes, type ReactNode } from 'react'
import { cn } from '../../lib/cn'

interface CheckboxProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> {
  label: ReactNode
  error?: string
}

/** The navy square checkbox from the registration "I agree to…" row. */
export const Checkbox = forwardRef<HTMLInputElement, CheckboxProps>(function Checkbox({ label, error, className, id: idProp, ...rest }, ref) {
  const autoId = useId()
  const id = idProp ?? autoId
  return (
    <div className={cn('flex flex-col gap-1', className)}>
      <div className="flex items-start gap-3">
        <span className="relative mt-0.5 inline-flex size-5 shrink-0">
          <input
            ref={ref}
            id={id}
            type="checkbox"
            aria-invalid={!!error || undefined}
            className="peer size-5 cursor-pointer appearance-none rounded-xs border border-border-strong checked:border-navy checked:bg-navy"
            {...rest}
          />
          <Check size={14} strokeWidth={3} aria-hidden="true" className="pointer-events-none absolute inset-0.5 m-auto hidden text-white peer-checked:block" />
        </span>
        <label htmlFor={id} className="cursor-pointer text-sm leading-5 text-text-secondary">
          {label}
        </label>
      </div>
      {error && (
        <span role="alert" className="ps-8 text-xs text-error">
          {error}
        </span>
      )}
    </div>
  )
})

interface SwitchProps {
  checked: boolean
  onChange: (checked: boolean) => void
  label: string
  description?: string
  disabled?: boolean
}

export function Switch({ checked, onChange, label, description, disabled }: SwitchProps) {
  const id = useId()
  return (
    <div className="flex items-center justify-between gap-4 py-3">
      <div className="flex flex-col">
        <label htmlFor={id} className="text-base text-text-primary">
          {label}
        </label>
        {description && <span className="text-xs text-text-secondary">{description}</span>}
      </div>
      <button
        id={id}
        type="button"
        role="switch"
        aria-checked={checked}
        disabled={disabled}
        onClick={() => onChange(!checked)}
        className={cn(
          'relative h-7 w-12 shrink-0 rounded-full transition-colors disabled:opacity-50',
          checked ? 'bg-navy' : 'bg-border',
        )}
      >
        <span
          className={cn(
            'absolute top-1 size-5 rounded-full bg-white shadow transition-[inset-inline-start]',
            checked ? 'start-6' : 'start-1',
          )}
        />
      </button>
    </div>
  )
}

interface RadioCardProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> {
  label: string
  icon?: ReactNode
}

/** The large selectable cards used for gender ("♂ Male" / "♀ Female"). */
export const RadioCard = forwardRef<HTMLInputElement, RadioCardProps>(function RadioCard({ label, icon, className, ...rest }, ref) {
  return (
    <label
      className={cn(
        'relative flex min-h-24 cursor-pointer flex-col justify-between rounded-s border border-border bg-surface p-4',
        'has-[:checked]:border-navy has-[:checked]:bg-surface-action-secondary has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-lavender',
        className,
      )}
    >
      <input ref={ref} type="radio" className="peer sr-only" {...rest} />
      <span aria-hidden="true" className="text-2xl text-navy">
        {icon}
      </span>
      <span className="text-base text-text-primary">{label}</span>
      <span
        aria-hidden="true"
        className="absolute end-3 top-3 size-5 rounded-full border border-border-strong peer-checked:border-[6px] peer-checked:border-navy"
      />
    </label>
  )
})

interface ChipProps {
  selected: boolean
  onClick: () => void
  children: ReactNode
}

/** Filter chips (Updates categories, Explore spaces). */
export function Chip({ selected, onClick, children }: ChipProps) {
  return (
    <button
      type="button"
      aria-pressed={selected}
      onClick={onClick}
      className={cn(
        'h-9 shrink-0 rounded-full border px-4 text-sm whitespace-nowrap transition-colors',
        selected ? 'border-navy bg-navy text-white' : 'border-border bg-surface text-text-primary hover:border-border-strong',
      )}
    >
      {children}
    </button>
  )
}

/** The segmented control from "Sign up: Email | Phone"; also used for the language setting. */
export function Segmented<T extends string>({
  options,
  value,
  onChange,
  label,
}: {
  options: { value: T; label: string; disabled?: boolean }[]
  value: T
  onChange: (value: T) => void
  label: string
}) {
  return (
    <div role="radiogroup" aria-label={label} className="flex rounded-s bg-surface-muted p-1">
      {options.map((o) => (
        <button
          key={o.value}
          type="button"
          role="radio"
          aria-checked={value === o.value}
          disabled={o.disabled}
          onClick={() => onChange(o.value)}
          className={cn(
            'h-11 flex-1 rounded-[10px] text-sm font-bold transition-colors disabled:cursor-not-allowed disabled:text-text-disabled',
            value === o.value ? 'bg-surface text-navy shadow-sm' : 'text-navy hover:bg-white/60',
          )}
        >
          {o.label}
        </button>
      ))}
    </div>
  )
}
