import { useQueryClient } from '@tanstack/react-query'
import { ApiError } from './ApiError'

/** Everything that shows projects or tasks. They contain counts of each other, so they are refreshed together. */
const affected = ['projects', 'tasks', 'dashboard']

/** Waits for a change, then loads whatever it may affect again (AC-UI-3). */
export function useRefreshAfter() {
  const queryClient = useQueryClient()
  const refresh = () => Promise.all(affected.map((key) => queryClient.invalidateQueries({ queryKey: [key] })))

  return async <T>(request: Promise<T>): Promise<T> => {
    try {
      const result = await request
      await refresh()
      return result
    } catch (error) {
      // What is on the screen is out of date: someone else changed or removed it.
      if (error instanceof ApiError && (error.status === 404 || error.status === 409)) {
        void refresh()
      }
      throw error
    }
  }
}
