import { defineConfig } from 'orval'
export default defineConfig({
  lab: {
    input: './openapi.json',
    output: {
      target: './src/api.ts',
      client: 'react-query',
      httpClient: 'fetch',
      override: {
        mutator: { path: './src/request.ts', name: 'request' },
        fetch: { includeHttpResponseReturnType: false },
      },
    },
  },
})
