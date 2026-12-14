import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { useParams } from 'react-router-dom'
import { cmsApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import { BackButton, Badge, CoverImage, Page, QueryState } from '../../components/ui'
import { useFormatters, useLocalized } from '../../lib/i18n-helpers'

/** One update with its full text (UC012): GET /api/updates/{id}. The body is plain text from the CMS cache. */
export default function UpdateDetailPage() {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const text = useLocalized()
  const fmt = useFormatters()
  const query = useQuery({ queryKey: queryKeys.update(id), queryFn: () => cmsApi.update(id) })
  return (
    <Page width="narrow">
      <div className="mb-4">
        <BackButton />
      </div>
      <QueryState query={query}>
        {(x) => (
          <article className="flex flex-col gap-5">
            <div className="flex items-center gap-2">
              <Badge>{x.updateType === 'Announcement' ? t('updates.announcement') : t('updates.news')}</Badge>
              <time dateTime={x.publishedAt} className="text-sm text-text-secondary">
                {fmt.date(x.publishedAt)}
              </time>
            </div>
            <h1 className="font-brand text-3xl font-extrabold md:text-4xl">{text(x.title)}</h1>
            <p className="text-lg text-text-secondary">{text(x.brief)}</p>
            {x.imageUrl && <CoverImage src={x.imageUrl} alt={text(x.title)} className="aspect-[16/9] w-full rounded-m" />}
            <div className="text-base leading-7 whitespace-pre-line">{text(x.body)}</div>
          </article>
        )}
      </QueryState>
    </Page>
  )
}
