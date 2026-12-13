import { defineConfig } from '@playwright/test';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

// The late end-to-end run (frontend-testing skill, Sprint 8 item 5): the flows that need today still open. The main run
// (playwright.config.ts) closes today at 00:00, so no order for today exists there; this run starts the API with a 23:59
// cutoff, so one flow can order for today, have the counter hand it out and rate it (R31, D65). A config of its own,
// because `webServer` belongs to a config, not a project, and the dev server proxies to one API on :5080.
// Its own temporary database (E2E_LATE_DATABASE, chosen once, deleted by e2e/global-teardown.ts) and never an API
// already running, which may close today at another hour: if :5080 is taken, stop that API first.
process.env['E2E_LATE_DATABASE'] ??= join(tmpdir(), `campus-canteen-e2e-late-${Date.now()}.db`);
const database = process.env['E2E_LATE_DATABASE'];

export default defineConfig({
  testDir: 'e2e-late',
  testMatch: '**/*.e2e.ts',
  globalTeardown: './e2e/global-teardown.ts',
  workers: 1,
  fullyParallel: false,
  forbidOnly: !!process.env['CI'],
  retries: 0,
  timeout: 120_000,
  outputDir: 'test-results-late',
  reporter: process.env['CI'] ? [['list'], ['html', { open: 'never', outputFolder: 'playwright-report-late' }]] : 'list',
  use: {
    baseURL: 'http://localhost:4200',
    channel: process.env['E2E_CHANNEL'] || undefined,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure'
  },
  // Desktop only: today's menu is one per database, and the flow takes it.
  projects: [{ name: 'desktop', use: { viewport: { width: 1600, height: 1000 } } }],
  webServer: [
    {
      command: 'dotnet run --project ../src/CampusCanteen.Api',
      url: 'http://localhost:5080/api/v1/canteen/settings',
      reuseExistingServer: false,
      timeout: 180_000,
      env: { ConnectionStrings__Canteen: `Data Source=${database}`, Canteen__OrderCutoffLocal: '23:59' }
    },
    {
      command: 'npm start',
      url: 'http://localhost:4200',
      reuseExistingServer: !process.env['CI'],
      timeout: 180_000
    }
  ]
});
