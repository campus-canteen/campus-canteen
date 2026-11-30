import { SaveFile } from '../app/core/export/csv';

/** An element's text as read aloud: every piece of text separated by a space (Angular drops the whitespace between elements). */
export function words(element: Element): string {
  const walker = element.ownerDocument.createTreeWalker(element, NodeFilter.SHOW_TEXT);
  const parts: string[] = [];
  while (walker.nextNode()) parts.push(walker.currentNode.textContent!.trim());
  return parts.filter(Boolean).join(' ');
}

/** The words of each cell of a row (or of each header cell), in order. */
export function cellWords(row: Element, selector = 'td'): string[] {
  return Array.from(row.querySelectorAll(selector)).map(words);
}

/** A file an *Export CSV* saved through a fake `SAVE_FILE`. */
export interface SavedFile { fileName: string; blob: Blob }

/** A fake `SAVE_FILE` that records each file into `saved`. */
export function recordSaves(saved: SavedFile[]): SaveFile {
  return (fileName, blob) => saved.push({ fileName, blob });
}

/** A saved CSV's lines (CRLF-separated; the last is empty, after the final line end). */
export async function csvLines(file: SavedFile): Promise<string[]> {
  return (await file.blob.text()).split('\r\n');
}
