import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import { cmsApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import { Button, Chip, EmptyState, ErrorState, Page, PageHeader } from '../../components/ui'
import { useLocalized } from '../../lib/i18n-helpers'
import { CardGridSkeleton, UpdateCard } from './cards'

const PAGE_SIZE = 12

/** ilmi updates (UC011): category chips (GET /api/updates/categories) and the paged list (GET /api/updates). */
export default function UpdatesPage() {
  const { t } = useTranslation()
  const text = useLocalized()
  const [params, setParams] = useSearchParams()
  const categoryId = params.get('category') ? Number(params.get('category')) : undefined
  const categories = useQuery({ queryKey: queryKeys.updateCategories, queryFn: cmsApi.updateCategories })
  const list = useInfiniteQuery({
    queryKey: queryKeys.updates(categoryId),
    initialPageParam: 1,
    queryFn: ({ pageParam }) => cmsApi.updates({ categoryId, page: pageParam, pageSize: PAGE_SIZE }),
    getNextPageParam: (last) => (last.page * last.pageSize < last.totalCount ? last.page + 1 : undefined),
  })
  const categoryName = (id: number) => text(categories.data?.find((c) => c.id === id)?.name)
  const items = list.data?.pages.flatMap((p) => p.items) ?? []

  return (
    <Page width="wide">
      <PageHeader title={t('updates.title')} back backTo="/" />
      {!!categories.data?.length && (
        <div className="-mx-4 mb-6 flex gap-2 overflow-x-auto px-4 pb-1 md:mx-0 md:flex-wrap md:px-0">
          <Chip selected={!categoryId} onClick={() => setParams({}, { replace: true })}>
            {t('updates.all')}
          </Chip>
          {categories.data.map((c) => (
            <Chip key={c.id} selected={c.id === categoryId} onClick={() => setParams({ category: String(c.id) }, { replace: true })}>
              {text(c.name)}
            </Chip>
          ))}
        </div>
      )}
      {list.isPending ? (
        <CardGridSkeleton count={6} />
      ) : list.isError ? (
        <ErrorState error={list.error} onRetry={() => void list.refetch()} />
      ) : !items.length ? (
        <EmptyState title={t('updates.empty')} />
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((x) => (
              <UpdateCard key={x.id} item={x} categoryName={categoryName(x.categoryId)} />
            ))}
          </div>
          {list.hasNextPage && (
            <div className="mt-8 flex justify-center">
              <Button variant="outline" loading={list.isFetchingNextPage} onClick={() => void list.fetchNextPage()}>
                {t('common.loadMore')}
              </Button>
            </div>
          )}
        </>
      )}
    </Page>
  )
}
