import { Component, computed, input } from '@angular/core';
import { FOOD_FILL, categoryLabel, foodTone } from '../../shared/ui/food';
import { arrived, counted } from '../../shared/ui/motion';
import { cutoffShare } from '../../core/time/canteen-time';
import { plural } from '../../core/state/plural';
import { CategoryPortions } from './serving-line';

/** The ring's circumference in SVG units (`pathLength`), so the dash is a percentage. */
const RING = 100;

/**
 * The student menu's hero band (D51, UI5): one slim strip, so the dishes show without
 * scrolling (Sprint 9 item 10): the day's heading and one line on where the day stands, then what is left. For today, a
 * small ring that drains toward the cutoff (the share of the day before the cutoff still left, from the API's clock, D31)
 * beside the countdown; for a later day the cutoff on that day; for a closed day its state in the closed colour. Beside
 * it, the portions left across the menu, counting up as the day arrives, with one
 * bar split by category in the food colours and each category's number in words. Every motion is off under reduced
 * motion. A screen reader reads the deadline as one sentence (`deadline`) and the numbers as text, never the ring or
 * the count.
 */
@Component({
  selector: 'cc-menu-hero',
  template: `
    <div class="grid grid-cols-1 gap-x-8 gap-y-4 rounded-lg border border-rim bg-surface p-4 sm:grid-cols-2 md:px-6 md:py-5" data-menu-hero>
      <div class="min-w-0" [class.sm:col-span-2]="!deadline() || portionsTotal() === 0">
        <!-- One line on a phone, where a page's title size takes two: the dishes should show without scrolling. -->
        <h1 id="menu-title" class="font-display text-2xl font-bold leading-tight text-fg sm:text-page">{{ heading() }}</h1>
        @if (deadline()) {
          <div class="mt-2 flex items-center gap-3 text-sm" [class]="closed() ? 'rounded border border-closed/40 bg-closed-soft px-3 py-2 text-closed' : 'text-fg'" data-hero-state>
            @if (today() && !closed()) {
              <svg viewBox="0 0 36 36" class="h-8 w-8 shrink-0" aria-hidden="true" data-cutoff-ring>
                <circle cx="18" cy="18" r="14" fill="none" stroke-width="6" class="stroke-sunken" />
                <circle cx="18" cy="18" r="14" fill="none" stroke-width="6" transform="rotate(-90 18 18)" [attr.pathLength]="ring"
                  [attr.stroke-dasharray]="ring" [attr.stroke-dashoffset]="ringOffset()"
                  class="stroke-action transition-[stroke-dashoffset] duration-reveal ease-out" />
              </svg>
            }
            <p class="min-w-0" aria-hidden="true">
              {{ stateLead() }} <span class="font-display text-base font-bold">{{ stateValue() }}</span> {{ stateTail() }}
            </p>
            <p class="sr-only">{{ deadline() }}@if (closed()) {<span>&#32;{{ closedHint }}</span>}</p>
          </div>
        }
      </div>

      @if (deadline() && portionsTotal() > 0) {
        <div class="min-w-0 sm:border-l sm:border-rim sm:pl-8" data-hero-portions>
          <p class="text-sm text-fg-muted">
            <span class="font-display text-base font-bold text-fg" aria-hidden="true">{{ shownLeft() }}</span>
            <span class="sr-only">{{ portionsLeft() }}</span>
            &ngsp;<span>{{ portionsOf() }}</span>
          </p>
          <div class="mt-2 flex h-2 overflow-hidden rounded-sm bg-sunken" aria-hidden="true">
            @for (part of portions(); track part.category) {
              <span class="h-full border-r-2 border-r-surface transition-[width] duration-reveal ease-out last:border-r-0"
                [class]="fill(part.category)" [style.width.%]="arrivedShare(part)"></span>
            }
          </div>
          <div class="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-sm">
            <ul class="flex flex-wrap gap-x-4 gap-y-1 text-fg" aria-label="Portions left by category" i18n-aria-label="@@hero.byCategory">
              @for (part of portions(); track part.category) {
                <li class="flex items-center gap-1.5">
                  <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(part.category)" aria-hidden="true"></span>{{ categoryLabel(part.category) }}
                  <span class="font-display font-bold">{{ part.left }}</span>
                </li>
              }
            </ul>
            @if (soldOut() > 0) {
              <p class="font-semibold text-soldout">{{ soldOutText() }}</p>
            }
          </div>
        </div>
      }
    </div>
  `,
  host: { class: 'block' }
})
export class MenuHeroComponent {
  readonly heading = input.required<string>();
  /** The canteen's cutoff, `"10:00"` (D31); empty until the settings load. */
  readonly cutoff = input('');
  /** The chosen day's deadline in one sentence (`orderDeadline`); empty while no menu is chosen. */
  readonly deadline = input('');
  /** The chosen day is the canteen's today. */
  readonly today = input(false);
  readonly closed = input(false);
  /** Seconds to today's cutoff, null once today is closed or before the clock loads. */
  readonly secondsToCutoff = input<number | null>(null);
  /** The countdown in words ("1 h 5 min"). */
  readonly countdown = input('');
  /** The chosen day's long label for a later day ("Wed 2 Dec"). */
  readonly dayLabel = input('');
  readonly portions = input<CategoryPortions[]>([]);
  /** How many of the menu's dishes have no portion left. */
  readonly soldOut = input(0);

