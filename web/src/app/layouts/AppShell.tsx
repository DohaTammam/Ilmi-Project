import { Bell, Globe, UserRound } from 'lucide-react'
import { Suspense } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, NavLink, Outlet } from 'react-router-dom'
import { useUnreadCount } from '../../api/queries'
import { Logo, PageLoader } from '../../components/ui'
import { cn } from '../../lib/cn'
import { useAuth } from '../auth'
import { mainNav } from '../navigation'

export function LanguageToggle({ className }: { className?: string }) {
  const { t, i18n } = useTranslation()
  return (
    <button
      type="button"
      onClick={() => void i18n.changeLanguage(i18n.language === 'ar' ? 'en' : 'ar')}
      className={cn('inline-flex h-10 items-center gap-1.5 rounded-full px-3 text-sm font-bold hover:bg-surface-muted', className)}
      lang={i18n.language === 'ar' ? 'en' : 'ar'}
    >
      <Globe size={18} aria-hidden="true" />
      {t('common.otherLanguage')}
    </button>
  )
}

function NotificationBell() {
  const { t } = useTranslation()
  const { data } = useUnreadCount()
  const count = data?.count ?? 0
  return (
    <Link
      to="/notifications"
      className="relative inline-flex size-10 items-center justify-center rounded-full hover:bg-surface-muted"
      aria-label={count ? `${t('nav.notifications')} (${count})` : t('nav.notifications')}
    >
      <Bell size={22} aria-hidden="true" />
      {count > 0 && (
        <span className="absolute -top-0.5 -end-0.5 flex h-5 min-w-5 items-center justify-center rounded-full bg-error px-1 text-[11px] font-bold text-white">
          {count > 99 ? '99+' : count}
        </span>
      )}
    </Link>
  )
}

function TopBar() {
  const { t } = useTranslation()
  const { isAuthenticated } = useAuth()
  return (
    <header className="sticky top-0 z-40 border-b border-surface-muted bg-surface/95 backdrop-blur">
      <div className="mx-auto flex h-16 max-w-7xl items-center gap-4 px-4 md:px-8">
        <Link to="/" aria-label={t('nav.home')} className="shrink-0">
          <Logo size="sm" />
        </Link>
        <nav aria-label={t('common.mainNavigation')} className="hidden flex-1 items-center gap-1 lg:flex">
          {mainNav
            .filter((i) => !i.mobileOnly)
            .map((item) => (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.to === '/'}
                className={({ isActive }) =>
                  cn(
                    'inline-flex h-10 items-center gap-2 rounded-full px-4 text-sm font-bold transition-colors',
                    isActive && !item.comingSoon ? 'bg-navy text-white' : 'text-navy hover:bg-surface-muted',
                  )
                }
              >
                {t(item.labelKey)}
                {item.comingSoon && (
                  <span className="rounded-full bg-lavender-50 px-2 py-0.5 text-[10px] text-lavender uppercase">{t('common.comingSoon')}</span>
                )}
              </NavLink>
            ))}
        </nav>
        <div className="ms-auto flex items-center gap-1">
          <LanguageToggle />
          {isAuthenticated && <NotificationBell />}
          {isAuthenticated ? (
            <Link
              to="/account"
              aria-label={t('nav.account')}
              className="inline-flex size-10 items-center justify-center rounded-full bg-surface-muted hover:bg-border-disabled"
            >
              <UserRound size={20} aria-hidden="true" />
            </Link>
          ) : (
            <>
              <Link to="/account" aria-label={t('nav.account')} className="inline-flex size-10 items-center justify-center rounded-full hover:bg-surface-muted md:hidden">
                <UserRound size={20} aria-hidden="true" />
              </Link>
              <Link to="/login" className="hidden h-10 items-center rounded-s bg-sky px-5 font-brand text-xs font-extrabold uppercase md:inline-flex">
                {t('common.logIn')}
              </Link>
            </>
          )}
        </div>
      </div>
    </header>
  )
}

/** The Figma "Bottom Nav": phones and tablets. The centre QR button is raised. */
function BottomNav() {
  const { t } = useTranslation()
  return (
    <nav
      aria-label={t('common.mainNavigation')}
      className="fixed inset-x-0 bottom-0 z-40 px-3 pb-[max(0.75rem,env(safe-area-inset-bottom))] lg:hidden"
    >
      <ul className="mx-auto flex max-w-xl items-end justify-between rounded-l bg-navy px-2 py-2 text-white shadow-xl">
        {mainNav
          .filter((i) => !i.desktopOnly)
          .map((item) =>
            item.mobileOnly ? (
              <li key={item.to} className="-mt-8">
                <NavLink
                  to={item.to}
                  aria-label={`${t(item.labelKey)} (${t('common.comingSoon')})`}
                  className="flex size-16 items-center justify-center rounded-full border-4 border-surface bg-navy-700 text-white"
                >
                  {item.icon}
                </NavLink>
              </li>
            ) : (
              <li key={item.to} className="flex-1">
                <NavLink
                  to={item.to}
                  end={item.to === '/'}
                  className={({ isActive }) =>
                    cn(
                      'flex flex-col items-center gap-1 rounded-s py-1.5 text-[11px]',
                      isActive && !item.comingSoon ? 'bg-white/15' : 'opacity-85 hover:bg-white/10',
                    )
                  }
                >
                  <span aria-hidden="true">{item.icon}</span>
                  <span>{t(item.labelKey)}</span>
                  {item.comingSoon && <span className="sr-only">({t('common.comingSoon')})</span>}
                </NavLink>
              </li>
            ),
          )}
      </ul>
    </nav>
  )
}

function Footer() {
  const { t } = useTranslation()
  return (
    <footer className="hidden border-t border-surface-muted bg-surface-muted/50 lg:block">
      <div className="mx-auto flex max-w-7xl flex-wrap items-center gap-6 px-8 py-8 text-sm text-text-secondary">
        <Logo size="sm" />
        <Link to="/pages/terms" className="hover:text-navy">
          {t('account.items.terms')}
        </Link>
        <Link to="/pages/privacy" className="hover:text-navy">
          {t('account.items.privacy')}
        </Link>
        <Link to="/pages/faq" className="hover:text-navy">
          {t('account.items.faq')}
        </Link>
        <Link to="/contact" className="hover:text-navy">
          {t('account.items.contact')}
        </Link>
        <span className="ms-auto">© {new Date().getFullYear()} ilmi</span>
      </div>
    </footer>
  )
}

export function AppShell() {
  const { t } = useTranslation()
  return (
    <div className="flex min-h-dvh flex-col">
      <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:start-4 focus:top-4 focus:z-50 focus:rounded-s focus:bg-surface focus:p-3">
        {t('common.skipToContent')}
      </a>
      <TopBar />
      <main id="main" className="flex-1 pb-28 lg:pb-0">
        <Suspense fallback={<PageLoader />}>
          <Outlet />
        </Suspense>
      </main>
      <Footer />
      <BottomNav />
    </div>
  )
}
