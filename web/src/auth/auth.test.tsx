import { screen, waitFor } from '@testing-library/react'
import type { UserEvent } from '@testing-library/user-event'
import { delay, http, HttpResponse } from 'msw'
import { expect, test, vi } from 'vitest'
import { renderApp } from '../test/renderApp'
import { API, loginResult, paula, problem, server } from '../test/server'
import { getSession, startSession } from './session'

const signInTitle = () => screen.findByRole('heading', { name: 'Sign in to TeamFlow' })
const dashboardTitle = () => screen.findByRole('heading', { name: 'Dashboard' })

async function signIn(user: UserEvent, email = 'paula@example.com', password = 'secret-password') {
  await user.type(await screen.findByLabelText('Email'), email)
  await user.type(screen.getByLabelText('Password'), password)
  await user.click(screen.getByRole('button', { name: 'Sign in' }))
}

test('signing in opens the dashboard and shows who is signed in', async () => {
  // US-6.1
  const sent = vi.fn()
  server.use(
    http.post(`${API}/api/auth/login`, async ({ request }) => {
      sent(await request.json())
      return HttpResponse.json(loginResult())
    }),
  )
  const { router, user } = renderApp('/login')

  await signIn(user, ' paula@example.com ')

  await dashboardTitle()
  expect(router.state.location.pathname).toBe('/')
  expect(sent).toHaveBeenCalledExactlyOnceWith({ email: 'paula@example.com', password: 'secret-password' })
  expect(screen.getByText('Paula Popescu')).toBeVisible()
  expect(screen.getByText('Project manager')).toBeVisible()
})

test('empty fields show an error each and send no request', async () => {
  // AC-UI-4
  const sent = vi.fn()
  server.events.on('request:start', sent)
  const { user } = renderApp('/login')

  await user.click(await screen.findByRole('button', { name: 'Sign in' }))

  expect(await screen.findByText('Email is required')).toBeVisible()
  expect(screen.getByText('Password is required')).toBeVisible()
  expect(sent).not.toHaveBeenCalled()
})

test('a refused sign-in shows the message of the API and keeps the form', async () => {
  // AC-6.1.2, AC-UI-2
  server.use(
    http.post(`${API}/api/auth/login`, () => problem(401, 'Sign-in failed', 'The email or password is incorrect.')),
  )
  const { user } = renderApp('/login')

  await signIn(user)

  expect(await screen.findByRole('alert')).toHaveTextContent('The email or password is incorrect.')
  expect(screen.getByLabelText('Email')).toHaveValue('paula@example.com')
  expect(getSession()).toBeNull()
})

test('an unreachable API shows a readable error', async () => {
  // AC-UI-2
  server.use(http.post(`${API}/api/auth/login`, () => HttpResponse.error()))
  const { user } = renderApp('/login')

  await signIn(user)

  expect(await screen.findByRole('alert')).toHaveTextContent('The server cannot be reached.')
})

test('the button shows that signing in is in progress', async () => {
  // AC-UI-1
  server.use(
    http.post(`${API}/api/auth/login`, async () => {
      await delay(100)
      return HttpResponse.json(loginResult())
    }),
  )
  const { user } = renderApp('/login')

  await signIn(user)

  expect(screen.getByRole('button', { name: 'Sign in' })).toBeDisabled()
  await dashboardTitle()
})

test('without a session every page leads to sign-in and back again', async () => {
  // AC-UI-7
  const { router, user } = renderApp('/tasks?status=ToDo&page=2')
  await signInTitle()

  await signIn(user)

  await waitFor(() => expect(router.state.location.pathname).toBe('/tasks'))
  expect(router.state.location.search).toBe('?status=ToDo&page=2')
})

test('a 401 from the API ends the session and asks to sign in again', async () => {
  // AC-UI-7
  startSession(loginResult())
  server.use(http.get(`${API}/api/auth/me`, () => problem(401, 'Unauthorized')))
  const { router } = renderApp('/some-page')

  await signInTitle()

  expect(getSession()).toBeNull()
  expect(sessionStorage).toHaveLength(0)
  expect(router.state.location.state.from.pathname).toBe('/some-page')
})

test('requests carry the token, and the profile follows changes in the API', async () => {
  // US-6.2
  startSession(loginResult())
  const token = vi.fn()
  server.use(
    http.get(`${API}/api/auth/me`, ({ request }) => {
      token(request.headers.get('Authorization'))
      return HttpResponse.json({ ...paula, role: 'Administrator' })
    }),
  )

  renderApp()

  expect(await screen.findByText('Administrator')).toBeVisible()
  expect(token).toHaveBeenCalledWith('Bearer token-of-Paula Popescu')
})

test('signing out removes the session, and the next user starts at the dashboard', async () => {
  startSession(loginResult())
  const ana = { ...paula, id: '5f0c3c1e-0000-4000-8000-000000000002', name: 'Ana Ionescu' }
  const { router, user } = renderApp('/some-page')

  await user.click(await screen.findByRole('button', { name: 'Sign out' }))
  await signInTitle()
  expect(sessionStorage).toHaveLength(0)

  server.use(
    http.post(`${API}/api/auth/login`, () => HttpResponse.json(loginResult(ana))),
    http.get(`${API}/api/auth/me`, () => HttpResponse.json(ana)),
  )
  await signIn(user, 'ana@example.com')

  await dashboardTitle()
  expect(router.state.location.pathname).toBe('/')
  expect(screen.getByText('Ana Ionescu')).toBeVisible()
  expect(screen.queryByText('Paula Popescu')).not.toBeInTheDocument()
})

test('a signed-in user who opens the sign-in page goes to the dashboard', async () => {
  startSession(loginResult())
  renderApp('/login')
  await dashboardTitle()
})
