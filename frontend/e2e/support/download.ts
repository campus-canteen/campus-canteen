import { readFile } from 'node:fs/promises';
import { Locator, Page } from '@playwright/test';

/** A CSV the browser saved: the name it suggested and its lines (CRLF-separated; the first starts with the byte-order mark). */
export interface SavedCsv {
  name: string;
  lines: string[];
}

/** Clicks a control that downloads a CSV (an *Export CSV* or the forecast log's *Download CSV*) and reads the saved file. */
export async function saveCsv(page: Page, control: Locator): Promise<SavedCsv> {
  const download = page.waitForEvent('download');
  await control.click();
  const file = await download;
  return { name: file.suggestedFilename(), lines: (await readFile(await file.path(), 'utf8')).split('\r\n') };
}

/** The *Export CSV* button of the section whose table is framed as `label` (`cc-table-frame`'s region name). */
export function exportOf(page: Page, label: string): Locator {
  return page.locator('section', { has: page.locator('cc-table-frame').getByRole('region', { name: label, exact: true }) }).getByRole('button', { name: 'Export CSV' });
}
