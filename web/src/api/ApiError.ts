/** The ProblemDetails format every API error has (AC-API-2). */
interface Problem {
  title?: string
  detail?: string | null
  errors?: Record<string, string[]>
}

/** A failed request. The message can be shown to the user (AC-UI-2). */
export class ApiError extends Error {
  /** Undefined when the API could not be reached. */
  readonly status: number | undefined
  /** Messages per field, with the same names as in the request. */
  readonly fieldErrors: Record<string, string[]>

  constructor(message: string, status?: number, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = fieldErrors
  }

  static async from(response: Response): Promise<ApiError> {
    // Something other than the API, such as a proxy, may answer without JSON.
    const problem = (await response.json().catch(() => null)) as Problem | null
    const message = problem?.detail || problem?.title || `The request failed (${response.status}).`
    return new ApiError(message, response.status, problem?.errors)
  }
}
