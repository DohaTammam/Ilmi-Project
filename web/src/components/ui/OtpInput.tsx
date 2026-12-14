import { forwardRef, useEffect, useRef, useState, type ClipboardEvent, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { cn } from '../../lib/cn'

/** Length of the emailed codes (UsersIdentity:Security:OtpLength = 4 in appsettings.json). */
export const OTP_LENGTH = 4

interface OtpInputProps {
  value: string
  onChange: (value: string) => void
  onComplete?: (value: string) => void
  length?: number
  error?: boolean
  disabled?: boolean
  autoFocus?: boolean
}

/** The four large code boxes of the "Enter OTP code" screens. Supports typing, paste, backspace and arrow keys. */
export function OtpInput({ value, onChange, onComplete, length = OTP_LENGTH, error, disabled, autoFocus = true }: OtpInputProps) {
  const { t } = useTranslation()
  const refs = useRef<(HTMLInputElement | null)[]>([])
  const digits = Array.from({ length }, (_, i) => value[i] ?? '')

  useEffect(() => {
    if (autoFocus) refs.current[0]?.focus()
  }, [autoFocus])

  const update = (next: string) => {
    const clean = next.replace(/\D/g, '').slice(0, length)
    onChange(clean)
    if (clean.length === length) onComplete?.(clean)
  }

  const setDigit = (index: number, digit: string) => {
    const chars = digits.slice()
    chars[index] = digit
    update(chars.join(''))
  }

  const onInput = (index: number, raw: string) => {
    const digit = raw.replace(/\D/g, '')
    if (!digit) return
    if (digit.length > 1) {
      update(value.slice(0, index) + digit)
      refs.current[Math.min(index + digit.length, length - 1)]?.focus()
      return
    }
    setDigit(index, digit)
    if (index < length - 1) refs.current[index + 1]?.focus()
  }

  const onKeyDown = (index: number, e: KeyboardEvent<HTMLInputElement>) => {
    const rtl = document.documentElement.dir === 'rtl'
    if (e.key === 'Backspace') {
      e.preventDefault()
      if (digits[index]) setDigit(index, '')
      else if (index > 0) {
        setDigit(index - 1, '')
        refs.current[index - 1]?.focus()
      }
    } else if (e.key === (rtl ? 'ArrowRight' : 'ArrowLeft') && index > 0) refs.current[index - 1]?.focus()
    else if (e.key === (rtl ? 'ArrowLeft' : 'ArrowRight') && index < length - 1) refs.current[index + 1]?.focus()
  }

  const onPaste = (e: ClipboardEvent<HTMLInputElement>) => {
    e.preventDefault()
    update(e.clipboardData.getData('text'))
    refs.current[Math.min(e.clipboardData.getData('text').replace(/\D/g, '').length, length - 1)]?.focus()
  }

  return (
    <div role="group" aria-label={t('otp.label')} dir="ltr" className="flex justify-center gap-3">
      {digits.map((d, i) => (
        <SingleDigit
          key={i}
          ref={(el) => {
            refs.current[i] = el
          }}
          value={d}
          label={t('otp.digit', { index: i + 1, length })}
          error={error}
          disabled={disabled}
          onInput={(v) => onInput(i, v)}
          onKeyDown={(e) => onKeyDown(i, e)}
          onPaste={onPaste}
          autoComplete={i === 0 ? 'one-time-code' : 'off'}
        />
      ))}
    </div>
  )
}

const SingleDigit = forwardRef<
  HTMLInputElement,
  {
    value: string
    label: string
    error?: boolean
    disabled?: boolean
    autoComplete: string
    onInput: (v: string) => void
    onKeyDown: (e: KeyboardEvent<HTMLInputElement>) => void
    onPaste: (e: ClipboardEvent<HTMLInputElement>) => void
  }
>(function SingleDigit({ value, label, error, disabled, autoComplete, onInput, onKeyDown, onPaste }, ref) {
  const [focused, setFocused] = useState(false)
  return (
    <input
      ref={ref}
      value={value}
      inputMode="numeric"
      pattern="[0-9]*"
      maxLength={OTP_LENGTH}
      aria-label={label}
      aria-invalid={error || undefined}
      autoComplete={autoComplete}
      disabled={disabled}
      placeholder={focused ? '' : '–'}
      onFocus={(e) => {
        setFocused(true)
        e.target.select()
      }}
      onBlur={() => setFocused(false)}
      onChange={(e) => onInput(e.target.value)}
      onKeyDown={onKeyDown}
      onPaste={onPaste}
      className={cn(
        'size-16 rounded-s border bg-surface text-center font-brand text-2xl font-extrabold text-navy sm:size-20',
        'placeholder:text-text-disabled focus:outline-none focus:ring-2 focus:ring-lavender/40',
        error ? 'border-error text-error' : 'border-border focus:border-navy',
      )}
    />
  )
})
