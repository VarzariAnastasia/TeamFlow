import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../../api/client'
import type { ProjectDetails, ProjectStatus, UserRole } from '../../api/types'

export function useProjects(search: string, status: ProjectStatus | undefined, page: number) {
  const query = { Search: search || undefined, Status: status, Page: page }
  return useQuery({
    queryKey: ['projects', 'list', query],
    queryFn: async ({ signal }) => (await api.GET('/api/projects', { params: { query }, signal })).data!,
    placeholderData: keepPreviousData,
  })
}

export const useProject = (id: string) =>
  useQuery({
    queryKey: ['projects', 'details', id],
    queryFn: async ({ signal }) => (await api.GET('/api/projects/{id}', { params: { path: { id } }, signal })).data!,
  })

export interface ProjectInput {
  name: string
  description: string | null
  startDate: string
  endDate: string | null
}

/** Every change of a project. Afterwards, whatever shows projects or their tasks is loaded again (AC-UI-3). */
export function useProjectActions() {
  const queryClient = useQueryClient()

  const refreshAfter = async <T>(request: Promise<T>) => {
    const result = await request
    await Promise.all(['projects', 'tasks', 'dashboard'].map((key) => queryClient.invalidateQueries({ queryKey: [key] })))
    return result
  }
  const path = (id: string) => ({ params: { path: { id } } })

  return {
    create: async (body: ProjectInput) => (await refreshAfter(api.POST('/api/projects', { body }))).data!,
    update: (id: string, body: ProjectInput & { status: ProjectStatus }) =>
      refreshAfter(api.PUT('/api/projects/{id}', { ...path(id), body })),
    archive: (id: string) => refreshAfter(api.PATCH('/api/projects/{id}/archive', path(id))),
    addMember: (id: string, userId: string) =>
      refreshAfter(api.POST('/api/projects/{id}/members', { ...path(id), body: { userId } })),
    removeMember: (id: string, userId: string) =>
      refreshAfter(api.DELETE('/api/projects/{id}/members/{userId}', { params: { path: { id, userId } } })),
  }
}

// The authorization matrix (§4), only to hide what the API would refuse anyway (AC-UI-5).

export const canCreateProjects = (role: UserRole | undefined) => role === 'Administrator' || role === 'ProjectManager'

/** Whoever can see a project is a member or an administrator, so only the role is left to check. */
export const canManageProject = (role: UserRole | undefined, project: ProjectDetails) =>
  canCreateProjects(role) && project.status !== 'Archived'
