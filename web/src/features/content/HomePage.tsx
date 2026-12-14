import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Link, Navigate } from 'react-router-dom'
import { cmsApi } from '../../api/endpoints'
import { queryKeys, useProfile } from '../../api/queries'
import { useAuth } from '../../app/auth'
import { ButtonLink, EmptyState, ForwardIcon, Page, QueryState, SectionTitle, Skeleton } from '../../components/ui'
import { isOnboardedLocally } from '../../lib/device'
import { CardGridSkeleton, EventCard, ExhibitionCard, UpdateCard } from './cards'

/** Home ("My ilmi"): trending exhibitions, upcoming events and the latest ilmi updates. Open to guests. */
export default function HomePage() {
  const { t } = useTranslation()
  const { isAuthenticated } = useAuth()
  const profile = useProfile()
  const trending = useQuery({ queryKey: queryKeys.trending, queryFn: cmsApi.trending })
  const events = useQuery({ queryKey: queryKeys.events, queryFn: () => cmsApi.upcomingEvents(6) })
  const updates = useQuery({ queryKey: queryKeys.updates(), queryFn: () => cmsApi.updates({ page: 1, pageSize: 3 }) })

  if (!isAuthenticated && !isOnboardedLocally()) return <Navigate to="/onboarding" replace />

  const seeAll = (to: string) => (
    <Link to={to} className="inline-flex items-center gap-1 text-sm font-bold text-navy hover:underline">
      {t('common.seeAll')}
      <ForwardIcon size={16} />
    </Link>
  )

  return (
    <>
      <section className="relative overflow-hidden bg-navy text-white">
        <div aria-hidden="true" className="absolute -end-16 -top-16 size-64 rounded-full bg-lavender/40" />
        <div aria-hidden="true" className="absolute end-10 bottom-6 size-16 rotate-12 rounded-s bg-lime/70" />
        <div className="relative mx-auto max-w-7xl px-4 py-10 md:px-8 md:py-16">
          <h1 className="font-brand text-3xl font-extrabold md:text-5xl">
            {isAuthenticated ? (
              profile.data ? (
                t('home.greeting', { name: profile.data.firstName })
              ) : (
                <Skeleton className="h-10 w-48 bg-white/20" />
              )
            ) : (
              t('home.greetingGuest')
            )}
          </h1>
          <p className="mt-3 max-w-xl text-white/80 md:text-lg">{t('home.subtitle')}</p>
          <div className="mt-6 flex flex-wrap gap-3">
            <ButtonLink to="/explore">{t('explore.hero.cta')}</ButtonLink>
            {!isAuthenticated && (
              <ButtonLink to="/register" variant="outline" className="border-white/40 bg-transparent text-white hover:bg-white/10">
                {t('common.registerNow')}
              </ButtonLink>
            )}
          </div>
        </div>
      </section>

      <Page width="wide" className="flex flex-col gap-10">
        <section aria-labelledby="trending">
          <SectionTitle action={seeAll('/explore/galleries')}>
            <span id="trending">{t('home.trending')}</span>
          </SectionTitle>
          <QueryState query={trending} loading={<CardGridSkeleton />} isEmpty={(d) => !d.length} empty={<EmptyState title={t('home.emptyTrending')} />}>
            {(items) => (
              <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {items.slice(0, 6).map((x) => (
                  <ExhibitionCard key={x.id} item={x} />
                ))}
              </div>
            )}
          </QueryState>
        </section>

        <div className="grid gap-10 lg:grid-cols-2">
          <section aria-labelledby="events">
            <SectionTitle action={seeAll('/explore/events')}>
              <span id="events">{t('home.upcomingEvents')}</span>
            </SectionTitle>
            <QueryState query={events} loading={<Skeleton className="h-60" />} isEmpty={(d) => !d.length} empty={<EmptyState title={t('home.emptyEvents')} />}>
              {(items) => (
                <div className="flex flex-col gap-3">
                  {items.map((x) => (
                    <EventCard key={x.id} item={x} />
                  ))}
                </div>
              )}
            </QueryState>
          </section>
          <section aria-labelledby="updates">
            <SectionTitle action={seeAll('/updates')}>
              <span id="updates">{t('home.latestUpdates')}</span>
            </SectionTitle>
            <QueryState query={updates} loading={<Skeleton className="h-60" />} isEmpty={(d) => !d.items.length} empty={<EmptyState title={t('home.emptyUpdates')} />}>
              {(page) => (
                <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-1 xl:grid-cols-2">
                  {page.items.map((x) => (
                    <UpdateCard key={x.id} item={x} />
                  ))}
                </div>
              )}
            </QueryState>
          </section>
        </div>
      </Page>
    </>
  )
}
