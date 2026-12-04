/**
 * Thin fetch wrapper for the gateway. Attaches the JWT, parses ProblemDetails into ApiError
 * (with the backend's `code` for translation) and notifies the app when the session expires.
 */

export class ApiError extends Error {
  constructor(
    public status: number,
    /** Machine-readable code from the API (e.g. "auth.invalidCredentials"), translated in the UI. */
    public code: string | null,
    message: string,
    /** Field-level validation codes from ValidationProblem responses. */
    public fieldErrors: Record<string, string[]> = {},
  ) {
    super(message)
  }
}

let tokenProvider: () => string | null = () => null
let onUnauthorized: () => void = () => {}

export function configureHttp(options: { getToken: () => string | null; onUnauthorized: () => void }) {
  tokenProvider = options.getToken
  onUnauthorized = options.onUnauthorized
}

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? ''

async function toApiError(response: Response): Promise<ApiError> {
  let body: Record<string, unknown> = {}
  try {
    body = await response.json()
  } catch {
    // Non-JSON error body
  }
  const errors = (body.errors as Record<string, string[]> | undefined) ?? {}
  // ASP.NET uses camelCase keys already; normalize just in case.
  const fieldErrors = Object.fromEntries(
    Object.entries(errors).map(([k, v]) => [k.charAt(0).toLowerCase() + k.slice(1), v]),
  )
  return new ApiError(
    response.status,
    (body.code as string | undefined) ?? null,
    (body.title as string | undefined) ?? response.statusText,
    fieldErrors,
  )
}

async function send(method: string, path: string, body?: unknown): Promise<Response> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  const token = tokenProvider()
  if (token) headers.Authorization = `Bearer ${token}`

  let payload: BodyInit | undefined
  if (body instanceof FormData) {
    payload = body
  } else if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
    payload = JSON.stringify(body)
  }

  const response = await fetch(`${baseUrl}${path}`, { method, headers, body: payload })
  if (response.status === 401 && token) {
    onUnauthorized()
  }
  if (!response.ok) {
    throw await toApiError(response)
  }
  return response
}

async function json<T>(method: string, path: string, body?: unknown): Promise<T> {
  const response = await send(method, path, body)
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

export const http = {
  get: <T>(path: string) => json<T>('GET', path),
  post: <T>(path: string, body?: unknown) => json<T>('POST', path, body),
  put: <T>(path: string, body?: unknown) => json<T>('PUT', path, body),
  delete: (path: string) => json<void>('DELETE', path),
  /** Downloads a protected file and returns it as a Blob. */
  blob: async (path: string) => (await send('GET', path)).blob(),
}
