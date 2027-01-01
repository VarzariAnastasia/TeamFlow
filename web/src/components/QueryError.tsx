import type { UseQueryResult } from '@tanstack/react-query'
import { ApiError } from '../api/ApiError'
import { ErrorMessage } from './ErrorMessage'

interface Props {
  query: UseQueryResult<unknown, Error>
  /** Replaces the message of the API, which contains only an id. */
  notFoundMessage: string
}

/** Why the item of a details page cannot be shown. Nothing when it can. */
export function QueryError({ query, notFoundMessage }: Props) {
  if (!query.isError) {
    return null
  }
  return query.error instanceof ApiError && query.error.status === 404 ? (
    <ErrorMessage message={notFoundMessage} />
  ) : (
    <ErrorMessage message={query.error.message} onRetry={() => void query.refetch()} />
  )
}
