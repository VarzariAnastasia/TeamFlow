import { MantineProvider } from '@mantine/core'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { http, HttpResponse } from 'msw'
import type { Profile } from '../api/types'
import { startSession } from '../auth/session'
import { routes } from '../routes'
import { API, loginResult, paula, server } from './server'

/** Opens the whole app at the given address. */
export function renderApp(url = '/') {
  const router = createMemoryRouter(routes, { initialEntries: [url] })
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  render(
    <MantineProvider env="test">
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={router} />
      </QueryClientProvider>
    </MantineProvider>,
  )
  return { router, user: userEvent.setup() }
}

/** Opens the app with a signed-in user: Paula, except for what is given. */
export function openAs(changes: Partial<Profile>, url: string) {
  const profile = { ...paula, ...changes }
  server.use(http.get(`${API}/api/auth/me`, () => HttpResponse.json(profile)))
  startSession(loginResult(profile))
  return renderApp(url)
}
