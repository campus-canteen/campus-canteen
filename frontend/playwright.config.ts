import { defineConfig } from '@playwright/test';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

// End-to-end tests (frontend-testing skill): the real UI on :4200 against the real API on :5080.
// When nothing is running, the API starts on a fresh temporary SQLite file with a 00:00 cutoff, so today is always
// closed and the next days always open, whatever the hour. Outside CI, servers already running are reused.
// The path is chosen once and kept in the environment: workers load this config again and inherit it, and
// e2e/global-teardown.ts deletes the file after the run, so no database is left in the temp folder.
process.env['E2E_DATABASE'] ??= join(tmpdir(), `campus-canteen-e2e-${Date.now()}.db`);
const database = process.env['E2E_DATABASE'];

export default defineConfig({
  testDir: 'e2e',
  testMatch: '**/*.e2e.ts',
  globalTeardown: './e2e/global-teardown.ts',
  // One database, menu dates picked from it: run the flows one after another.
  workers: 1,
  fullyParallel: false,
  forbidOnly: !!process.env['CI'],
  retries: 0,
  timeout: 60_000,
  reporter: process.env['CI'] ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: 'http://localhost:4200',
    channel: process.env['E2E_CHANNEL'] || undefined,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure'
  },
  // Every flow on a desktop, all but the manager's on a phone, the manager's and the counter's (its scan too) on a tablet (README §11).
  projects: [
    { name: 'desktop', use: { viewport: { width: 1600, height: 1000 } } },
    { name: 'phone', use: { viewport: { width: 360, height: 800 }, isMobile: true, hasTouch: true }, testIgnore: /publisher/ },
    { name: 'tablet', use: { viewport: { width: 768, height: 1024 }, hasTouch: true }, testMatch: /(publisher|counter|qr-ticket)\.e2e\.ts/ }
  ],
  webServer: [
    {
      command: 'dotnet run --project ../src/CampusCanteen.Api',
      url: 'http://localhost:5080/api/v1/canteen/settings',
      reuseExistingServer: !process.env['CI'],
      timeout: 180_000,
      env: { ConnectionStrings__Canteen: `Data Source=${database}`, Canteen__OrderCutoffLocal: '00:00' }
    },
    {
      command: 'npm start',
      url: 'http://localhost:4200',
      reuseExistingServer: !process.env['CI'],
      timeout: 180_000
    }
  ]
});
