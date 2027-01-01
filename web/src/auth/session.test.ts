import { beforeEach, expect, test, vi } from 'vitest'
import { loginResult } from '../test/server'

const KEY = 'teamflow.session'

// The session is read from storage once, when the page loads.
async function reloadPage() {
  vi.resetModules()
  return (await import('./session')).getSession()
}

beforeEach(() => sessionStorage.clear())

test('a session survives a refresh', async () => {
  const session = loginResult()
  sessionStorage.setItem(KEY, JSON.stringify(session))

  expect(await reloadPage()).toEqual(session)
})

test.each([
  ['expired', JSON.stringify({ ...loginResult(), expiresAt: '2020-01-01T00:00:00Z' })],
  ['damaged', '{ not json'],
  ['without an expiry', '{}'],
])('a stored session that is %s is ignored', async (_, stored) => {
  sessionStorage.setItem(KEY, stored)

  expect(await reloadPage()).toBeNull()
})
