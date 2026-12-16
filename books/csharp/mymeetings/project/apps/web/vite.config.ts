import { tanstackStart } from '@tanstack/solid-start/plugin/vite'
import { nitro } from 'nitro/vite'
import { defineConfig } from 'vite'
import solid from 'vite-plugin-solid'

export default defineConfig(({ command }) => ({
  server: { host: '127.0.0.1', port: 5111, strictPort: true },
  plugins: [tanstackStart(), command === 'build' && nitro(), solid({ ssr: true })],
}))