  readonly ring = RING;
  /** The ring and the bar grow in once the chosen day's state is shown (the menu loads after the band). */
  private readonly arrived = arrived(() => !!this.deadline());

  readonly portionsLeft = computed(() => this.portions().reduce((sum, part) => sum + part.left, 0));
  readonly portionsTotal = computed(() => this.portions().reduce((sum, part) => sum + part.total, 0));
  readonly shownLeft = counted(() => this.portionsLeft());

  /** The ring's dash offset: full until the band arrives, then the share of the day before the cutoff left. */
  readonly ringOffset = computed(() => {
    const seconds = this.secondsToCutoff();
    const share = seconds === null ? 0 : cutoffShare(seconds, this.cutoff());
    return RING * (1 - (this.arrived() ? share : 1));
  });

  /** What a closed day still allows, said after its deadline. */
  readonly closedHint = $localize`:@@hero.closedHint:You can still look, or pick a later day.`;

  /** "of 120 portions left on this menu", after the count. */
  readonly portionsOf = computed(() => {
    const total = this.portionsTotal();
    return plural(total, {
      one: $localize`:@@hero.portionsOf.one:of ${total}:total: portion left on this menu`,
      few: $localize`:@@hero.portionsOf.few:of ${total}:total: portions left on this menu`,
      other: $localize`:@@hero.portionsOf.other:of ${total}:total: portions left on this menu`
    });
  });
  readonly soldOutText = computed(() => {
    const count = this.soldOut();
    return plural(count, {
      one: $localize`:@@hero.soldOut.one:${count}:count: dish sold out`,
      few: $localize`:@@hero.soldOut.few:${count}:count: dishes sold out`,
      other: $localize`:@@hero.soldOut.other:${count}:count: dishes sold out`
    });
  });

  // The state's three lines ("Orders close" / "in 1 h 5 min" / "at 10:00 today") are shown only; a screen reader reads
  // `deadline`, one whole sentence, instead.
  readonly stateLead = computed(() => (this.closed() ? $localize`:@@hero.lead.closed:Ordering closed` : $localize`:@@hero.lead.open:Orders close`));
  readonly stateValue = computed(() => {
    const cutoff = this.cutoff();
    const countdown = this.countdown();
    if (!this.closed() && this.today() && countdown) return $localize`:@@hero.value.in:in ${countdown}:countdown:`;
    return $localize`:@@hero.value.at:at ${cutoff}:cutoff:`;
  });
  readonly stateTail = computed(() => {
    const cutoff = this.cutoff();
    const day = this.dayLabel();
    if (this.closed()) return this.closedHint;
    if (this.today()) return this.countdown() ? $localize`:@@hero.tail.atToday:at ${cutoff}:cutoff: today` : $localize`:@@hero.tail.today:today`;
    return $localize`:@@hero.tail.on:on ${day}:date:`;
  });

  protected readonly categoryLabel = categoryLabel;

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  /** A category's share of the bar: its portions left of every portion cooked, empty until the band arrives. */
  arrivedShare(part: CategoryPortions): number {
    const total = this.portionsTotal();
    return this.arrived() && total > 0 ? (part.left / total) * 100 : 0;
  }
}
