import { useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import type { LocalizedText } from '../api/types'
import { ApiError, toApiError } from '../api/errors'

/** Picks the current language from a CMS `{ ar, en }` text, falling back to the other language. */
export function useLocalized() {
  const { i18n } = useTranslation()
  const isAr = i18n.language === 'ar'
  return useCallback(
    (text: LocalizedText | null | undefined): string => {
      if (!text) return ''
      return (isAr ? text.ar || text.en : text.en || text.ar) ?? ''
    },
    [isAr],
  )
}

/** Picks nameAr/nameEn from a lookup row. */
export function useLookupName() {
  const { i18n } = useTranslation()
  const isAr = i18n.language === 'ar'
  return useCallback(
    (row: { nameEn: string; nameAr: string | null }) => (isAr ? row.nameAr || row.nameEn : row.nameEn),
    [isAr],
  )
}

/** Translates any thrown value into a user-facing message: by error code, else the server detail, else generic. */
export function useErrorMessage() {
  const { t } = useTranslation()
  return useCallback(
    (error: unknown): string => {
      const e: ApiError = toApiError(error)
      if (e.isNetwork) return t('errors.network')
      const byCode = (t('errors.codes', { returnObjects: true }) as Record<string, string>)[e.code]
      if (byCode) return byCode
      if (e.detail) return e.detail
      if (e.status === 404) return t('errors.notFound')
      return t('errors.generic')
    },
    [t],
  )
}

export function useFormatters() {
  const { i18n } = useTranslation()
  const locale = i18n.language === 'ar' ? 'ar-SA-u-nu-latn' : 'en-GB'
  return {
    date: (iso: string | null | undefined) =>
      iso ? new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', year: 'numeric' }).format(new Date(iso)) : '',
    dateTime: (iso: string | null | undefined) =>
      iso
        ? new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' }).format(
            new Date(iso),
          )
        : '',
    /** DateOnly ("YYYY-MM-DD") without a timezone shift. */
    dateOnly: (value: string | null | undefined) => {
      if (!value) return ''
      const [y, m, d] = value.split('-').map(Number)
      return new Intl.DateTimeFormat(locale, { day: '2-digit', month: '2-digit', year: 'numeric' }).format(new Date(y, m - 1, d))
    },
    relative: (iso: string) => {
      const diff = (new Date(iso).getTime() - Date.now()) / 1000
      const rtf = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' })
      const abs = Math.abs(diff)
      if (abs < 60) return rtf.format(Math.round(diff), 'second')
      if (abs < 3600) return rtf.format(Math.round(diff / 60), 'minute')
      if (abs < 86400) return rtf.format(Math.round(diff / 3600), 'hour')
      if (abs < 86400 * 7) return rtf.format(Math.round(diff / 86400), 'day')
      return new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short', year: 'numeric' }).format(new Date(iso))
    },
  }
}
