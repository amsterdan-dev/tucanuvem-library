export class ShopHttpError extends Error {
  constructor(readonly status: number, message: string, readonly data?: unknown) {
    super(message)
  }
}

type ShopRequestOptions = RequestInit & { shopOrigin?: string }

export async function shopFetch<T>(url: string, options: ShopRequestOptions = {}): Promise<T> {
  const { shopOrigin, ...init } = options
  const headers = new Headers(options.headers)
  headers.set('Accept', 'application/json')
  const method = options.method ?? 'GET'
  if (typeof window !== 'undefined' && method !== 'GET' && method !== 'HEAD') {
    const response = await fetch('/api/account/csrf', { cache: 'no-store', signal: options.signal })
    if (!response.ok) throw new ShopHttpError(response.status, 'Não foi possível preparar o formulário.')
    const { token } = await response.json() as { token: string }
    headers.set('X-CSRF', token)
  }
  const response = await fetch(shopOrigin ? new URL(url, shopOrigin) : url, { ...init, headers, cache: 'no-store', redirect: 'manual' })
  const data = response.headers.get('content-type')?.includes('json') ? await response.json() : undefined
  if (!response.ok) throw new ShopHttpError(response.status, data?.detail ?? data?.title ?? 'Não foi possível completar a operação.', data)
  return { data, status: response.status, headers: response.headers } as T
}

export function errorMessage(error: unknown) {
  return error instanceof Error ? error.message : 'Tente novamente.'
}


export function success<T>(result: { status: 200; data: T } | { status: number }) {
  if (result.status !== 200 || !('data' in result)) throw new Error('Resposta inesperada da loja.')
  return result.data as T
}
