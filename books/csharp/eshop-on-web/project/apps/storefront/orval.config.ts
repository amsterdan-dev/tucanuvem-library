import { defineConfig } from 'orval'

export default defineConfig({
  shop: {
    input: '../../contracts/openapi.json',
    output: {
      target: './src/api/generated.ts',
      client: 'fetch',
      override: { mutator: { path: './src/api/http.ts', name: 'shopFetch' } },
    },
  },
})
