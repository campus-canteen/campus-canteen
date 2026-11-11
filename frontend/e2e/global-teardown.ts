// Runs once after every end-to-end run (playwright.config.ts): deletes the temporary SQLite database the API was started
// on, with its journal files, so runs do not pile up databases in the temp folder. When an API already running was
// reused (outside CI), the file was never created, and there is nothing to delete.
import { rmSync } from 'node:fs';

export default function globalTeardown(): void {
  const database = process.env['E2E_DATABASE'];
  if (!database) return;
  for (const file of [database, `${database}-journal`, `${database}-wal`, `${database}-shm`]) {
    try {
      rmSync(file, { force: true });
    } catch (error) {
      // The API may still hold the file while Playwright stops it; a leftover file must not fail a green run.
      console.warn(`Could not delete ${file}: ${(error as Error).message}`);
    }
  }
}
