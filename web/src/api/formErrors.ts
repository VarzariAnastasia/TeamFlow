import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { ApiError } from './ApiError'

/**
 * Shows the validation errors of the API next to their fields (AC-UI-2).
 * Returns the message to show above the form, when not everything belongs to a field.
 */
export function showFieldErrors<T extends FieldValues>(
  error: Error,
  fields: readonly Path<T>[],
  setError: UseFormSetError<T>,
): string | null {
  const fieldErrors = error instanceof ApiError ? Object.entries(error.fieldErrors) : []
  const others: string[] = []
  for (const [name, messages] of fieldErrors) {
    const field = fields.find((candidate) => candidate === name)
    if (field) {
      setError(field, { type: 'server', message: messages.join(' ') })
    } else {
      others.push(...messages)
    }
  }
  return fieldErrors.length === 0 ? error.message : others.join(' ') || null
}
