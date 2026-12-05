import { Component, computed, input } from '@angular/core';
import { FOOD_FILL, categoryLabel, foodTone } from '../../shared/ui/food';
import { arrived, counted } from '../../shared/ui/motion';
import { cutoffShare } from '../../core/time/canteen-time';
import { plural } from '../../core/state/plural';
import { CategoryPortions } from './serving-line';

/** The ring's circumference in SVG units (`pathLength`), so the dash is a percentage. */
const RING = 100;

/**
 * The student menu's hero band (D51, UI5): the day's heading, then where the day stands and what is left. For today,
 * a ring that drains toward the cutoff (the share of the day before the cutoff still left, from the API's clock, D31)
 * with the cutoff inside it and the countdown beside it; for a later day the cutoff on that day; for a closed day its
 * state in the closed colour. Beside it, the portions left across the menu, counting up as the day arrives, with one
 * bar split by category in the food colours and each category's number in words. Every motion is off under reduced
 * motion. A screen reader reads the deadline as one sentence (`deadline`) and the numbers as text, never the ring or
 * the count.
 */
@Component({
  selector: 'cc-menu-hero',
  template: `
    <div class="rounded-lg border border-rim bg-surface" data-menu-hero>
      <div class="p-5 md:p-8">
        <h1 id="menu-title" class="font-display text-3xl font-bold leading-[1.05] text-fg md:text-5xl">{{ heading() }}</h1>
        @if (cutoff()) {
          <p class="mt-3 max-w-prose text-base text-fg-muted" i18n="@@hero.intro">One order per day. You can change or cancel it in My orders until {{ cutoff() }} on its day.</p>
        }
      </div>

      @if (deadline()) {
        <div class="grid grid-cols-1 border-t border-rim sm:grid-cols-2">
          <div class="flex items-center gap-4 p-5 md:px-8" [class]="closed() ? 'bg-closed-soft text-closed' : 'text-fg'" data-hero-state>
            @if (today()) {
              <svg viewBox="0 0 36 36" class="h-20 w-20 shrink-0" aria-hidden="true" data-cutoff-ring>
                <circle cx="18" cy="18" r="15" fill="none" stroke-width="4" class="stroke-sunken" />
                <circle cx="18" cy="18" r="15" fill="none" stroke-width="4" transform="rotate(-90 18 18)" [attr.pathLength]="ring"
                  [attr.stroke-dasharray]="ring" [attr.stroke-dashoffset]="ringOffset()" [class]="closed() ? 'stroke-closed' : 'stroke-action'"
                  class="transition-[stroke-dashoffset] duration-reveal ease-out" />
                <text x="18" y="18" font-size="8" class="fill-current font-display font-bold" text-anchor="middle" dominant-baseline="central">{{ cutoff() }}</text>
              </svg>
            }
            <p class="min-w-0" aria-hidden="true">
              <span class="block text-sm font-semibold" [class.text-fg-muted]="!closed()">{{ stateLead() }}</span>
              <span class="block font-display text-3xl font-bold leading-tight">{{ stateValue() }}</span>
              <span class="block text-sm" [class.text-fg-muted]="!closed()">{{ stateTail() }}</span>
            </p>
            <p class="sr-only">{{ deadline() }}@if (closed()) {<span>&#32;{{ closedHint }}</span>}</p>
          </div>

          @if (portionsTotal() > 0) {
            <div class="border-t border-rim p-5 sm:border-l sm:border-t-0 md:px-8" data-hero-portions>
              <p class="flex flex-wrap items-baseline gap-x-2 font-display text-fg">
                <span class="text-3xl font-bold leading-tight" aria-hidden="true">{{ shownLeft() }}</span>
                <span class="sr-only">{{ portionsLeft() }}</span>
                <span class="font-sans text-sm text-fg-muted">{{ portionsOf() }}</span>
              </p>
              <div class="mt-3 flex h-3 overflow-hidden rounded-sm bg-sunken" aria-hidden="true">
                @for (part of portions(); track part.category) {
                  <span class="h-full border-r-2 border-r-surface transition-[width] duration-reveal ease-out last:border-r-0"
                    [class]="fill(part.category)" [style.width.%]="arrivedShare(part)"></span>
                }
              </div>
              <ul class="mt-3 flex flex-wrap gap-x-4 gap-y-1 text-sm text-fg" aria-label="Portions left by category" i18n-aria-label="@@hero.byCategory">
                @for (part of portions(); track part.category) {
                  <li class="flex items-center gap-1.5">
                    <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(part.category)" aria-hidden="true"></span>{{ categoryLabel(part.category) }}
                    <span class="font-display font-bold">{{ part.left }}</span>
                  </li>
                }
              </ul>
              @if (soldOut() > 0) {
                <p class="mt-2 text-sm font-semibold text-soldout">{{ soldOutText() }}</p>
              }
            </div>
          }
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
    const share = this.closed() || seconds === null ? 0 : cutoffShare(seconds, this.cutoff());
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
