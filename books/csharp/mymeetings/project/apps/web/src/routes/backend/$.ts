import { createFileRoute } from '@tanstack/solid-router'
import { proxyApi } from '../../api/backend.server'

export const Route = createFileRoute('/backend/$')({
  server: {
    handlers: {
      GET: ({ request }) => proxyApi(request),
      POST: ({ request }) => proxyApi(request),
      PATCH: ({ request }) => proxyApi(request),
    },
  },
})
