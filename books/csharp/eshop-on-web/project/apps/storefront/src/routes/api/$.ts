import { createFileRoute } from '@tanstack/solid-router'
import { proxyApi } from '../../api/backend.server'

export const Route = createFileRoute('/api/$')({
  server: {
    handlers: {
      GET: ({ request }) => proxyApi(request),
      POST: ({ request }) => proxyApi(request),
      PUT: ({ request }) => proxyApi(request),
    },
  },
})
