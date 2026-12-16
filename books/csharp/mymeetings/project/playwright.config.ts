import { defineConfig, devices } from '@playwright/test'

const localTlsKey = process.env.MYMEETINGS_TEST_TLS_SPKI

export default defineConfig({
  testDir: './tests/e2e',
  timeout: 120_000,
  expect: { timeout: 15_000 },
  use: {
    ...devices['Desktop Chrome'],
    baseURL: process.env.MYMEETINGS_WEB_URL ?? 'http://127.0.0.1:5111',
    trace: 'retain-on-failure',
    launchOptions: {
      executablePath: process.env.PLAYWRIGHT_CHROME,
      args: localTlsKey ? [`--ignore-certificate-errors-spki-list=${localTlsKey}`] : undefined,
    },
  },
})
