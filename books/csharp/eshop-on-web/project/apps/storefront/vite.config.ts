import { tanstackStart } from '@tanstack/solid-start/plugin/vite'
import { nitro } from 'nitro/vite'
import { defineConfig } from 'vite'
import solid from 'vite-plugin-solid'

export default defineConfig({
  server: { host: '127.0.0.1', port: 5110, strictPort: true },
  plugins: [tanstackStart(), nitro(), solid({ ssr: true })],
})
