import { formatNumber } from '@angular/common';
import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';

/**
 * A RON amount in the app's language (D57): the number with two decimals in the locale's format, then a no-break space
 * and *RON*, the same unit in every language: `12,50 RON` in Romanian and French, `12.50 RON` in English. One format
 * for every price the UI shows, instead of the currency pipe, which puts the unit first in English and last elsewhere.
 */
export function formatRon(amount: number, locale: string): string {
  return `${formatNumber(amount, locale, '1.2-2')}\u00a0RON`;
}

/** `{{ price | ron }}`: `formatRon` with the app's `LOCALE_ID`. */
@Pipe({ name: 'ron' })
export class RonPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(amount: number): string {
    return formatRon(amount, this.locale);
  }
}
