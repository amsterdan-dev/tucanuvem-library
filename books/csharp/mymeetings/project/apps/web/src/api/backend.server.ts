import contract from '../../../../contracts/mymeetings.openapi.json'

const routes = Object.entries(contract.paths).map(([path, methods]) => ({
  pattern: new RegExp('^' + path.replace(/\{[^}]+\}/g, '[a-fA-F0-9-]{36}') + '$'),
  methods,
}))

const responseHeaders = {
  'cache-control': 'private, no-store',
  'x-content-type-options': 'nosniff',
}

export function backendOrigin() {
  return new URL(process.env.MYMEETINGS_API_ORIGIN ?? 'http://127.0.0.1:5003')
}

async function readBody(request: Request) {
  if (!request.body) return undefined

  const reader = request.body.getReader()
  const chunks: Uint8Array<ArrayBuffer>[] = []
  let length = 0
  for (;;) {
    const { done, value } = await reader.read()
    if (done) break
    length += value.byteLength
    if (length > 16 * 1024) {
      await reader.cancel()
      return null
    }
    chunks.push(new Uint8Array(value))
  }

  const bytes = new Uint8Array(length)
  let offset = 0
  for (const chunk of chunks) {
    bytes.set(chunk, offset)
    offset += chunk.byteLength
  }
  return bytes.buffer
}

export async function proxyApi(request: Request) {
  const incoming = new URL(request.url)
  const path = incoming.pathname.slice('/backend'.length)
  const operation = routes.find(({ pattern }) => pattern.test(path))
  if (!operation || !Object.hasOwn(operation.methods, request.method.toLowerCase())) {
    return new Response(null, { status: 404, headers: responseHeaders })
  }

  const expectedOrigin = process.env.MYMEETINGS_PUBLIC_ORIGIN ?? incoming.origin
  if (request.method !== 'GET' && request.headers.get('origin') !== expectedOrigin) {
    return new Response(null, { status: 403, headers: responseHeaders })
  }

  const destination = backendOrigin()
  destination.pathname = path
  destination.search = incoming.search
  const headers = new Headers()
  for (const name of ['accept', 'content-type', 'cookie', 'x-csrf']) {
    const value = request.headers.get(name)
    if (value) headers.set(name, value)
  }

  try {
    const body = await readBody(request)
    if (body === null) return new Response(null, { status: 413, headers: responseHeaders })

    const upstream = await fetch(destination, {
      method: request.method,
      headers,
      body,
      redirect: 'manual',
      signal: AbortSignal.any([request.signal, AbortSignal.timeout(12_000)]),
    })
    const output = new Headers(responseHeaders)
    const type = upstream.headers.get('content-type')
    if (type) output.set('content-type', type)
    for (const cookie of upstream.headers.getSetCookie()) output.append('set-cookie', cookie)
    return new Response(upstream.body, { status: upstream.status, headers: output })
  } catch {
    return Response.json({ detail: 'O MyMeetings está temporariamente indisponível.' }, {
      status: 502,
      headers: responseHeaders,
    })
  }
}
