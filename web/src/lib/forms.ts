import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { z } from 'zod'
import type { CountryDto } from '../api/types'
import { toApiError } from '../api/errors'

/**
 * Client-side checks are FORMAT checks only, for quick feedback (required, email shape, digits, length limits from the
 * DTO validators). Business rules (age limits, duplicates, password policy, OTP limits) stay in the backend and come back
 * as error codes, which `applyApiError` attaches to the right field.
 *
 * Messages are i18n keys (validation.*), optionally with parameters as a query string ("validation.maxLength?max=250");
 * useFieldError translates them.
 */
export const v = {
  required: () => z.string().trim().min(1, 'validation.required'),
  name: () =>
    z
      .string()
      .trim()
      .min(1, 'validation.required')
      .max(250, 'validation.maxLength?max=250')
      .regex(/^[A-Za-zء-ي ]+$/, 'validation.name'),
  email: () => z.string().trim().min(1, 'validation.required').email('validation.email'),
  digits: () => z.string().trim().min(1, 'validation.required').regex(/^\d+$/, 'validation.digitsOnly'),
  password: () => z.string().min(1, 'validation.required').max(256, 'validation.maxLength?max=256'),
}

/** Mobile length against the selected country's min/max (data from GET /api/lookups/countries). */
export function checkMobile(
  countries: CountryDto[] | undefined,
  countryId: number,
  number: string,
  ctx: z.RefinementCtx,
  path = 'mobileNationalNumber',
) {
  const country = countries?.find((c) => c.id === countryId)
  if (!country || !/^\d+$/.test(number)) return
  if (number.length < country.minLength || number.length > country.maxLength)
    ctx.addIssue({ code: 'custom', path: [path], message: `validation.mobileLength?min=${country.minLength}&max=${country.maxLength}` })
}

/**
 * Puts a backend error on the field it belongs to. Returns the error when it is not field-specific, so the form can show it
 * in a banner instead.
 */
export function applyApiError<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
  fieldsByCode: Partial<Record<string, Path<T>>>,
): unknown | null {
  const e = toApiError(error)
  const field = fieldsByCode[e.code]
  if (field) {
    setError(field, { type: 'server', message: `errors.code?code=${encodeURIComponent(e.code)}` }, { shouldFocus: true })
    return null
  }
  return e
}
