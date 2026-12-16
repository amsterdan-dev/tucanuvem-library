import { defineConfig } from 'orval'

export default defineConfig({
  mymeetings: {
    input: '../../contracts/mymeetings.openapi.json',
    output: {
      target: './src/api/generated.ts',
      client: 'fetch',
      override: { mutator: { path: './src/api/http.ts', name: 'meetingsFetch' } },
    },
  },
})
