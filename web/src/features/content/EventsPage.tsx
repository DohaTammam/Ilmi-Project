import { useQuery } from '@tanstack/react-query'
import { CalendarDays } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { cmsApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import { EmptyState, Page, PageHeader, QueryState, Skeleton } from '../../components/ui'
import { EventCard } from './cards'

/** Explore / Events: GET /api/events/upcoming (soonest first). */
export default function EventsPage() {
  const { t } = useTranslation()
  const events = useQuery({ queryKey: [...queryKeys.events, 'all'], queryFn: () => cmsApi.upcomingEvents(100) })
  return (
    <Page>
      <PageHeader title={t('explore.events')} back backTo="/explore" />
      <QueryState
        query={events}
        loading={<Skeleton className="h-80" />}
        isEmpty={(d) => !d.length}
        empty={<EmptyState title={t('explore.eventsEmpty')} icon={<CalendarDays size={28} />} />}
      >
        {(items) => (
          <div className="grid gap-3 md:grid-cols-2">
            {items.map((x) => (
              <EventCard key={x.id} item={x} />
            ))}
          </div>
        )}
      </QueryState>
    </Page>
  )
}
