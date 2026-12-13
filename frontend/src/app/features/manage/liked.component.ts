import { formatNumber } from '@angular/common';
import { Component, LOCALE_ID, inject, input } from '@angular/core';
import { plural } from '../../core/state/plural';

/**
 * A dish's liked share in words (R31, D65): the API's share of thumbs up as a whole percent, and of how many ratings
 * (*67 % of 3 ratings*), so a 100 % from one rating reads as such. Only for a rated dish: one without is the dash of
 * {@link LikedComponent}. The period report, Dishes and Forecast all say it this way (Sprint 8 item 4).
 */
export function likedText(share: number, count: number, locale: string): string {
  const percent = formatNumber(Math.round(share * 100), locale, '1.0-0');
  const ratings = formatNumber(count, locale, '1.0-0');
  return plural(count, {
    one: $localize`:@@period.likedOf.one:${percent}:percent:\u00a0% of ${ratings}:ratings:\u00a0rating`,
    few: $localize`:@@period.likedOf.few:${percent}:percent:\u00a0% of ${ratings}:ratings:\u00a0ratings`,
    other: $localize`:@@period.likedOf.other:${percent}:percent:\u00a0% of ${ratings}:ratings:\u00a0ratings`
  });
}

/**
 * A *Liked* cell's content: {@link likedText} for a rated dish, or a dash heard as *Not rated* when `share` is null
 * (no rating, never 0 %). The `sr-only` text sits in a table cell, which `cc-table-frame` keeps from widening the page.
 */
@Component({
  selector: 'cc-liked',
  template: `
    @let value = share();
    @if (value === null) {
      <span aria-hidden="true">–</span><span class="sr-only" i18n="@@period.notRated">Not rated</span>
    } @else { {{ text(value) }} }
  `
})
export class LikedComponent {
  private readonly locale = inject(LOCALE_ID);
  readonly share = input.required<number | null>();
  readonly ratings = input.required<number>();

  text(share: number): string {
    return likedText(share, this.ratings(), this.locale);
  }
}
