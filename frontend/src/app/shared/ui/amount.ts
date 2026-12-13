/** Under an amount field whose text is not a number (the counter's desk, a top-up by card). */
export const AMOUNT_UNREADABLE = $localize`:@@desk.amountUnreadable:Enter the amount as a number, such as 20 or 12.50.`;

/** "12,50", "12.50" or " 20 " as a number; null when it is not one. The API checks the range and the decimals (R34, R35). */
export function readAmount(text: string): number | null {
  const normalised = text.trim().replace(',', '.');
  if (!/^\d+(\.\d+)?$/.test(normalised)) return null;
  return Number(normalised);
}
