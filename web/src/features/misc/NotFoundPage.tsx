import { useTranslation } from 'react-i18next'
import { ButtonLink, EmptyState, Page } from '../../components/ui'

export default function NotFoundPage() {
  const { t } = useTranslation()
  return (
    <Page width="narrow">
      <EmptyState title={t('notFound.title')} text={t('notFound.text')} action={<ButtonLink to="/">{t('notFound.home')}</ButtonLink>} />
    </Page>
  )
}
