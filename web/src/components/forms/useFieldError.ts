import { useCallback } from 'react'
import type { FieldError } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { OTP_LENGTH } from '../ui/OtpInput'

/**
 * Translates a react-hook-form error whose message is an i18n key, optionally carrying parameters as a query string
 * ("validation.mobileLength?min=8&max=9"). Messages that are not keys are shown as they are.
 */
export function useFieldError() {
  const { t } = useTranslation()
  return useCallback(
    (error: FieldError | undefined): string | undefined => {
      if (!error?.message) return undefined
      const [key, query] = error.message.split('?')
      if (!key.startsWith('validation.') && !key.startsWith('errors.')) return error.message
      const params = Object.fromEntries(new URLSearchParams(query ?? ''))
      // Backend error codes contain dots, so they are looked up in the codes map rather than used as nested keys.
      if (key === 'errors.code') {
        const codes = t('errors.codes', { returnObjects: true }) as Record<string, string>
        return codes[params.code] ?? t('errors.generic')
      }
      return t(key, { length: OTP_LENGTH, ...params })
    },
    [t],
  )
}
