import { Component, computed, input } from '@angular/core';
import { IsoTime } from '../../core/models/api.models';

/**
 * One pickup window as the kitchen reads it: its times, a bar of the orders booked out of its places, and the count
 * in words ("12 of 20", "Full"), so the load reads without the bar. Display only.
 */
@Component({
  selector: 'cc-window-load',
  template: `
    <div class="grid grid-cols-[7.5rem_minmax(0,1fr)_auto] items-center gap-3 font-display text-base">
      <span class="whitespace-nowrap text-fg">{{ start().slice(0, 5) }} to {{ end().slice(0, 5) }}</span>
      <div role="meter" [attr.aria-label]="'Orders, ' + start().slice(0, 5) + ' window'" [attr.aria-valuenow]="booked()" aria-valuemin="0"
        [attr.aria-valuemax]="capacity()" [attr.aria-valuetext]="label()" class="h-2.5 overflow-hidden rounded-sm bg-sunken">
        <div class="h-full bg-action" [style.width.%]="percent()"></div>
      </div>
      <span class="whitespace-nowrap text-right" [class]="full() ? 'font-bold text-fg' : 'text-fg-muted'">{{ label() }}</span>
    </div>
  `,
  host: { class: 'block' }
})
export class WindowLoadComponent {
  readonly start = input.required<IsoTime>();
  readonly end = input.required<IsoTime>();
  readonly booked = input.required<number>();
  readonly capacity = input.required<number>();

  readonly full = computed(() => this.booked() >= this.capacity());
  readonly percent = computed(() => (this.capacity() > 0 ? Math.min(100, (this.booked() / this.capacity()) * 100) : 0));
  readonly label = computed(() => (this.full() ? `Full, ${this.booked()}` : `${this.booked()} of ${this.capacity()}`));
}
