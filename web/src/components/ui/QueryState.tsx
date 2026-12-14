import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { ErrorState } from './Feedback'
import { PageLoader } from './Spinner'

interface QueryStateProps<T> {
  query: UseQueryResult<T>
  children: (data: T) => ReactNode
  loading?: ReactNode
  isEmpty?: (data: T) => boolean
  empty?: ReactNode
}

/** The one place that turns a React Query result into loading / error (with retry) / empty / content. */
export function QueryState<T>({ query, children, loading, isEmpty, empty }: QueryStateProps<T>) {
  if (query.isPending) return <>{loading ?? <PageLoader />}</>
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />
  if (isEmpty?.(query.data) && empty) return <>{empty}</>
  return <>{children(query.data)}</>
}
