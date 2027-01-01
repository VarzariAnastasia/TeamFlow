import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api } from '../../api/client'
import type { paths } from '../../api/schema'

export type TaskQuery = NonNullable<paths['/api/tasks']['get']['parameters']['query']>

export const useTasks = (query: TaskQuery) =>
  useQuery({
    queryKey: ['tasks', 'list', query],
    queryFn: async ({ signal }) => (await api.GET('/api/tasks', { params: { query }, signal })).data!,
    placeholderData: keepPreviousData,
  })
