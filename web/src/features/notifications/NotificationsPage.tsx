import { useInfiniteQuery, useMutation, useQueryClient, type InfiniteData } from '@tanstack/react-query'
import { Bell, BellOff, Trash2 } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { notificationsApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import type { NotificationDto, Page as PageDto } from '../../api/types'
import { Button, ConfirmDialog, EmptyState, ErrorState, IconButton, Page, PageHeader, Skeleton, useToast } from '../../components/ui'
import { cn } from '../../lib/cn'
import { useErrorMessage, useFormatters } from '../../lib/i18n-helpers'

const PAGE_SIZE = 20
type Pages = InfiniteData<PageDto<NotificationDto>>

/** Notification centre (UC020): list, open = mark read, delete, clear all. Text is built from templateCode + parameters. */
export default function NotificationsPage() {
  const { t } = useTranslation()
  const toast = useToast()
  const errorMessage = useErrorMessage()
  const queryClient = useQueryClient()
  const [toDelete, setToDelete] = useState<NotificationDto | null>(null)
  const [confirmClear, setConfirmClear] = useState(false)
  const listKey = [...queryKeys.notifications, 'list']

  const list = useInfiniteQuery({
    queryKey: listKey,
    initialPageParam: 1,
    queryFn: ({ pageParam }) => notificationsApi.list(pageParam, PAGE_SIZE),
    getNextPageParam: (last) => (last.page * last.pageSize < last.totalCount ? last.page + 1 : undefined),
  })

  const patch = (fn: (n: NotificationDto) => NotificationDto | null) =>
    queryClient.setQueryData<Pages>(listKey, (data) =>
      data && {
        ...data,
        pages: data.pages.map((p) => ({ ...p, items: p.items.map(fn).filter((n): n is NotificationDto => n !== null) })),
      },
    )
  const refreshBadge = () => void queryClient.invalidateQueries({ queryKey: queryKeys.unreadCount })
  const onError = (e: unknown) => toast(errorMessage(e), 'error')

  const markRead = useMutation({
    mutationFn: (n: NotificationDto) => notificationsApi.markRead(n.id),
    onSuccess: (_r, n) => {
      patch((x) => (x.id === n.id ? { ...x, isRead: true, readAt: new Date().toISOString() } : x))
      refreshBadge()
    },
    onError,
  })
  const remove = useMutation({
    mutationFn: (n: NotificationDto) => notificationsApi.remove(n.id),
    onSuccess: (_r, n) => {
      patch((x) => (x.id === n.id ? null : x))
      setToDelete(null)
      refreshBadge()
    },
    onError,
  })
  const clearAll = useMutation({
    mutationFn: notificationsApi.clearAll,
    onSuccess: () => {
      queryClient.setQueryData<Pages>(listKey, (data) => data && { ...data, pages: data.pages.map((p) => ({ ...p, items: [], totalCount: 0 })) })
      setConfirmClear(false)
      refreshBadge()
    },
    onError,
  })

  const items = list.data?.pages.flatMap((p) => p.items) ?? []

  return (
    <Page width="narrow">
      <PageHeader
        title={t('notifications.title')}
        back
        action={
          items.length > 0 && (
            <Button variant="link" onClick={() => setConfirmClear(true)}>
              {t('notifications.clearAll')}
            </Button>
          )
        }
      />
      {list.isPending ? (
        <div className="flex flex-col gap-3">
          {Array.from({ length: 4 }, (_, i) => (
            <Skeleton key={i} className="h-20" />
          ))}
        </div>
      ) : list.isError ? (
        <ErrorState error={list.error} onRetry={() => void list.refetch()} />
      ) : !items.length ? (
        <EmptyState title={t('notifications.empty')} text={t('notifications.emptyText')} icon={<BellOff size={28} />} />
      ) : (
        <>
          <ul className="flex flex-col gap-3">
            {items.map((n) => (
              <NotificationItem key={n.id} item={n} onOpen={() => !n.isRead && markRead.mutate(n)} onDelete={() => setToDelete(n)} />
            ))}
          </ul>
          {list.hasNextPage && (
            <div className="mt-6 flex justify-center">
              <Button variant="outline" loading={list.isFetchingNextPage} onClick={() => void list.fetchNextPage()}>
                {t('common.loadMore')}
              </Button>
            </div>
          )}
        </>
      )}
      <ConfirmDialog
        open={!!toDelete}
        onOpenChange={(open) => !open && setToDelete(null)}
        title={t('notifications.deleteConfirm')}
        confirmLabel={t('common.delete')}
        danger
        loading={remove.isPending}
        onConfirm={() => toDelete && remove.mutate(toDelete)}
      />
      <ConfirmDialog
        open={confirmClear}
        onOpenChange={setConfirmClear}
        title={t('notifications.clearConfirm')}
        confirmLabel={t('notifications.clearAll')}
        danger
        loading={clearAll.isPending}
        onConfirm={() => clearAll.mutate()}
      />
    </Page>
  )
}

function NotificationItem({ item, onOpen, onDelete }: { item: NotificationDto; onOpen: () => void; onDelete: () => void }) {
  const { t } = useTranslation()
  const fmt = useFormatters()
  const templates = t('notifications.templates', { returnObjects: true }) as Record<string, { title: string; body: string }>
  const template = templates[item.templateCode]
  const params = item.parameters ?? {}
  const title = template?.title ?? t('notifications.fallbackTitle')
  const body = template ? t(`notifications.templates.${item.templateCode}.body`, params) : ''

  return (
    <li className={cn('flex items-start gap-3 rounded-m p-4', item.isRead ? 'bg-surface-muted' : 'bg-lavender-50')}>
      <span aria-hidden="true" className="relative mt-0.5 flex size-10 shrink-0 items-center justify-center rounded-full bg-surface text-lavender">
        <Bell size={18} />
        {!item.isRead && <span className="absolute -end-0.5 -top-0.5 size-3 rounded-full bg-error" />}
      </span>
      <button type="button" onClick={onOpen} className="min-w-0 flex-1 text-start" aria-label={item.isRead ? title : `${title} (${t('notifications.unread')})`}>
        <span className={cn('block font-brand text-base', item.isRead ? 'font-bold' : 'font-extrabold')}>{title}</span>
        {body && <span className="mt-1 block text-sm text-text-secondary">{body}</span>}
        <time dateTime={item.createdAt} className="mt-1 block text-xs text-text-secondary">
          {fmt.relative(item.createdAt)}
        </time>
      </button>
      <IconButton label={t('common.delete')} tone="plain" onClick={onDelete}>
        <Trash2 size={18} />
      </IconButton>
    </li>
  )
}
