import { useSyncExternalStore } from 'react'
import type { LoginResult } from '../api/types'

// sessionStorage survives a refresh and is emptied when the tab is closed.
const KEY = 'teamflow.session'

let session = load()
let signedOut = false
const listeners = new Set<() => void>()

function load(): LoginResult | null {
  try {
    const stored = JSON.parse(sessionStorage.getItem(KEY) ?? 'null') as LoginResult | null
    return stored && Date.parse(stored.expiresAt) > Date.now() ? stored : null
  } catch {
    return null
  }
}

function change(next: LoginResult | null) {
  session = next
  if (next) {
    sessionStorage.setItem(KEY, JSON.stringify(next))
  } else {
    sessionStorage.removeItem(KEY)
  }
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export const getSession = () => session

export const useSession = () => useSyncExternalStore(subscribe, getSession)

export function startSession(result: LoginResult) {
  signedOut = false
  change(result)
}

/** The API no longer accepts the token. After signing in, the user returns to the page they were on. */
export function endSession() {
  signedOut = false
  change(null)
}

/** The user chose to sign out, so the next sign-in starts at the dashboard. */
export function signOut() {
  signedOut = true
  change(null)
}

export const hasSignedOut = () => signedOut
