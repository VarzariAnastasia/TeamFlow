import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'
import type { LoginResult, Paged, Profile } from '../api/types'

export const API = 'http://api.test'

export const paula: Profile = {
  id: '5f0c3c1e-0000-4000-8000-000000000001',
  name: 'Paula Popescu',
  email: 'paula@example.com',
  role: 'ProjectManager',
}

export const loginResult = (profile = paula): LoginResult => ({
  accessToken: `token-of-${profile.name}`,
  expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
  profile,
})

/** An error in the format of the API. */
export const problem = (status: number, title: string, detail?: string, errors?: Record<string, string[]>) =>
  HttpResponse.json({ status, title, detail, errors }, { status })

export const paged = <T>(items: T[], totalCount = items.length): Paged<T> => ({ items, totalCount, page: 1, pageSize: 20 })

/** The API as it answers when nothing goes wrong. Tests replace single handlers with server.use(...). */
export const server = setupServer(
  http.post(`${API}/api/auth/login`, () => HttpResponse.json(loginResult())),
  http.get(`${API}/api/auth/me`, () => HttpResponse.json(paula)),
)
