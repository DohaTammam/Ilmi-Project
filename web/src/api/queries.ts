import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../app/auth'
import { lookupsApi, meApi, notificationsApi } from './endpoints'

/** Query keys in one place so mutations can invalidate precisely. */
export const queryKeys = {
  countries: ['lookups', 'countries'] as const,
  disabilityTypes: ['lookups', 'disability-types'] as const,
  profile: ['me', 'profile'] as const,
  settings: ['me', 'settings'] as const,
  needs: ['me', 'accessibility-needs'] as const,
  family: ['family'] as const,
  notifications: ['notifications'] as const,
  unreadCount: ['notifications', 'unread-count'] as const,
  ticketTypes: ['support', 'ticket-types'] as const,
  nodes: ['explore', 'nodes'] as const,
  exhibitions: (nodeId?: string) => ['explore', 'exhibitions', nodeId ?? 'all'] as const,
  trending: ['explore', 'trending'] as const,
  exhibition: (id: string) => ['explore', 'exhibition', id] as const,
  events: ['events', 'upcoming'] as const,
  updateCategories: ['updates', 'categories'] as const,
  updates: (categoryId?: number) => ['updates', 'list', categoryId ?? 'all'] as const,
  update: (id: string) => ['updates', 'detail', id] as const,
  page: (key: string) => ['pages', key] as const,
}

const DAY = 24 * 60 * 60 * 1000

export const useCountries = () => useQuery({ queryKey: queryKeys.countries, queryFn: lookupsApi.countries, staleTime: DAY })

export const useDisabilityTypes = () =>
  useQuery({ queryKey: queryKeys.disabilityTypes, queryFn: lookupsApi.disabilityTypes, staleTime: DAY })

export function useProfile() {
  const { isAuthenticated } = useAuth()
  return useQuery({ queryKey: queryKeys.profile, queryFn: meApi.getProfile, enabled: isAuthenticated })
}

/** The notification badge. Polls once a minute while signed in. */
export function useUnreadCount() {
  const { isAuthenticated } = useAuth()
  return useQuery({
    queryKey: queryKeys.unreadCount,
    queryFn: notificationsApi.unreadCount,
    enabled: isAuthenticated,
    refetchInterval: 60_000,
  })
}
