import { Component, computed, input } from '@angular/core';
import { IsoTime } from '../../core/models/api.models';
import { plural } from '../../core/state/plural';

/** Above this many places a slot shows a count instead of one mark per place. */
export const MAX_MARKS = 24;

/**
 * A pickup window in the timetable column (D43): start and end in the tabular face, the places left in words, and one
 * mark per place, filled when booked, so how full a window is reads at a glance. `<button ccWindowSlot>` keeps the
 * native button; a full window is disabled (a hint from the API's numbers, R3: the API decides), the chosen one says
 * `aria-pressed`.
 */
@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- an attribute on the native element it keeps (D43)
  selector: 'button[ccWindowSlot]',
  template: `
    <span class="shrink-0 font-display text-sm font-bold leading-none" i18n="@@slot.window">{{ start().slice(0, 5) }}<span class="font-normal"> to {{ end().slice(0, 5) }}</span></span>
    <span class="flex min-w-0 flex-1 items-center justify-end gap-3">
      @if (capacity() <= maxMarks) {
        <!-- One row whatever the width: each mark narrows (down to 2 px) instead of the row wrapping. -->
        <span class="grid min-w-0 justify-end gap-px sm:gap-0.5" [style.grid-template-columns]="'repeat(' + capacity() + ', minmax(2px, 4px))'" aria-hidden="true">
          @for (mark of marks(); track $index) {
            <span class="h-2.5 rounded-sm" [class]="mark ? markBooked() : markFree()"></span>
          }
        </span>
      }
      <span class="w-24 shrink-0 text-right text-sm" [class.font-semibold]="full()">{{ placesText() }}</span>
    </span>
  `,
  host: { '[class]': 'classes()', '[attr.aria-pressed]': 'selected()', '[disabled]': 'full()' }
})
export class WindowSlotComponent {
  readonly start = input.required<IsoTime>();
  readonly end = input.required<IsoTime>();
  readonly capacity = input.required<number>();
  readonly booked = input.required<number>();
  readonly selected = input(false);
  readonly maxMarks = MAX_MARKS;

  readonly full = computed(() => this.booked() >= this.capacity());
  readonly left = computed(() => Math.max(0, this.capacity() - this.booked()));
  /** "Full", or the places left ("3 left"). */
  readonly placesText = computed(() => {
    const left = this.left();
    if (this.full()) return $localize`:@@slot.full:Full`;
    return plural(left, {
      one: $localize`:@@slot.left.one:${left}:count: left`,
      few: $localize`:@@slot.left.few:${left}:count: left`,
      other: $localize`:@@slot.left.other:${left}:count: left`
    });
  });
  readonly marks = computed(() => Array.from({ length: this.capacity() }, (_, index) => index < this.booked()));
  readonly classes = computed(() => {
    const base = 'relative flex min-h-tap w-full shrink-0 items-center gap-3 rounded-sm border-b px-3 py-1 text-left last:border-b-transparent focus-visible:z-10 transition-colors duration-quick ease-out ';
    if (this.full()) return base + 'border-rim/60 bg-sunken text-fg-muted';
    return base + (this.selected() ? 'border-action bg-action text-on-action' : 'border-rim/60 bg-surface text-fg hover:bg-sunken');
  });

  markBooked(): string {
    return this.selected() ? 'bg-on-action' : 'bg-fg';
  }

  markFree(): string {
    return this.selected() ? 'bg-on-action/30' : 'bg-rim';
  }
}
