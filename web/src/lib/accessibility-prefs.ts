import { useSyncExternalStore } from 'react'

/**
 * Accessibility *modes* (text size, contrast, motion). Per the backend README these are managed by the Frontend only:
 * there is no API for them, so they are stored per device and applied as data-attributes on <html> (see styles/index.css).
 */
export type TextSize = 'normal' | 'large' | 'x-large'
export interface AccessibilityPrefs {
  textSize: TextSize
  highContrast: boolean
  reduceMotion: boolean
}

const KEY = 'ilmi.a11y'
const defaults: AccessibilityPrefs = { textSize: 'normal', highContrast: false, reduceMotion: false }
const listeners = new Set<() => void>()

function load(): AccessibilityPrefs {
  try {
    const raw = localStorage.getItem(KEY)
    return raw ? { ...defaults, ...(JSON.parse(raw) as Partial<AccessibilityPrefs>) } : defaults
  } catch {
    return defaults
  }
}

let prefs = load()

function apply(p: AccessibilityPrefs) {
  const el = document.documentElement
  el.dataset.textSize = p.textSize
  el.dataset.contrast = p.highContrast ? 'high' : 'normal'
  el.dataset.reduceMotion = String(p.reduceMotion)
}
apply(prefs)

export function setAccessibilityPrefs(patch: Partial<AccessibilityPrefs>) {
  prefs = { ...prefs, ...patch }
  apply(prefs)
  try {
    localStorage.setItem(KEY, JSON.stringify(prefs))
  } catch {
    /* ignore */
  }
  listeners.forEach((l) => l())
}

export function useAccessibilityPrefs(): AccessibilityPrefs {
  return useSyncExternalStore(
    (l) => {
      listeners.add(l)
      return () => listeners.delete(l)
    },
    () => prefs,
  )
}
