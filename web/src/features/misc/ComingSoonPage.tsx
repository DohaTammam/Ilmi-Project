import { Hourglass } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useParams } from 'react-router-dom'
import { Badge, BackButton, ButtonLink, Page } from '../../components/ui'

/**
 * Placeholder for designed features that have no backend yet (Tickets, Map, Payments, Membership, Rewards, AI buddy…).
 * Deliberately no mock data and no fake API.
 */
export default function ComingSoonPage() {
  const { feature = '' } = useParams()
  const { t } = useTranslation()
  const names = t('comingSoon.features', { returnObjects: true }) as Record<string, string>
  const name = names[feature] ?? t('common.comingSoon')
  return (
    <Page width="narrow">
      <div className="mb-4">
        <BackButton />
      </div>
      <div className="flex flex-col items-center gap-5 rounded-l bg-surface-muted px-6 py-16 text-center">
        <span aria-hidden="true" className="flex size-24 items-center justify-center rounded-full bg-lavender-50 text-lavender">
          <Hourglass size={44} />
        </span>
        <Badge>{t('comingSoon.badge')}</Badge>
        <h1 className="font-brand text-3xl font-extrabold">{t('comingSoon.title', { feature: name })}</h1>
        <p className="max-w-md text-text-secondary">{t('comingSoon.description')}</p>
        <ButtonLink to="/">{t('comingSoon.backHome')}</ButtonLink>
      </div>
    </Page>
  )
}
