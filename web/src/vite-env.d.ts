/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Address of the API. Empty means the same address as the web app. */
  readonly VITE_API_URL?: string
}
