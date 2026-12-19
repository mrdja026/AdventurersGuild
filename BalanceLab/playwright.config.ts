import { defineConfig } from '@playwright/test'
export default defineConfig({
  testMatch: 'dashboard.spec.ts',
  outputDir: '../Unity/Logs/BalanceLab/browser',
  use: { channel: 'chrome', baseURL: 'http://127.0.0.1:8766', viewport: { width: 1440, height: 1050 } },
  webServer: {
    command: '"..\\Launch Balance Lab.cmd"',
    env: { GUILD_LAB_TEST: '1' },
    url: 'http://127.0.0.1:8766/api/library',
    timeout: 60000,
  },
  timeout: 45000,
})
