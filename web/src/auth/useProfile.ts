import { useQuery } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Profile } from '../api/types'
import { useSession } from './session'

/**
 * The signed-in user. Starts with the profile from sign-in and refreshes it from the API,
 * so a changed role or a deactivated account is noticed.
 */
export function useProfile(): Profile | undefined {
  const session = useSession()
  const { data } = useQuery({
    queryKey: ['profile', session?.profile.id],
    queryFn: async ({ signal }) => (await api.GET('/api/auth/me', { signal })).data!,
    enabled: session !== null,
    initialData: session?.profile,
    initialDataUpdatedAt: 0,
    staleTime: 60_000,
  })
  return data
}
