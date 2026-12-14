import { BookOpen, CalendarDays, Landmark, Sparkles } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { comingSoonPath } from '../../app/navigation'
import { Badge, ButtonLink, ForwardIcon } from '../../components/ui'
import { cn } from '../../lib/cn'

interface ExploreCardProps {
  to: string
  title: string
  text: string
  icon: ReactNode
  accent: string
  comingSoon?: boolean
}

function ExploreCard({ to, title, text, icon, accent, comingSoon }: ExploreCardProps) {
  const { t } = useTranslation()
  return (
    <Link to={to} className="group relative flex min-h-44 gap-4 overflow-hidden rounded-m bg-surface-muted p-5 transition-shadow hover:shadow-md">
      <div className="flex flex-1 flex-col gap-2">
        <span className="flex items-center gap-2">
          <span aria-hidden="true" className={cn('size-2 rounded-full', accent)} />
          <span className="font-brand text-2xl font-extrabold">{title}</span>
        </span>
        <p className="max-w-xs text-sm text-text-secondary">{text}</p>
        {comingSoon && (
          <span className="mt-auto">
            <Badge>{t('common.comingSoon')}</Badge>
          </span>
        )}
      </div>
      <div className="flex flex-col items-end justify-between">
        <span className="flex size-9 items-center justify-center rounded-full bg-border-disabled text-navy group-hover:bg-navy group-hover:text-white">
          <ForwardIcon size={18} />
        </span>
        <span aria-hidden="true" className={cn('flex size-20 items-center justify-center rounded-m text-white', accent)}>
          {icon}
        </span>
      </div>
    </Link>
  )
}

/** Explore landing (Figma "Explore"): "What's on" hero and the four entry cards. */
export default function ExplorePage() {
  const { t } = useTranslation()
  return (
    <>
      <section className="relative overflow-hidden bg-navy text-white">
        <div aria-hidden="true" className="absolute -start-10 top-8 size-28 rotate-12 rounded-m bg-lavender/60" />
        <div aria-hidden="true" className="absolute end-8 top-10 size-20 -rotate-6 rounded-m bg-sky/50" />
        <div className="relative mx-auto flex max-w-7xl flex-col items-center px-4 py-14 text-center md:px-8 md:py-20">
          <p className="font-brand text-sm font-extrabold tracking-wide uppercase">{t('explore.title')}</p>
          <h1 className="mt-6 font-brand text-4xl font-extrabold md:text-5xl">{t('explore.hero.title')}</h1>
          <p className="mt-3 max-w-md text-white/85">{t('explore.hero.text')}</p>
          <ButtonLink to="/explore/galleries" className="mt-6">
            {t('explore.hero.cta')}
          </ButtonLink>
        </div>
      </section>
      <div className="relative mx-auto -mt-6 max-w-7xl rounded-t-l bg-surface px-4 pt-6 pb-10 md:px-8">
        <div className="grid gap-4 md:grid-cols-2">
          <ExploreCard to="/explore/events" title={t('explore.cards.events.title')} text={t('explore.cards.events.text')} icon={<CalendarDays size={36} />} accent="bg-lavender" />
          <ExploreCard to={comingSoonPath('activities')} title={t('explore.cards.activities.title')} text={t('explore.cards.activities.text')} icon={<Sparkles size={36} />} accent="bg-sky" comingSoon />
          <ExploreCard to="/explore/galleries" title={t('explore.cards.galleries.title')} text={t('explore.cards.galleries.text')} icon={<Landmark size={36} />} accent="bg-lime" />
          <ExploreCard to={comingSoonPath('learning-resources')} title={t('explore.cards.learning.title')} text={t('explore.cards.learning.text')} icon={<BookOpen size={36} />} accent="bg-navy" comingSoon />
        </div>
      </div>
    </>
  )
}
