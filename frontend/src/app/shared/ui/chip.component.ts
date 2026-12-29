import { Component, computed, input } from '@angular/core';
import { FOOD_FILL, FoodTone } from './food';

/**
 * A chip: one choice among several (a day, a category). `<button ccChip [pressed]="...">` keeps the native button and
 * says its state with `aria-pressed`; the chosen chip is the action fill, so it never relies on colour alone. A `tone`
 * adds the category's food mark.
 */
@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- an attribute on the native element it keeps (D43)
  selector: 'button[ccChip]',
  template: `
    @if (tone(); as tone) { <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="mark(tone)" aria-hidden="true"></span> }
    <ng-content />
  `,
  host: { '[class]': 'classes()', '[attr.aria-pressed]': 'pressed()' }
})
export class ChipComponent {
  readonly pressed = input(false);
  readonly tone = input<FoodTone | null>(null);
  readonly classes = computed(() =>
    'inline-flex min-h-tap items-center gap-2 rounded border px-3 text-sm font-semibold transition-colors duration-quick ease-out ' +
    (this.pressed() ? 'border-action bg-action text-on-action' : 'border-rim-strong/60 bg-surface text-fg hover:bg-sunken'));

  mark(tone: FoodTone): string {
    return `${FOOD_FILL[tone]}${this.pressed() ? ' ring-1 ring-on-action' : ''}`;
  }
}
