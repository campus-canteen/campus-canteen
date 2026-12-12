import { Component, DestroyRef, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DailyMenu, Product, PublishDailyMenuRequest } from '../../core/models/api.models';
import { addDays, CanteenDay, formatMenuDate } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';

/** Accessible names that hold a dish, a day or a time, in the app's language (D57). */
const LABELS = {
  form: (day: string) => $localize`:@@copy.form:Copy the menu of ${day}:day:`
};

/**
 * Copies a menu to another day in its expanded row under Published menus (Sprint 6 item 2, CP1), through the existing
 * `POST /api/v1/daily-menus` (UC-6): the same dishes with their portions, the same windows with their places. Orders
 * and bookings are not copied. A deactivated dish is left out (the API would refuse it, `MenuItem.Inactive`) and the
 * row says how many. The date starts on the first day from the canteen's today on without a menu in the list; a date
 * that has one is a hint only: the API decides (`DailyMenu.AlreadyPublished`, `DateInPast`), and its refusal shows here,
 * in the row, with the form still open.
 */
@Component({
  selector: 'cc-menu-copy',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <form (ngSubmit)="publish()" [attr.aria-label]="labels.form(label())">
      <div class="flex flex-wrap items-end gap-x-4 gap-y-2">
        <cc-field label="Copy to" i18n-label="@@copy.date" class="w-52" [hint]="date() ? format(date()) : ''" [error]="takenError()">
          <input ccInput type="date" name="copy-date" [min]="day()?.today ?? ''" [(ngModel)]="date">
        </cc-field>
        <p class="min-w-0 flex-1 basis-64 pb-2 text-sm text-fg" data-copy-summary i18n="@@copy.summary">Dishes with their portions: <span class="font-display font-semibold">{{ request().entries.length }}</span>. Pickup windows with their places: <span class="font-display font-semibold">{{ request().slots.length }}</span>. Orders and bookings are not copied.</p>
      </div>
      @if (leftOut()) {
        <p class="mt-3 text-sm text-fg-muted" data-copy-left-out>
          @if (request().entries.length) {
            <ng-container i18n="@@copy.leftOut">{leftOut(), plural, =1 {<span class="font-display font-semibold text-fg">1</span> deactivated dish is left out. Reactivate it in Dishes to copy it too.} other {<span class="font-display font-semibold text-fg">{{ leftOut() }}</span> deactivated dishes are left out. Reactivate them in Dishes to copy them too.}}</ng-container>
          } @else {
            <ng-container i18n="@@copy.allDeactivated">Every dish on this menu is deactivated, so there is nothing to copy. Reactivate them in Dishes first.</ng-container>
          }
        </p>
      }
      <div aria-live="polite">
        @if (error()) { <p role="alert" class="mt-4 rounded border border-danger/40 bg-danger-soft p-3 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>
      <div class="mt-5 flex flex-wrap items-center justify-end gap-2">
        <button ccButton variant="quiet" type="button" (click)="cancelled.emit()" i18n="@@action.cancel">Cancel</button>
        <button ccButton type="submit" [disabled]="!canPublish()" i18n="@@copy.publish">Publish copy</button>
      </div>
    </form>
  `
})
export class MenuCopyComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  protected readonly labels = LABELS;
  private readonly api = inject(DailyMenusApiService);
  protected readonly format = formatMenuDate;

  /** The menu to copy: a published one, or a past day's. */
  readonly menu = input.required<DailyMenu>();
  /** The menu's day as its row says it, for the form's name. */
  readonly label = input('');
  /** The active dishes: a dish not among them is deactivated and left out. */
  readonly products = input.required<Product[]>();
  /** The canteen's day from the API, for the earliest date. */
  readonly day = input<CanteenDay | null>(null);
  /** The dates that already have a menu in the list. */
  readonly taken = input<string[]>([]);
  readonly copied = output<DailyMenu>();
  readonly cancelled = output<void>();

  readonly date = signal('');
  readonly saving = signal(false);
  readonly error = signal('');

  /** The `POST` body: the menu's active dishes with their portions, its windows with their places, by start. */
  readonly request = computed<PublishDailyMenuRequest>(() => {
    const active = new Set(this.products().map(product => product.id));
    const menu = this.menu();
    return {
      date: this.date(),
      entries: menu.entries.filter(entry => active.has(entry.menuItemId)).map(entry => ({ menuItemId: entry.menuItemId, portionsTotal: entry.portionsTotal })),
      slots: [...menu.slots].sort((a, b) => a.start.localeCompare(b.start)).map(slot => ({ start: slot.start, end: slot.end, capacity: slot.capacity }))
    };
  });
  readonly leftOut = computed(() => this.menu().entries.length - this.request().entries.length);
  readonly takenError = computed(() => (this.taken().includes(this.date()) ? $localize`:@@copy.taken:This day already has a menu. Choose another.` : ''));
  readonly canPublish = computed(() => !this.saving() && !!this.date() && !this.takenError() && this.request().entries.length > 0 && this.request().slots.length > 0);

  ngOnInit(): void {
    const day = this.day();
    if (!day) return;
    const taken = new Set(this.taken());
    let date = day.todayClosed ? addDays(day.today, 1) : day.today;
    while (taken.has(date)) date = addDays(date, 1);
    this.date.set(date);
  }

  publish(): void {
    if (!this.canPublish()) return;
    this.saving.set(true);
    this.error.set('');
    this.api.publish(this.request()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: menu => { this.saving.set(false); this.copied.emit(menu); },
      error: (error: unknown) => { this.saving.set(false); this.error.set(problemMessage(error, $localize`:@@copy.failed:The menu could not be copied. Try again.`)); }
    });
  }
}
