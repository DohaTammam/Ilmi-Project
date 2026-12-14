import { useQuery } from '@tanstack/react-query'
import { UserPlus, Users } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { familyApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import { Badge, ButtonLink, EmptyState, Page, PageHeader, QueryState } from '../../components/ui'
import { useFormatters } from '../../lib/i18n-helpers'

/** My family (UC015): the caller's dependents from GET /api/family. */
export default function FamilyPage() {
  const { t } = useTranslation()
  const fmt = useFormatters()
  const family = useQuery({ queryKey: queryKeys.family, queryFn: familyApi.get })
  const add = (
    <ButtonLink to="/account/family/add" icon={<UserPlus size={18} aria-hidden="true" />}>
      {t('family.addChild')}
    </ButtonLink>
  )

  return (
    <Page>
      <PageHeader title={t('family.title')} back backTo="/account" />
      <p className="mb-6 text-sm text-text-secondary">{t('family.description')}</p>
      <QueryState
        query={family}
        isEmpty={(d) => !d.dependents.length}
        empty={<EmptyState title={t('family.empty')} icon={<Users size={28} />} action={add} />}
      >
        {(f) => (
          <>
            <ul className="grid gap-3 sm:grid-cols-2">
              {f.dependents.map((d) => (
                <li key={d.userId} className="flex items-center gap-4 rounded-m bg-surface-muted p-4">
                  <span aria-hidden="true" className="flex size-12 shrink-0 items-center justify-center rounded-full bg-lavender font-brand font-extrabold text-white">
                    {d.firstName[0]}
                    {d.lastName[0]}
                  </span>
                  <div className="min-w-0 flex-1">
                    <p className="truncate font-brand text-lg font-extrabold">
                      {d.firstName} {d.lastName}
                    </p>
                    <p className="text-xs text-text-secondary">{t('family.linkedOn', { date: fmt.date(d.linkedAt) })}</p>
                  </div>
                  {d.lifeStage && <Badge>{d.lifeStage}</Badge>}
                </li>
              ))}
            </ul>
            <div className="mt-6">{add}</div>
          </>
        )}
      </QueryState>
    </Page>
  )
}
