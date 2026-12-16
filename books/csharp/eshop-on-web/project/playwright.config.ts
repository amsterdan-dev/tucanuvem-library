import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
  testDir: './tests/e2e',
  fullyParallel: true,
  retries: process.env.CI ? 1 : 0,
  use: {
    baseURL: process.env.ESHOP_URL ?? 'http://127.0.0.1:5110',
    trace: 'retain-on-failure',
    launchOptions: { executablePath: process.env.PLAYWRIGHT_CHROME },
  },
  projects: [{ name: 'Chromium', use: { ...devices['Desktop Chrome'] } }],
})
