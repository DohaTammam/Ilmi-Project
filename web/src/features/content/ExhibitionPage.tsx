import { useQuery } from '@tanstack/react-query'
import { Clock, MapPin, PlayCircle, Tag, Users } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useParams } from 'react-router-dom'
import { cmsApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import { Alert, Badge, BackButton, CoverImage, Page, QueryState } from '../../components/ui'
import { useFormatters, useLocalized } from '../../lib/i18n-helpers'

function Fact({ icon, label, value }: { icon: ReactNode; label: string; value: string }) {
  if (!value) return null
  return (
    <div className="flex items-start gap-3 rounded-s bg-surface-muted p-4">
      <span aria-hidden="true" className="text-lavender">
        {icon}
      </span>
      <div>
        <dt className="text-xs text-text-secondary">{label}</dt>
        <dd className="text-base">{value}</dd>
      </div>
    </div>
  )
}

/** Exhibit details: GET /api/explore/exhibitions/{id}. */
export default function ExhibitionPage() {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const text = useLocalized()
  const fmt = useFormatters()
  const query = useQuery({ queryKey: queryKeys.exhibition(id), queryFn: () => cmsApi.exhibition(id) })

  return (
    <Page width="wide">
      <div className="mb-4">
        <BackButton />
      </div>
      <QueryState query={query}>
        {(x) => {
          const name = text(x.name)
          const ages =
            x.targetAgeMin != null && x.targetAgeMax != null
              ? t('explore.details.agesRange', { min: x.targetAgeMin, max: x.targetAgeMax })
              : x.targetAgeMin != null
                ? t('explore.details.agesFrom', { min: x.targetAgeMin })
                : ''
          const availability = [
            x.availabilityFrom && t('explore.details.from', { date: fmt.dateOnly(x.availabilityFrom) }),
            x.availabilityTo && t('explore.details.until', { date: fmt.dateOnly(x.availabilityTo) }),
          ]
            .filter(Boolean)
            .join(' · ')
          return (
            <article className="grid gap-8 lg:grid-cols-[3fr_2fr]">
              <div className="flex flex-col gap-6">
                <CoverImage src={x.imageUrl} alt={name} className="aspect-[16/10] w-full rounded-m" />
                <div className="flex flex-wrap gap-2">
                  {x.category && <Badge>{x.category}</Badge>}
                  {x.isTrending && <Badge tone="navy">{t('explore.details.trending')}</Badge>}
                </div>
                <h1 className="font-brand text-3xl font-extrabold md:text-4xl">{name}</h1>
                <p className="text-base leading-7 whitespace-pre-line text-text-secondary">{text(x.description)}</p>
                {x.videoUrl && (
                  <a href={x.videoUrl} target="_blank" rel="noreferrer" className="inline-flex items-center gap-2 self-start font-bold text-navy underline">
                    <PlayCircle size={20} aria-hidden="true" />
                    {t('explore.details.video')}
                  </a>
                )}
              </div>
              <aside className="flex flex-col gap-3 lg:sticky lg:top-24 lg:self-start">
                <dl className="grid gap-3 sm:grid-cols-2 lg:grid-cols-1">
                  <Fact icon={<MapPin size={20} />} label={t('explore.details.location')} value={text(x.location)} />
                  <Fact icon={<Tag size={20} />} label={t('explore.details.price')} value={text(x.price)} />
                  <Fact icon={<Users size={20} />} label={t('explore.details.audience')} value={text(x.targetAudience) || ages} />
                  <Fact icon={<Clock size={20} />} label={t('explore.details.duration')} value={text(x.duration)} />
                  <Fact icon={<Clock size={20} />} label={t('explore.details.availability')} value={availability} />
                </dl>
                {text(x.disclaimer) && (
                  <Alert tone="info">
                    <strong className="block">{t('explore.details.disclaimer')}</strong>
                    {text(x.disclaimer)}
                  </Alert>
                )}
              </aside>
            </article>
          )
        }}
      </QueryState>
    </Page>
  )
}
