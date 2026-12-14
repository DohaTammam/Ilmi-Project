import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import type { Language } from '../api/types'
import ar from './ar'
import en from './en'

const STORAGE_KEY = 'ilmi.language'

function initialLanguage(): Language {
  try {
    const stored = localStorage.getItem(STORAGE_KEY)
    if (stored === 'ar' || stored === 'en') return stored
  } catch {
    /* ignore */
  }
  return navigator.language?.toLowerCase().startsWith('ar') ? 'ar' : 'en'
}

/** Applies <html lang dir> so the whole layout mirrors for Arabic (Tailwind logical properties: ms-/me-/ps-/pe-/start/end). */
function applyDocumentLanguage(lng: string) {
  document.documentElement.lang = lng
  document.documentElement.dir = lng === 'ar' ? 'rtl' : 'ltr'
}

void i18n.use(initReactI18next).init({
  resources: { en: { translation: en }, ar: { translation: ar } },
  lng: initialLanguage(),
  fallbackLng: 'en',
  interpolation: { escapeValue: false },
  returnObjects: true,
})

applyDocumentLanguage(i18n.language)
i18n.on('languageChanged', (lng) => {
  applyDocumentLanguage(lng)
  try {
    localStorage.setItem(STORAGE_KEY, lng)
  } catch {
    /* ignore */
  }
})

export const currentLanguage = (): Language => (i18n.language === 'ar' ? 'ar' : 'en')
export default i18n
