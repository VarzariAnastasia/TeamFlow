import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api } from '../../api/client'
import type { paths } from '../../api/schema'
import type { TaskPriority, TaskStatus } from '../../api/types'
import { useRefreshAfter } from '../../api/useRefreshAfter'

export type TaskQuery = NonNullable<paths['/api/tasks']['get']['parameters']['query']>

/** All visible tasks, or only the user's own (US-3.6, US-3.7). */
export const useTasks = (source: 'all' | 'mine', query: TaskQuery) =>
  useQuery({
    queryKey: ['tasks', source, query],
    queryFn: async ({ signal }) => {
      const options = { params: { query }, signal }
      const response = source === 'mine' ? api.GET('/api/dashboard/my-tasks', options) : api.GET('/api/tasks', options)
      return (await response).data!
    },
    placeholderData: keepPreviousData,
  })

export const useTask = (id: string) =>
  useQuery({
    queryKey: ['tasks', 'details', id],
    queryFn: async ({ signal }) => (await api.GET('/api/tasks/{id}', { params: { path: { id } }, signal })).data!,
  })

export interface TaskInput {
  title: string
  description: string | null
  assignedToUserId: string | null
  priority: TaskPriority
  dueDate: string | null
}

export function useTaskActions() {
  const refreshAfter = useRefreshAfter()
  const path = (id: string) => ({ params: { path: { id } } })

  return {
    create: (projectId: string, input: TaskInput) =>
      refreshAfter(api.POST('/api/tasks', { body: { projectId, ...input } })),
    /** updatedAt is the version that was edited. The API refuses to overwrite a newer one (AC-3.3.3). */
    update: (id: string, input: TaskInput, updatedAt: string) =>
      refreshAfter(api.PUT('/api/tasks/{id}', { ...path(id), body: { ...input, updatedAt } })),
    changeStatus: (id: string, status: TaskStatus) =>
      refreshAfter(api.PATCH('/api/tasks/{id}/status', { ...path(id), body: { status } })),
    archive: (id: string) => refreshAfter(api.DELETE('/api/tasks/{id}', path(id))),
    addComment: (taskId: string, content: string) =>
      refreshAfter(api.POST('/api/tasks/{taskId}/comments', { params: { path: { taskId } }, body: { content } })),
    updateComment: (id: string, content: string) =>
      refreshAfter(api.PUT('/api/comments/{id}', { ...path(id), body: { content } })),
    deleteComment: (id: string) => refreshAfter(api.DELETE('/api/comments/{id}', path(id))),
  }
}
