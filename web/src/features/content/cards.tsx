import { CalendarDays, Flame } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import type { EventDto, ExhibitionSummaryDto, UpdateSummaryDto } from '../../api/types'
import { Badge, CoverImage, Skeleton } from '../../components/ui'
import { useFormatters, useLocalized } from '../../lib/i18n-helpers'

export function ExhibitionCard({ item }: { item: ExhibitionSummaryDto }) {
  const { t } = useTranslation()
  const text = useLocalized()
  const fmt = useFormatters()
  const name = text(item.name)
  return (
    <Link to={`/explore/exhibitions/${item.id}`} className="group flex flex-col overflow-hidden rounded-m bg-surface-muted transition-shadow hover:shadow-md">
      <div className="relative">
        <CoverImage src={item.imageUrl} alt={name} className="aspect-[4/3] w-full" />
        {item.isTrending && (
          <span className="absolute start-3 top-3">
            <Badge tone="navy">
              <Flame size={12} className="me-1" aria-hidden="true" />
              {t('explore.details.trending')}
            </Badge>
          </span>
        )}
      </div>
      <div className="flex flex-1 flex-col gap-1 p-4">
        {item.category && <span className="text-xs font-bold text-lavender uppercase">{item.category}</span>}
        <span className="font-brand text-lg leading-snug font-extrabold group-hover:underline">{name}</span>
        {item.availabilityTo && <span className="text-xs text-text-secondary">{t('explore.details.until', { date: fmt.dateOnly(item.availabilityTo) })}</span>}
      </div>
    </Link>
  )
}

export function EventCard({ item }: { item: EventDto }) {
  const text = useLocalized()
  const fmt = useFormatters()
  const title = text(item.title)
  return (
    <article className="flex gap-4 overflow-hidden rounded-m bg-surface-muted p-3">
      <CoverImage src={item.imageUrl} alt={title} className="size-24 shrink-0 rounded-s" />
      <div className="flex min-w-0 flex-col gap-1">
        <span className="inline-flex items-center gap-1 text-xs font-bold text-lavender">
          <CalendarDays size={14} aria-hidden="true" />
          <time dateTime={item.startsAt}>{fmt.dateTime(item.startsAt)}</time>
        </span>
        <h3 className="font-brand text-base leading-snug font-extrabold">{title}</h3>
        <p className="line-clamp-2 text-sm text-text-secondary">{text(item.description)}</p>
      </div>
    </article>
  )
}

export function UpdateCard({ item, categoryName }: { item: UpdateSummaryDto; categoryName?: string }) {
  const { t } = useTranslation()
  const text = useLocalized()
  const fmt = useFormatters()
  const title = text(item.title)
  return (
    <Link to={`/updates/${item.id}`} className="group flex flex-col overflow-hidden rounded-m bg-surface-muted transition-shadow hover:shadow-md">
      <CoverImage src={item.imageUrl} alt={title} className="aspect-[16/9] w-full" />
      <div className="flex flex-1 flex-col gap-2 p-4">
        <div className="flex flex-wrap items-center gap-2">
          <Badge>{item.updateType === 'Announcement' ? t('updates.announcement') : t('updates.news')}</Badge>
          {categoryName && <Badge tone="muted">{categoryName}</Badge>}
        </div>
        <h3 className="font-brand text-lg leading-snug font-extrabold group-hover:underline">{title}</h3>
        <p className="line-clamp-2 text-sm text-text-secondary">{text(item.brief)}</p>
        <time dateTime={item.publishedAt} className="mt-auto text-xs text-text-secondary">
          {fmt.date(item.publishedAt)}
        </time>
      </div>
    </Link>
  )
}

export function CardGridSkeleton({ count = 3 }: { count?: number }) {
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      {Array.from({ length: count }, (_, i) => (
        <Skeleton key={i} className="h-64" />
      ))}
    </div>
  )
}
