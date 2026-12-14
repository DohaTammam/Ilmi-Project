import { useQuery } from '@tanstack/react-query'
import { useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import { cmsApi } from '../../api/endpoints'
import { queryKeys } from '../../api/queries'
import type { ExhibitionNodeDto } from '../../api/types'
import { Chip, EmptyState, Page, PageHeader, QueryState } from '../../components/ui'
import { useLocalized } from '../../lib/i18n-helpers'
import { CardGridSkeleton, ExhibitionCard } from './cards'

/**
 * Galleries and Gardens: the exhibition tree (Wing -> Gallery -> Cluster, GET /api/explore/nodes) as filter chips, and the
 * exhibitions of the selected node (GET /api/explore/exhibitions?nodeId=).
 */
export default function GalleriesPage() {
  const { t } = useTranslation()
  const text = useLocalized()
  const [params, setParams] = useSearchParams()
  const nodeId = params.get('node') ?? undefined
  const nodes = useQuery({ queryKey: queryKeys.nodes, queryFn: cmsApi.nodes })
  const exhibitions = useQuery({ queryKey: queryKeys.exhibitions(nodeId), queryFn: () => cmsApi.exhibitions(nodeId) })

  // Top-level nodes as chips; the children of the selected top-level node as a second row.
  const { roots, children, rootId } = useMemo(() => {
    const all = nodes.data ?? []
    const sorted = (list: ExhibitionNodeDto[]) => [...list].sort((a, b) => a.sortOrder - b.sortOrder)
    const roots = sorted(all.filter((n) => !n.parentId))
    const selected = all.find((n) => n.id === nodeId)
    const rootId = selected?.parentId ? findRoot(all, selected).id : selected?.id
    return { roots, children: rootId ? sorted(all.filter((n) => n.parentId === rootId)) : [], rootId }
  }, [nodes.data, nodeId])

  const select = (id?: string) => setParams(id ? { node: id } : {}, { replace: true })

  return (
    <Page width="wide">
      <PageHeader title={t('explore.galleries')} back backTo="/explore" />
      {!!roots.length && (
        <div className="mb-6 flex flex-col gap-3">
          <div className="-mx-4 flex gap-2 overflow-x-auto px-4 pb-1 md:mx-0 md:flex-wrap md:px-0">
            <Chip selected={!nodeId} onClick={() => select()}>
              {t('explore.allSpaces')}
            </Chip>
            {roots.map((n) => (
              <Chip key={n.id} selected={n.id === rootId} onClick={() => select(n.id)}>
                {text(n.name)}
              </Chip>
            ))}
          </div>
          {!!children.length && (
            <div className="-mx-4 flex gap-2 overflow-x-auto px-4 pb-1 md:mx-0 md:flex-wrap md:px-0">
              {children.map((n) => (
                <Chip key={n.id} selected={n.id === nodeId} onClick={() => select(n.id)}>
                  {text(n.name)}
                </Chip>
              ))}
            </div>
          )}
        </div>
      )}
      <QueryState query={exhibitions} loading={<CardGridSkeleton count={6} />} isEmpty={(d) => !d.length} empty={<EmptyState title={t('explore.exhibitionsEmpty')} />}>
        {(items) => (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((x) => (
              <ExhibitionCard key={x.id} item={x} />
            ))}
          </div>
        )}
      </QueryState>
    </Page>
  )
}

function findRoot(all: ExhibitionNodeDto[], node: ExhibitionNodeDto): ExhibitionNodeDto {
  let current = node
  for (let guard = 0; current.parentId && guard < 10; guard++) {
    const parent = all.find((n) => n.id === current.parentId)
    if (!parent) break
    current = parent
  }
  return current
}
