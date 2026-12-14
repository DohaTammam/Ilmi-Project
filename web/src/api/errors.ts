import { AxiosError } from 'axios'

/**
 * Every backend failure is an RFC 7807 problem details body with a stable `code` (see each module's ApiResults.cs).
 * Validation failures arrive as ONE combined message under `validation.failed`. The frontend shows messages by code and
 * falls back to the server's `detail`.
 */
export class ApiError extends Error {
  readonly status: number
  readonly code: string
  readonly detail: string | undefined

  constructor(status: number, code: string, detail?: string) {
    super(detail ?? code)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.detail = detail
  }

  get isNetwork() {
    return this.code === 'network'
  }
}

interface ProblemDetails {
  status?: number
  title?: string
  detail?: string
  code?: string
}

export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error
  if (error instanceof AxiosError) {
    if (!error.response) return new ApiError(0, 'network', error.message)
    const status = error.response.status
    const body = error.response.data as ProblemDetails | undefined
    const code = body?.code ?? body?.title ?? fallbackCode(status)
    return new ApiError(status, code, body?.detail)
  }
  return new ApiError(0, 'unknown', error instanceof Error ? error.message : undefined)
}

function fallbackCode(status: number): string {
  switch (status) {
    case 400:
      return 'validation.failed'
    case 401:
      return 'auth.unauthenticated'
    case 403:
      return 'forbidden'
    case 404:
      return 'not_found'
    case 423:
      return 'locked'
    case 503:
      return 'integration.not_configured'
    default:
      return status >= 500 ? 'server_error' : 'unknown'
  }
}
