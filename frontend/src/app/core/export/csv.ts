import { InjectionToken } from '@angular/core';

/**
 * CSV exports (D51): what a staff table shows, built in the browser from what the page already loaded, so no API route
 * is needed (the forecast log is the one export with a route of its own). UTF-8 with a byte-order mark, so Excel reads
 * ș, ț and ă; comma-separated; RFC 4180 quoting and CRLF line ends; a header row in words; dates as the API sends them
 * (yyyy-MM-dd). Never offered on a student's page.
 */
export type CsvCell = string | number | null | undefined;

export interface CsvColumn<T> {
  header: string;
  value: (row: T) => CsvCell;
}

/** A table ready to export: its file name, header and rows. */
export interface CsvTable {
  fileName: string;
  header: readonly string[];
  rows: readonly (readonly CsvCell[])[];
}

/** `campuscanteen-<what>-<date>.csv`, `-<from>-<to>` for a range, or no date for a list that is not a day's (dishes). */
export function csvFileName(what: string, from?: string, to?: string): string {
  const dates = from ? `-${from}${to && to !== from ? `-${to}` : ''}` : '';
  return `campuscanteen-${what}${dates}.csv`;
}

/**
 * The file name in a `Content-Disposition` header (ASP.NET sends `filename=` and `filename*=UTF-8''`; the second wins),
 * or null when there is none.
 */
export function attachmentName(header: string | null): string | null {
  if (!header) return null;
  const encoded = /filename\*\s*=\s*UTF-8''([^;]+)/i.exec(header);
  if (encoded) {
    try {
      return decodeURIComponent(encoded[1].trim());
    } catch {
      // A malformed encoding: fall back to the plain name.
    }
  }
  const plain = /filename\s*=\s*"?([^";]+)"?/i.exec(header);
  return plain ? plain[1].trim() : null;
}

export function csvTable<T>(fileName: string, columns: readonly CsvColumn<T>[], rows: readonly T[]): CsvTable {
  return { fileName, header: columns.map(column => column.header), rows: rows.map(row => columns.map(column => column.value(row))) };
}

/**
 * One cell. A number as it is. Text that a spreadsheet would run as a formula (starting with =, +, -, @, a tab or a
 * carriage return: a dish or a student's name is typed by people) gets a leading apostrophe, so it stays text (OWASP,
 * CSV injection). Then RFC 4180: quoted when it holds a comma, a quote, a line break or an edge space, quotes doubled.
 */
export function csvCell(value: CsvCell): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'number') return String(value);
  const text = /^[=+\-@\t\r]/.test(value) ? `'${value}` : value;
  return /[",\r\n]|^\s|\s$/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
}

/** The file's text: the byte-order mark, the header, each row, every line ended by CRLF. */
export function toCsv(table: Pick<CsvTable, 'header' | 'rows'>): string {
  const lines = [table.header, ...table.rows].map(cells => cells.map(csvCell).join(','));
  return `\uFEFF${lines.map(line => `${line}\r\n`).join('')}`;
}

export function csvBlob(table: CsvTable): Blob {
  return new Blob([toCsv(table)], { type: 'text/csv;charset=utf-8' });
}

/** Hands a file to the browser to save. */
export type SaveFile = (fileName: string, blob: Blob) => void;

/** Saves through a temporary link with `download`, the way every browser saves a file made in the page. */
export const saveFile: SaveFile = (fileName, blob) => {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.hidden = true;
  document.body.append(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url));
};

/** How the *Export CSV* button saves; a spec provides a fake. */
export const SAVE_FILE = new InjectionToken<SaveFile>('SAVE_FILE', { providedIn: 'root', factory: () => saveFile });

/** Builds and saves one table's CSV. */
export function downloadCsv<T>(fileName: string, columns: readonly CsvColumn<T>[], rows: readonly T[], save: SaveFile = saveFile): void {
  const table = csvTable(fileName, columns, rows);
  save(table.fileName, csvBlob(table));
}
