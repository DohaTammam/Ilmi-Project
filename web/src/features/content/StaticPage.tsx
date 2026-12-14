import { useQuery } from '@tanstack/react-query'
import { FileText } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useParams } from 'react-router-dom'
import { cmsApi } from '../../api/endpoints'
import { toApiError } from '../../api/errors'
import { queryKeys } from '../../api/queries'
import { EmptyState, ErrorState, Page, PageHeader, PageLoader } from '../../components/ui'

const titles: Record<string, string> = { terms: 'pages.terms', privacy: 'pages.privacy', faq: 'pages.faq', about: 'pages.about' }

/**
 * Static CMS pages (GET /api/pages/{pageKey}). The backend returns the CMS JSON blocks as-is and their schema is not fixed
 * yet (Q26), so they are rendered defensively as text: strings, arrays and objects with common text fields. No HTML is
 * injected.
 */
export default function StaticPage() {
  const { pageKey = '' } = useParams()
  const { t, i18n } = useTranslation()
  const query = useQuery({ queryKey: queryKeys.page(pageKey), queryFn: () => cmsApi.page(pageKey), retry: false })
  const title = titles[pageKey] ? t(titles[pageKey]) : pageKey

  let body: ReactNode
  if (query.isPending) body = <PageLoader />
  else if (query.isError)
    body =
      toApiError(query.error).status === 404 ? (
        <EmptyState title={t('pages.notAvailable')} icon={<FileText size={28} />} />
      ) : (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      )
  else {
    const content = i18n.language === 'ar' ? (query.data.ar ?? query.data.en) : (query.data.en ?? query.data.ar)
    body = <div className="flex flex-col gap-4 leading-7">{renderBlocks(content)}</div>
  }

  return (
    <Page width="narrow">
      <PageHeader title={title} back />
      {body}
    </Page>
  )
}

const TEXT_KEYS = ['title', 'heading', 'question', 'text', 'body', 'content', 'answer', 'value'] as const

function renderBlocks(node: unknown, key: string | number = 0): ReactNode {
  if (node == null) return null
  if (typeof node === 'string' || typeof node === 'number') return <p key={key}>{String(node)}</p>
  if (Array.isArray(node)) return node.map((child, i) => renderBlocks(child, `${key}-${i}`))
  if (typeof node === 'object') {
    const obj = node as Record<string, unknown>
    const heading = obj.title ?? obj.heading ?? obj.question
    const rest = TEXT_KEYS.filter((k) => !['title', 'heading', 'question'].includes(k)).map((k) => obj[k])
    const children = obj.blocks ?? obj.items ?? obj.children ?? obj.sections
    return (
      <section key={key} className="flex flex-col gap-2">
        {typeof heading === 'string' && <h2 className="font-brand text-xl font-extrabold">{heading}</h2>}
        {rest.map((r, i) => renderBlocks(r, `${key}-t${i}`))}
        {renderBlocks(children, `${key}-c`)}
      </section>
    )
  }
  return null
}
