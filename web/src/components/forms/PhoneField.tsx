import { useId } from 'react'
import type { FieldError, UseFormRegisterReturn } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import type { CountryDto } from '../../api/types'
import { cn } from '../../lib/cn'
import { useLookupName } from '../../lib/i18n-helpers'
import { FieldShell, controlClasses } from '../ui/Field'
import { useFieldError } from './useFieldError'

interface PhoneFieldProps {
  countries: CountryDto[] | undefined
  countryField: UseFormRegisterReturn
  numberField: UseFormRegisterReturn
  countryError?: FieldError
  numberError?: FieldError
  required?: boolean
  selectedCountryId?: number
}

/** "Country code" select + "Phone number" input, side by side (Figma "User data" screen). */
export function PhoneField({ countries, countryField, numberField, countryError, numberError, required, selectedCountryId }: PhoneFieldProps) {
  const { t } = useTranslation()
  const fieldError = useFieldError()
  const name = useLookupName()
  const countryId = useId()
  const numberId = useId()
  const selected = countries?.find((c) => c.id === selectedCountryId)

  return (
    <div className="grid grid-cols-[8.5rem_1fr] gap-3">
      <FieldShell id={countryId} label={t('auth.register.details.countryCode')} required={required} error={fieldError(countryError)}>
        <select
          id={countryId}
          dir="ltr"
          aria-invalid={!!countryError || undefined}
          className={cn(controlClasses(fieldError(countryError)), 'h-14 appearance-none pe-8')}
          {...countryField}
        >
          {!countries?.length && <option value="0">…</option>}
          {countries?.map((c) => (
            <option key={c.id} value={c.id} aria-label={name(c)}>
              {c.callingCode} {name(c)}
            </option>
          ))}
        </select>
        <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 end-3 flex items-center text-text-secondary">
          ▾
        </span>
      </FieldShell>
      <FieldShell
        id={numberId}
        label={t('auth.register.details.phone')}
        required={required}
        error={fieldError(numberError)}
        hint={selected?.example ? `${selected.callingCode} ${selected.example}` : undefined}
      >
        <input
          id={numberId}
          type="tel"
          inputMode="numeric"
          dir="ltr"
          autoComplete="tel-national"
          aria-invalid={!!numberError || undefined}
          aria-describedby={`${numberId}-msg`}
          className={cn(controlClasses(fieldError(numberError)), 'h-14 text-start rtl:text-end')}
          {...numberField}
        />
      </FieldShell>
    </div>
  )
}
