export class ApiError extends Error {
  constructor(readonly status: number) {
    super(`MyMeetings API returned ${status}`)
  }
}

type RequestOptions = RequestInit & { backend?: string }

export async function meetingsFetch<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { backend, ...init } = options
  const headers = new Headers(init.headers)
  const method = init.method?.toUpperCase() ?? 'GET'
  headers.set('Accept', 'application/json')

  if (!backend && method !== 'GET') {
    const response = await fetch('/backend/api/userAccess/session/csrf', {
      cache: 'no-store', credentials: 'same-origin', signal: init.signal,
    })
    if (!response.ok) throw new ApiError(response.status)
    const { token } = await response.json() as { token: string }
    headers.set('X-CSRF', token)
  }

  const response = await fetch(backend ? new URL(path, backend) : `/backend${path}`, {
    ...init,
    headers,
    credentials: 'same-origin',
    cache: 'no-store',
    redirect: 'manual',
    signal: init.signal ?? AbortSignal.timeout(15_000),
  })
  if (!response.ok) throw new ApiError(response.status)
  const data = response.headers.get('content-type')?.includes('json') ? await response.json() : undefined
  return { data, status: response.status, headers: response.headers } as T
}

export function errorMessage(error: unknown, message = 'Não foi possível concluir. Tente novamente.') {
  if (error instanceof ApiError && error.status === 401) return 'Sua sessão terminou. Entre para continuar.'
  if (error instanceof ApiError && error.status === 403) return 'Sua conta não tem permissão para essa ação.'
  return message
}
