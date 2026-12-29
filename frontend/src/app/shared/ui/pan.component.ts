import { Component, computed, input, signal } from '@angular/core';
import { Allergen } from '../../core/models/api.models';
import { plural } from '../../core/state/plural';
import { allergenWords } from './allergens';
import { FOOD_FILL, categoryLabel, foodTone } from './food';
import { arrived } from './motion';
import { RonPipe } from './ron.pipe';

export type PanState = 'full' | 'low' | 'soldout';

/** At or below this share of the portions a pan reads "low": a display hint only, the API decides (R4). */
export const LOW_SHARE = 0.2;

/**
 * A description longer than this many characters is cut to one line on the pan, with *More* to read the rest: about one
 * line of the pan's narrowest width (a phone, or three pans in a row). A shorter one shows whole and needs no button.
 */
export const DESCRIPTION_PREVIEW = 40;

export function panState(left: number, total: number): PanState {
  if (left <= 0) return 'soldout';
  return total > 0 && left / total <= LOW_SHARE ? 'low' : 'full';
}

/**
 * The pan: one dish on the serving line, the signature of D43. Its fill bar is the portions left out of the portions
 * cooked (R4 made visible), in the category's food colour. Every state also reads without colour: the words
 * ("12 left", "Only 2 left", "Sold out"), the bar's length, and hatching for an empty pan. The action (add to the
 * ticket) is projected, so the pan only shows. The fill eases in from empty when the pan arrives and to its new level
 * when the portions change (the reveal duration, D51); under reduced motion it stands at its level at once.
 * Under the price, the dish's description (one line, *More* for the rest) and its allergens in words, or "No allergens
 * listed" when the canteen entered none (D49): never icons alone, and never a claim that a dish is safe.
 */
@Component({
  selector: 'cc-pan',
  imports: [RonPipe],
  template: `
    <article class="flex h-full flex-col rounded border border-rim bg-surface" [attr.data-state]="state()">
      <div class="flex items-center gap-2 border-b border-rim px-4 py-1.5">
        <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill()" aria-hidden="true"></span>
        <p class="text-sm text-fg-muted">{{ categoryText() }}</p>
      </div>
      <div class="flex flex-1 flex-col gap-3 p-4">
        <div>
          <h3 [id]="nameId" class="font-display text-base font-bold leading-snug text-fg">{{ name() }}</h3>
          <p class="mt-0.5 font-display text-sm text-fg">{{ price() | ron }}</p>
          @if (description()) {
            <p [id]="descriptionId" class="mt-2 text-sm text-fg-muted" [class.line-clamp-1]="long() && !expanded()" data-pan-description>{{ description() }}</p>
            @if (long()) {
              <button type="button" class="-my-2 inline-flex min-h-tap items-center text-sm font-semibold text-fg underline underline-offset-2"
                [attr.aria-expanded]="expanded()" [attr.aria-controls]="descriptionId" (click)="expanded.set(!expanded())" data-pan-more>
                @if (expanded()) {
                  <ng-container i18n="@@pan.less">Less<span class="sr-only"> about {{ name() }}</span></ng-container>
                } @else {
                  <ng-container i18n="@@pan.more">More<span class="sr-only"> about {{ name() }}</span></ng-container>
                }
              </button>
            }
          }
          <p class="mt-2 text-sm" [class]="allergens().length ? 'text-fg' : 'text-fg-muted'" data-pan-allergens>
            @if (allergens().length) { <span class="font-semibold" i18n="@@pan.allergens">Allergens:</span>&ngsp; }{{ allergenText() }}
          </p>
        </div>
        <div class="mt-auto">
          <div role="meter" aria-label="Portions left" i18n-aria-label="@@pan.portionsLeft" [attr.aria-valuenow]="shownLeft()" aria-valuemin="0" [attr.aria-valuemax]="total()"
            [attr.aria-valuetext]="label()" class="h-1.5 overflow-hidden rounded-sm bg-sunken" [class.hatch]="state() === 'soldout'">
            <div class="h-full transition-[width] duration-reveal ease-out" [class]="fill()" [style.width.%]="shownPercent()" data-pan-fill></div>
          </div>
          <p class="mt-2 flex flex-wrap items-baseline justify-between gap-x-2 font-display text-sm">
            <span class="font-bold" [class]="state() === 'soldout' ? 'text-soldout' : 'text-fg'">{{ label() }}</span>
            <span class="text-sm text-fg-muted" i18n="@@pan.of">of {{ total() }}</span>
          </p>
        </div>
        <ng-content />
      </div>
    </article>
  `,
  host: { class: 'block h-full' }
})
export class PanComponent {
  readonly name = input.required<string>();
  readonly category = input.required<string>();
  readonly price = input.required<number>();
  readonly left = input.required<number>();
  readonly total = input.required<number>();
  readonly description = input('');
  readonly allergens = input<readonly Allergen[]>([]);

  private static next = 0;
  readonly descriptionId = `cc-pan-description-${PanComponent.next++}`;
  /** The name's id, for the control a page puts in the pan (*Add to cart*): `aria-describedby` says which dish it is for. */
  readonly nameId = `cc-pan-name-${PanComponent.next++}`;
  /** Whether the whole description shows (only a long one is ever cut). */
  readonly expanded = signal(false);
  readonly long = computed(() => this.description().length > DESCRIPTION_PREVIEW);
  readonly allergenText = computed(() => allergenWords(this.allergens()));

  readonly shownLeft = computed(() => Math.max(0, this.left()));
  readonly state = computed(() => panState(this.left(), this.total()));
  readonly fill = computed(() => FOOD_FILL[foodTone(this.category())]);
  readonly categoryText = computed(() => categoryLabel(this.category()));
  readonly percent = computed(() => (this.total() > 0 ? Math.min(100, (this.shownLeft() / this.total()) * 100) : 0));
  private readonly arrived = arrived();
  /** The fill drawn: empty until the pan has arrived, then the portions left. */
  readonly shownPercent = computed(() => (this.arrived() ? this.percent() : 0));
  readonly label = computed(() => {
    const state = this.state();
    const left = this.left();
    if (state === 'soldout') return $localize`:@@dish.soldOut:Sold out`;
    return state === 'low'
      ? plural(left, {
        one: $localize`:@@pan.onlyLeft.one:Only ${left}:count: left`,
        few: $localize`:@@pan.onlyLeft.few:Only ${left}:count: left`,
        other: $localize`:@@pan.onlyLeft.other:Only ${left}:count: left`
      })
      : plural(left, {
        one: $localize`:@@pan.left.one:${left}:count: left`,
        few: $localize`:@@pan.left.few:${left}:count: left`,
        other: $localize`:@@pan.left.other:${left}:count: left`
      });
  });
}
