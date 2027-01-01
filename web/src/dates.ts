/** "2027-01-04T00:00:00" → "2027-01-04", the format of date fields. */
export const toDateInput = (value: string | null) => value?.slice(0, 10) ?? ''

/** A calendar date in the language of the browser. Never shifts to another day because of the time zone. */
export function formatDate(value: string | null) {
  if (!value) {
    return '–'
  }
  return new Date(`${toDateInput(value)}T00:00:00Z`).toLocaleDateString(undefined, { dateStyle: 'medium', timeZone: 'UTC' })
}

/** A moment, such as when a comment was written, in the time zone of the user. */
export const formatDateTime = (value: string) =>
  new Date(value).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })

/** Today as the API sees it: in UTC (BR-T5, BR-X1). */
export const todayUtc = () => toDateInput(new Date().toISOString())
