import {
  Accessibility,
  Bell,
  CreditCard,
  Crown,
  FileText,
  Gift,
  HeartHandshake,
  HelpCircle,
  KeyRound,
  LifeBuoy,
  LogOut,
  Settings,
  ShieldCheck,
  Ticket,
  UserRound,
  Users,
} from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { useProfile } from '../../api/queries'
import { useAuth } from '../../app/auth'
import { comingSoonPath } from '../../app/navigation'
import { Badge, ButtonLink, Card, ConfirmDialog, ListRow, Page, PageHeader, SectionTitle, Skeleton } from '../../components/ui'

function Group({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section>
      <SectionTitle>{title}</SectionTitle>
      <Card>{children}</Card>
    </section>
  )
}

/** "My account" menu. Guests see a log in / register prompt plus the public items. */
export default function AccountPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { isAuthenticated, signOut } = useAuth()
  const profile = useProfile()
  const [confirmLogout, setConfirmLogout] = useState(false)
  const [loggingOut, setLoggingOut] = useState(false)
  const soon = <Badge>{t('common.comingSoon')}</Badge>

  const logout = async () => {
    setLoggingOut(true)
    await signOut()
    setLoggingOut(false)
    navigate('/', { replace: true })
  }

  return (
    <Page>
      <PageHeader title={t('account.title')} />
      {isAuthenticated ? (
        <div className="mb-8 flex items-center gap-4 rounded-m bg-navy p-5 text-white">
          <span aria-hidden="true" className="flex size-14 items-center justify-center rounded-full bg-lavender font-brand text-xl font-extrabold">
            {profile.data ? `${profile.data.firstName[0] ?? ''}${profile.data.lastName[0] ?? ''}` : <UserRound />}
          </span>
          <div className="min-w-0">
            {profile.data ? (
              <>
                <p className="truncate font-brand text-xl font-extrabold">
                  {profile.data.firstName} {profile.data.lastName}
                </p>
                <p className="truncate text-sm text-white/80" dir="ltr">
                  {profile.data.email}
                </p>
              </>
            ) : (
              <Skeleton className="h-12 w-48 bg-white/20" />
            )}
          </div>
        </div>
      ) : (
        <div className="mb-8 flex flex-col gap-4 rounded-m bg-surface-muted p-6 md:flex-row md:items-center">
          <div className="flex-1">
            <p className="font-brand text-xl font-extrabold">{t('account.guestTitle')}</p>
            <p className="mt-1 text-sm text-text-secondary">{t('account.guestText')}</p>
          </div>
          <div className="flex gap-3">
            <ButtonLink to="/login" state={{ from: '/account' }}>
              {t('common.logIn')}
            </ButtonLink>
            <ButtonLink to="/register" variant="outline">
              {t('common.registerNow')}
            </ButtonLink>
          </div>
        </div>
      )}

      <div className="grid gap-8 md:grid-cols-2">
        {isAuthenticated && (
          <>
            <Group title={t('account.sections.account')}>
              <ListRow to="/account/profile" icon={<UserRound size={18} />} label={t('account.items.profile')} />
              <ListRow to="/account/password" icon={<KeyRound size={18} />} label={t('account.items.changePassword')} />
              <ListRow to="/notifications" icon={<Bell size={18} />} label={t('account.items.notifications')} />
            </Group>
            <Group title={t('account.sections.family')}>
              <ListRow to="/account/family" icon={<Users size={18} />} label={t('account.items.family')} />
              <ListRow to={comingSoonPath('friends')} icon={<HeartHandshake size={18} />} label={t('comingSoon.features.friends')} badge={soon} />
            </Group>
          </>
        )}
        <Group title={t('account.sections.preferences')}>
          {isAuthenticated && <ListRow to="/account/settings" icon={<Settings size={18} />} label={t('account.items.settings')} />}
          {isAuthenticated && <ListRow to="/account/needs" icon={<HeartHandshake size={18} />} label={t('account.items.needs')} />}
          <ListRow to="/account/accessibility" icon={<Accessibility size={18} />} label={t('account.items.accessibility')} />
        </Group>
        {isAuthenticated && (
          <Group title={t('account.sections.more')}>
            <ListRow to={comingSoonPath('tickets')} icon={<Ticket size={18} />} label={t('comingSoon.features.tickets')} badge={soon} />
            <ListRow to={comingSoonPath('payments')} icon={<CreditCard size={18} />} label={t('comingSoon.features.payments')} badge={soon} />
            <ListRow to={comingSoonPath('membership')} icon={<Crown size={18} />} label={t('comingSoon.features.membership')} badge={soon} />
            <ListRow to={comingSoonPath('rewards')} icon={<Gift size={18} />} label={t('comingSoon.features.rewards')} badge={soon} />
          </Group>
        )}
        <Group title={t('account.sections.help')}>
          <ListRow to="/contact" icon={<LifeBuoy size={18} />} label={t('account.items.contact')} />
          <ListRow to="/pages/faq" icon={<HelpCircle size={18} />} label={t('account.items.faq')} />
          <ListRow to="/pages/terms" icon={<FileText size={18} />} label={t('account.items.terms')} />
          <ListRow to="/pages/privacy" icon={<ShieldCheck size={18} />} label={t('account.items.privacy')} />
        </Group>
      </div>

      {isAuthenticated && (
        <div className="mt-8">
          <Card>
            <ListRow onClick={() => setConfirmLogout(true)} icon={<LogOut size={18} />} label={t('common.logOut')} trailing={<span />} />
          </Card>
        </div>
      )}
      <ConfirmDialog
        open={confirmLogout}
        onOpenChange={setConfirmLogout}
        title={t('account.logoutConfirm')}
        confirmLabel={t('common.logOut')}
        onConfirm={() => void logout()}
        loading={loggingOut}
        danger
      />
    </Page>
  )
}
