import { getRequestIP } from '@tanstack/solid-start/server'
import { lookup } from 'node:dns/promises'
import { isIP } from 'node:net'

const addressHeader = 'x-eshop-client-address'

async function clientAddress(request: Request) {
  const peer = getRequestIP()?.replace(/^::ffff:/i, '')
  if (!peer || !isIP(peer)) return
  const gateway = process.env.SHOP_TRUSTED_GATEWAY
  const forwarded = request.headers.get(addressHeader)
  if (gateway && forwarded && isIP(forwarded)) {
    try {
      const addresses = await lookup(gateway, { all: true })
      if (addresses.some(({ address }) => address.replace(/^::ffff:/i, '') === peer)) return forwarded
    } catch {
      // Keep the socket address when the gateway cannot be verified.
    }
  }
  return peer
}

export function backendOrigin() {
  return new URL(process.env.SHOP_API_URL ?? 'http://127.0.0.1:5210')
}

export async function proxyApi(request: Request) {
  const incoming = new URL(request.url)
  if (!incoming.pathname.startsWith('/api/')) return new Response(null, { status: 404 })
  const origin = request.headers.get('origin')
  const expected = process.env.SHOP_PUBLIC_ORIGIN ?? incoming.origin
  if (!['GET', 'HEAD'].includes(request.method) && origin && origin !== expected)
    return new Response(null, { status: 403 })

  const destination = backendOrigin()
  destination.pathname = incoming.pathname
  destination.search = incoming.search
  const headers = new Headers()
  for (const name of ['accept', 'content-type', 'cookie', 'x-csrf', 'traceparent', 'tracestate']) {
    const value = request.headers.get(name)
    if (value) headers.set(name, value)
  }
  const client = await clientAddress(request)
  if (client) headers.set(addressHeader, client)
  let body: ArrayBuffer | undefined
  if (request.body) {
    const reader = request.body.getReader()
    const chunks: Uint8Array<ArrayBuffer>[] = []
    let size = 0
    for (;;) {
      const { value, done } = await reader.read()
      if (done) break
      size += value.byteLength
      if (size > 32 * 1024) {
        await reader.cancel()
        return new Response(null, { status: 413 })
      }
      chunks.push(new Uint8Array(value))
    }
    body = new ArrayBuffer(size)
    let offset = 0
    const bytes = new Uint8Array(body)
    for (const chunk of chunks) {
      bytes.set(chunk, offset)
      offset += chunk.byteLength
    }
  }

  try {
    const response = await fetch(destination, {
      method: request.method, headers, body, redirect: 'manual', signal: AbortSignal.timeout(15_000),
    })
    const output = new Headers({ 'cache-control': 'no-store', 'x-content-type-options': 'nosniff' })
    const type = response.headers.get('content-type')
    if (type) output.set('content-type', type)
    for (const cookie of response.headers.getSetCookie()) output.append('set-cookie', cookie)
    return new Response(response.body, { status: response.status, headers: output })
  } catch {
    return Response.json({ detail: 'A loja está temporariamente indisponível.' }, {
      status: 502, headers: { 'cache-control': 'no-store' },
    })
  }
}
