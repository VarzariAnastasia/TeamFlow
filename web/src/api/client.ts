import createClient from 'openapi-fetch'
import { endSession, getSession } from '../auth/session'
import { ApiError } from './ApiError'
import type { paths } from './schema'

/** Typed from the OpenAPI description of the API. Every failure is thrown as an ApiError. */
export const api = createClient<paths>({
  baseUrl: import.meta.env.VITE_API_URL ?? '',
  fetch: (request) => globalThis.fetch(request),
})

const bearer = (token: string) => `Bearer ${token}`

api.use({
  onRequest({ request }) {
    const session = getSession()
    if (session) {
      request.headers.set('Authorization', bearer(session.accessToken))
    }
    return request
  },

  async onResponse({ request, response }) {
    if (response.ok) {
      return
    }

    // AC-UI-7. Only when the current token was refused: not for a wrong password,
    // nor for a late answer to a request from an earlier session.
    const session = getSession()
    if (response.status === 401 && session && request.headers.get('Authorization') === bearer(session.accessToken)) {
      endSession()
    }

    throw await ApiError.from(response)
  },

  onError({ error }) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      return
    }
    return new ApiError('The server cannot be reached. Check your connection and try again.')
  },
})
