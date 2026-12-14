import { X } from 'lucide-react'
import { Suspense, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, Outlet, useNavigate } from 'react-router-dom'
import { BackIcon, IconButton, Logo, PageLoader, ProgressSteps } from '../../components/ui'
import { LanguageToggle } from './AppShell'

/**
 * Auth screens. Phones: full screen as in Figma. Tablet: a centred card. Desktop: a navy brand panel beside the form
 * (derived layout).
 */
export function AuthLayout() {
  const { t } = useTranslation()
  return (
    <div className="flex min-h-dvh bg-surface md:bg-surface-muted">
      <aside className="relative hidden w-[42%] max-w-xl flex-col justify-between overflow-hidden bg-navy p-12 text-white lg:flex">
        <Link to="/" aria-label={t('nav.home')}>
          <Logo size="md" className="bg-white text-navy" />
        </Link>
        <div>
          <p className="font-brand text-4xl leading-tight font-extrabold">{t('onboarding.steps.0.title')}</p>
          <p className="mt-4 max-w-sm text-lg text-white/80">{t('onboarding.steps.0.text')}</p>
        </div>
        <div aria-hidden="true" className="pointer-events-none absolute -end-24 -bottom-24 size-80 rounded-full bg-lavender/40" />
        <div aria-hidden="true" className="pointer-events-none absolute end-24 top-32 size-24 rotate-12 rounded-s bg-lime/70" />
        <div aria-hidden="true" className="pointer-events-none absolute end-10 top-60 size-16 -rotate-12 rounded-s bg-sky/70" />
      </aside>
      <div className="flex flex-1 flex-col items-center md:justify-center md:p-8">
        <div className="absolute end-4 top-4 hidden md:block">
          <LanguageToggle />
        </div>
        <main className="flex w-full flex-1 flex-col md:max-w-lg md:flex-none md:rounded-l md:bg-surface md:shadow-sm">
          <Suspense fallback={<PageLoader />}>
            <Outlet />
          </Suspense>
        </main>
      </div>
    </div>
  )
}

interface AuthScreenProps {
  title: string
  onBack?: () => void
  backTo?: string
  closeTo?: string
  progress?: { current: number; total: number }
  children: ReactNode
  footer?: ReactNode
}

/** One auth screen: header (back, uppercase title, close), optional progress bar, content, footer pinned to the bottom. */
export function AuthScreen({ title, onBack, backTo, closeTo, progress, children, footer }: AuthScreenProps) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const back = onBack ?? (backTo ? () => navigate(backTo) : undefined)
  return (
    <div className="flex flex-1 flex-col px-4 pt-4 pb-6 md:px-8 md:pt-8">
      <div className="grid grid-cols-[2.5rem_1fr_2.5rem] items-center gap-2">
        <div>
          {back && (
            <IconButton label={t('common.back')} onClick={back}>
              <BackIcon />
            </IconButton>
          )}
        </div>
        <h1 className="text-center font-brand text-sm font-extrabold tracking-wide uppercase">{title}</h1>
        <div className="flex justify-end">
          {closeTo && (
            <IconButton label={t('auth.register.exit')} onClick={() => navigate(closeTo)}>
              <X size={20} />
            </IconButton>
          )}
        </div>
      </div>
      {progress && (
        <div className="mt-4">
          <ProgressSteps current={progress.current} total={progress.total} label={t('auth.register.step', progress)} />
        </div>
      )}
      <div className="mt-6 flex flex-1 flex-col">{children}</div>
      {footer && <div className="mt-8">{footer}</div>}
      <div className="mt-6 flex justify-center md:hidden">
        <LanguageToggle />
      </div>
    </div>
  )
}
