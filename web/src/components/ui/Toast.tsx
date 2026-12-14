import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { Alert } from './Feedback'

type ToastTone = 'success' | 'error' | 'info'
interface ToastItem {
  id: number
  tone: ToastTone
  message: string
}

const ToastContext = createContext<(message: string, tone?: ToastTone) => void>(() => {})

/** Short-lived banners at the top of the screen ("OTP code has been sent.", "Changes saved."). */
export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([])

  const show = useCallback((message: string, tone: ToastTone = 'success') => {
    const id = Date.now() + Math.random()
    setItems((list) => [...list, { id, tone, message }])
    window.setTimeout(() => setItems((list) => list.filter((t) => t.id !== id)), 4000)
  }, [])

  const value = useMemo(() => show, [show])
  return (
    <ToastContext.Provider value={value}>
      {children}
      <div aria-live="polite" className="pointer-events-none fixed inset-x-0 top-3 z-[60] flex flex-col items-center gap-2 px-4">
        {items.map((t) => (
          <Alert key={t.id} tone={t.tone} className="pointer-events-auto w-full max-w-md shadow-lg">
            {t.message}
          </Alert>
        ))}
      </div>
    </ToastContext.Provider>
  )
}

export const useToast = () => useContext(ToastContext)
